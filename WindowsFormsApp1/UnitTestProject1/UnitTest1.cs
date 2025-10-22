using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Reflection;
using System.Windows.Forms;
using WindowsFormsApp1;

namespace WindowsFormsApp1.Tests
{
    [TestClass]
    public class FixedOrderManagementTests
    {
        private class TestableForm3 : Form3
        {
            public string LastErrorMessage { get; private set; }
            public bool MessageBoxShown { get; private set; }
            public string MessageBoxText { get; private set; }
            public string MessageBoxCaption { get; private set; }

            public TestableForm3() : base()
            {
                InitializeComponents();
            }

            private void InitializeComponents()
            {
                var textBox1Field = typeof(Form3).GetField("textBox1", BindingFlags.NonPublic | BindingFlags.Instance);
                var textBox2Field = typeof(Form3).GetField("textBox2", BindingFlags.NonPublic | BindingFlags.Instance);
                var comboBox1Field = typeof(Form3).GetField("comboBox1", BindingFlags.NonPublic | BindingFlags.Instance);
                var button1Field = typeof(Form3).GetField("button1", BindingFlags.NonPublic | BindingFlags.Instance);

                textBox1Field?.SetValue(this, new TextBox());
                textBox2Field?.SetValue(this, new TextBox());

                var comboBox = new ComboBox();
                comboBox1Field?.SetValue(this, comboBox);

                var button = new Button();
                button1Field?.SetValue(this, button);
            }

            protected override void ShowErrorMessage(string message)
            {
                MessageBoxShown = true;
                MessageBoxText = message;
                MessageBoxCaption = "Ошибка";
                LastErrorMessage = message;
            }

            protected override void ShowInfoMessage(string message)
            {
                MessageBoxShown = true;
                MessageBoxText = message;
                MessageBoxCaption = "Информация";
            }

            public void SetINN(string inn)
            {
                var textBoxField = typeof(Form3).GetField("textBox1", BindingFlags.NonPublic | BindingFlags.Instance);
                var textBox = textBoxField?.GetValue(this) as TextBox;
                if (textBox != null)
                    textBox.Text = inn;
            }

            public void SetQuantity(string quantity)
            {
                var textBoxField = typeof(Form3).GetField("textBox2", BindingFlags.NonPublic | BindingFlags.Instance);
                var textBox = textBoxField?.GetValue(this) as TextBox;
                if (textBox != null)
                    textBox.Text = quantity;
            }

            public void SetProductSelection(int productId, string productName)
            {
                var comboBoxField = typeof(Form3).GetField("comboBox1", BindingFlags.NonPublic | BindingFlags.Instance);
                var comboBox = comboBoxField?.GetValue(this) as ComboBox;

                if (comboBox != null)
                {
                    var dataTable = new System.Data.DataTable();
                    dataTable.Columns.Add("produkt_id", typeof(int));
                    dataTable.Columns.Add("name_produkt", typeof(string));
                    dataTable.Columns.Add("artikl", typeof(string));

                    dataTable.Rows.Add(productId, productName, "TEST001");

                    comboBox.DisplayMember = "name_produkt";
                    comboBox.ValueMember = "produkt_id";
                    comboBox.DataSource = dataTable;

                    if (comboBox.Items.Count > 0)
                        comboBox.SelectedIndex = 0;
                }
            }

            public void InvokeCreateOrder()
            {
                MessageBoxShown = false;
                MessageBoxText = null;
                MessageBoxCaption = null;
                LastErrorMessage = null;

                var button1ClickMethod = typeof(Form3).GetMethod("button1_Click", BindingFlags.NonPublic | BindingFlags.Instance);
                button1ClickMethod?.Invoke(this, new object[] { null, EventArgs.Empty });
            }
        }

