using System;
using System.Collections.Generic;
using System.Linq;
using Zenova.Core.Models;

namespace Zenova.Core.Services
{
    public sealed class FeedAndThoughtService
    {
        private readonly List<PostItem> _posts = new();
        private readonly List<DailyThought> _thoughts = new();
        private readonly List<SongTrack> _songCatalog = new();
        private readonly List<ContentReport> _reports = new();

        public const int AutoHideReportThreshold = 5;

        public FeedAndThoughtService()
        {
            // Seed starter songs users can attach when creating a post
            _songCatalog.AddRange(new[]
            {
                new SongTrack { Title = "Nairobi Sunset", Artist = "Zenova Studio", AudioStreamUrl = "https://cdn.zenova.app/audio/nairobi-sunset.mp3", DurationSeconds = 30 },
                new SongTrack { Title = "Midnight Study", Artist = "LoFi Waves", AudioStreamUrl = "https://cdn.zenova.app/audio/midnight-study.mp3", DurationSeconds = 45 },
                new SongTrack { Title = "Campus Vibes", Artist = "Amapiano Pulse", AudioStreamUrl = "https://cdn.zenova.app/audio/campus-vibes.mp3", DurationSeconds = 30 }
            });
        }

        public IReadOnlyList<SongTrack> GetAvailableSongs() => _songCatalog.AsReadOnly();

        public void AddSongToCatalog(SongTrack track) => _songCatalog.Add(track);

        // --- 25-Hour Daily Thoughts ---

        public DailyThought PublishDailyThought(string authorId, string text)
        {
            var thought = new DailyThought
            {
                AuthorId = authorId,
                Text = text.Trim(),
                CreatedAtUtc = DateTime.UtcNow,
                Lifetime = TimeSpan.FromHours(25)
            };

            _thoughts.Add(thought);
            return thought;
        }

        public IReadOnlyList<DailyThought> GetActiveThoughts(UserProfile viewer, Func<string, UserProfile?> userLookup)
        {
            DateTime now = DateTime.UtcNow;
            // Purge expired thoughts (> 25 hours)
            _thoughts.RemoveAll(t => t.IsExpired(now));

            return _thoughts
                .Where(t =>
                {
                    if (t.AuthorId == viewer.UserId) return true;
                    var author = userLookup(t.AuthorId);
                    return author != null && (author.FriendIds.Contains(viewer.UserId) || author.FollowerIds.Contains(viewer.UserId));
                })
                .OrderByDescending(t => t.CreatedAtUtc)
                .ToList();
        }

        public int RecordThoughtView(string thoughtId, string viewerId)
        {
            var thought = _thoughts.FirstOrDefault(t => t.ThoughtId == thoughtId && !t.IsExpired(DateTime.UtcNow));
            if (thought == null) return 0;

            if (thought.AuthorId != viewerId)
            {
                thought.ViewerIds.Add(viewerId);
            }

            return thought.ViewerCount;
        }

        // --- Posts, Creative Filters, Song Attachments & Privacy ---

        public PostItem CreatePost(
            string authorId,
            string caption,
            string? mediaUrl,
            bool isVideo,
            MediaFilterType filter = MediaFilterType.None,
            string? songId = null,
            AudienceVisibility visibility = AudienceVisibility.Public,
            IEnumerable<string>? excludedOrHiddenUserIds = null,
            string? groupId = null)
        {
            SongTrack? selectedSong = string.IsNullOrWhiteSpace(songId)
                ? null
                : _songCatalog.FirstOrDefault(s => s.SongId == songId);

            var post = new PostItem
            {
                AuthorId = authorId,
                GroupId = groupId,
                Caption = caption.Trim(),
                MediaUrl = mediaUrl,
                IsVideo = isVideo,
                AppliedFilter = filter,
                AttachedSongTitle = selectedSong != null ? $"{selectedSong.Title} - {selectedSong.Artist}" : null,
                Visibility = visibility,
                CreatedAtUtc = DateTime.UtcNow
            };

            if (excludedOrHiddenUserIds != null)
            {
                foreach (var hiddenId in excludedOrHiddenUserIds)
                {
                    post.ExcludedOrHiddenUserIds.Add(hiddenId);
                }
            }

            _posts.Add(post);
            return post;
        }

