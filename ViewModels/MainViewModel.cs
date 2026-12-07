using ResourceGuardian.Helpers;

namespace ResourceGuardian.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        public ProcessListViewModel ProcessList { get; }

        public MainViewModel()
        {
            ProcessList = new ProcessListViewModel();
        }
    }
}