        [TestMethod]
        public void CreateOrder_EmptyINN_ShowsValidationError()
        {
            // Arrange
            var form3 = new TestableForm3();
            form3.SetCurrentPartnerId(-1);
            form3.SetProductSelection(1, "Test Product");
            form3.SetQuantity("5");
            form3.SetINN("");

            // Act
            form3.InvokeCreateOrder();

            // Assert - Исправлены вызовы Contains
            Assert.IsTrue(form3.MessageBoxShown, "Должно быть показано сообщение об ошибке");

            bool hasExpectedText = form3.MessageBoxText.Contains("Сначала найдите партнера по ИНН") ||
                                 form3.MessageBoxText.Contains("партнер") ||
                                 form3.MessageBoxText.Contains("ИНН");

            Assert.IsTrue(hasExpectedText, $"Текст ошибки: {form3.MessageBoxText}");
        }

        [TestMethod]
        public void CreateOrder_InvalidQuantity_ShowsValidationError()
        {
            // Arrange
            var form3 = new TestableForm3();
            form3.SetCurrentPartnerId(1);
            form3.SetProductSelection(1, "Test Product");
            form3.SetQuantity("0");
            form3.SetINN("1234567890");

            // Act
            form3.InvokeCreateOrder();

            // Assert - Исправлены вызовы Contains
            Assert.IsTrue(form3.MessageBoxShown, "Должно быть показано сообщение об ошибке для невалидного количества");

            bool hasExpectedText = form3.MessageBoxText.Contains("количество") ||
                                 form3.MessageBoxText.Contains("корректное") ||
                                 form3.MessageBoxText.Contains("товар");

            Assert.IsTrue(hasExpectedText, $"Текст ошибки: {form3.MessageBoxText}");
        }

        [TestMethod]
        public void CreateOrder_NoProductSelected_ShowsValidationError()
        {
            // Arrange
            var form3 = new TestableForm3();
            form3.SetCurrentPartnerId(1);
            form3.SetQuantity("5");
            form3.SetINN("1234567890");

            // Act
            form3.InvokeCreateOrder();

            // Assert
            Assert.IsTrue(form3.MessageBoxShown, "Должно быть показано сообщение об ошибке при отсутствии выбора товара");
        }

        [TestMethod]
        public void CreateOrder_ShouldShowError_WhenNoPartner()
        {
            var form = new TestableForm3();
            // не устанавливаем INN — ожидаем ошибку
            form.SetQuantity("1");
            form.SetProductSelection(1, "Тестовый товар");

            form.InvokeCreateOrder();

            Assert.IsTrue(form.MessageBoxShown);
            Assert.IsTrue(form.MessageBoxText.Contains("Сначала найдите партнера по ИНН"));
        }

        [TestMethod]
        public void CreateOrder_NegativeQuantity_ShowsValidationError()
        {
            // Arrange
            var form3 = new TestableForm3();
            form3.SetCurrentPartnerId(1);
            form3.SetProductSelection(1, "Test Product");
            form3.SetQuantity("-5"); // Отрицательное количество
            form3.SetINN("1234567890");

            // Act
            form3.InvokeCreateOrder();

            // Assert
            Assert.IsTrue(form3.MessageBoxShown, "Должно быть показано сообщение об ошибке для отрицательного количества");
        }

        [TestMethod]
        public void CreateOrder_ZeroQuantity_ShowsValidationError()
        {
            // Arrange
            var form3 = new TestableForm3();
            form3.SetCurrentPartnerId(1);
            form3.SetProductSelection(1, "Test Product");
            form3.SetQuantity("0"); // Нулевое количество
            form3.SetINN("1234567890");

            // Act
            form3.InvokeCreateOrder();

            // Assert
            Assert.IsTrue(form3.MessageBoxShown, "Должно быть показано сообщение об ошибке для нулевого количества");
        }
    }

    public static class Form3Extensions
    {
        public static void SetCurrentPartnerId(this Form3 form, int partnerId)
        {
            var field = typeof(Form3).GetField("currentPartnerId", BindingFlags.NonPublic | BindingFlags.Instance);
            field?.SetValue(form, partnerId);
        }

        public static int GetCurrentPartnerId(this Form3 form)
        {
            var field = typeof(Form3).GetField("currentPartnerId", BindingFlags.NonPublic | BindingFlags.Instance);
            return field != null ? (int)field.GetValue(form) : -1;
        }
    }
}