using Client_WPF.Commands;
using Client_WPF.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace Client_WPF.ViewModels
{
    public class UserListViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly ChatClient _client;
        private readonly MainViewModel _main;

        // ===== INotifyPropertyChanged =====
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // ===== Bindable Properties =====
        public ObservableCollection<string> Users { get; }

        private string _selectedUser;
        public string SelectedUser
        {
            get => _selectedUser;
            set
            {
                _selectedUser = value;
                OnPropertyChanged();
            }
        }

        // ===== Command =====
        public ICommand UserDoubleClickCommand { get; }
        public ICommand LogoutCommand { get; }


        public UserListViewModel(MainViewModel main, ChatClient client)
        {
            _client = client;
            _main = main;

            Users = new ObservableCollection<string>();

            // subscribe
            _client.UserList += OnUserListUpdated;
            _client.ReceiveError += OnReceiveError;
            _client.ConnectRequestReceived += OnConnectRequest;

            // command 등록
            UserDoubleClickCommand = new RelayCommand<string>(OnUserDoubleClick);
            LogoutCommand = new RelayCommand(OnLogout);
            
        }

        private void OnConnectRequest(string fromUser)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                var result = MessageBox.Show($"{fromUser}님과 대화하시겠습니까?",
                    "대화 요청", MessageBoxButton.YesNo);
                if (result == MessageBoxResult.Yes)
                    _main.StartChatWith(fromUser);
                else
                    _client.SendDisconnectMSG(fromUser);
            });
        }

        private void OnReceiveError(string errorMsg)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                MessageBox.Show(errorMsg, "연결 종료");
                _main.ShowConnect();
            });
        }

        private void OnUserListUpdated(string[] userList)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                Users.Clear();
                if (userList.Length == 0) return;
                foreach (var u in userList) Users.Add(u);
            });
        }

        private void OnUserDoubleClick(string targetUser)
        {
            if (string.IsNullOrEmpty(targetUser)) return;

            var result = MessageBox.Show($"{targetUser}님과 대화하시겠습니까?",
                "대화 요청", MessageBoxButton.YesNo);

            if (result == MessageBoxResult.Yes)
            {
                _client.SendConnectRequestMSG(targetUser);
                _main.StartChatWith(targetUser); // MainViewModel에서 채팅 시작
            }
        }

        private void OnLogout()
        {
           _ = _client.SendLogoutMSG();
            _main.ShowLogin();
        }

        public void Dispose()
        {
            _client.UserList -= OnUserListUpdated;
            _client.ReceiveError -= OnReceiveError;
            _client.ConnectRequestReceived -= OnConnectRequest;
        }
    }
}
