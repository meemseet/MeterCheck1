using System.Data;

namespace MeterCheck;

public class ChooseForm : Form
{
    public int? SelectedId => cmbItems.SelectedValue is null ? null : Convert.ToInt32(cmbItems.SelectedValue);

    public ChooseForm()
    {
        InitializeComponent();
    }

    public ChooseForm(string title, string prompt, DataTable data, string displayColumn) : this()
    {
        Text = title;
        lblPrompt.Text = prompt;
        cmbItems.DisplayMember = displayColumn;
        cmbItems.ValueMember = "id";
        cmbItems.DataSource = data;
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
        cmbItems = new ComboBox();
        btnOk = new Button();
        SuspendLayout();
        // 
        // lblPrompt
        // 
        lblPrompt.AutoSize = true;
        lblPrompt.Location = new Point(15, 15);
        lblPrompt.Text = "Выберите значение:";
        lblPrompt.Name = "lblPrompt";
        // 
        // cmbItems
        // 
        cmbItems.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbItems.FormattingEnabled = true;
        cmbItems.Location = new Point(15, 42);
        cmbItems.Size = new Size(450, 23);
        cmbItems.Name = "cmbItems";
        // 
        // btnOk
        // 
        btnOk.Text = "Выбрать";
        btnOk.Size = new Size(110, 34);
        btnOk.UseVisualStyleBackColor = true;
        btnOk.DialogResult = DialogResult.OK;
        btnOk.Location = new Point(355, 80);
        btnOk.Name = "btnOk";
        // 
        // ChooseForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        AcceptButton = btnOk;
        ClientSize = new Size(480, 130);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Выбор";
        Controls.Add(lblPrompt);
        Controls.Add(cmbItems);
        Controls.Add(btnOk);
        Name = "ChooseForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblPrompt;
    private ComboBox cmbItems;
    private Button btnOk;
#nullable restore
}
