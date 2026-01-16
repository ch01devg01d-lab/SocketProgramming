using Client_WPF.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Client_WPF.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {   

        private readonly ChatClient _client;
        private readonly DBManager _db;
        private object _currentViewModel;
        public object CurrentViewModel
        {
            get => _currentViewModel;
            private set
            {
                if (_currentViewModel is IDisposable disposable)
                {
                    disposable.Dispose();
                }
                _currentViewModel = value;
                OnPropertyChanged();
            }
        }

        // ---------- INotifyPropertyChanged ----------
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string prop = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));

        public MainViewModel()
        {
            _client = new ChatClient();
            _db = new DBManager();

            ShowConnect();
        }
        public void ShowConnect()
        {
            CurrentViewModel = new ConnectViewModel(this, _client);
        }

        public void ShowLogin()
        {
            CurrentViewModel = new LoginViewModel(this, _client, _db);
        }

        public void ShowUserList()
        {
            CurrentViewModel = new UserListViewModel(this, _client);
        }

        public void StartChatWith(string targetId)
        {
            CurrentViewModel = new ChatViewModel(this, _client, _db, targetId);
        } 
    }
}
