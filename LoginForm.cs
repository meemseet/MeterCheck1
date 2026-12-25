namespace MeterCheck;

public class LoginForm : Form
{
    public UserInfo? CurrentUser { get; private set; }

    public LoginForm()
    {
        InitializeComponent();
    }

    private void btnLogin_Click(object? sender, EventArgs e)
    {
        CurrentUser = Database.Authenticate(txtLogin.Text.Trim(), txtPassword.Text);
        if (CurrentUser is null) { MessageBox.Show("Неверный логин или пароль."); return; }
        DialogResult = DialogResult.OK; Close();
    }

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
        lblLogin = new Label();
        txtLogin = new TextBox();
        lblPassword = new Label();
        txtPassword = new TextBox();
        lblHint = new Label();
        btnLogin = new Button();
        SuspendLayout();
        // 
        // lblLogin
        // 
        lblLogin.AutoSize = true;
        lblLogin.Location = new Point(24, 31);
        lblLogin.Text = "Логин";
        lblLogin.Name = "lblLogin";
        // 
        // txtLogin
        // 
        txtLogin.Location = new Point(124, 27);
        txtLogin.Size = new Size(230, 23);
        txtLogin.Text = "admin";
        txtLogin.Name = "txtLogin";
        // 
        // lblPassword
        // 
        lblPassword.AutoSize = true;
        lblPassword.Location = new Point(24, 69);
        lblPassword.Text = "Пароль";
        lblPassword.Name = "lblPassword";
        // 
        // txtPassword
        // 
        txtPassword.Location = new Point(124, 65);
        txtPassword.Size = new Size(230, 23);
        txtPassword.Text = "admin123";
        txtPassword.UseSystemPasswordChar = true;
        txtPassword.Name = "txtPassword";
        // 
        // lblHint
        // 
        lblHint.AutoSize = true;
        lblHint.Location = new Point(24, 110);
        lblHint.Text = "Первый вход: admin / admin123";
        lblHint.ForeColor = Color.DimGray;
        lblHint.Name = "lblHint";
        // 
        // btnLogin
        // 
        btnLogin.Text = "Войти";
        btnLogin.Size = new Size(110, 34);
        btnLogin.UseVisualStyleBackColor = true;
        btnLogin.Location = new Point(244, 150);
        btnLogin.Name = "btnLogin";
        btnLogin.Click += btnLogin_Click;
        // 
        // LoginForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        AcceptButton = btnLogin;
        ClientSize = new Size(380, 210);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "MeterCheck — вход";
        Controls.Add(lblLogin);
        Controls.Add(txtLogin);
        Controls.Add(lblPassword);
        Controls.Add(txtPassword);
        Controls.Add(lblHint);
        Controls.Add(btnLogin);
        Name = "LoginForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblLogin;
    private TextBox txtLogin;
    private Label lblPassword;
    private TextBox txtPassword;
    private Label lblHint;
    private Button btnLogin;
#nullable restore
}
