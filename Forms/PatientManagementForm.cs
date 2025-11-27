using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Dental.Config;
using Dental.Database;
using Dental.Models;
using Dental.Utils;

namespace Dental.Forms
{
    /// <summary>
    /// 患者管理窗体 - 患者信息增删改查，程序主入口
    /// </summary>
    public class PatientManagementForm : Form
    {
        // 输入框控件
        private Label lblNo;
        private TextBox txtNo;
        private Label lblName;
        private TextBox txtName;
        private Label lblIdentityCard;
        private TextBox txtIdentityCard;
        private Label lblTel;
        private TextBox txtTel;

        // 按钮控件
        private Button btnAdd;
        private Button btnEdit;
        private Button btnDelete;
        private Button btnSearch;
        private Button btnEnter;
        private Button btnClear;  // 改名为btnClear,避免与MainForm的btnExit冲突

        // 患者列表
        private DataGridView dgvPatients;

        // 依赖注入
        private PatientRepository patientRepository;

        /// <summary>
        /// 构造函数
        /// </summary>
        public PatientManagementForm()
        {
            // 初始化Repository
            this.patientRepository = new PatientRepository();

            InitializeComponents();
        }

        /// <summary>
        /// 初始化窗体和控件（代码设计UI）
        /// </summary>
        private void InitializeComponents()
        {
            // === 窗体属性设置 ===
            this.Text = LanguageManager.Instance.GetText("PatientManagementForm.Text");
            this.Size = new Size(380, 480);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MaximizeBox = false;
            this.MinimizeBox = true;
            this.BackColor = ColorTranslator.FromHtml("#F0F0F0");
            this.Font = new Font("Tahoma", 8F);
            this.KeyPreview = true; // 启用键盘事件捕获

            int leftMargin = 10;
            int topMargin = 10;
            int labelWidth = 80;
            int textBoxWidth = 200;
            int rowHeight = 30;
            int currentY = topMargin;

            // === 创建输入框组 ===
            // 1. NO
            lblNo = new Label();
            lblNo.Text = LanguageManager.Instance.GetText("lblNo.Text");
            lblNo.Location = new Point(leftMargin, currentY + 5);
            lblNo.Size = new Size(labelWidth, 20);
            lblNo.TextAlign = ContentAlignment.MiddleLeft;
            this.Controls.Add(lblNo);

            txtNo = new TextBox();
            txtNo.Location = new Point(leftMargin + labelWidth, currentY);
            txtNo.Size = new Size(textBoxWidth, 22);
            txtNo.BackColor = Color.LightGray; // 只读，灰色背景
            txtNo.ReadOnly = true;
            txtNo.TabStop = false; // 不可选，Tab键跳过
            this.Controls.Add(txtNo);
            currentY += rowHeight;

            // 2. Name
            lblName = new Label();
            lblName.Text = LanguageManager.Instance.GetText("lblName.Text");
            lblName.Location = new Point(leftMargin, currentY + 5);
            lblName.Size = new Size(labelWidth, 20);
            lblName.TextAlign = ContentAlignment.MiddleLeft;
            this.Controls.Add(lblName);

            txtName = new TextBox();
            txtName.Location = new Point(leftMargin + labelWidth, currentY);
            txtName.Size = new Size(textBoxWidth, 22);
            txtName.BackColor = ColorTranslator.FromHtml("#FFE4E1");
            this.Controls.Add(txtName);
            currentY += rowHeight;

            // 3. Identity card
            lblIdentityCard = new Label();
            lblIdentityCard.Text = LanguageManager.Instance.GetText("lblIdentityCard.Text");
            lblIdentityCard.Location = new Point(leftMargin, currentY + 5);
            lblIdentityCard.Size = new Size(labelWidth, 20);
            lblIdentityCard.TextAlign = ContentAlignment.MiddleLeft;
            this.Controls.Add(lblIdentityCard);

            txtIdentityCard = new TextBox();
            txtIdentityCard.Location = new Point(leftMargin + labelWidth, currentY);
            txtIdentityCard.Size = new Size(textBoxWidth, 22);
            txtIdentityCard.BackColor = ColorTranslator.FromHtml("#FFE4E1");
            this.Controls.Add(txtIdentityCard);
            currentY += rowHeight;

            // 4. Tel
            lblTel = new Label();
            lblTel.Text = LanguageManager.Instance.GetText("lblTel.Text");
            lblTel.Location = new Point(leftMargin, currentY + 5);
            lblTel.Size = new Size(labelWidth, 20);
            lblTel.TextAlign = ContentAlignment.MiddleLeft;
            this.Controls.Add(lblTel);

            txtTel = new TextBox();
            txtTel.Location = new Point(leftMargin + labelWidth, currentY);
            txtTel.Size = new Size(textBoxWidth, 22);
            txtTel.BackColor = ColorTranslator.FromHtml("#FFE4E1");
            this.Controls.Add(txtTel);
            currentY += rowHeight + 10;

            // === 创建按钮组（2行×3列） ===
            int buttonWidth = 90;
            int buttonHeight = 30;
            int buttonSpacing = 10;
            int buttonsStartX = leftMargin + 10;

            // 第1行
            btnAdd = new Button();
            btnAdd.Text = LanguageManager.Instance.GetText("btnAdd.Text");
            btnAdd.Location = new Point(buttonsStartX, currentY);
            btnAdd.Size = new Size(buttonWidth, buttonHeight);
            btnAdd.BackColor = ColorTranslator.FromHtml("#FFE4E1");
            btnAdd.FlatStyle = FlatStyle.Flat;
            btnAdd.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#FFB6C1");
            btnAdd.Click += btnAdd_Click;
            this.Controls.Add(btnAdd);

            btnEdit = new Button();
            btnEdit.Text = LanguageManager.Instance.GetText("btnEdit.Text");
            btnEdit.Location = new Point(buttonsStartX + buttonWidth + buttonSpacing, currentY);
            btnEdit.Size = new Size(buttonWidth, buttonHeight);
            btnEdit.BackColor = ColorTranslator.FromHtml("#FFE4E1");
            btnEdit.FlatStyle = FlatStyle.Flat;
            btnEdit.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#FFB6C1");
            btnEdit.Click += btnEdit_Click;
            this.Controls.Add(btnEdit);

            btnDelete = new Button();
            btnDelete.Text = LanguageManager.Instance.GetText("btnDelete.Text");
            btnDelete.Location = new Point(buttonsStartX + (buttonWidth + buttonSpacing) * 2, currentY);
            btnDelete.Size = new Size(buttonWidth, buttonHeight);
            btnDelete.BackColor = ColorTranslator.FromHtml("#FFE4E1");
            btnDelete.FlatStyle = FlatStyle.Flat;
            btnDelete.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#FFB6C1");
            btnDelete.Click += btnDelete_Click;
            this.Controls.Add(btnDelete);

            currentY += buttonHeight + buttonSpacing;

            // 第2行
            btnSearch = new Button();
            btnSearch.Text = LanguageManager.Instance.GetText("btnSearch.Text");
            btnSearch.Location = new Point(buttonsStartX, currentY);
            btnSearch.Size = new Size(buttonWidth, buttonHeight);
            btnSearch.BackColor = ColorTranslator.FromHtml("#FFE4E1");
            btnSearch.FlatStyle = FlatStyle.Flat;
            btnSearch.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#FFB6C1");
            btnSearch.Click += btnSearch_Click;
            this.Controls.Add(btnSearch);

            btnEnter = new Button();
            btnEnter.Text = LanguageManager.Instance.GetText("btnEnter.Text");
            btnEnter.Location = new Point(buttonsStartX + buttonWidth + buttonSpacing, currentY);
            btnEnter.Size = new Size(buttonWidth, buttonHeight);
            btnEnter.BackColor = ColorTranslator.FromHtml("#FFE4E1");
            btnEnter.FlatStyle = FlatStyle.Flat;
            btnEnter.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#FFB6C1");
            btnEnter.Click += btnEnter_Click;
            this.Controls.Add(btnEnter);

            btnClear = new Button();
            btnClear.Text = LanguageManager.Instance.GetText("btnClear.Text");
            btnClear.Location = new Point(buttonsStartX + (buttonWidth + buttonSpacing) * 2, currentY);
            btnClear.Size = new Size(buttonWidth, buttonHeight);
            btnClear.BackColor = ColorTranslator.FromHtml("#FFE4E1");
            btnClear.FlatStyle = FlatStyle.Flat;
            btnClear.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#FFB6C1");
            btnClear.Click += btnClear_Click;
            this.Controls.Add(btnClear);

            currentY += buttonHeight + 15;

            // === 创建DataGridView ===
            dgvPatients = new DataGridView();
            dgvPatients.Location = new Point(leftMargin, currentY);
            dgvPatients.Size = new Size(350, 180);
            dgvPatients.BackgroundColor = ColorTranslator.FromHtml("#FFFFE0");
            dgvPatients.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvPatients.MultiSelect = false;
            dgvPatients.AllowUserToAddRows = false;
            dgvPatients.AllowUserToDeleteRows = false;
            dgvPatients.ReadOnly = true;
            dgvPatients.RowHeadersVisible = false;
            dgvPatients.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvPatients.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvPatients.ScrollBars = ScrollBars.Vertical;
            dgvPatients.AutoGenerateColumns = false;
            dgvPatients.SelectionChanged += dgvPatients_SelectionChanged;
            dgvPatients.CellDoubleClick += dgvPatients_CellDoubleClick;
            this.Controls.Add(dgvPatients);

            // 配置DataGridView列
            ConfigureDataGridView();

            // === 注册事件 ===
            this.Load += PatientManagementForm_Load;
            this.KeyDown += PatientManagementForm_KeyDown;
        }

