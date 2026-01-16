using Client_WPF.Services;
using Client_WPF.ViewModels;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Client_WPF.Views
{
    /// <summary>
    /// ChatPage.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class ChatPage : UserControl
    {
        public ChatPage()
        {
            InitializeComponent();
        }

        private void MessageInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;

            var vm = DataContext as ChatViewModel;
            if (vm == null) return;

            string msg = MessageInput.Text;
            if(string.IsNullOrWhiteSpace(msg)) return;

            // 내부 저장소 저장 & UI update
            vm.AddMessage(msg);
            vm.SendCommand.Execute(msg);
            // input clear
            MessageInput.Clear();
            // scroll 최하단
            ChatScrollViewer.ScrollToEnd();

        }
    }
}
