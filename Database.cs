using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;

namespace MeterCheck;

public static class Database
{
    // Файл базы данных лежит рядом с программой.
    private static readonly string DbPath = Path.Combine(AppContext.BaseDirectory, "metercheck.db");
    private static string ConnectionString => $"Data Source={DbPath}";

    public static SqliteConnection Open()
    {
        var c = new SqliteConnection(ConnectionString);
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys=ON;";
        cmd.ExecuteNonQuery();
        return c;
    }

    public static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public static void Initialize()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
        CREATE TABLE IF NOT EXISTS Role(
            id_role INTEGER PRIMARY KEY AUTOINCREMENT, title TEXT NOT NULL UNIQUE);
        CREATE TABLE IF NOT EXISTS Employee(
            id_employee INTEGER PRIMARY KEY AUTOINCREMENT,
            full_name TEXT NOT NULL, login TEXT NOT NULL UNIQUE,
            password_hash TEXT NOT NULL, id_role INTEGER NOT NULL REFERENCES Role(id_role));
        CREATE TABLE IF NOT EXISTS House(
            id_house INTEGER PRIMARY KEY AUTOINCREMENT,
            street TEXT NOT NULL, house_number TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS Apartment(
            id_apartment INTEGER PRIMARY KEY AUTOINCREMENT,
            id_house INTEGER NOT NULL REFERENCES House(id_house),
            number INTEGER NOT NULL CHECK(number > 0));
        CREATE TABLE IF NOT EXISTS Resident(
            id_resident INTEGER PRIMARY KEY AUTOINCREMENT,
            full_name TEXT NOT NULL, phone TEXT NULL,
            id_apartment INTEGER NOT NULL REFERENCES Apartment(id_apartment));
        CREATE TABLE IF NOT EXISTS MeterType(
            id_type INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL UNIQUE, resource TEXT NOT NULL,
            interval_years INTEGER NOT NULL CHECK(interval_years > 0));
        CREATE TABLE IF NOT EXISTS Meter(
            id_meter INTEGER PRIMARY KEY AUTOINCREMENT,
            serial_number TEXT NOT NULL, install_date TEXT NOT NULL,
            is_active INTEGER NOT NULL DEFAULT 1,
            id_apartment INTEGER NOT NULL REFERENCES Apartment(id_apartment),
            id_type INTEGER NOT NULL REFERENCES MeterType(id_type));
        CREATE TABLE IF NOT EXISTS Verification(
            id_verification INTEGER PRIMARY KEY AUTOINCREMENT,
            id_meter INTEGER NOT NULL REFERENCES Meter(id_meter),
            verified_on TEXT NOT NULL, valid_until TEXT NOT NULL,
            is_passed INTEGER NOT NULL, arshin_number TEXT NULL,
            id_employee INTEGER NOT NULL REFERENCES Employee(id_employee),
            CHECK(valid_until > verified_on));
        CREATE TABLE IF NOT EXISTS Notification(
            id_notification INTEGER PRIMARY KEY AUTOINCREMENT,
            id_meter INTEGER NOT NULL REFERENCES Meter(id_meter),
            id_employee INTEGER NOT NULL REFERENCES Employee(id_employee),
            sent_on TEXT NOT NULL, channel TEXT NOT NULL, note TEXT NULL);
        CREATE TABLE IF NOT EXISTS Visit(
            id_visit INTEGER PRIMARY KEY AUTOINCREMENT,
            id_apartment INTEGER NOT NULL REFERENCES Apartment(id_apartment),
            planned_on TEXT NOT NULL, result TEXT NULL,
            id_employee INTEGER NOT NULL REFERENCES Employee(id_employee));
        """;
        cmd.ExecuteNonQuery();

        foreach (var role in new[] { "Инспектор", "Мастер", "Руководитель", "Администратор" })
        {
            using var r = c.CreateCommand();
            r.CommandText = "INSERT OR IGNORE INTO Role(title) VALUES($r)";
            r.Parameters.AddWithValue("$r", role);
            r.ExecuteNonQuery();
        }
        using var count = c.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM Employee";
        if (Convert.ToInt32(count.ExecuteScalar()) == 0)
        {
            using var seed = c.CreateCommand();
            seed.CommandText = """
                INSERT INTO Employee(full_name,login,password_hash,id_role)
                VALUES('Администратор системы','admin',$hash,
                    (SELECT id_role FROM Role WHERE title='Администратор'));
                """;
            seed.Parameters.AddWithValue("$hash", Hash("admin123"));
            seed.ExecuteNonQuery();
        }

        // Дополнительные демонстрационные данные из SQLite-скрипта.
        var seedPath = Path.Combine(AppContext.BaseDirectory, "MeterCheck.SQLite.sql");
        if (File.Exists(seedPath))
        {
            using var seed = c.CreateCommand();
            seed.CommandText = File.ReadAllText(seedPath, Encoding.UTF8);
            seed.ExecuteNonQuery();
        }
    }

    public static DataTableQuery Query(string sql, params (string, object?)[] args)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        using var reader = cmd.ExecuteReader();

        // Не используем DataTable.Load(reader): Microsoft.Data.Sqlite может
        // передавать метаданные ограничений, из-за которых Load выбрасывает
        // ConstraintException при чтении вычисляемых столбцов и JOIN.
        // Формируем таблицу по фактическому набору строк без навязанных ключей.
        var table = new System.Data.DataTable();
        for (int i = 0; i < reader.FieldCount; i++)
        {
            var columnName = reader.GetName(i);
            if (string.IsNullOrWhiteSpace(columnName)) columnName = $"Column{i + 1}";
            var baseName = columnName;
            int suffix = 2;
            while (table.Columns.Contains(columnName))
                columnName = $"{baseName}_{suffix++}";
            table.Columns.Add(columnName, typeof(object));
        }

        while (reader.Read())
        {
            var values = new object[reader.FieldCount];
            reader.GetValues(values);
            table.Rows.Add(values);
        }

        return new DataTableQuery(table);
    }

    public static int Execute(string sql, params (string, object?)[] args)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd.ExecuteNonQuery();
    }

    public static object? Scalar(string sql, params (string, object?)[] args)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd.ExecuteScalar();
    }

    public static UserInfo? Authenticate(string login, string password)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            SELECT e.id_employee,e.full_name,e.login,r.title
            FROM Employee e JOIN Role r ON r.id_role=e.id_role
            WHERE e.login=$login AND e.password_hash=$hash
            """;
        cmd.Parameters.AddWithValue("$login", login);
        cmd.Parameters.AddWithValue("$hash", Hash(password));
        using var rd = cmd.ExecuteReader();
        return rd.Read() ? new UserInfo(rd.GetInt32(0), rd.GetString(1), rd.GetString(2), rd.GetString(3)) : null;
    }
}

public sealed record UserInfo(int Id, string FullName, string Login, string Role);
public sealed class DataTableQuery(System.Data.DataTable table)
{
    public System.Data.DataTable Table { get; } = table;
}
