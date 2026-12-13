using System;
using System.Collections.Generic;

namespace Zenova.Core.Models
{
    public sealed class SongTrack
    {
        public string SongId { get; init; } = Guid.NewGuid().ToString("N");
        public string Title { get; init; } = string.Empty;
        public string Artist { get; init; } = string.Empty;
        public string AudioStreamUrl { get; init; } = string.Empty;
        public int DurationSeconds { get; init; }
    }

    public sealed class DashboardPreviewItem
    {
        public string PostId { get; init; } = string.Empty;
        public string AuthorId { get; init; } = string.Empty;
        public string Caption { get; init; } = string.Empty;
        public string? MediaUrl { get; init; }
        public string? ThumbnailPreviewUrl { get; init; } // Fast dashboard preview for photos & videos
        public bool IsVideo { get; init; }
        public MediaFilterType AppliedFilter { get; init; }
        public SongTrack? AttachedSong { get; init; }
        public int ViewerCount { get; init; }
        public int LikeCount { get; init; }
        public int ShareCount { get; init; }
        public DateTime CreatedAtUtc { get; init; }
    }

    public sealed class ContentReport
    {
        public string ReportId { get; init; } = Guid.NewGuid().ToString("N");
        public string PostId { get; init; } = string.Empty;
        public string ReporterUserId { get; init; } = string.Empty;
        public string GuidelineCategory { get; init; } = string.Empty;
        public string Details { get; init; } = string.Empty;
        public DateTime ReportedAtUtc { get; init; } = DateTime.UtcNow;
    }
}
