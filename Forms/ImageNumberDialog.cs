using System;
using System.Drawing;
using System.Windows.Forms;
using Dental.Config;
using Dental.Utils;

namespace Dental.Forms
{
    /// <summary>
    /// 图像数量设置对话框 - 设置缩略图一行显示数量
    /// </summary>
    public class ImageNumberDialog : Form
    {
        // 控件
        private Label lblImageNumber;
        private NumericUpDown numericUpDownNum;
        private Button btnOK;
        private Button btnCancel;

        // 公共属性
        public int SelectedNumber { get; private set; }
        public bool NeedRefresh { get; private set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public ImageNumberDialog()
        {
            this.SelectedNumber = 6;
            this.NeedRefresh = false;

            InitializeComponents();
        }

        /// <summary>
        /// 初始化窗体和控件（代码设计UI）
        /// </summary>
        private void InitializeComponents()
        {
            // === 窗体属性设置 ===
            this.Text = LanguageManager.Instance.GetText("ImageNumberDialog.Text");
            this.Size = new Size(200, 160);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.BackColor = ColorTranslator.FromHtml("#FFFFE0"); // 米黄色
            this.Font = new Font("Tahoma", 8F);

            // === Label控件 ===
            lblImageNumber = new Label();
            lblImageNumber.Text = LanguageManager.Instance.GetText("lblImageNumber.Text");
            lblImageNumber.Location = new Point(15, 20);
            lblImageNumber.Size = new Size(100, 22);
            lblImageNumber.Font = new Font("Tahoma", 8F);
            lblImageNumber.TextAlign = ContentAlignment.MiddleLeft;
            this.Controls.Add(lblImageNumber);

            // === NumericUpDown控件 ===
            numericUpDownNum = new NumericUpDown();
            numericUpDownNum.Location = new Point(115, 20);
            numericUpDownNum.Size = new Size(60, 22);
            numericUpDownNum.Minimum = 1;
            numericUpDownNum.Maximum = 30;
            numericUpDownNum.Value = 6;
            numericUpDownNum.Increment = 1;
            numericUpDownNum.DecimalPlaces = 0;
            numericUpDownNum.Font = new Font("Tahoma", 8F);
            this.Controls.Add(numericUpDownNum);

            // === OK按钮 ===
            btnOK = new Button();
            btnOK.Text = LanguageManager.Instance.GetText("btnOK.Text");
            btnOK.Location = new Point(20, 75);
            btnOK.Size = new Size(70, 30);
            btnOK.Font = new Font("Tahoma", 8F);
            btnOK.DialogResult = DialogResult.OK;
            btnOK.Click += btnOK_Click;
            this.Controls.Add(btnOK);

            // === Cancel按钮 ===
            btnCancel = new Button();
            btnCancel.Text = LanguageManager.Instance.GetText("btnCancel.Text");
            btnCancel.Location = new Point(100, 75);
            btnCancel.Size = new Size(70, 30);
            btnCancel.Font = new Font("Tahoma", 8F);
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Click += btnCancel_Click;
            this.Controls.Add(btnCancel);

            // === 设置AcceptButton和CancelButton ===
            this.AcceptButton = btnOK;
            this.CancelButton = btnCancel;

            // === 注册Load事件 ===
            this.Load += ImageNumberDialog_Load;
        }

        /// <summary>
        /// 窗体加载事件 - 读取当前Num值
        /// </summary>
        private void ImageNumberDialog_Load(object sender, EventArgs e)
        {
            try
            {
                // 读取当前Num值
                int currentNum = ConfigManager.Instance.GetInt("Video", "Num", 6);

                // 验证范围
                if (currentNum < 1)
                    currentNum = 1;
                else if (currentNum > 30)
                    currentNum = 30;

                // 设置NumericUpDown的值
                numericUpDownNum.Value = currentNum;

                DiagnosticLogger.Info($"ImageNumberDialog加载，当前Num值：{currentNum}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("加载图像数量设置失败", ex);
                numericUpDownNum.Value = 6; // 默认值
            }
        }

        /// <summary>
        /// OK按钮点击事件 - 保存设置
        /// </summary>
        private void btnOK_Click(object sender, EventArgs e)
        {
            try
            {
                // 获取输入值
                int newNum = (int)numericUpDownNum.Value;

                // 边界检查（虽然NumericUpDown已限制，但仍需验证）
                if (newNum < 1)
                    newNum = 1;
                else if (newNum > 30)
                    newNum = 30;

                // 保存到Sys.ini
                ConfigManager.Instance.SetValue("Video", "Num", newNum.ToString());
                ConfigManager.Instance.Save();

                DiagnosticLogger.Info($"图像数量已更新：{newNum}");

                // 设置返回值
                this.SelectedNumber = newNum;
                this.NeedRefresh = true;

                // 关闭对话框
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("保存图像数量设置失败", ex);
                MessageBox.Show($"保存设置失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Cancel按钮点击事件
        /// </summary>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.NeedRefresh = false;
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
