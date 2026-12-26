using Microsoft.Maui.Networking;
using Zenova.Core.Pages;

namespace Zenova.Android;

public partial class StartupPage : ContentPage
{
    private CancellationTokenSource? _animationToken;
    private bool _isNavigating;

    public StartupPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _animationToken?.Cancel();
        _animationToken = new CancellationTokenSource();

        CancellationToken token = _animationToken.Token;

        _ = StartAnimationsAsync(token);
        _ = CheckInternetAndContinueAsync(token);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _animationToken?.Cancel();
    }

    // PURPLE SOUND WAVE ANIMATION
    private async Task StartAnimationsAsync(
        CancellationToken token)
    {
        var bars = new[]
        {
            Wave1,
            Wave2,
            Wave3,
            Wave4,
            Wave5
        };

        var animations = bars.Select(
            (bar, index) => AnimateBarAsync(
                bar,
                index * 90,
                token));

        try
        {
            await Task.WhenAll(animations);
        }
        catch (OperationCanceledException)
        {
            // Animation stopped.
        }
    }

    private async Task AnimateBarAsync(
        BoxView bar,
        int delay,
        CancellationToken token)
    {
        await Task.Delay(delay, token);

        while (!token.IsCancellationRequested)
        {
            await bar.ScaleYTo(
                1.7,
                220,
                Easing.SinInOut);

            token.ThrowIfCancellationRequested();

            await bar.ScaleYTo(
                0.65,
                220,
                Easing.SinInOut);
        }
    }

    // WAIT FOR A REAL INTERNET CONNECTION
    private async Task CheckInternetAndContinueAsync(
        CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                bool connected =
                    Connectivity.Current.NetworkAccess ==
                    NetworkAccess.Internet;

                if (connected)
                {
                    StatusLabel.Text =
                        "Getting Zenova ready...";

                    await Task.Delay(900, token);

                    if (token.IsCancellationRequested ||
                        _isNavigating)
                        return;

                    _isNavigating = true;

                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        // StartupPage is already hosted inside the app's
                        // NavigationPage. Push AuthPage onto that same stack
                        // instead of replacing Window.Page during startup.
                        if (Navigation is not null)
                            await Navigation.PushAsync(new AuthPage());
                    });

                    return;
                }

                StatusLabel.Text =
                    "Waiting for internet connection...";

                await Task.Delay(3000, token);
            }
        }
        catch (OperationCanceledException)
        {
            // Startup was interrupted.
        }
        catch (Exception ex)
        {
            StatusLabel.Text =
                "Connecting... " + ex.Message;
        }
    }
}
