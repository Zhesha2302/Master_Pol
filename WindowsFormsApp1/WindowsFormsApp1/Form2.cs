using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static WindowsFormsApp1.Form1;

namespace WindowsFormsApp1
{
    public partial class Form2 : Form
    {

        private UserRole _currentRole;
        public Form2(UserRole role)
        {
            InitializeComponent();
            _currentRole = role;
            SetupAccessControls();
        }
        private void SetupAccessControls()
        {
            // Настройка доступности кнопок в зависимости от роли
            if (_currentRole == UserRole.Partner)
            {
                button2.Enabled = false;
                button3.Enabled = false;
            }
            if (_currentRole == UserRole.Manager)
            {
                button3.Enabled = false;
            }
        }
        
        private void button2_Click(object sender, EventArgs e)
        {
            Form4 form4 = new Form4();
            form4.ShowDialog();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            Form5 form5 = new Form5();
            form5.ShowDialog();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Form3 form3 = new Form3();
            form3.ShowDialog();
        }
    }
}
