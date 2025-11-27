using System;
using System.Drawing;
using System.Windows.Forms;
using Dental.Config;
using Dental.Utils;

namespace Dental.Forms
{
    /// <summary>
    /// 语言选择窗体 - 程序启动时显示，用户选择界面语言
    /// </summary>
    public class LanguageSelectionForm : Form
    {
        // 控件
        private RadioButton rbEnglish;
        private RadioButton rbSpanish;
        private RadioButton rbChineseGB;
        private RadioButton rbBig5;
        private RadioButton rbGerman;
        private Button btnOK;

        /// <summary>
        /// 构造函数 - 初始化所有控件
        /// </summary>
        public LanguageSelectionForm()
        {
            InitializeComponents();
        }

        /// <summary>
        /// 初始化窗体和控件（代码设计UI）
        /// </summary>
        private void InitializeComponents()
        {
            // === 窗体属性设置 ===
            this.Text = "Language Selection / 语言选择";
            this.Size = new Size(380, 440);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = ColorTranslator.FromHtml("#F0F0F0");
            this.Font = new Font("Tahoma", 8F);

            // === 创建5个RadioButton ===
            int topMargin = 50;
            int leftMargin = 60;
            int spacing = 45;
            int currentY = topMargin;

            // 1. English
            rbEnglish = new RadioButton();
            rbEnglish.Text = "English";
            rbEnglish.Location = new Point(leftMargin, currentY);
            rbEnglish.Size = new Size(260, 40);
            rbEnglish.Font = new Font("Tahoma", 10F);
            rbEnglish.CheckedChanged += RadioButton_CheckedChanged;
            this.Controls.Add(rbEnglish);
            currentY += spacing;

            // 2. Español
            rbSpanish = new RadioButton();
            rbSpanish.Text = "Español";
            rbSpanish.Location = new Point(leftMargin, currentY);
            rbSpanish.Size = new Size(260, 40);
            rbSpanish.Font = new Font("Tahoma", 10F);
            rbSpanish.CheckedChanged += RadioButton_CheckedChanged;
            this.Controls.Add(rbSpanish);
            currentY += spacing;

            // 3. 简体中文
            rbChineseGB = new RadioButton();
            rbChineseGB.Text = "简体中文";
            rbChineseGB.Location = new Point(leftMargin, currentY);
            rbChineseGB.Size = new Size(260, 40);
            rbChineseGB.Font = new Font("Tahoma", 10F);
            rbChineseGB.CheckedChanged += RadioButton_CheckedChanged;
            this.Controls.Add(rbChineseGB);
            currentY += spacing;

            // 4. 繁體中文
            rbBig5 = new RadioButton();
            rbBig5.Text = "繁體中文";
            rbBig5.Location = new Point(leftMargin, currentY);
            rbBig5.Size = new Size(260, 40);
            rbBig5.Font = new Font("Tahoma", 10F);
            rbBig5.CheckedChanged += RadioButton_CheckedChanged;
            this.Controls.Add(rbBig5);
            currentY += spacing;

            // 5. Deutsch
            rbGerman = new RadioButton();
            rbGerman.Text = "Deutsch";
            rbGerman.Location = new Point(leftMargin, currentY);
            rbGerman.Size = new Size(260, 40);
            rbGerman.Font = new Font("Tahoma", 10F);
            rbGerman.CheckedChanged += RadioButton_CheckedChanged;
            this.Controls.Add(rbGerman);

            // === 创建确定按钮 ===
            btnOK = new Button();
            btnOK.Text = "OK / 确定";
            btnOK.Size = new Size(120, 35);
            btnOK.Location = new Point((this.ClientSize.Width - 120) / 2, currentY + 60);
            btnOK.Font = new Font("Tahoma", 9F);
            btnOK.Click += btnOK_Click;
            this.Controls.Add(btnOK);

            // === 注册Load事件 ===
            this.Load += LanguageSelectionForm_Load;
        }

