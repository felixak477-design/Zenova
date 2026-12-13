using System;
using System.Collections.Generic;
using System.Linq;

namespace Zenova.Core.Models
{
    public enum AudienceVisibility
    {
        Public,
        Friends,
        FriendsExcept,
        OnlyMe,
        HideFromUsers
    }

    public enum MediaFilterType
    {
        None,
        Vivid,
        WarmSunset,
        CoolNight,
        CrispMono
    }

    public sealed class UserProfile
    {
        public string UserId { get; init; } = Guid.NewGuid().ToString("N");
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public bool IsEmailVerified { get; set; }
        public DateTime? LastVerificationSentAtUtc { get; set; }
        public DateTime DateOfBirth { get; private set; }
        public string? ProfilePictureUrl { get; set; }
        public string? CoverPictureUrl { get; set; } // Optional
        public HashSet<string> FriendIds { get; } = new();
        public HashSet<string> FollowerIds { get; } = new();
        public int VerifiedViewsCount { get; set; }

        public UserProfile(DateTime dateOfBirth)
        {
            DateOfBirth = dateOfBirth.Date;
        }

        public bool TryUpdateDateOfBirth(DateTime newDob, string? idDocumentProofUrl, out string error)
        {
            if (string.IsNullOrWhiteSpace(idDocumentProofUrl))
            {
                error = "A picture/proof of ID is required to change your date of birth.";
                return false;
            }

            if (newDob.Date > DateTime.UtcNow.Date)
            {
                error = "Date of birth cannot be in the future.";
                return false;
            }

            DateOfBirth = newDob.Date;
            error = string.Empty;
            return true;
        }
    }

    public sealed class DailyThought
    {
        public string ThoughtId { get; init; } = Guid.NewGuid().ToString("N");
        public string AuthorId { get; init; } = string.Empty;
        public string Text { get; init; } = string.Empty;
        public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
        public TimeSpan Lifetime { get; init; } = TimeSpan.FromHours(25);
        public HashSet<string> ViewerIds { get; } = new();

        public bool IsExpired(DateTime nowUtc) => nowUtc >= CreatedAtUtc + Lifetime;
        public int ViewerCount => ViewerIds.Count;
    }

    public sealed class PostItem
    {
        public string PostId { get; init; } = Guid.NewGuid().ToString("N");
        public string AuthorId { get; init; } = string.Empty;
        public string? GroupId { get; init; } // Null for main feed, set for group posts
        public string Caption { get; init; } = string.Empty;
        public string? MediaUrl { get; init; } // Photo or video preview source
        public bool IsVideo { get; init; }
        public MediaFilterType AppliedFilter { get; init; } = MediaFilterType.None;
        public string? AttachedSongTitle { get; init; }
        public AudienceVisibility Visibility { get; init; } = AudienceVisibility.Public;
        public HashSet<string> ExcludedOrHiddenUserIds { get; } = new();
        public HashSet<string> ViewerIds { get; } = new();
        public HashSet<string> LikedByUserIds { get; } = new();
        public int ShareCount { get; set; }
        public List<string> ReportReasons { get; } = new();
        public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;

        public int ViewCount => ViewerIds.Count;

        public bool CanView(string viewerId, UserProfile author)
        {
            if (viewerId == AuthorId) return true;
            if (ExcludedOrHiddenUserIds.Contains(viewerId)) return false;

            return Visibility switch
            {
                AudienceVisibility.Public => true,
                AudienceVisibility.OnlyMe => false,
                AudienceVisibility.Friends => author.FriendIds.Contains(viewerId),
                AudienceVisibility.FriendsExcept => author.FriendIds.Contains(viewerId),
                AudienceVisibility.HideFromUsers => true,
                _ => false
            };
        }
    }

    public sealed class ChatMessage
    {
        public string MessageId { get; init; } = Guid.NewGuid().ToString("N");
        public string SenderId { get; init; } = string.Empty;
        public string RecipientOrGroupId { get; init; } = string.Empty;
        public bool IsGroupMessage { get; init; }
        public bool IsViewOnce { get; init; }
        public bool HasBeenViewed { get; set; }
        public string? AudioNoteUrl { get; init; }
        public string Body { get; init; } = string.Empty;
        public DateTime SentAtUtc { get; init; } = DateTime.UtcNow;
    }

    public static class MonetizationCalculator
    {
        public const int MinimumFollowersRequired = 1000;
        public const int ViewBlockSize = 100;
        public const decimal KesPerViewBlock = 5.00m;

        public static bool IsEligible(UserProfile user) =>
            user.FollowerIds.Count >= MinimumFollowersRequired;

        public static decimal CalculateEarningsKes(UserProfile user)
        {
            if (!IsEligible(user)) return 0.00m;
            int eligibleBlocks = user.VerifiedViewsCount / ViewBlockSize;
            return eligibleBlocks * KesPerViewBlock;
        }
    }
}
