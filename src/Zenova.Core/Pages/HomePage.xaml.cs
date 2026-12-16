using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;

namespace Zenova.Core.Pages;

public partial class HomePage : ContentPage
{
    public ObservableCollection<StudentPost> Posts { get; } = new();

    public HomePage()
    {
        InitializeComponent();
        FeedCollectionView.ItemsSource = Posts;

        Posts.Add(new StudentPost
        {
            Author = "Amina • University",
            Level = "University",
            Content = "Welcome to Zenova! Looking for study partners for exam prep."
        });
        Posts.Add(new StudentPost
        {
            Author = "Brian • Secondary",
            Level = "Secondary",
            Content = "Anyone sharing revision notes for physics and math this term?"
        });
    }

    private void OnPostClicked(object? sender, EventArgs e)
    {
        var text = PostEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        Posts.Insert(0, new StudentPost
        {
            Author = "You • Student",
            Level = "Student",
            Content = text
        });
        PostEntry.Text = string.Empty;
    }

    private async void OnProfileClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new ProfilePage());
    }

    private async void OnRulesClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new RulesPage());
    }
}

public class StudentPost
{
    public string Author { get; set; } = string.Empty;
    public string Level { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
