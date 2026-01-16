using Client_WPF.Commands;
using Client_WPF.Services;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace Client_WPF.ViewModels
{
    public class ChatViewModel : INotifyPropertyChanged
    {

        private readonly ChatClient _client;
        private readonly DBManager _db;
        private readonly MainViewModel _main;
        private readonly string _targetUser;


        // ===== INotifyPropertyChanged =====
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // ===== Bindable Properties =====
        public ObservableCollection<ChatMessage> Messages { get; }
         = new ObservableCollection<ChatMessage>(); // UI와 Binding 되어 Add 시에 UI update


        // ===== Command =====
        public ICommand SendCommand { get; }
        public ICommand BackCommand { get; }
        public ICommand OpenFileCommand { get; }

        public ChatViewModel(MainViewModel main, ChatClient client, DBManager db, string targetUser)
        {
            _main = main;
            _client = client;
            _db = db;
            _targetUser = targetUser;

            SendCommand = new RelayCommand<string>(SendMessage);
            BackCommand = new RelayCommand(Back);
    
            OpenFileCommand = new RelayCommand(OpenFileAndSendFile);

            _client.MessageReceived += OnMessageReceived;
            _client.FileReceived += OnFileReceived;
            _client.ConnectRequestDenied += OnConnectDenied;
            _client.ReceiveError += OnError;
        }

        private void Back()
        {
            _client.SendDisconnectMSG(_targetUser);
            _main.ShowUserList();
        }

        private void SendMessage(string msg)
        {
            _client.SendChatMSG(msg);
        }

        private void OnError(string errorMsg)
        {
            MessageBox.Show(errorMsg, "연결 종료");
            _main.ShowUserList();
        }

        private void OnConnectDenied(string with)
        {
            MessageBox.Show(with + "님이 거절하셨습니다.");
            _main.ShowUserList();
        }


        private void OnFileReceived(string fileName, string filePath)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                Messages.Add(new ChatMessage($"파일 수신 완료: {fileName}", false));
                var result = MessageBox.Show(
                      "파일을 여시겠습니까?",
                      "파일 수신",
                      MessageBoxButton.YesNo
                  );
                if (result == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = filePath,
                        UseShellExecute = true
                    });
                }
            });
            _ = _db.InsertFile(_targetUser, fileName, filePath);
        }

        private void OnMessageReceived(string msg)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                Messages.Add(new ChatMessage(msg, false));
            });
            _ = _db.InsertMessage(_targetUser, msg);
        }

        private void OpenFileAndSendFile()
        {
            var dlg = new OpenFileDialog();
            if (dlg.ShowDialog() != true) return;

            AddMessage($"파일 전송: {System.IO.Path.GetFileName(dlg.FileName)}");
            _ = _client.SendFile(dlg.FileName);
        }

        public void AddMessage(string msg)
        {
            Messages.Add(new ChatMessage(msg, true));
            _ = _db.InsertMessage(_targetUser, msg);
        }
    }
}
