using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ClientUI
{
    public partial class ConnectPage : UserControl
    {
        private Panel mainPanel;
        public ConnectPage(Panel mainPanel)
        {
            InitializeComponent();
            this.Dock = DockStyle.Fill;
            this.mainPanel = mainPanel;
        }

        private async void loginBtn_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(textBox1.Text) &&
                !string.IsNullOrWhiteSpace(textBox2.Text))
            {
                string ip = textBox1.Text.Trim();
                int port = int.Parse(textBox2.Text);
                mainPanel.Controls.Clear();
                mainPanel.Controls.Add(new ChatPage(mainPanel, ip, port));
            }
            else
            {
                MessageBox.Show("모든 항목을 입력해주세요.");
            }
        }

        private void panel3_Paint(object sender, PaintEventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
