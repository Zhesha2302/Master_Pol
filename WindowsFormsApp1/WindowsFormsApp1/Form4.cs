using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace WindowsFormsApp1
{
    public partial class Form4 : Form
    {
        private readonly string connectionString = "Data Source=WIN-QKC3MJARA7J\\SQLEXPRESS;Initial Catalog=MasterPol;Integrated Security=True;Encrypt=False"; // <- замените
        private SqlConnection conn;
        private SqlDataAdapter dataAdapter;
        private DataTable currentTable;
        private BindingSource bindingSource = new BindingSource();

        public Form4()
        {
            InitializeComponent();
            conn = new SqlConnection(connectionString);


            // привязка BindingSource к DataGridView
            dataGridView1.DataSource = bindingSource;

            // события
            this.Load += Form4_Load;
            comboBox1.SelectedIndexChanged += ComboBoxTables_SelectedIndexChanged;
            button3.Click += BtnAdd_Click;
            button2.Click += BtnDelete_Click;
            button1.Click += BtnSave_Click;
            comboBox2.SelectedIndexChanged += ComboBox2_SelectedIndexChanged;
        }

        private void Form4_Load(object sender, EventArgs e)
        {
            LoadTableList();
            comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox2.Enabled = false;
            filterTextBox.Enabled = false; // Отключаем фильтр до загрузки таблицы
        }

        private void LoadTableList()
        {
            try
            {
                conn.Open();
                // Получаем список таблиц (для SQL Server)
                var dt = new DataTable();
                using (var cmd = new SqlCommand(
                    "SELECT TABLE_SCHEMA + '.' + TABLE_NAME AS FullName, TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE='BASE TABLE' ORDER BY TABLE_SCHEMA, TABLE_NAME", conn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }

                comboBox1.DisplayMember = "FullName";
                comboBox1.ValueMember = "TABLE_NAME";
                comboBox1.DataSource = dt;
                label3.Text = "Список таблиц загружен";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при получении списка таблиц:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                label3.Text = "Ошибка загрузки таблиц";
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                    conn.Close();
            }
        }

        private void ComboBoxTables_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem == null) return;
            var row = comboBox1.SelectedItem as DataRowView;
            var tableName = row["TABLE_NAME"].ToString();
            LoadTableData(tableName);
        }

        private void ComboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            // При смене столбца фильтрации применяем текущий фильтр заново
            ApplyFilter(filterTextBox.Text);
        }

        private void FilterTextBox_TextChanged(object sender, EventArgs e)
        {
            // Применяем фильтр при изменении текста
            ApplyFilter(filterTextBox.Text);
        }

        private void LoadTableData(string tableName)
        {
            try
            {
                // Закрываем/освобождаем предыдущие объекты
                dataAdapter?.Dispose();
                currentTable?.Dispose();

                conn.Open();
                currentTable = new DataTable();

                // SELECT * безопасно для демонстрации; при необходимости ограничьте кол-во строк
                var selectSql = $"SELECT * FROM [{tableName}]";
                dataAdapter = new SqlDataAdapter(selectSql, conn);

                // Нужно, чтобы были ключи для корректной генерации команд
                dataAdapter.MissingSchemaAction = MissingSchemaAction.AddWithKey;

                // Автоматическое построение команд INSERT/UPDATE/DELETE
                var builder = new SqlCommandBuilder(dataAdapter);
                dataAdapter.Fill(currentTable);

                bindingSource.DataSource = currentTable;
                label3.Text = $"Таблица [{tableName}] загружена, строк: {currentTable.Rows.Count}";
                LoadFilterColumns();

                // Включаем/выключаем кнопки в зависимости от возможности обновления
                button1.Enabled = true;
                button3.Enabled = true;
                button2.Enabled = true;
                filterTextBox.Enabled = true; // Включаем поле фильтра

                // Сбрасываем фильтр при загрузке новой таблицы
                filterTextBox.Text = "";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке данных:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                label3.Text = "Ошибка загрузки данных";
                button1.Enabled = false;
                button3.Enabled = false;
                button2.Enabled = false;
                filterTextBox.Enabled = false;
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                    conn.Close();
            }
        }

        private void LoadFilterColumns()
        {
            comboBox2.Items.Clear();

            if (currentTable == null || currentTable.Columns.Count == 0)
            {
                comboBox2.Enabled = false;
                return;
            }

            // Добавляем все столбцы в ComboBox
            foreach (DataColumn column in currentTable.Columns)
            {
                comboBox2.Items.Add(column.ColumnName);
            }

            // Выбираем первый столбец по умолчанию
            if (comboBox2.Items.Count > 0)
            {
                comboBox2.SelectedIndex = 0;
                comboBox2.Enabled = true;
            }
            else
            {
                comboBox2.Enabled = false;
            }
        }

        private void ApplyFilter(string filterText)
        {
            if (currentTable == null || comboBox2.SelectedItem == null)
                return;

            if (string.IsNullOrWhiteSpace(filterText))
            {
                bindingSource.Filter = string.Empty;
                label3.Text = $"Отображены все строки: {currentTable.Rows.Count}";
                return;
            }

            try
            {
                string selectedColumn = comboBox2.SelectedItem.ToString();
                var column = currentTable.Columns[selectedColumn];

                if (column == null)
                {
                    bindingSource.Filter = string.Empty;
                    return;
                }

                string filterExpression = "";

                // В зависимости от типа данных столбца применяем разный фильтр
                if (column.DataType == typeof(string))
                {
                    // Для строковых типов - поиск по подстроке
                    var safe = filterText.Replace("'", "''");
                    filterExpression = $"[{selectedColumn}] LIKE '%{safe}%'";
                }
                else if (column.DataType == typeof(int) || column.DataType == typeof(decimal) ||
                         column.DataType == typeof(float) || column.DataType == typeof(double))
                {
                    // Для числовых типов - точное совпадение
                    if (decimal.TryParse(filterText, out decimal numericValue))
                    {
                        filterExpression = $"[{selectedColumn}] = {numericValue}";
                    }
                    else
                    {
                        bindingSource.Filter = string.Empty;
                        label3.Text = "Некорректное числовое значение для фильтра";
                        return;
                    }
                }
                else if (column.DataType == typeof(DateTime))
                {
                    // Для дат - поиск по части даты
                    if (DateTime.TryParse(filterText, out DateTime dateValue))
                    {
                        filterExpression = $"[{selectedColumn}] = #{dateValue:yyyy-MM-dd}#";
                    }
                    else
                    {
                        bindingSource.Filter = string.Empty;
                        label3.Text = "Некорректное значение даты для фильтра";
                        return;
                    }
                }
                else
                {
                    // Для других типов - преобразуем в строку
                    var safe = filterText.Replace("'", "''");
                    filterExpression = $"CONVERT([{selectedColumn}], 'System.String') LIKE '%{safe}%'";
                }

                bindingSource.Filter = filterExpression;
                label3.Text = $"Применен фильтр. Отображено строк: {bindingSource.Count}";
            }
            catch (Exception ex)
            {
                bindingSource.Filter = string.Empty;
                label3.Text = "Ошибка фильтрации: " + ex.Message;
            }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (currentTable == null) return;

            try
            {
                // Создать новую пустую строку
                var newRow = currentTable.NewRow();

                // Можно задать значения по умолчанию, если нужно, например:
                // newRow["CreatedAt"] = DateTime.Now;

                currentTable.Rows.Add(newRow);

                // Переместить BindingSource на новую строку, чтобы пользователь мог редактировать её сразу
                bindingSource.MoveLast();

                label3.Text = "Добавлена новая строка (не сохранена)";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при добавлении строки:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (currentTable == null) return;

            try
            {
                if (dataGridView1.SelectedRows.Count == 0 && bindingSource.Current == null)
                {
                    MessageBox.Show("Выберите строки для удаления.", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Подтверждение удаления
                if (MessageBox.Show("Удалить выделенные строки?", "Подтвердите", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                int deletedCount = 0;

                // Удаляем выделенные строки (если есть выделение строк в grid)
                if (dataGridView1.SelectedRows.Count > 0)
                {
                    foreach (DataGridViewRow dgvr in dataGridView1.SelectedRows)
                    {
                        if (!dgvr.IsNewRow && dgvr.DataBoundItem is DataRowView drv)
                        {
                            drv.Row.Delete(); // пометит как Deleted
                            deletedCount++;
                        }
                    }
                }
                else
                {
                    // иначе удаляем текущую строку
                    if (bindingSource.Current is DataRowView currentDrv)
                    {
                        currentDrv.Row.Delete();
                        deletedCount = 1;
                    }
                }

                label3.Text = $"Удалено строк: {deletedCount} (изменения не сохранены)";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (currentTable == null || dataAdapter == null) return;

            try
            {
                // Обязательно завершить редактирование текущей строки (если пользователь редактирует)
                dataGridView1.EndEdit();
                bindingSource.EndEdit();

                conn.Open();

                // dataAdapter должен быть построен с командами Insert/Update/Delete (SqlCommandBuilder делает это автоматически)
                var changes = currentTable.GetChanges();
                if (changes == null)
                {
                    label3.Text = "Изменений не обнаружено";
                    return;
                }

                int rowsAffected = dataAdapter.Update(currentTable);
                currentTable.AcceptChanges();

                label3.Text = $"Изменения сохранены. Обработано строк: {rowsAffected}";
            }
            catch (DBConcurrencyException dbex)
            {
                MessageBox.Show("Ошибка конкурентного обновления:\n" + dbex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                label3.Text = "Конфликт при сохранении";
                // Откатываем изменения в DataTable
                currentTable.RejectChanges();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении данных:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                label3.Text = "Ошибка сохранения";
                // Откатываем изменения в DataTable
                currentTable.RejectChanges();
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                    conn.Close();
            }
        }
    }
}