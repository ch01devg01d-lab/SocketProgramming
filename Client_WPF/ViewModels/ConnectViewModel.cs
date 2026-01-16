using Client_WPF.Commands;
using Client_WPF.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace Client_WPF.ViewModels
{
    public class ConnectViewModel : INotifyPropertyChanged
    {
        private readonly ChatClient _client;
        private readonly MainViewModel _main;

        // ===== INotifyPropertyChanged =====
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // ===== Bindable Properties =====
        private string _ip;
        public string Ip
        {
            get => _ip;
            set { _ip = value; OnPropertyChanged(); }
        }

        public string _port;
        public string Port
        {
            get => _port;
            set { _port = value; OnPropertyChanged(); }
        }

        // ===== Command =====
        public ICommand ConnectCommand { get; }

        public ConnectViewModel(MainViewModel main, ChatClient client)
        {
            _client = client;
            _main = main;
            ConnectCommand = new AsyncRelayCommand(ConnectAsync);
        }

        private async Task ConnectAsync()
        {
            if (string.IsNullOrWhiteSpace(Ip) ||
                string.IsNullOrWhiteSpace(Port))
            {
                MessageBox.Show("모든 항목을 입력해주세요.");
                return;
            }

            if (!int.TryParse(Port, out int port))
            {
                MessageBox.Show("Port는 숫자여야 합니다.");
            }

            try
            {
                await _client.ConnectToServer(Ip.Trim(), port);
                _ = _client.StartReceive();

                MessageBox.Show("서버에 연결되었습니다.");
                // 연결 성공 → MainViewModel의 ShowLogin 호출
                _main.ShowLogin();
            }
            catch (Exception ex)
            {
                MessageBox.Show("서버 연결 실패: " + ex.Message);
            }
        }

    }
}
