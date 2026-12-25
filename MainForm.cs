using System.Data;
using System.Text;

namespace MeterCheck;

public class MainForm : Form
{
    private readonly UserInfo user;

    public MainForm(UserInfo currentUser)
    {
        InitializeComponent();
        user = currentUser;
        Text = $"MeterCheck — контроль сроков поверки приборов учёта | {user.FullName} ({user.Role})";
    }

    private void MainForm_Load(object? sender, EventArgs e) => RefreshAll();

    private void metersGrid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.ColumnIndex < 0 || e.CellStyle is null) return;
        if (metersGrid.Columns[e.ColumnIndex].Name == "Статус" && e.Value is string s)
        {
            if (s == "Просрочен") e.CellStyle.BackColor = Color.MistyRose;
            else if (s == "Истекает") e.CellStyle.BackColor = Color.LemonChiffon;
            else if (s == "Не годен") e.CellStyle.BackColor = Color.Gainsboro;
        }
    }

    private void tabDirectories_Enter(object? sender, EventArgs e) { LoadHouses(housesGrid); LoadTypes(typesGrid); }

    private void btnAddMeter_Click(object? sender, EventArgs e) => AddMeter();
    private void btnAddVerification_Click(object? sender, EventArgs e) => AddVerification();
    private void btnRefreshMeters_Click(object? sender, EventArgs e) => RefreshMeters();
    private void btnAddHouse_Click(object? sender, EventArgs e) => AddHouse(housesGrid);
    private void btnAddApartment_Click(object? sender, EventArgs e) => AddApartment();
    private void btnAddResident_Click(object? sender, EventArgs e) => AddResident();
    private void btnAddMeterType_Click(object? sender, EventArgs e) => AddMeterType();
    private void btnAddNotification_Click(object? sender, EventArgs e) => AddNotification();
    private void btnRefreshNotifications_Click(object? sender, EventArgs e) => LoadNotifications();
    private void btnAddVisit_Click(object? sender, EventArgs e) => AddVisit();
    private void btnCompleteVisit_Click(object? sender, EventArgs e) => CompleteVisit();
    private void btnRefreshVisits_Click(object? sender, EventArgs e) => LoadVisits();
    private void btnExportMeters_Click(object? sender, EventArgs e) => ExportMeters();
    private void btnExportOverdue_Click(object? sender, EventArgs e) => ExportOverdue();
    private void btnExportNotifications_Click(object? sender, EventArgs e) => ExportNotifications();

    private void RefreshAll()
    {
        RefreshMeters(); LoadNotifications(); LoadVisits();
        int total = Convert.ToInt32(Database.Scalar("SELECT COUNT(*) FROM Meter WHERE is_active=1") ?? 0);
        int overdue = Convert.ToInt32(Database.Scalar("""
            SELECT COUNT(*) FROM Meter m WHERE m.is_active=1 AND
            (SELECT v.valid_until FROM Verification v WHERE v.id_meter=m.id_meter AND v.is_passed=1
             ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1) < $today
            """, ("$today", DateTime.Today.ToString("yyyy-MM-dd"))) ?? 0);
        int expiring = Convert.ToInt32(Database.Scalar("""
            SELECT COUNT(*) FROM Meter m WHERE m.is_active=1 AND
            (SELECT v.valid_until FROM Verification v WHERE v.id_meter=m.id_meter AND v.is_passed=1
             ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1) BETWEEN $today AND $limit
            """, ("$today", DateTime.Today.ToString("yyyy-MM-dd")),
                 ("$limit", DateTime.Today.AddDays(60).ToString("yyyy-MM-dd"))) ?? 0);
        lblSummary.Text = $"Активных приборов: {total}     Истекает в ближайшие 60 дней: {expiring}     Просрочено: {overdue}";
    }

    private void RefreshMeters()
    {
        metersGrid.DataSource = Database.Query("""
            SELECT m.id_meter AS 'ID', m.serial_number AS 'Заводской номер',
              mt.name AS 'Тип', mt.resource AS 'Ресурс',
              h.street || ', д. ' || h.house_number || ', кв. ' || a.number AS 'Адрес',
              m.install_date AS 'Дата установки',
              COALESCE((SELECT v.verified_on FROM Verification v WHERE v.id_meter=m.id_meter
                ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1),'—') AS 'Последняя поверка',
              COALESCE((SELECT v.valid_until FROM Verification v WHERE v.id_meter=m.id_meter AND v.is_passed=1
                ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1),'—') AS 'Действует до',
              CASE WHEN m.is_active=0 THEN 'Не активен'
                WHEN (SELECT v.is_passed FROM Verification v WHERE v.id_meter=m.id_meter
                      ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1)=0 THEN 'Не годен'
                WHEN (SELECT v.valid_until FROM Verification v WHERE v.id_meter=m.id_meter AND v.is_passed=1
                      ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1) IS NULL THEN 'Нет поверки'
                WHEN (SELECT v.valid_until FROM Verification v WHERE v.id_meter=m.id_meter AND v.is_passed=1
                      ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1) < $today THEN 'Просрочен'
                WHEN (SELECT v.valid_until FROM Verification v WHERE v.id_meter=m.id_meter AND v.is_passed=1
                      ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1) <= $limit THEN 'Истекает'
                ELSE 'Действует' END AS 'Статус'
            FROM Meter m JOIN MeterType mt ON mt.id_type=m.id_type
            JOIN Apartment a ON a.id_apartment=m.id_apartment
            JOIN House h ON h.id_house=a.id_house
            ORDER BY h.street,h.house_number,a.number,m.serial_number
            """, ("$today", DateTime.Today.ToString("yyyy-MM-dd")),
                 ("$limit", DateTime.Today.AddDays(60).ToString("yyyy-MM-dd"))).Table;
        if (metersGrid.Columns.Contains("ID")) metersGrid.Columns["ID"].Visible = false;
    }

    private void LoadHouses(DataGridView grid)
    {
        grid.DataSource = Database.Query("""
            SELECT h.id_house AS ID,h.street AS Улица,h.house_number AS Дом,
              COUNT(a.id_apartment) AS Квартир
            FROM House h LEFT JOIN Apartment a ON a.id_house=h.id_house
            GROUP BY h.id_house ORDER BY h.street,h.house_number
            """).Table;
        if (grid.Columns.Contains("ID")) grid.Columns["ID"].Visible = false;
    }

    private void LoadTypes(DataGridView grid)
    {
        grid.DataSource = Database.Query("SELECT id_type AS ID,name AS 'Тип прибора',resource AS 'Ресурс',interval_years AS 'Интервал, лет' FROM MeterType ORDER BY name").Table;
        if (grid.Columns.Contains("ID")) grid.Columns["ID"].Visible = false;
    }

    private void LoadNotifications()
    {
        notificationsGrid.DataSource = Database.Query("""
            SELECT n.id_notification AS ID,m.serial_number AS 'Прибор',
              n.sent_on AS 'Дата',n.channel AS 'Канал',n.note AS 'Примечание',
              e.full_name AS 'Сотрудник'
            FROM Notification n JOIN Meter m ON m.id_meter=n.id_meter
            JOIN Employee e ON e.id_employee=n.id_employee
            ORDER BY n.sent_on DESC,n.id_notification DESC
            """).Table;
        if (notificationsGrid.Columns.Contains("ID")) notificationsGrid.Columns["ID"].Visible = false;
    }

    private void LoadVisits()
    {
        visitsGrid.DataSource = Database.Query("""
            SELECT v.id_visit AS ID,h.street || ', д. ' || h.house_number || ', кв. ' || a.number AS 'Адрес',
              v.planned_on AS 'Дата обхода',COALESCE(v.result,'Не выполнен') AS 'Результат',
              e.full_name AS 'Ответственный'
            FROM Visit v JOIN Apartment a ON a.id_apartment=v.id_apartment
            JOIN House h ON h.id_house=a.id_house JOIN Employee e ON e.id_employee=v.id_employee
            ORDER BY v.planned_on DESC
            """).Table;
        if (visitsGrid.Columns.Contains("ID")) visitsGrid.Columns["ID"].Visible = false;
    }

    private static bool Ask(string title, string prompt, out string value)
    {
        using var f = new InputForm(title, prompt);
        var result = f.ShowDialog();
        value = f.Value;
        return result == DialogResult.OK && value.Length > 0;
    }

    private static int? Choose(string title, string prompt, DataTable data, string displayColumn)
    {
        using var f = new ChooseForm(title, prompt, data, displayColumn);
        return f.ShowDialog() == DialogResult.OK ? f.SelectedId : null;
    }

    private void AddHouse(DataGridView grid)
    {
        if (!Ask("Новый дом", "Улица:", out var street)) return;
        if (!Ask("Новый дом", "Номер дома:", out var number)) return;
        Database.Execute("INSERT INTO House(street,house_number) VALUES($s,$n)", ("$s", street), ("$n", number));
        LoadHouses(grid);
    }

    private void AddApartment()
    {
        var houses = Database.Query("SELECT id_house AS id,street || ', д. ' || house_number AS name FROM House ORDER BY street").Table;
        var houseId = Choose("Квартира", "Выберите дом:", houses, "name");
        if (houseId is null) return;
        if (!Ask("Квартира", "Номер квартиры:", out var num) || !int.TryParse(num, out var n) || n <= 0) { MessageBox.Show("Введите положительный номер квартиры."); return; }
        Database.Execute("INSERT INTO Apartment(id_house,number) VALUES($h,$n)", ("$h", houseId), ("$n", n));
        MessageBox.Show("Квартира добавлена.");
    }

    private void AddResident()
    {
        var apartments = Database.Query("""
            SELECT a.id_apartment AS id,h.street || ', д. ' || h.house_number || ', кв. ' || a.number AS name
            FROM Apartment a JOIN House h ON h.id_house=a.id_house ORDER BY h.street,a.number
            """).Table;
        var id = Choose("Житель", "Выберите квартиру:", apartments, "name");
        if (id is null) return;
        if (!Ask("Житель", "ФИО:", out var name)) return;
        Ask("Житель", "Телефон (можно оставить пустым):", out var phone);
        Database.Execute("INSERT INTO Resident(full_name,phone,id_apartment) VALUES($n,$p,$a)", ("$n", name), ("$p", phone), ("$a", id));
        MessageBox.Show("Житель добавлен.");
    }

    private void AddMeterType()
    {
        if (!Ask("Тип прибора", "Название типа (например, Счётчик холодной воды):", out var name)) return;
        if (!Ask("Тип прибора", "Измеряемый ресурс:", out var resource)) return;
        if (!Ask("Тип прибора", "Интервал поверки в годах (по паспорту):", out var years) || !int.TryParse(years, out var y) || y <= 0) { MessageBox.Show("Интервал должен быть положительным целым числом."); return; }
        try { Database.Execute("INSERT INTO MeterType(name,resource,interval_years) VALUES($n,$r,$y)", ("$n", name), ("$r", resource), ("$y", y)); MessageBox.Show("Тип прибора добавлен."); }
        catch (Exception ex) { MessageBox.Show("Не удалось добавить тип: " + ex.Message); }
    }

    private void AddMeter()
    {
        var apartments = Database.Query("""
            SELECT a.id_apartment AS id,h.street || ', д. ' || h.house_number || ', кв. ' || a.number AS name
            FROM Apartment a JOIN House h ON h.id_house=a.id_house ORDER BY h.street,a.number
            """).Table;
        var types = Database.Query("SELECT id_type AS id,name AS name FROM MeterType ORDER BY name").Table;
        var apartmentId = Choose("Новый прибор", "Квартира:", apartments, "name");
        if (apartmentId is null) return;
        var typeId = Choose("Новый прибор", "Тип прибора:", types, "name");
        if (typeId is null) return;
        if (!Ask("Новый прибор", "Заводской номер:", out var serial)) return;
        if (!Ask("Новый прибор", "Дата установки (ГГГГ-ММ-ДД):", out var dateText) || !DateTime.TryParse(dateText, out var date)) { MessageBox.Show("Некорректная дата."); return; }
        try { Database.Execute("INSERT INTO Meter(serial_number,install_date,id_apartment,id_type) VALUES($s,$d,$a,$t)", ("$s", serial), ("$d", date.ToString("yyyy-MM-dd")), ("$a", apartmentId), ("$t", typeId)); RefreshMeters(); }
        catch (Exception ex) { MessageBox.Show("Ошибка добавления: " + ex.Message); }
    }

    private void AddVerification()
    {
        if (metersGrid.CurrentRow is null) { MessageBox.Show("Сначала выберите прибор во вкладке «Приборы и сроки»."); return; }
        var meterId = Convert.ToInt32(metersGrid.CurrentRow.Cells["ID"].Value);
        if (!Ask("Новая поверка", "Дата поверки (ГГГГ-ММ-ДД):", out var verifiedText) || !DateTime.TryParse(verifiedText, out var verified)) { MessageBox.Show("Некорректная дата."); return; }
        if (!Ask("Новая поверка", "Действует до (ГГГГ-ММ-ДД):", out var validText) || !DateTime.TryParse(validText, out var valid) || valid <= verified) { MessageBox.Show("Дата окончания должна быть позже даты поверки."); return; }
        if (!Ask("Новая поверка", "Номер записи ФГИС «Аршин» (необязательно, введите - если нет):", out var arshin)) arshin = "";
        var passed = MessageBox.Show("Поверка пройдена успешно?", "Результат поверки", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        Database.Execute("""
            INSERT INTO Verification(id_meter,verified_on,valid_until,is_passed,arshin_number,id_employee)
            VALUES($m,$v,$u,$p,$a,$e)
            """, ("$m", meterId), ("$v", verified.ToString("yyyy-MM-dd")), ("$u", valid.ToString("yyyy-MM-dd")),
                 ("$p", passed ? 1 : 0), ("$a", arshin == "-" ? "" : arshin), ("$e", user.Id));
        RefreshAll();
    }

    private void AddNotification()
    {
        var meters = Database.Query("SELECT id_meter AS id,serial_number AS name FROM Meter WHERE is_active=1 ORDER BY serial_number").Table;
        var id = Choose("Уведомление", "Выберите прибор:", meters, "name");
        if (id is null) return;
        if (!Ask("Уведомление", "Канал (телефон, бумажное, e-mail и т.п.):", out var channel)) return;
        Ask("Уведомление", "Примечание:", out var note);
        Database.Execute("INSERT INTO Notification(id_meter,id_employee,sent_on,channel,note) VALUES($m,$e,$d,$c,$n)",
            ("$m", id), ("$e", user.Id), ("$d", DateTime.Today.ToString("yyyy-MM-dd")), ("$c", channel), ("$n", note));
        LoadNotifications();
        MessageBox.Show("Запись об уведомлении сохранена. Фактическая отправка сообщения жителю выполняется сотрудником вне программы.");
    }

    private void AddVisit()
    {
        var apartments = Database.Query("""
            SELECT a.id_apartment AS id,h.street || ', д. ' || h.house_number || ', кв. ' || a.number AS name
            FROM Apartment a JOIN House h ON h.id_house=a.id_house ORDER BY h.street,a.number
            """).Table;
        var id = Choose("Планирование обхода", "Квартира:", apartments, "name");
        if (id is null) return;
        if (!Ask("Планирование обхода", "Дата (ГГГГ-ММ-ДД):", out var dateText) || !DateTime.TryParse(dateText, out var date)) { MessageBox.Show("Некорректная дата."); return; }
        Database.Execute("INSERT INTO Visit(id_apartment,planned_on,id_employee) VALUES($a,$d,$e)", ("$a", id), ("$d", date.ToString("yyyy-MM-dd")), ("$e", user.Id));
        LoadVisits();
    }

    private void CompleteVisit()
    {
        if (visitsGrid.CurrentRow is null) { MessageBox.Show("Выберите обход."); return; }
        if (!Ask("Результат обхода", "Результат / комментарий:", out var result)) return;
        var id = Convert.ToInt32(visitsGrid.CurrentRow.Cells["ID"].Value);
        Database.Execute("UPDATE Visit SET result=$r WHERE id_visit=$id", ("$r", result), ("$id", id));
        LoadVisits();
    }

    private void ExportMeters() => Export("""
        SELECT m.serial_number AS 'Заводской номер',mt.name AS 'Тип',mt.resource AS 'Ресурс',
        h.street || ', д. ' || h.house_number || ', кв. ' || a.number AS 'Адрес',
        m.install_date AS 'Дата установки'
        FROM Meter m JOIN MeterType mt ON mt.id_type=m.id_type
        JOIN Apartment a ON a.id_apartment=m.id_apartment JOIN House h ON h.id_house=a.id_house
        ORDER BY h.street,h.house_number,a.number
        """, "Реестр приборов");

    private void ExportOverdue() => Export("""
        SELECT m.serial_number AS 'Заводской номер',mt.name AS 'Тип',
        h.street || ', д. ' || h.house_number || ', кв. ' || a.number AS 'Адрес',
        v.valid_until AS 'Срок поверки'
        FROM Meter m JOIN MeterType mt ON mt.id_type=m.id_type
        JOIN Apartment a ON a.id_apartment=m.id_apartment JOIN House h ON h.id_house=a.id_house
        JOIN Verification v ON v.id_verification=(SELECT v2.id_verification FROM Verification v2
          WHERE v2.id_meter=m.id_meter AND v2.is_passed=1 ORDER BY v2.verified_on DESC,v2.id_verification DESC LIMIT 1)
        WHERE m.is_active=1 AND v.valid_until < $today ORDER BY v.valid_until
        """, "Просроченные приборы", ("$today", DateTime.Today.ToString("yyyy-MM-dd")));

    private void ExportNotifications() => Export("""
        SELECT m.serial_number AS 'Прибор',n.sent_on AS 'Дата',n.channel AS 'Канал',n.note AS 'Примечание'
        FROM Notification n JOIN Meter m ON m.id_meter=n.id_meter ORDER BY n.sent_on DESC
        """, "Журнал уведомлений");

    private void Export(string sql, string title, params (string, object?)[] args)
    {
        using var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = title + ".csv" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        var table = Database.Query(sql, args).Table;
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", table.Columns.Cast<DataColumn>().Select(c => Csv(c.ColumnName))));
        foreach (DataRow row in table.Rows)
            sb.AppendLine(string.Join(";", row.ItemArray.Select(v => Csv(Convert.ToString(v) ?? ""))));
        File.WriteAllText(dialog.FileName, "\uFEFF" + sb, Encoding.UTF8);
        MessageBox.Show($"Экспортировано строк: {table.Rows.Count}");
    }

    private static string Csv(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";

#nullable disable
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        tabs = new TabControl();
        tabDashboard = new TabPage();
        panelDashboard = new Panel();
        lblInfo = new Label();
        lblSummary = new Label();
        tabMeters = new TabPage();
        metersGrid = new DataGridView();
        barMeters = new FlowLayoutPanel();
        btnAddMeter = new Button();
        btnAddVerification = new Button();
        btnRefreshMeters = new Button();
        lblLegend = new Label();
        tabDirectories = new TabPage();
        split = new SplitContainer();
        housesGrid = new DataGridView();
        barHouses = new FlowLayoutPanel();
        btnAddHouse = new Button();
        btnAddApartment = new Button();
        btnAddResident = new Button();
        typesGrid = new DataGridView();
        barTypes = new FlowLayoutPanel();
        btnAddMeterType = new Button();
        tabNotifications = new TabPage();
        notificationsGrid = new DataGridView();
        barNotifications = new FlowLayoutPanel();
        btnAddNotification = new Button();
        btnRefreshNotifications = new Button();
        tabVisits = new TabPage();
        visitsGrid = new DataGridView();
        barVisits = new FlowLayoutPanel();
        btnAddVisit = new Button();
        btnCompleteVisit = new Button();
        btnRefreshVisits = new Button();
        tabReports = new TabPage();
        lblReports = new Label();
        panelReports = new FlowLayoutPanel();
        btnExportMeters = new Button();
        btnExportOverdue = new Button();
        btnExportNotifications = new Button();
        ((System.ComponentModel.ISupportInitialize)metersGrid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)split).BeginInit();
        ((System.ComponentModel.ISupportInitialize)housesGrid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)typesGrid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)notificationsGrid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)visitsGrid).BeginInit();
        split.Panel1.SuspendLayout();
        split.Panel2.SuspendLayout();
        split.SuspendLayout();
        tabs.SuspendLayout();
        tabDashboard.SuspendLayout();
        panelDashboard.SuspendLayout();
        tabMeters.SuspendLayout();
        barMeters.SuspendLayout();
        tabDirectories.SuspendLayout();
        barHouses.SuspendLayout();
        barTypes.SuspendLayout();
        tabNotifications.SuspendLayout();
        barNotifications.SuspendLayout();
        tabVisits.SuspendLayout();
        barVisits.SuspendLayout();
        tabReports.SuspendLayout();
        panelReports.SuspendLayout();
        SuspendLayout();
        // 
        // tabs
        // 
        tabs.TabPages.Add(tabDashboard);
        tabs.TabPages.Add(tabMeters);
        tabs.TabPages.Add(tabDirectories);
        tabs.TabPages.Add(tabNotifications);
        tabs.TabPages.Add(tabVisits);
        tabs.TabPages.Add(tabReports);
        tabs.Dock = DockStyle.Fill;
        tabs.SelectedIndex = 0;
        tabs.Name = "tabs";
        // 
        // tabDashboard
        // 
        tabDashboard.Controls.Add(panelDashboard);
        tabDashboard.Text = "Обзор";
        tabDashboard.UseVisualStyleBackColor = true;
        tabDashboard.Name = "tabDashboard";
        // 
        // panelDashboard
        // 
        panelDashboard.Controls.Add(lblInfo);
        panelDashboard.Controls.Add(lblSummary);
        panelDashboard.Dock = DockStyle.Fill;
        panelDashboard.Padding = new Padding(18);
        panelDashboard.Name = "panelDashboard";
        // 
        // lblInfo
        // 
        lblInfo.Dock = DockStyle.Top;
        lblInfo.Height = 110;
        lblInfo.Text = "Система ведёт единый реестр приборов, рассчитывает срок следующей поверки, выделяет приборы с остатком 60 дней и менее, а также просроченные приборы.\r\nСтатус рассчитывается по последней успешной поверке. Интервал берётся из справочника типа прибора.";
        lblInfo.Font = new Font("Segoe UI", 10F);
        lblInfo.Padding = new Padding(12);
        lblInfo.Name = "lblInfo";
        // 
        // lblSummary
        // 
        lblSummary.Dock = DockStyle.Top;
        lblSummary.Height = 58;
        lblSummary.Text = "Контроль сроков поверки приборов учёта";
        lblSummary.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        lblSummary.Padding = new Padding(12);
        lblSummary.Name = "lblSummary";
        // 
        // tabMeters
        // 
        tabMeters.Controls.Add(metersGrid);
        tabMeters.Controls.Add(barMeters);
        tabMeters.Text = "Приборы и сроки";
        tabMeters.UseVisualStyleBackColor = true;
        tabMeters.Name = "tabMeters";
        // 
        // metersGrid
        // 
        metersGrid.AllowUserToAddRows = false;
        metersGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        metersGrid.BackgroundColor = Color.White;
        metersGrid.Dock = DockStyle.Fill;
        metersGrid.MultiSelect = false;
        metersGrid.ReadOnly = true;
        metersGrid.RowHeadersVisible = false;
        metersGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        metersGrid.Name = "metersGrid";
        metersGrid.CellFormatting += metersGrid_CellFormatting;
        // 
        // barMeters
        // 
        barMeters.Controls.Add(btnAddMeter);
        barMeters.Controls.Add(btnAddVerification);
        barMeters.Controls.Add(btnRefreshMeters);
        barMeters.Controls.Add(lblLegend);
        barMeters.Dock = DockStyle.Top;
        barMeters.Height = 48;
        barMeters.Padding = new Padding(6);
        barMeters.Name = "barMeters";
        // 
        // btnAddMeter
        // 
        btnAddMeter.Text = "Добавить прибор";
        btnAddMeter.Size = new Size(140, 34);
        btnAddMeter.UseVisualStyleBackColor = true;
        btnAddMeter.Margin = new Padding(4);
        btnAddMeter.Name = "btnAddMeter";
        btnAddMeter.Click += btnAddMeter_Click;
        // 
        // btnAddVerification
        // 
        btnAddVerification.Text = "Внести поверку";
        btnAddVerification.Size = new Size(130, 34);
        btnAddVerification.UseVisualStyleBackColor = true;
        btnAddVerification.Margin = new Padding(4);
        btnAddVerification.Name = "btnAddVerification";
        btnAddVerification.Click += btnAddVerification_Click;
        // 
        // btnRefreshMeters
        // 
        btnRefreshMeters.Text = "Обновить";
        btnRefreshMeters.Size = new Size(100, 34);
        btnRefreshMeters.UseVisualStyleBackColor = true;
        btnRefreshMeters.Margin = new Padding(4);
        btnRefreshMeters.Name = "btnRefreshMeters";
        btnRefreshMeters.Click += btnRefreshMeters_Click;
        // 
        // lblLegend
        // 
        lblLegend.AutoSize = true;
        lblLegend.Location = new Point(0, 0);
        lblLegend.Text = "  Жёлтый — срок ≤ 60 дней; красный — просрочен.";
        lblLegend.Padding = new Padding(8, 10, 0, 0);
        lblLegend.Name = "lblLegend";
        // 
        // tabDirectories
        // 
        tabDirectories.Controls.Add(split);
        tabDirectories.Text = "Справочники";
        tabDirectories.UseVisualStyleBackColor = true;
        tabDirectories.Name = "tabDirectories";
        tabDirectories.Enter += tabDirectories_Enter;
        // 
        // split
        // 
        split.Panel1.Controls.Add(housesGrid);
        split.Panel1.Controls.Add(barHouses);
        split.Panel2.Controls.Add(typesGrid);
        split.Panel2.Controls.Add(barTypes);
        split.Dock = DockStyle.Fill;
        split.Size = new Size(1236, 752);
        split.SplitterDistance = 570;
        split.Name = "split";
        // 
        // housesGrid
        // 
        housesGrid.AllowUserToAddRows = false;
        housesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        housesGrid.BackgroundColor = Color.White;
        housesGrid.Dock = DockStyle.Fill;
        housesGrid.MultiSelect = false;
        housesGrid.ReadOnly = true;
        housesGrid.RowHeadersVisible = false;
        housesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        housesGrid.Name = "housesGrid";
        // 
        // barHouses
        // 
        barHouses.Controls.Add(btnAddHouse);
        barHouses.Controls.Add(btnAddApartment);
        barHouses.Controls.Add(btnAddResident);
        barHouses.Dock = DockStyle.Top;
        barHouses.Height = 56;
        barHouses.Padding = new Padding(6);
        barHouses.Name = "barHouses";
        // 
        // btnAddHouse
        // 
        btnAddHouse.Text = "Добавить дом";
        btnAddHouse.Size = new Size(120, 34);
        btnAddHouse.UseVisualStyleBackColor = true;
        btnAddHouse.Margin = new Padding(4);
        btnAddHouse.Name = "btnAddHouse";
        btnAddHouse.Click += btnAddHouse_Click;
        // 
        // btnAddApartment
        // 
        btnAddApartment.Text = "Добавить квартиру";
        btnAddApartment.Size = new Size(150, 34);
        btnAddApartment.UseVisualStyleBackColor = true;
        btnAddApartment.Margin = new Padding(4);
        btnAddApartment.Name = "btnAddApartment";
        btnAddApartment.Click += btnAddApartment_Click;
        // 
        // btnAddResident
        // 
        btnAddResident.Text = "Добавить жителя";
        btnAddResident.Size = new Size(140, 34);
        btnAddResident.UseVisualStyleBackColor = true;
        btnAddResident.Margin = new Padding(4);
        btnAddResident.Name = "btnAddResident";
        btnAddResident.Click += btnAddResident_Click;
        // 
        // typesGrid
        // 
        typesGrid.AllowUserToAddRows = false;
        typesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        typesGrid.BackgroundColor = Color.White;
        typesGrid.Dock = DockStyle.Fill;
        typesGrid.MultiSelect = false;
        typesGrid.ReadOnly = true;
        typesGrid.RowHeadersVisible = false;
        typesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        typesGrid.Name = "typesGrid";
        // 
        // barTypes
        // 
        barTypes.Controls.Add(btnAddMeterType);
        barTypes.Dock = DockStyle.Top;
        barTypes.Height = 56;
        barTypes.Padding = new Padding(6);
        barTypes.Name = "barTypes";
        // 
        // btnAddMeterType
        // 
        btnAddMeterType.Text = "Добавить тип прибора";
        btnAddMeterType.Size = new Size(170, 34);
        btnAddMeterType.UseVisualStyleBackColor = true;
        btnAddMeterType.Margin = new Padding(4);
        btnAddMeterType.Name = "btnAddMeterType";
        btnAddMeterType.Click += btnAddMeterType_Click;
        // 
        // tabNotifications
        // 
        tabNotifications.Controls.Add(notificationsGrid);
        tabNotifications.Controls.Add(barNotifications);
        tabNotifications.Text = "Уведомления";
        tabNotifications.UseVisualStyleBackColor = true;
        tabNotifications.Name = "tabNotifications";
        // 
        // notificationsGrid
        // 
        notificationsGrid.AllowUserToAddRows = false;
        notificationsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        notificationsGrid.BackgroundColor = Color.White;
        notificationsGrid.Dock = DockStyle.Fill;
        notificationsGrid.MultiSelect = false;
        notificationsGrid.ReadOnly = true;
        notificationsGrid.RowHeadersVisible = false;
        notificationsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        notificationsGrid.Name = "notificationsGrid";
        // 
        // barNotifications
        // 
        barNotifications.Controls.Add(btnAddNotification);
        barNotifications.Controls.Add(btnRefreshNotifications);
        barNotifications.Dock = DockStyle.Top;
        barNotifications.Height = 48;
        barNotifications.Padding = new Padding(6);
        barNotifications.Name = "barNotifications";
        // 
        // btnAddNotification
        // 
        btnAddNotification.Text = "Создать запись об уведомлении";
        btnAddNotification.Size = new Size(220, 34);
        btnAddNotification.UseVisualStyleBackColor = true;
        btnAddNotification.Margin = new Padding(4);
        btnAddNotification.Name = "btnAddNotification";
        btnAddNotification.Click += btnAddNotification_Click;
        // 
        // btnRefreshNotifications
        // 
        btnRefreshNotifications.Text = "Обновить";
        btnRefreshNotifications.Size = new Size(100, 34);
        btnRefreshNotifications.UseVisualStyleBackColor = true;
        btnRefreshNotifications.Margin = new Padding(4);
        btnRefreshNotifications.Name = "btnRefreshNotifications";
        btnRefreshNotifications.Click += btnRefreshNotifications_Click;
        // 
        // tabVisits
        // 
        tabVisits.Controls.Add(visitsGrid);
        tabVisits.Controls.Add(barVisits);
        tabVisits.Text = "Обходы";
        tabVisits.UseVisualStyleBackColor = true;
        tabVisits.Name = "tabVisits";
        // 
        // visitsGrid
        // 
        visitsGrid.AllowUserToAddRows = false;
        visitsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        visitsGrid.BackgroundColor = Color.White;
        visitsGrid.Dock = DockStyle.Fill;
        visitsGrid.MultiSelect = false;
        visitsGrid.ReadOnly = true;
        visitsGrid.RowHeadersVisible = false;
        visitsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        visitsGrid.Name = "visitsGrid";
        // 
        // barVisits
        // 
        barVisits.Controls.Add(btnAddVisit);
        barVisits.Controls.Add(btnCompleteVisit);
        barVisits.Controls.Add(btnRefreshVisits);
        barVisits.Dock = DockStyle.Top;
        barVisits.Height = 48;
        barVisits.Padding = new Padding(6);
        barVisits.Name = "barVisits";
        // 
        // btnAddVisit
        // 
        btnAddVisit.Text = "Запланировать обход";
        btnAddVisit.Size = new Size(170, 34);
        btnAddVisit.UseVisualStyleBackColor = true;
        btnAddVisit.Margin = new Padding(4);
        btnAddVisit.Name = "btnAddVisit";
        btnAddVisit.Click += btnAddVisit_Click;
        // 
        // btnCompleteVisit
        // 
        btnCompleteVisit.Text = "Отметить результат";
        btnCompleteVisit.Size = new Size(160, 34);
        btnCompleteVisit.UseVisualStyleBackColor = true;
        btnCompleteVisit.Margin = new Padding(4);
        btnCompleteVisit.Name = "btnCompleteVisit";
        btnCompleteVisit.Click += btnCompleteVisit_Click;
        // 
        // btnRefreshVisits
        // 
        btnRefreshVisits.Text = "Обновить";
        btnRefreshVisits.Size = new Size(100, 34);
        btnRefreshVisits.UseVisualStyleBackColor = true;
        btnRefreshVisits.Margin = new Padding(4);
        btnRefreshVisits.Name = "btnRefreshVisits";
        btnRefreshVisits.Click += btnRefreshVisits_Click;
        // 
        // tabReports
        // 
        tabReports.Controls.Add(lblReports);
        tabReports.Controls.Add(panelReports);
        tabReports.Text = "Отчёты";
        tabReports.UseVisualStyleBackColor = true;
        tabReports.Name = "tabReports";
        // 
        // lblReports
        // 
        lblReports.Dock = DockStyle.Top;
        lblReports.Height = 90;
        lblReports.Text = "Отчёты сохраняются в CSV и открываются в Microsoft Excel. Выгрузка просроченных приборов может использоваться бухгалтерией для дальнейшей обработки.";
        lblReports.Font = new Font("Segoe UI", 10F);
        lblReports.Padding = new Padding(18);
        lblReports.Name = "lblReports";
        // 
        // panelReports
        // 
        panelReports.Controls.Add(btnExportMeters);
        panelReports.Controls.Add(btnExportOverdue);
        panelReports.Controls.Add(btnExportNotifications);
        panelReports.AutoSize = true;
        panelReports.Dock = DockStyle.Top;
        panelReports.Padding = new Padding(18);
        panelReports.Name = "panelReports";
        // 
        // btnExportMeters
        // 
        btnExportMeters.Text = "Экспорт реестра приборов в CSV";
        btnExportMeters.Size = new Size(250, 34);
        btnExportMeters.UseVisualStyleBackColor = true;
        btnExportMeters.Margin = new Padding(4);
        btnExportMeters.Name = "btnExportMeters";
        btnExportMeters.Click += btnExportMeters_Click;
        // 
        // btnExportOverdue
        // 
        btnExportOverdue.Text = "Экспорт просроченных приборов в CSV";
        btnExportOverdue.Size = new Size(280, 34);
        btnExportOverdue.UseVisualStyleBackColor = true;
        btnExportOverdue.Margin = new Padding(4);
        btnExportOverdue.Name = "btnExportOverdue";
        btnExportOverdue.Click += btnExportOverdue_Click;
        // 
        // btnExportNotifications
        // 
        btnExportNotifications.Text = "Экспорт уведомлений в CSV";
        btnExportNotifications.Size = new Size(220, 34);
        btnExportNotifications.UseVisualStyleBackColor = true;
        btnExportNotifications.Margin = new Padding(4);
        btnExportNotifications.Name = "btnExportNotifications";
        btnExportNotifications.Click += btnExportNotifications_Click;
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1234, 741);
        MinimumSize = new Size(950, 600);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "MeterCheck — контроль сроков поверки приборов учёта";
        Controls.Add(tabs);
        Name = "MainForm";
        Load += MainForm_Load;
        ((System.ComponentModel.ISupportInitialize)metersGrid).EndInit();
        ((System.ComponentModel.ISupportInitialize)split).EndInit();
        ((System.ComponentModel.ISupportInitialize)housesGrid).EndInit();
        ((System.ComponentModel.ISupportInitialize)typesGrid).EndInit();
        ((System.ComponentModel.ISupportInitialize)notificationsGrid).EndInit();
        ((System.ComponentModel.ISupportInitialize)visitsGrid).EndInit();
        split.Panel1.ResumeLayout(false);
        split.Panel2.ResumeLayout(false);
        tabs.ResumeLayout(false);
        tabs.PerformLayout();
        tabDashboard.ResumeLayout(false);
        tabDashboard.PerformLayout();
        panelDashboard.ResumeLayout(false);
        panelDashboard.PerformLayout();
        tabMeters.ResumeLayout(false);
        tabMeters.PerformLayout();
        barMeters.ResumeLayout(false);
        barMeters.PerformLayout();
        tabDirectories.ResumeLayout(false);
        tabDirectories.PerformLayout();
        split.ResumeLayout(false);
        split.PerformLayout();
        barHouses.ResumeLayout(false);
        barHouses.PerformLayout();
        barTypes.ResumeLayout(false);
        barTypes.PerformLayout();
        tabNotifications.ResumeLayout(false);
        tabNotifications.PerformLayout();
        barNotifications.ResumeLayout(false);
        barNotifications.PerformLayout();
        tabVisits.ResumeLayout(false);
        tabVisits.PerformLayout();
        barVisits.ResumeLayout(false);
        barVisits.PerformLayout();
        tabReports.ResumeLayout(false);
        tabReports.PerformLayout();
        panelReports.ResumeLayout(false);
        panelReports.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TabControl tabs;
    private TabPage tabDashboard;
    private Panel panelDashboard;
    private Label lblInfo;
    private Label lblSummary;
    private TabPage tabMeters;
    private DataGridView metersGrid;
    private FlowLayoutPanel barMeters;
    private Button btnAddMeter;
    private Button btnAddVerification;
    private Button btnRefreshMeters;
    private Label lblLegend;
    private TabPage tabDirectories;
    private SplitContainer split;
    private DataGridView housesGrid;
    private FlowLayoutPanel barHouses;
    private Button btnAddHouse;
    private Button btnAddApartment;
    private Button btnAddResident;
    private DataGridView typesGrid;
    private FlowLayoutPanel barTypes;
    private Button btnAddMeterType;
    private TabPage tabNotifications;
    private DataGridView notificationsGrid;
    private FlowLayoutPanel barNotifications;
    private Button btnAddNotification;
    private Button btnRefreshNotifications;
    private TabPage tabVisits;
    private DataGridView visitsGrid;
    private FlowLayoutPanel barVisits;
    private Button btnAddVisit;
    private Button btnCompleteVisit;
    private Button btnRefreshVisits;
    private TabPage tabReports;
    private Label lblReports;
    private FlowLayoutPanel panelReports;
    private Button btnExportMeters;
    private Button btnExportOverdue;
    private Button btnExportNotifications;
#nullable restore
}
