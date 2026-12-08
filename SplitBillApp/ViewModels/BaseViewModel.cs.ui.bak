using System.ComponentModel;
using System.Runtime.CompilerServices;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public abstract class BaseViewModel : INotifyPropertyChanged
{
    private bool _isBusy;
    private string _title = string.Empty;
    private string? _errorMessage;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsBusy
    {
        get => _isBusy;
        protected set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(IsNotBusy));
            }
        }
    }

    public bool IsNotBusy => !IsBusy;

    public string Title
    {
        get => _title;
        protected set => SetProperty(ref _title, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        protected set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    protected bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "")
    {
        if (EqualityComparer<T>.Default.Equals(backingStore, value))
        {
            return false;
        }

        backingStore = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected void ClearError() => ErrorMessage = null;

    // LEARN: Centralizes IsBusy double-tap protection and translates ProblemDetails ApiException
    // into user-friendly ErrorMessage text across every ViewModel.
    protected async Task<bool> RunBusyAsync(Func<Task> action)
    {
        if (IsBusy)
        {
            return false;
        }

        ClearError();
        IsBusy = true;

        try
        {
            await action();
            return true;
        }
        catch (ApiException ex)
        {
            ErrorMessage = ApiErrorMapper.ToUserMessage(ex);
            return false;
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Cannot reach the SplitBill server. Check your connection and try again.";
            return false;
        }
        catch (TaskCanceledException)
        {
            ErrorMessage = "Request timed out. Retrying will safely reuse the same Idempotency-Key.";
            return false;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
