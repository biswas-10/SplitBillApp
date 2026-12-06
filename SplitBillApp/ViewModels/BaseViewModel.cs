
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private string? _errorTitle;

    [ObservableProperty]
    private string? _errorDetail;

    [ObservableProperty]
    private bool _hasError;

    protected void SetProblemError(ApiProblemException ex)
    {
        ErrorTitle = ex.Problem.Title ?? $"Error ({ex.Problem.Status})";
        ErrorDetail = ex.Problem.Detail ?? ex.Message;
        HasError = true;
    }

    protected void SetGenericError(string title, string detail)
    {
        ErrorTitle = title;
        ErrorDetail = detail;
        HasError = true;
    }

    [RelayCommand]
    protected void DismissError()
    {
        HasError = false;
        ErrorTitle = null;
        ErrorDetail = null;
    }
}