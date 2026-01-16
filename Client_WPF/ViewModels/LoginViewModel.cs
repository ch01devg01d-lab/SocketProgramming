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
    public class LoginViewModel : INotifyPropertyChanged
    {
        private readonly ChatClient _client;
        private readonly MainViewModel _main;
        private readonly DBManager _dbManager;

        // ===== INotifyPropertyChanged =====
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // ===== Bindable Properties =====
        private string _displayName;
        // WPF Binding 엔진은 public 프로퍼티만 대상으로 인식한다.
        public string DisplayName
        {
            get => _displayName;
            set
            {
                _displayName = value;
                OnPropertyChanged();
            }
        }
        // ===== Command =====
        public ICommand LoginCommand { get; }

        public LoginViewModel(MainViewModel main, ChatClient client, DBManager dbManager)
        {
            _client = client;
            _main = main;
            _dbManager = dbManager;
            LoginCommand = new AsyncRelayCommand(LoginAsync);
        }

        private async Task LoginAsync()
        {
            string id = DisplayName?.Trim();
            if (string.IsNullOrWhiteSpace(id))
            {
                MessageBox.Show("닉네임을 입력해주세요.");
                return;
            }
            try
            {
                await _client.SendLoginMSG(id);
                await _dbManager.InsertUser(id);
                _main.ShowUserList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("로그인 실패: " + ex.Message);
            }
        }
    }
}
