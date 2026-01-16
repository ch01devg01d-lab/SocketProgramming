using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Windows.Input;

namespace Client_WPF.Commands
{
    /// <summary>
    /// 비동기 메소드를 버튼에 안전하게 연결해주는 도구
    /// ❌ Button_Click 같은 이벤트 쓰기 싫고
    /// ❌ async 버튼을 여러 번 눌러서 중복 실행되는 것도 싫고
    /// ❌ View 코드에 로직 넣고 싶지도 않음
    /// </summary>
    public class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> _execute;
        private bool _isExecuting;
        public event EventHandler CanExecuteChanged;
        private void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        
        /// <summary>
        /// 비동기 함수를 받아서
        /// </summary>
        /// <param name="execute"></param>
        public AsyncRelayCommand(Func<Task> execute)
        {
            // 언젠가 실행할 함수 등록 -> 버튼을 누르면 Execute 자동 실행 !!
            _execute = execute;
        }

        public bool CanExecute(object parameter) => !_isExecuting;

        public async void Execute(object parameter)
        {
            if (_isExecuting) return;
            try
            {
                _isExecuting = true;
                RaiseCanExecuteChanged(); // 버튼 비활성화
                await _execute();
            } 
            finally
            {
                _isExecuting = false;
                RaiseCanExecuteChanged(); // 버튼 다시 활성화
            }
        }
        // UI 로드
        // CanExecute() 호출
        // 버튼 상태 결정 
        // 대기
        // 버튼 클릭 -> Execute()
    }

    /// <summary>
    /// 파라미터를 받는 비동기 ICommand
    /// 중복 실행 방지 + 버튼 비활성화 지원
    /// </summary>
    public class AsyncRelayCommand<T> : ICommand
    {
        private readonly Func<T, Task> _execute;
        private bool _isExecuting;

        public event EventHandler CanExecuteChanged;

        public AsyncRelayCommand(Func<T, Task> execute)
        {
            if (execute == null)
                throw new ArgumentNullException("execute");

            _execute = execute;
        }

        public bool CanExecute(object parameter)
        {
            if (_isExecuting) return false;
            if (parameter == null) return false;

            return parameter is T;
        }

        public async void Execute(object parameter)
        {
            if (!CanExecute(parameter)) return;

            try
            {
                _isExecuting = true;
                RaiseCanExecuteChanged();

                await _execute((T)parameter);
            }
            finally
            {
                _isExecuting = false;
                RaiseCanExecuteChanged();
            }
        }

        private void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
