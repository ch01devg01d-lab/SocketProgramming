using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ClientUI
{
    public partial class ChatPage : UserControl
    {
        private TcpClient client;
        private Panel mainPanel;
        private NetworkStream stream;
        private static readonly Random _rand = new Random();
        public ChatPage(Panel mainPanel, string ip, int port)
        {
            InitializeComponent();
            this.Dock = DockStyle.Fill;
            this.mainPanel = mainPanel;
            connectToServer(ip, port); 
        }
        private async void backBtn_Click(object sender, EventArgs e)
        {
            mainPanel.Controls.Clear();
            mainPanel.Controls.Add(new LoginPage(mainPanel));
        }

        private void textBox3_KeyDown(object sender, KeyEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox3.Text)) return;
            if (e.KeyCode == Keys.Enter)
            {
                AddMessage(textBox3.Text, true);
                sendMessage(textBox3.Text);
                textBox3.Clear();
                e.SuppressKeyPress = true;
            }
        }

        private async void sendMessage(string msg)
        {
            byte[] data = Encoding.UTF8.GetBytes(msg);
            await stream.WriteAsync(data, 0, data.Length);
        }

        private async void connectToServer(string ip, int port)
        {
            try
            {
                client = new TcpClient();
                await client.ConnectAsync(ip, port);
                stream = client.GetStream();

                MessageBox.Show("서버에 연결되었습니다.");

                StartReceive();
            }
            catch (Exception ex)
            {
                MessageBox.Show("서버 연결 실패: " + ex.Message);
            }
        }

        private async void StartReceive()
        {
            byte[] buffer = new byte[1024];
            while(true)
            {
                int size = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (size <= 0) break;
                string msg = Encoding.UTF8.GetString(buffer, 0, size);
                Invoke(new Action(() =>
                {
                    AddMessage(msg,false);
                }));
            }
        }

        private void flowLayoutPanel1_Paint(object sender, PaintEventArgs e)
        {

        }
    }

}
