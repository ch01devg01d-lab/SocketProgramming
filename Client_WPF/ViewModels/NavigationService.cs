using Client_WPF.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Client_WPF.ViewModels
{
    public class NavigationService : INotifyPropertyChanged
    {

        private object _currentViewModel;
        public object CurrentViewModel
        {
            get => _currentViewModel;
            private set {
                _currentViewModel = value;
                OnPropertyChanged();
            }
        }

        // ---------- INotifyPropertyChanged ----------
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string prop = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));

        public void Navigate(object viewModel)
        {
            // WPF가 DataTemplate을 찾아서 매칭된 View를 생성
            CurrentViewModel = viewModel;
        }
    }
}
