namespace MeterCheck;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Database.Initialize();
        using var login = new LoginForm();
        if (login.ShowDialog() == DialogResult.OK && login.CurrentUser is not null)
            Application.Run(new MainForm(login.CurrentUser));
    }
}