        /// <summary>
        /// 配置DataGridView列
        /// </summary>
        private void ConfigureDataGridView()
        {
            // 定义列
            dgvPatients.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "No",
                DataPropertyName = "No",
                HeaderText = LanguageManager.Instance.GetText("dgvPatients.No"),
                Width = 60,
                ReadOnly = true
            });

            dgvPatients.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Name",
                DataPropertyName = "Name",
                HeaderText = LanguageManager.Instance.GetText("dgvPatients.Name"),
                Width = 80,
                ReadOnly = true
            });

            dgvPatients.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "IdentityCard",
                DataPropertyName = "IdentityCard",
                HeaderText = LanguageManager.Instance.GetText("dgvPatients.IdentityCard"),
                Width = 120,
                ReadOnly = true
            });

            dgvPatients.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Tel",
                DataPropertyName = "Tel",
                HeaderText = LanguageManager.Instance.GetText("dgvPatients.Tel"),
                Width = 90,
                ReadOnly = true
            });

            // 设置选中行颜色
            dgvPatients.DefaultCellStyle.SelectionBackColor = ColorTranslator.FromHtml("#0078D7");
            dgvPatients.DefaultCellStyle.SelectionForeColor = Color.White;
        }

        /// <summary>
        /// 窗体加载事件
        /// </summary>
        private void PatientManagementForm_Load(object sender, EventArgs e)
        {
            try
            {
                // 初始化清空输入框和列表选中状态
                ClearInputFields();
                dgvPatients.ClearSelection();

                // 加载患者列表
                LoadPatients();

                // 再次清空选中和输入框（避免LoadPatients后自动选中触发填充）
                dgvPatients.ClearSelection();
                ClearInputFields();

                DiagnosticLogger.Info("患者管理窗体加载完成");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("窗体初始化失败", ex);
                MessageBox.Show($"窗体初始化失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 加载患者列表
        /// </summary>
        private void LoadPatients()
        {
            try
            {
                List<Patient> patients = patientRepository.GetAll();

                // 按NO降序排序
                patients = patients.OrderByDescending(p => p.No).ToList();

                dgvPatients.DataSource = patients;

                DiagnosticLogger.Info($"加载患者列表：共{patients.Count}条记录");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("加载患者列表失败", ex);
                MessageBox.Show($"加载患者列表失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 列表选中事件 - 自动填充输入框
        /// </summary>
        private void dgvPatients_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvPatients.SelectedRows.Count > 0)
            {
                DataGridViewRow row = dgvPatients.SelectedRows[0];

                txtNo.Text = row.Cells["No"].Value?.ToString() ?? "";
                txtName.Text = row.Cells["Name"].Value?.ToString() ?? "";
                txtIdentityCard.Text = row.Cells["IdentityCard"].Value?.ToString() ?? "";
                txtTel.Text = row.Cells["Tel"].Value?.ToString() ?? "";
            }
        }

        /// <summary>
        /// 双击列表行 - 进入主界面
        /// </summary>
        private void dgvPatients_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                btnEnter_Click(sender, e);
            }
        }

        /// <summary>
        /// Add按钮点击事件
        /// </summary>
        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. 验证至少一个字段不为空
                string name = txtName.Text.Trim();
                string identityCard = txtIdentityCard.Text.Trim();
                string tel = txtTel.Text.Trim();

                if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(identityCard) && string.IsNullOrEmpty(tel))
                {
                    MessageBox.Show("请至少填写姓名、身份证或电话中的一项！", "输入验证",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtName.Focus();
                    return;
                }

                // 2. 如果Name为空，自动填充
                if (string.IsNullOrEmpty(name))
                {
                    name = !string.IsNullOrEmpty(tel) ? tel :
                           !string.IsNullOrEmpty(identityCard) ? identityCard : "未命名患者";
                }

                // 3. 检查是否重复(姓名、身份证、电话都相同才算重复)
                List<Patient> allPatients = patientRepository.GetAll();
                bool isDuplicate = allPatients.Any(p =>
                    p.Name == name &&
                    p.IdentityCard == identityCard &&
                    p.Tel == tel);

                if (isDuplicate)
                {
                    MessageBox.Show("该患者已存在,不能重复添加！", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 4. 获取最大NO并生成新NO
                int maxNo = patientRepository.GetMaxNo();
                int newNo = (maxNo == 0) ? 1 : maxNo + 1;

                // 4. 创建Patient对象
                Patient patient = new Patient
                {
                    No = newNo,
                    Name = name,
                    IdentityCard = identityCard,
                    Tel = tel,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                // 5. 创建患者目录
                string patientDir = Path.Combine(Application.StartupPath, "Picture", newNo.ToString());
                string tempDir = Path.Combine(Application.StartupPath, "Picture", "temp", newNo.ToString());
                FileHelper.EnsureDirectoryExists(patientDir);
                FileHelper.EnsureDirectoryExists(tempDir);

                // 6. 保存到数据库
                int patientId = patientRepository.Add(patient);

                // 7. 提示成功
                MessageBox.Show($"患者添加成功！NO: {newNo}", "操作成功",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // 8. 清空输入框并取消列表选中
                ClearInputFields();
                dgvPatients.ClearSelection();

                // 9. 刷新列表
                LoadPatients();

                // 10. 记录日志
                DiagnosticLogger.Info($"添加患者成功：NO={newNo}, Name={name}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"添加患者失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                DiagnosticLogger.Error("添加患者失败", ex);
            }
        }

        /// <summary>
        /// Search按钮点击事件
        /// </summary>
        private void btnSearch_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. 获取搜索条件
                string no = txtNo.Text.Trim();
                string name = txtName.Text.Trim();
                string idCard = txtIdentityCard.Text.Trim();
                string tel = txtTel.Text.Trim();

                // 2. 调用Repository搜索
                List<Patient> results = patientRepository.Search(no, name, idCard, tel);

                // 3. 绑定结果到DataGridView
                dgvPatients.DataSource = results;

                // 4. 提示结果数量
                if (results.Count == 0)
                {
                    MessageBox.Show("未找到符合条件的患者", "搜索结果",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    DiagnosticLogger.Info($"搜索到{results.Count}条患者记录");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"搜索失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                DiagnosticLogger.Error("搜索患者失败", ex);
            }
        }

        /// <summary>
        /// Edit按钮点击事件
        /// </summary>
        private void btnEdit_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. 验证是否选中患者
                if (dgvPatients.SelectedRows.Count == 0)
                {
                    MessageBox.Show("请先选择要编辑的患者！", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 2. 验证至少一个字段不为空
                string name = txtName.Text.Trim();
                string identityCard = txtIdentityCard.Text.Trim();
                string tel = txtTel.Text.Trim();

                if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(identityCard) && string.IsNullOrEmpty(tel))
                {
                    MessageBox.Show("请至少填写姓名、身份证或电话中的一项！", "输入验证",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtName.Focus();
                    return;
                }

                // 3. 如果Name为空，自动填充
                if (string.IsNullOrEmpty(name))
                {
                    name = !string.IsNullOrEmpty(tel) ? tel :
                           !string.IsNullOrEmpty(identityCard) ? identityCard : "未命名患者";
                }

                // 4. 从列表选中行获取NO并查询患者
                int no = (int)dgvPatients.SelectedRows[0].Cells["No"].Value;
                Patient patient = patientRepository.GetByNo(no);

                if (patient == null)
                {
                    MessageBox.Show("患者不存在！", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 5. 更新患者信息
                patient.Name = name;
                patient.IdentityCard = identityCard;
                patient.Tel = tel;
                patient.UpdatedAt = DateTime.Now;

                // 6. 保存到数据库
                bool success = patientRepository.Update(patient);

                if (success)
                {
                    MessageBox.Show("患者信息已更新！", "操作成功",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // 7. 清空输入框并取消列表选中
                    ClearInputFields();
                    dgvPatients.ClearSelection();

                    // 8. 刷新列表
                    LoadPatients();

                    // 9. 记录日志
                    DiagnosticLogger.Info($"编辑患者成功：NO={no}, Name={name}");
                }
                else
                {
                    MessageBox.Show("更新失败，请重试！", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"编辑患者失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                DiagnosticLogger.Error("编辑患者失败", ex);
            }
        }

        /// <summary>
        /// Delete按钮点击事件
        /// </summary>
        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. 验证是否选中患者
                if (dgvPatients.SelectedRows.Count == 0)
                {
                    MessageBox.Show("请先选择要删除的患者！", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 2. 获取选中的患者信息
                DataGridViewRow selectedRow = dgvPatients.SelectedRows[0];
                int no = (int)selectedRow.Cells["No"].Value;
                string name = selectedRow.Cells["Name"].Value.ToString();

                // 3. 获取患者ID
                Patient patient = patientRepository.GetByNo(no);
                if (patient == null)
                {
                    MessageBox.Show("患者不存在！", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 4. 二次确认
                DialogResult result = MessageBox.Show(
                    $"确定要删除患者【{name}】吗？",
                    "删除确认",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes)
                {
                    return;
                }

                // 5. 执行删除（事务处理）
                bool success = patientRepository.Delete(patient.Id);

                if (success)
                {
                    MessageBox.Show("患者已删除！", "操作成功",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // 6. 清空输入框并取消列表选中
                    ClearInputFields();
                    dgvPatients.ClearSelection();

                    // 7. 刷新列表
                    LoadPatients();

                    // 8. 再次清空,防止LoadPatients后自动选中触发填充
                    dgvPatients.ClearSelection();
                    ClearInputFields();

                    // 9. 记录日志
                    DiagnosticLogger.Info($"删除患者成功：NO={no}, Name={name}");
                }
                else
                {
                    MessageBox.Show("删除失败，请重试！", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"删除患者失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                DiagnosticLogger.Error("删除患者失败", ex);
            }
        }

        /// <summary>
        /// Enter按钮点击事件 - 进入主界面
        /// </summary>
        private void btnEnter_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. 验证是否选中患者
                if (dgvPatients.SelectedRows.Count == 0)
                {
                    MessageBox.Show("请先选择患者！", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 2. 获取选中的患者NO
                DataGridViewRow selectedRow = dgvPatients.SelectedRows[0];
                int patientNo = (int)selectedRow.Cells["No"].Value;

                // 3. 从数据库查询完整的Patient对象
                Patient selectedPatient = patientRepository.GetByNo(patientNo);
                if (selectedPatient == null)
                {
                    MessageBox.Show($"未找到患者信息（NO={patientNo}）", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 4. 记录日志
                DiagnosticLogger.Info($"进入患者主界面：NO={selectedPatient.No}, Name={selectedPatient.Name}");

                // 5. 隐藏当前窗口
                this.Hide();

                // 6. 创建并显示MainForm（依赖注入所有服务）
                using (MainForm mainForm = new MainForm(
                    selectedPatient,
                    patientRepository,
                    new ImageRepository(),
                    ConfigManager.Instance,
                    LanguageManager.Instance))
                {
                    mainForm.ShowDialog();
                }

                // 7. MainForm关闭后，重新显示
                this.Show();

                // 8. 刷新列表
                LoadPatients();
            }
            catch (Exception ex)
            {
                this.Show(); // 确保出错时窗口可见
                MessageBox.Show($"打开主界面失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                DiagnosticLogger.Error("打开MainForm失败", ex);
            }
        }

        /// <summary>
        /// Clear按钮点击事件 - 清空输入框和列表选择
        /// </summary>
        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearInputFields();           // 清空4个编辑框
            dgvPatients.ClearSelection(); // 取消列表选中
        }

        /// <summary>
        /// 键盘事件处理 - Del键删除
        /// </summary>
        private void PatientManagementForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                btnDelete_Click(sender, e);
            }
            // Esc键不再绑定，用户可通过窗口X关闭
        }

        /// <summary>
        /// 清空输入框
        /// </summary>
        private void ClearInputFields()
        {
            txtNo.Clear();
            txtName.Clear();
            txtIdentityCard.Clear();
            txtTel.Clear();
        }
    }
}
