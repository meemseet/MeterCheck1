namespace MeterCheck;

public class InputForm : Form
{
    public string Value => txtValue.Text.Trim();

    public InputForm()
    {
        InitializeComponent();
    }

    public InputForm(string title, string prompt) : this()
    {
        Text = title;
        lblPrompt.Text = prompt;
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
        lblPrompt = new Label();
        txtValue = new TextBox();
        btnOk = new Button();
        SuspendLayout();
        // 
        // lblPrompt
        // 
        lblPrompt.AutoSize = true;
        lblPrompt.Location = new Point(15, 15);
        lblPrompt.Text = "Введите значение:";
        lblPrompt.Name = "lblPrompt";
        // 
        // txtValue
        // 
        txtValue.Location = new Point(15, 42);
        txtValue.Size = new Size(400, 23);
        txtValue.Name = "txtValue";
        // 
        // btnOk
        // 
        btnOk.Text = "Сохранить";
        btnOk.Size = new Size(110, 34);
        btnOk.UseVisualStyleBackColor = true;
        btnOk.DialogResult = DialogResult.OK;
        btnOk.Location = new Point(305, 80);
        btnOk.Name = "btnOk";
        // 
        // InputForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        AcceptButton = btnOk;
        ClientSize = new Size(430, 130);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Ввод данных";
        Controls.Add(lblPrompt);
        Controls.Add(txtValue);
        Controls.Add(btnOk);
        Name = "InputForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblPrompt;
    private TextBox txtValue;
    private Button btnOk;
#nullable restore
}