        // --- Dashboard Feed with Picture & Video Previews ---

        public IReadOnlyList<DashboardPreviewItem> GetDashboardPreviews(
            string viewerId,
            Func<string, UserProfile?> userLookup,
            string? groupIdFilter = null)
        {
            return _posts
                .Where(p => p.GroupId == groupIdFilter)
                .Where(p => p.ReportReasons.Count < AutoHideReportThreshold)
                .Where(p =>
                {
                    var author = userLookup(p.AuthorId);
                    return author != null && p.CanView(viewerId, author);
                })
                .OrderByDescending(p => p.CreatedAtUtc)
                .Select(p =>
                {
                    var matchedSong = string.IsNullOrWhiteSpace(p.AttachedSongTitle)
                        ? null
                        : _songCatalog.FirstOrDefault(s => $"{s.Title} - {s.Artist}" == p.AttachedSongTitle);

                    return new DashboardPreviewItem
                    {
                        PostId = p.PostId,
                        AuthorId = p.AuthorId,
                        Caption = p.Caption,
                        MediaUrl = p.MediaUrl,
                        ThumbnailPreviewUrl = BuildPreviewUrl(p.MediaUrl, p.IsVideo, p.AppliedFilter),
                        IsVideo = p.IsVideo,
                        AppliedFilter = p.AppliedFilter,
                        AttachedSong = matchedSong,
                        ViewerCount = p.ViewCount,
                        LikeCount = p.LikedByUserIds.Count,
                        ShareCount = p.ShareCount,
                        CreatedAtUtc = p.CreatedAtUtc
                    };
                })
                .ToList();
        }

        private static string? BuildPreviewUrl(string? mediaUrl, bool isVideo, MediaFilterType filter)
        {
            if (string.IsNullOrWhiteSpace(mediaUrl)) return null;
            string mode = isVideo ? "video-thumb" : "photo-thumb";
            return $"{mediaUrl}?preview={mode}&filter={filter}";
        }

        // --- Viewer Count, Likes, Shares & Community Guideline Reports ---

        public int RecordPostView(string postId, string viewerId, Func<string, UserProfile?> userLookup)
        {
            var post = _posts.FirstOrDefault(p => p.PostId == postId);
            if (post == null) return 0;

            var author = userLookup(post.AuthorId);
            if (author == null || !post.CanView(viewerId, author)) return post.ViewCount;

            if (post.AuthorId != viewerId && post.ViewerIds.Add(viewerId))
            {
                // Count unique verified views toward creator monetization
                author.VerifiedViewsCount++;
            }

            return post.ViewCount;
        }

        public bool ToggleLike(string postId, string userId)
        {
            var post = _posts.FirstOrDefault(p => p.PostId == postId);
            if (post == null) return false;

            if (!post.LikedByUserIds.Add(userId))
            {
                post.LikedByUserIds.Remove(userId);
                return false; // Unliked
            }

            return true; // Liked
        }

        public int SharePost(string postId)
        {
            var post = _posts.FirstOrDefault(p => p.PostId == postId);
            if (post == null) return 0;

            post.ShareCount++;
            return post.ShareCount;
        }

        public ContentReport? ReportPost(string postId, string reporterUserId, string guidelineCategory, string details)
        {
            var post = _posts.FirstOrDefault(p => p.PostId == postId);
            if (post == null) return null;

            post.ReportReasons.Add($"{guidelineCategory}: {details}");

            var report = new ContentReport
            {
                PostId = postId,
                ReporterUserId = reporterUserId,
                GuidelineCategory = guidelineCategory.Trim(),
                Details = details.Trim(),
                ReportedAtUtc = DateTime.UtcNow
            };

            _reports.Add(report);
            return report;
        }
    }
}
