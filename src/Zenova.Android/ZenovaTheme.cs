using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Zenova.Android;

// Intentionally page-level only. Recursive visual-tree styling during startup
// can touch controls before their native handlers are ready.
internal static class ZenovaTheme
{
    public static void Apply(Page? page, AppTheme theme)
    {
        if (page is null) return;
        page.BackgroundColor = theme == AppTheme.Light
            ? Colors.White
            : Color.FromArgb("#0F0C29");

        if (page is NavigationPage navigation)
        {
            navigation.BarBackgroundColor = page.BackgroundColor;
            navigation.BarTextColor = theme == AppTheme.Light
                ? Color.FromArgb("#A78BFA")
                : Colors.White;
        }
    }
}
