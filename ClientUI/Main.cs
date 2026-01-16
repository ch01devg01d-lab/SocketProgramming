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
    public partial class Main : Form
    {

        private Panel mainPanel;
        public Main()
        {
            InitializeComponent();
            CreateMainPanel();
            showLogin();
        }
        private void CreateMainPanel() {
            mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            this.Controls.Add(mainPanel);
        }
        private void showLogin()
        {
            mainPanel.Controls.Clear();
            mainPanel.Controls.Add(new ConnectPage(mainPanel));
        }

        private void Main_Load(object sender, EventArgs e)
        {

        }
    }
}
