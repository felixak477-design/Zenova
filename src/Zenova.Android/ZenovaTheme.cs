using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Zenova.Android;

internal static class ZenovaTheme
{
    private static readonly Color LightBackground = Color.FromArgb("#FFFFFF");
    private static readonly Color LightSurface = Color.FromArgb("#FBFAFF");
    private static readonly Color LightText = Color.FromArgb("#A78BFA");
    private static readonly Color LightMutedText = Color.FromArgb("#B9A7E8");
    private static readonly Color DarkPurple = Color.FromArgb("#0F0C29");
    private static readonly Color DarkSurface = Color.FromArgb("#1C1938");
    private static readonly Color DarkSurfaceAlt = Color.FromArgb("#211A3A");
    private static readonly Color DividerDark = Color.FromArgb("#30284D");
    private static readonly Color Accent = Color.FromArgb("#6C5CE7");

    public static void Apply(Page? page, AppTheme theme)
    {
        if (page is null) return;

        var light = theme == AppTheme.Light;
        page.BackgroundColor = light ? LightBackground : DarkPurple;

        if (page is NavigationPage navigation)
        {
            navigation.BarBackgroundColor = light ? LightBackground : DarkPurple;
            navigation.BarTextColor = light ? LightText : Colors.White;
        }

        ApplyElement(page, light);
    }

    private static void ApplyElement(IVisualTreeElement element, bool light)
    {
        if (element is VisualElement visual)
        {
            if (visual is Page or Layout or Border or ScrollView or ContentView or Grid)
            {
                if (IsDarkSurface(visual.BackgroundColor))
                    visual.BackgroundColor = light ? LightBackground : DarkPurple;
            }

            if (visual is Label label)
            {
                if (IsLightText(label.TextColor))
                    label.TextColor = light ? LightText : Colors.White;
                else if (IsMutedText(label.TextColor))
                    label.TextColor = light ? LightMutedText : Color.FromArgb("#B8B5D1");
            }
            else if (visual is Button button)
            {
                var accentButton = IsAccent(button.BackgroundColor);
                if (IsDarkSurface(button.BackgroundColor))
                    button.BackgroundColor = light ? LightSurface : DarkSurfaceAlt;
                if (IsLightText(button.TextColor))
                    button.TextColor = light ? (accentButton ? Colors.White : LightText) : Colors.White;
                else if (IsMutedText(button.TextColor))
                    button.TextColor = light ? LightText : Color.FromArgb("#B8B5D1");
            }
            else if (visual is Entry entry)
            {
                if (IsLightText(entry.TextColor)) entry.TextColor = light ? LightText : Colors.White;
                if (IsLightText(entry.PlaceholderColor)) entry.PlaceholderColor = light ? LightMutedText : Color.FromArgb("#B8B5D1");
            }
            else if (visual is Editor editor)
            {
                if (IsLightText(editor.TextColor)) editor.TextColor = light ? LightText : Colors.White;
                if (IsLightText(editor.PlaceholderColor)) editor.PlaceholderColor = light ? LightMutedText : Color.FromArgb("#B8B5D1");
            }
            else if (visual is Picker picker && IsLightText(picker.TextColor))
                picker.TextColor = light ? LightText : Colors.White;
        }

        foreach (var child in element.GetVisualTreeElements(100))
            ApplyElement(child, light);
    }

    private static bool IsDarkSurface(Color? color)
    {
        if (color is null || color.Alpha < 0.05f) return false;
        var c = color;
        return c.Red < 0.22f && c.Green < 0.22f && c.Blue < 0.32f;
    }

    private static bool IsLightText(Color? color)
    {
        if (color is null) return false;
        return color.Red > 0.88f && color.Green > 0.88f && color.Blue > 0.88f;
    }

    private static bool IsMutedText(Color? color)
    {
        if (color is null) return false;
        return color.Red > 0.60f && color.Red < 0.90f &&
               color.Green > 0.55f && color.Green < 0.90f &&
               color.Blue > 0.65f;
    }

    private static bool IsAccent(Color? color) =>
        color is not null && color.Red > 0.25f && color.Blue > 0.55f &&
        color.Green > 0.20f && color.Green < 0.60f;
}
