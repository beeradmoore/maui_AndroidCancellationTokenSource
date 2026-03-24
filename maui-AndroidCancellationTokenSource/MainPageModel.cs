using System.Net;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace maui_AndroidCancellationTokenSource;

public partial class MainPageModel : ObservableObject
{
    CancellationTokenSource? _cancellationTokenSource;
    int _requestNumber = 0;

    [ObservableProperty]
    public partial string LogText { get; set; } = string.Empty;

    readonly private HttpClient _httpClient;

    public MainPageModel()
    {
#if IOS
        var httpMessageHandler = new NSUrlSessionHandler(Foundation.NSUrlSessionConfiguration.EphemeralSessionConfiguration);
#elif ANDROID
        var httpMessageHandler = new Xamarin.Android.Net.AndroidMessageHandler();
#else
        var httpMessageHandler = new HttpClientHandler();
#endif
        httpMessageHandler.AutomaticDecompression = DecompressionMethods.All;
        httpMessageHandler.AllowAutoRedirect = true;
        
        _httpClient  = new HttpClient(httpMessageHandler);
    }
    
    [RelayCommand(AllowConcurrentExecutions = true)]
    async Task StartRequestAsync()
    {
        var requestNumber = Interlocked.Increment(ref _requestNumber);
        Log($"StartRequestAsync - {requestNumber} - started");
        
        if (_cancellationTokenSource is not null)
        {
            Log($"StartRequestAsync - {requestNumber} - _cancellationTokenSource exists from previous request, cancelling");
            var oldCancellationTokenSource = _cancellationTokenSource;
            _cancellationTokenSource = null;
            await oldCancellationTokenSource.CancelAsync();
        }
        _cancellationTokenSource = new CancellationTokenSource();
        var currentCancellationTokenSource = _cancellationTokenSource;
        var cancellationToken = _cancellationTokenSource.Token;
        try
        {
            await _httpClient.GetAsync("https://httpbin.org/delay/2", cancellationToken);
            
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            
            Log($"StartRequestAsync - {requestNumber} - request successful");
        }
        catch (TaskCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            Log($"StartRequestAsync - {requestNumber} - request cancelled");
        }
        catch (Exception ex)
        {
            Log($"StartRequestAsync - {requestNumber} - {ex.GetType()}: {ex.Message}");
        }
        finally
        {
            // CancellationTokenSource MUST be disposed when we are done with it.
            Log($"StartRequestAsync - {requestNumber} - disposing of Disposing of CancellationTokenSource");
            currentCancellationTokenSource?.Dispose();
            currentCancellationTokenSource = null;
        }
        Log($"StartRequestAsync - {requestNumber} - ended");
    }

    [RelayCommand]
    async Task CancelRequestAsync()
    {
        Log("CancelRequestAsync started");
        if (_cancellationTokenSource is not null)
        {
            try
            {
                await _cancellationTokenSource.CancelAsync();
                _cancellationTokenSource.Dispose();
                _cancellationTokenSource = null;
            }
            catch (Exception)
            {
                // NOOP
            }
        }
        Log("CancelRequestAsync ended");
    }

    [RelayCommand]
    void ClearLog()
    {
        LogText = string.Empty;
    }

    void Log(string message)
    {
        LogText += $"{message}\n";
    }
    
}