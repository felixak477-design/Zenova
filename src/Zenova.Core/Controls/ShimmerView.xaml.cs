namespace Zenova.Core.Controls;

public partial class ShimmerView : ContentView
{
    private CancellationTokenSource? _animationToken;

    public ShimmerView()
    {
        InitializeComponent();

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        _animationToken?.Cancel();
        _animationToken = new CancellationTokenSource();

        _ = RunShimmerAsync(_animationToken.Token);
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        _animationToken?.Cancel();
        Opacity = 1;
    }

    private async Task RunShimmerAsync(
        CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await this.FadeTo(
                    0.45,
                    650,
                    Easing.SinInOut);

                token.ThrowIfCancellationRequested();

                await this.FadeTo(
                    1,
                    650,
                    Easing.SinInOut);
            }
        }
        catch (OperationCanceledException)
        {
            // Stop animation when page closes.
        }
    }
}
