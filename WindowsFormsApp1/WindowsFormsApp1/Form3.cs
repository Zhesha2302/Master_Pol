using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace WindowsFormsApp1
{
    public partial class Form3 : Form
    {
        private readonly string connectionString = "Data Source=WIN-QKC3MJARA7J\\SQLEXPRESS;Initial Catalog=MasterPol;Integrated Security=True;Encrypt=False";
        private int currentPartnerId = -1;

        public Form3()
        {
            InitializeComponent();
            LoadProducts();
        }

        // Загрузка списка товаров в ComboBox
        private void LoadProducts()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = "SELECT produkt_id, name_produkt, artikl FROM Product ORDER BY name_produkt";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        SqlDataAdapter adapter = new SqlDataAdapter(command);
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);

                        comboBox1.DisplayMember = "name_produkt";
                        comboBox1.ValueMember = "produkt_id";
                        comboBox1.DataSource = dataTable;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке товаров: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            string inn = textBox1.Text.Trim();

            if (string.IsNullOrEmpty(inn))
            {
                MessageBox.Show("Пожалуйста, введите ИНН", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                label1.Text = string.Empty;
                label3.Text = string.Empty;
                return;
            }
            LoadPartnerInfo(inn);
            LoadOrdersByINN(inn);
        }

        private void LoadPartnerInfo(string inn)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            p.id_partner,
                            p.name_partner,
                            p.rating,
                            ISNULL(SUM(o.summa), 0) as total_sales
                        FROM Partner p
                        LEFT JOIN [Order] o ON p.id_partner = o.id_partner
                        WHERE p.INN = @INN
                        GROUP BY p.id_partner, p.name_partner, p.rating";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@INN", inn);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                currentPartnerId = reader.GetInt32(0);
                                string partnerName = reader.GetString(1);
                                decimal rating = reader.IsDBNull(2) ? 0 : reader.GetDecimal(2);
                                decimal totalSales = reader.GetDecimal(3);

                                (decimal discountPercent, string discountLevel) = CalculateDiscount(totalSales);

                                label1.Text = $"Рейтинг партнера: {rating:F2}";
                                label3.Text = $"Общая сумма: {totalSales:N2} руб.\n" +
                                             $"Скидка: {discountPercent}% ({discountLevel})";

                                this.Text = $"Form3 - {partnerName}";
                            }
                            else
                            {
                                currentPartnerId = -1;
                                MessageBox.Show("Партнер с указанным ИНН не найден", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                currentPartnerId = -1;
                MessageBox.Show($"Ошибка при загрузке информации о партнере: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private (decimal discountPercent, string discountLevel) CalculateDiscount(decimal totalSales)
        {
            if (totalSales >= 300000)
                return (15, "Уровень 4");
            else if (totalSales >= 50000)
                return (10, "Уровень 3");
            else if (totalSales >= 10000)
                return (5, "Уровень 2");
            else
                return (0, "Уровень 1");
        }

        private void LoadOrdersByINN(string inn)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            o.order_id AS 'Номер заказа',
                            o.data_zakaza AS 'Дата заказа',
                            p.name_partner AS 'Партнер',
                            s.name_sotrudnik AS 'Сотрудник',
                            o.summa AS 'Сумма',
                            o.status_zakaza AS 'Статус заказа'
                        FROM [Order] o
                        INNER JOIN Partner p ON o.id_partner = p.id_partner
                        LEFT JOIN Sotrudnik s ON o.id_sotrudnik = s.id_sotrudnik
                        WHERE p.INN = @INN
                        ORDER BY o.data_zakaza DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@INN", inn);

                        SqlDataAdapter adapter = new SqlDataAdapter(command);
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);

                        dataGridView1.DataSource = dataTable;
                        ConfigureDataGridView();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureDataGridView()
        {
            if (dataGridView1.Columns.Count > 0)
            {
                dataGridView1.Columns["Номер заказа"].Width = 80;
                dataGridView1.Columns["Дата заказа"].Width = 100;
                dataGridView1.Columns["Партнер"].Width = 150;
                dataGridView1.Columns["Сотрудник"].Width = 120;
                dataGridView1.Columns["Сумма"].Width = 100;
                dataGridView1.Columns["Статус заказа"].Width = 120;

                dataGridView1.Columns["Сумма"].DefaultCellStyle.Format = "N2";
                dataGridView1.Columns["Сумма"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

                dataGridView1.Columns["Дата заказа"].DefaultCellStyle.Format = "dd.MM.yyyy";

                foreach (DataGridViewColumn column in dataGridView1.Columns)
                {
                    column.SortMode = DataGridViewColumnSortMode.Automatic;
                }

                dataGridView1.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            }
        }

        // Создание заявки
        private void button1_Click(object sender, EventArgs e)
        {
            if (currentPartnerId == -1)
            {
                ShowErrorMessage("Сначала найдите партнера по ИНН");
                return;
            }

            if (comboBox1.SelectedValue == null)
            {
                ShowErrorMessage("Выберите товар");
                return;
            }

            if (!int.TryParse(textBox2.Text, out int quantity) || quantity <= 0)
            {
                ShowErrorMessage("Введите корректное количество товара");
                return;
            }

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    decimal productPrice = GetProductPrice(Convert.ToInt32(comboBox1.SelectedValue));
                    decimal totalAmount = productPrice * quantity;
                    int orderId = CreateOrder(connection, totalAmount);
                    AddOrderItems(connection, orderId, Convert.ToInt32(comboBox1.SelectedValue), quantity, productPrice);

                    ShowInfoMessage("Заявка успешно создана! Внесите предоплату в течение 3 дней или заявка отменится!");

                    if (!string.IsNullOrEmpty(textBox1.Text))
                        LoadOrdersByINN(textBox1.Text.Trim());

                    textBox2.Clear();
                }
            }
            catch (Exception ex)
            {
                ShowErrorMessage($"Ошибка при создании заявки: {ex.Message}");
            }
        }

        // Методы для тестирования
        protected virtual void ShowErrorMessage(string message)
        {
            MessageBox.Show(message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        protected virtual void ShowInfoMessage(string message)
        {
            MessageBox.Show(message, "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }


        private decimal GetProductPrice(int productId)
        {
            // В реальном приложении здесь должна быть логика расчета цены
            // с учетом скидки партнера и других факторов
            // Пока возвращаем минимальную стоимость для партнера
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                string query = "SELECT min_stoimost_partner FROM Product WHERE produkt_id = @ProductId";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ProductId", productId);
                    return Convert.ToDecimal(command.ExecuteScalar());
                }
            }
        }

        private int CreateOrder(SqlConnection connection, decimal totalAmount)
        {
            string query = @"
                INSERT INTO [Order] (id_partner, data_zakaza, summa, status_zakaza)
                VALUES (@PartnerId, @OrderDate, @TotalAmount, @Status);
                SELECT SCOPE_IDENTITY();";

            using (SqlCommand command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@PartnerId", currentPartnerId);
                command.Parameters.AddWithValue("@OrderDate", DateTime.Today);
                command.Parameters.AddWithValue("@TotalAmount", totalAmount);
                command.Parameters.AddWithValue("@Status", "Заявка подана");

                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private void AddOrderItems(SqlConnection connection, int orderId, int productId, int quantity, decimal price)
        {
            string query = @"
                INSERT INTO order_items (order_id, product_id, kolichestvo, stoimost)
                VALUES (@OrderId, @ProductId, @Quantity, @Price)";

            using (SqlCommand command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@OrderId", orderId);
                command.Parameters.AddWithValue("@ProductId", productId);
                command.Parameters.AddWithValue("@Quantity", quantity);
                command.Parameters.AddWithValue("@Price", price);

                command.ExecuteNonQuery();
            }
        }

        private void LoadOrderDetails(int orderId)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            p.name_produkt AS 'Товар',
                            p.artikl AS 'Артикул',
                            oi.kolichestvo AS 'Количество',
                            oi.stoimost AS 'Стоимость',
                            (oi.kolichestvo * oi.stoimost) AS 'Общая стоимость'
                        FROM order_items oi
                        INNER JOIN Product p ON oi.product_id = p.produkt_id
                        WHERE oi.order_id = @OrderId";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@OrderId", orderId);

                        SqlDataAdapter adapter = new SqlDataAdapter(command);
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);

                        ShowOrderDetails(dataTable);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке деталей заказа: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowOrderDetails(DataTable details)
        {
            Form detailsForm = new Form();
            detailsForm.Text = "Детали заказа";
            detailsForm.Size = new System.Drawing.Size(600, 400);

            DataGridView dgvDetails = new DataGridView();
            dgvDetails.Dock = DockStyle.Fill;
            dgvDetails.DataSource = details;
            dgvDetails.ReadOnly = true;

            detailsForm.Controls.Add(dgvDetails);
            detailsForm.ShowDialog();
        }

        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                int orderId = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["Номер заказа"].Value);
                LoadOrderDetails(orderId);
            }
        }
    }
}