        /// <summary>
        /// 窗体加载事件 - 读取当前语言设置并选中对应RadioButton
        /// </summary>
        private void LanguageSelectionForm_Load(object sender, EventArgs e)
        {
            try
            {
                // 读取当前语言设置（1-5）
                int currentLanguage = ConfigManager.Instance.GetInt("Video", "Language", 2);

                // 边界检查
                if (currentLanguage < 1 || currentLanguage > 5)
                {
                    currentLanguage = 2; // 默认简体中文
                }

                // 选中对应的RadioButton
                switch (currentLanguage)
                {
                    case 1:
                        rbEnglish.Checked = true;
                        break;
                    case 2:
                        rbChineseGB.Checked = true;
                        break;
                    case 3:
                        rbBig5.Checked = true;
                        break;
                    case 4:
                        rbGerman.Checked = true;
                        break;
                    case 5:
                        rbSpanish.Checked = true;
                        break;
                }

                DiagnosticLogger.Info($"LanguageSelectionForm加载，当前语言：{currentLanguage}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("加载语言选择窗体失败", ex);
                // 默认选中简体中文
                rbChineseGB.Checked = true;
            }
            finally
            {
                // 初始化完成，允许用户选择触发事件
                isInitializing = false;
            }
        }

        private bool isInitializing = true;  // 标记是否正在初始化

        /// <summary>
        /// RadioButton选中变化事件 - 保存语言并进入下一窗口
        /// </summary>
        private void RadioButton_CheckedChanged(object sender, EventArgs e)
        {
            RadioButton rb = sender as RadioButton;

            // 只处理选中事件（避免重复触发）
            if (rb == null || !rb.Checked)
                return;

            // 跳过初始化时的自动触发
            if (isInitializing)
                return;

            // 确定语言值（1-5）
            int languageValue = 2; // 默认简体中文

            if (rb == rbEnglish)
                languageValue = 1;
            else if (rb == rbChineseGB)
                languageValue = 2;
            else if (rb == rbBig5)
                languageValue = 3;
            else if (rb == rbGerman)
                languageValue = 4;
            else if (rb == rbSpanish)
                languageValue = 5;

            // 保存并进入下一窗口
            SaveLanguageAndProceed(languageValue);
        }

        /// <summary>
        /// 确定按钮点击事件 - 读取当前选中的语言并进入系统
        /// </summary>
        private void btnOK_Click(object sender, EventArgs e)
        {
            // 确定当前选中的RadioButton对应的语言值
            int languageValue = 2; // 默认简体中文

            if (rbEnglish.Checked)
                languageValue = 1;
            else if (rbChineseGB.Checked)
                languageValue = 2;
            else if (rbBig5.Checked)
                languageValue = 3;
            else if (rbGerman.Checked)
                languageValue = 4;
            else if (rbSpanish.Checked)
                languageValue = 5;

            // 保存并进入下一窗口
            SaveLanguageAndProceed(languageValue);
        }

        /// <summary>
        /// 保存语言选择并进入下一窗口
        /// </summary>
        private void SaveLanguageAndProceed(int languageValue)
        {
            try
            {
                // 1. 保存到Sys.ini
                ConfigManager.Instance.SetValue("Video", "Language", languageValue.ToString());
                ConfigManager.Instance.Save();

                DiagnosticLogger.Info($"保存语言设置：{languageValue}");

                // 2. 设置语言管理器（转换为0-based索引）
                LanguageManager.Instance.SetLanguage(languageValue - 1);

                // 3. 隐藏当前窗口
                this.Hide();

                // 4. 创建并显示患者管理窗体
                // 注意：这里需要依赖注入，暂时使用临时创建
                // TODO: 在实际集成时，通过依赖注入传递PatientRepository等对象
                PatientManagementForm patientForm = new PatientManagementForm();
                patientForm.ShowDialog();

                // 5. 关闭当前窗口
                this.Close();
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("保存语言设置失败", ex);
                MessageBox.Show($"保存语言设置失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
