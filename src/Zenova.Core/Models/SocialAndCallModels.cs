using System;
using System.Collections.Generic;

namespace Zenova.Core.Models
{
    public enum CallMediaType
    {
        Voice,
        Video
    }

    public enum CallState
    {
        Ringing,
        Connected,
        Declined,
        Ended
    }

    public sealed class GroupSpace
    {
        public string GroupId { get; init; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = string.Empty;
        public string OwnerId { get; init; } = string.Empty;
        public HashSet<string> MemberIds { get; } = new();
        public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
    }

    public sealed class CallSession
    {
        public string CallId { get; init; } = Guid.NewGuid().ToString("N");
        public string CallerId { get; init; } = string.Empty;
        public string CalleeId { get; init; } = string.Empty;
        public CallMediaType MediaType { get; init; }
        public CallState State { get; set; } = CallState.Ringing;
        public DateTime StartedAtUtc { get; init; } = DateTime.UtcNow;
        public DateTime? ConnectedAtUtc { get; set; }
        public DateTime? EndedAtUtc { get; set; }
    }

    public sealed class MonetizationReport
    {
        public string UserId { get; init; } = string.Empty;
        public int FollowerCount { get; init; }
        public int MinimumFollowersRequired { get; init; }
        public bool IsEligible { get; init; }
        public int VerifiedViews { get; init; }
        public int ViewsPerBlock { get; init; }
        public decimal KesPerBlock { get; init; }
        public decimal TotalEarnedKes { get; init; }
        public int ViewsUntilNextBlock { get; init; }
    }
}
