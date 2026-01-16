using Client_WPF.Services;
using Client_WPF.ViewModels;
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Client_WPF.Views
{
    /// <summary>
    /// UserListPage.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class UserListPage : UserControl
    {
        public UserListPage()
        {
            InitializeComponent();
        }

        private void UserListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var vm = DataContext as UserListViewModel;
            if (vm == null) return;

            string selectedUser = UserListBox.SelectedItem as string;
            if (selectedUser != null && vm.UserDoubleClickCommand.CanExecute(selectedUser))
            {
                vm.UserDoubleClickCommand.Execute(selectedUser);
            }
        }
    }
}
