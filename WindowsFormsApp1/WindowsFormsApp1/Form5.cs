using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace WindowsFormsApp1
{
    public partial class Form5 : Form
    {
        private readonly string connectionString = "Data Source=WIN-QKC3MJARA7J\\SQLEXPRESS;Initial Catalog=MasterPol;Integrated Security=True;Encrypt=False";

        // Chart-поле остаётся, но мы гарантируем его инициализацию в InitializeChartIfNeeded
        private Chart chart;

        public Form5()
        {
            InitializeComponent();
        }

        private void InitializeChartIfNeeded()
        {
            if (chart != null) return;

            // Попробуем найти chart, созданный в дизайнере (обычно имя chart1)
            var found = this.Controls.Find("chart1", true).FirstOrDefault() as Chart;
            if (found != null)
            {
                chart = found;
            }
            else
            {
                // Иначе создаём новый Chart программно
                chart = new Chart
                {
                    Name = "chart1",
                    Dock = DockStyle.Fill,
                    BackColor = Color.White
                };
                var area = new ChartArea("DefaultArea");
                chart.ChartAreas.Add(area);
                this.Controls.Add(chart);
                chart.BringToFront();
            }

            // Убедимся, что есть хотя бы одна ChartArea
            if (chart.ChartAreas.Count == 0)
                chart.ChartAreas.Add(new ChartArea("DefaultArea"));
        }

        private T GetValue<T>(DataRow row, string columnName, T defaultValue = default)
        {
            object v = row[columnName];
            if (v == DBNull.Value || v == null) return defaultValue;
            if (v is T t) return t;
            try
            {
                // Convert.ChangeType работает для базовых типов (int, double, decimal, string и т.д.)
                return (T)Convert.ChangeType(v, typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }

        private void GenerateProductReport()
        {
            InitializeChartIfNeeded();

            // Очистим предыдущие данные
            chart.Series.Clear();
            chart.Titles.Clear();
            chart.Legends.Clear();

            string query = @"
                SELECT 
                    name_produkt as ProductName,
                    ISNULL(sebestoimost, 0) as Cost,
                    ISNULL(min_stoimost_partner, 0) as MinPrice
                FROM Product 
                WHERE name_produkt IS NOT NULL
                ORDER BY sebestoimost DESC";

            DataTable data = ExecuteQuery(query);

            if (data.Rows.Count == 0)
            {
                chart.Titles.Add("Нет данных о товарах");
                return;
            }

            // Prepare data (без прямых приведения Field<decimal> — используем безопасный GetValue)
            var productNames = data.AsEnumerable()
                .Select(row => GetValue<string>(row, "ProductName", string.Empty))
                .ToArray();
            var costs = data.AsEnumerable()
                .Select(row => GetValue<decimal>(row, "Cost", 0m))
                .ToArray();
            var minPrices = data.AsEnumerable()
                .Select(row => GetValue<decimal>(row, "MinPrice", 0m))
                .ToArray();

            // Create series for costs
            Series costSeries = new Series("Себестоимость")
            {
                ChartType = SeriesChartType.Column,
                Color = Color.SkyBlue,
                XValueType = ChartValueType.String
            };

            // Create series for min prices
            Series priceSeries = new Series("Минимальная цена")
            {
                ChartType = SeriesChartType.Column,
                Color = Color.LightCoral,
                XValueType = ChartValueType.String
            };

            // Add data points
            for (int i = 0; i < productNames.Length; i++)
            {
                string label = TruncateName(productNames[i]);
                costSeries.Points.AddXY(label, Convert.ToDouble(costs[i]));
                priceSeries.Points.AddXY(label, Convert.ToDouble(minPrices[i]));
            }

            // Add series to chart
            chart.Series.Add(costSeries);
            chart.Series.Add(priceSeries);

            // Configure chart
            var area = chart.ChartAreas[0];
            area.AxisX.Title = "Товары";
            area.AxisY.Title = "Стоимость (руб.)";
            area.AxisX.Interval = 1;
            area.AxisX.LabelStyle.Angle = -45;
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.MajorGrid.LineDashStyle = ChartDashStyle.Dash;

            chart.Titles.Add("Сравнение себестоимости и минимальной цены товаров");

            // Add legend
            chart.Legends.Add(new Legend());
        }

        private void GenerateSupplierReport()
        {
            InitializeChartIfNeeded();

            // Очистим предыдущие данные
            chart.Series.Clear();
            chart.Titles.Clear();
            chart.Legends.Clear();

            string query = @"
                SELECT 
                    p.name as SupplierName,
                    COUNT(ps.postavka_id) as DeliveryCount,
                    COALESCE(SUM(ps.kolvo), 0) as TotalQuantity
                FROM Postavchic p
                LEFT JOIN Postavka ps ON p.postavchic_id = ps.postavchik_id
                WHERE p.name IS NOT NULL
                GROUP BY p.postavchic_id, p.name
                ORDER BY DeliveryCount DESC";

            DataTable data = ExecuteQuery(query);

            if (data.Rows.Count == 0)
            {
                chart.Titles.Add("Нет данных о поставщиках");
                return;
            }

            // Prepare data
            var supplierNames = data.AsEnumerable()
                .Select(row => GetValue<string>(row, "SupplierName", string.Empty))
                .ToArray();
            var deliveryCounts = data.AsEnumerable()
                .Select(row => GetValue<int>(row, "DeliveryCount", 0))
                .ToArray();
            var totalQuantities = data.AsEnumerable()
                .Select(row => GetValue<decimal>(row, "TotalQuantity", 0m))
                .ToArray();

            // Create series for delivery counts (bars)
            Series deliverySeries = new Series("Количество поставок")
            {
                ChartType = SeriesChartType.Column,
                Color = Color.LightGreen,
                XValueType = ChartValueType.String
            };

            // Create series for total quantities (line)
            Series quantitySeries = new Series("Общее количество товаров")
            {
                ChartType = SeriesChartType.Line,
                Color = Color.Red,
                BorderWidth = 3,
                MarkerStyle = MarkerStyle.Circle,
                MarkerSize = 8,
                XValueType = ChartValueType.String
            };

            // Add data points
            for (int i = 0; i < supplierNames.Length; i++)
            {
                string label = TruncateName(supplierNames[i]);
                deliverySeries.Points.AddXY(label, deliveryCounts[i]);
                quantitySeries.Points.AddXY(label, Convert.ToDouble(totalQuantities[i]));
            }

            // Add series to chart
            chart.Series.Add(deliverySeries);
            chart.Series.Add(quantitySeries);

            // Configure chart
            var area = chart.ChartAreas[0];
            area.AxisX.Title = "Поставщики";
            area.AxisY.Title = "Количество поставок";
            area.AxisX.Interval = 1;
            area.AxisX.LabelStyle.Angle = -45;

            // Create secondary Y axis for quantities
            area.AxisY2.Enabled = AxisEnabled.True;
            area.AxisY2.Title = "Общее количество товаров";
            quantitySeries.YAxisType = AxisType.Secondary;

            chart.Titles.Add("Активность поставщиков");

            // Add legend
            chart.Legends.Add(new Legend());
        }

        private string TruncateName(string name, int maxLength = 15)
        {
            // Обрезаем длинные названия для лучшего отображения на графике
            if (string.IsNullOrEmpty(name) || name.Length <= maxLength)
                return name;

            return name.Substring(0, maxLength) + "...";
        }

        private DataTable ExecuteQuery(string query)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    DataTable dataTable = new DataTable();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                    {
                        adapter.Fill(dataTable);
                    }
                    return dataTable;
                }
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // Убедимся, что comboBox1.SelectedIndex валиден
                if (comboBox1.SelectedIndex == 0)
                    GenerateSupplierReport();
                else if (comboBox1.SelectedIndex == 1)
                    GenerateProductReport();
                else
                    MessageBox.Show("Выберите тип отчёта", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при формировании отчета: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
