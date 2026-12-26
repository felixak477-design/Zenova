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
    private static readonly Color DarkBackground = Color.FromArgb("#0F0C29");
    private static readonly Color DarkSurface = Color.FromArgb("#211A3A");
    private static readonly Color DarkMutedText = Color.FromArgb("#B8B5D1");

    public static void Apply(Page? page, AppTheme theme)
    {
        if (page is null) return;
        bool light = theme == AppTheme.Light;

        page.BackgroundColor = light ? LightBackground : DarkBackground;
        if (page is NavigationPage navigation)
        {
            navigation.BarBackgroundColor = light ? LightBackground : DarkBackground;
            navigation.BarTextColor = light ? LightText : Colors.White;
        }

        ApplyElement(page, light, true);
    }

    private static void ApplyElement(IVisualTreeElement element, bool light, bool isRoot = false)
    {
        if (element is VisualElement visual)
        {
            if (visual is Page)
            {
                visual.BackgroundColor = light ? LightBackground : DarkBackground;
            }
            else if (visual is Layout or Border or ScrollView or ContentView or Grid)
            {
                if (IsDarkColor(visual.BackgroundColor))
                    visual.BackgroundColor = light ? LightSurface : DarkSurface;
                else if (IsLightSurface(visual.BackgroundColor))
                    visual.BackgroundColor = light ? LightSurface : DarkSurface;
            }

            if (visual is Label label)
            {
                if (IsWhite(label.TextColor) || IsLightPurple(label.TextColor))
                    label.TextColor = light ? LightText : Colors.White;
                else if (IsMuted(label.TextColor) || IsLightMuted(label.TextColor))
                    label.TextColor = light ? LightMutedText : DarkMutedText;
            }
            else if (visual is Button button)
            {
                bool accent = IsAccent(button.BackgroundColor);
                if (IsDarkColor(button.BackgroundColor) || IsLightSurface(button.BackgroundColor))
                    button.BackgroundColor = light ? LightSurface : DarkSurface;
                if (IsWhite(button.TextColor) || IsLightPurple(button.TextColor))
                    button.TextColor = light ? (accent ? Colors.White : LightText) : Colors.White;
                else if (IsMuted(button.TextColor) || IsLightMuted(button.TextColor))
                    button.TextColor = light ? LightText : DarkMutedText;
            }
            else if (visual is Entry entry)
            {
                if (IsWhite(entry.TextColor) || IsLightPurple(entry.TextColor))
                    entry.TextColor = light ? LightText : Colors.White;
                if (IsWhite(entry.PlaceholderColor) || IsLightMuted(entry.PlaceholderColor))
                    entry.PlaceholderColor = light ? LightMutedText : DarkMutedText;
            }
            else if (visual is Editor editor)
            {
                if (IsWhite(editor.TextColor) || IsLightPurple(editor.TextColor))
                    editor.TextColor = light ? LightText : Colors.White;
                if (IsWhite(editor.PlaceholderColor) || IsLightMuted(editor.PlaceholderColor))
                    editor.PlaceholderColor = light ? LightMutedText : DarkMutedText;
            }
            else if (visual is Picker picker &&
                     (IsWhite(picker.TextColor) || IsLightPurple(picker.TextColor)))
            {
                picker.TextColor = light ? LightText : Colors.White;
            }
        }

        var bounds = new Rect(-100000, -100000, 200000, 200000);
        foreach (var child in element.GetVisualTreeElements(bounds))
            ApplyElement(child, light);
    }

    private static bool IsDarkColor(Color? c) =>
        c is not null && c.Alpha > 0.05f &&
        c.Red < 0.22f && c.Green < 0.22f && c.Blue < 0.32f;

    private static bool IsLightSurface(Color? c) =>
        c is not null && c.Alpha > 0.05f &&
        c.Red > 0.94f && c.Green > 0.93f && c.Blue > 0.96f;

    private static bool IsWhite(Color? c) =>
        c is not null && c.Red > 0.88f && c.Green > 0.88f && c.Blue > 0.88f;

    private static bool IsLightPurple(Color? c) =>
        c is not null && c.Red > 0.55f && c.Red < 0.85f &&
        c.Green > 0.40f && c.Green < 0.75f && c.Blue > 0.80f;

    private static bool IsMuted(Color? c) =>
        c is not null && c.Red > 0.60f && c.Red < 0.90f &&
        c.Green > 0.55f && c.Green < 0.90f && c.Blue > 0.65f;

    private static bool IsLightMuted(Color? c) =>
        c is not null && c.Red > 0.65f && c.Red < 0.85f &&
        c.Green > 0.55f && c.Green < 0.80f && c.Blue > 0.80f;

    private static bool IsAccent(Color? c) =>
        c is not null && c.Red > 0.25f && c.Blue > 0.55f &&
        c.Green > 0.20f && c.Green < 0.60f;
}