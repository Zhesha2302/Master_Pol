using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string login = textBox1.Text;
            string password = textBox2.Text;

            UserRole role = AuthenticateUser(login, password);

            if (role != UserRole.None)
            {
                this.Hide();
                Form2 form2 = new Form2(role);
                form2.ShowDialog();
                this.Close();
            }
            else
            {
                MessageBox.Show("Неверный логин или пароль!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private UserRole AuthenticateUser(string login, string password)
        {
            // Простая аутентификация (в реальном приложении используйте базу данных)
            if (login == "admin" && password == "admin123")
                return UserRole.Administrator;
            else if (login == "manager" && password == "manager123")
                return UserRole.Manager;
            else if (login == "partner" && password == "partner123")
                return UserRole.Partner;
            else
                return UserRole.None;
        }
        public enum UserRole
        {
            None,
            Administrator,
            Manager,
            Partner
        }
    }
}
