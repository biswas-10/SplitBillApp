using CommunityToolkit.Mvvm.Input;
using SplitBillApp.Models;

namespace SplitBillApp.PageModels
{
    public interface IProjectTaskPageModel
    {
        IAsyncRelayCommand<ProjectTask> NavigateToTaskCommand { get; }
        bool IsBusy { get; }
    }
}