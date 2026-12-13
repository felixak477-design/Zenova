using System;
using Microsoft.Maui.Controls;
using Zenova.Core.Models;
using Zenova.Core.Services;

namespace Zenova.Android
{
    public partial class MainPage : ContentPage
    {
        private readonly AuthAndProfileService _auth;
        private readonly FeedAndThoughtService _feed;
        private readonly MessagingAndSocialService _social;
        private UserProfile? _currentUser;

        public MainPage(
            AuthAndProfileService auth,
            FeedAndThoughtService feed,
            MessagingAndSocialService social)
        {
            InitializeComponent();
            _auth = auth;
            _feed = feed;
            _social = social;
        }

        private void OnContinueClicked(object sender, EventArgs e)
        {
            var result = _auth.RegisterOrSignInWithNewPhone(
                fullName: string.IsNullOrWhiteSpace(NameEntry.Text) ? "Zenova User" : NameEntry.Text,
                email: string.IsNullOrWhiteSpace(EmailEntry.Text) ? "user@zenova.app" : EmailEntry.Text,
                phoneNumber: string.IsNullOrWhiteSpace(PhoneEntry.Text) ? "+254700000000" : PhoneEntry.Text,
                dateOfBirth: new DateTime(2004, 1, 1),
                passwordHash: "demo_hash");

            if (result.Success && result.User != null)
            {
                _currentUser = result.User;
                var report = _social.GetMonetizationReport(_currentUser);
                StatusLabel.Text = $"{result.Message} | Followers: {report.FollowerCount}/{report.MinimumFollowersRequired} | Earned: {report.TotalEarnedKes} KES";
            }
            else
            {
                StatusLabel.Text = result.Message;
            }
        }

        private void OnPostThoughtClicked(object sender, EventArgs e)
        {
            if (_currentUser == null)
            {
                StatusLabel.Text = "Sign in or register first.";
                return;
            }

            if (string.IsNullOrWhiteSpace(ThoughtEntry.Text)) return;
            var thought = _feed.PublishDailyThought(_currentUser.UserId, ThoughtEntry.Text);
            ThoughtEntry.Text = string.Empty;
            StatusLabel.Text = $"Posted 25h thought (ID: {thought.ThoughtId[..6]}).";
        }

        private void OnPublishPostClicked(object sender, EventArgs e)
        {
            if (_currentUser == null)
            {
                StatusLabel.Text = "Sign in or register first.";
                return;
            }

            var post = _feed.CreatePost(_currentUser.UserId, PostCaptionEntry.Text ?? string.Empty, null, false);
            PostCaptionEntry.Text = string.Empty;
            StatusLabel.Text = $"Published post (ID: {post.PostId[..6]}).";
        }
    }
}
