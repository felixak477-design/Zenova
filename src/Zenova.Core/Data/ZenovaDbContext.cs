using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Zenova.Core.Models;

namespace Zenova.Core.Data
{
    public sealed class ZenovaDbContext : DbContext
    {
        public ZenovaDbContext(DbContextOptions<ZenovaDbContext> options) : base(options)
        {
        }

        public DbSet<UserProfile> Users => Set<UserProfile>();
        public DbSet<PostItem> Posts => Set<PostItem>();
        public DbSet<DailyThought> DailyThoughts => Set<DailyThought>();
        public DbSet<SongTrack> Songs => Set<SongTrack>();
        public DbSet<ContentReport> Reports => Set<ContentReport>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
        public DbSet<GroupSpace> Groups => Set<GroupSpace>();
        public DbSet<CallSession> Calls => Set<CallSession>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var stringSetConverter = new ValueConverter<HashSet<string>, string>(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrWhiteSpace(v)
                    ? new HashSet<string>()
                    : JsonSerializer.Deserialize<HashSet<string>>(v, (JsonSerializerOptions?)null) ?? new HashSet<string>());

            var stringSetComparer = new ValueComparer<HashSet<string>>(
                (c1, c2) => c1 != null && c2 != null && c1.SetEquals(c2),
                c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                c => new HashSet<string>(c));

            var stringListConverter = new ValueConverter<List<string>, string>(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => string.IsNullOrWhiteSpace(v)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>());

            var stringListComparer = new ValueComparer<List<string>>(
                (c1, c2) => c1 != null && c2 != null && c1.SequenceEqual(c2),
                c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                c => new List<string>(c));

            modelBuilder.Entity<UserProfile>(entity =>
            {
                entity.HasKey(u => u.UserId);
                entity.HasIndex(u => u.Email).IsUnique();
                entity.Property(u => u.FriendIds).HasConversion(stringSetConverter, stringSetComparer);
                entity.Property(u => u.FollowerIds).HasConversion(stringSetConverter, stringSetComparer);
            });

            modelBuilder.Entity<PostItem>(entity =>
            {
                entity.HasKey(p => p.PostId);
                entity.Property(p => p.ExcludedOrHiddenUserIds).HasConversion(stringSetConverter, stringSetComparer);
                entity.Property(p => p.ViewerIds).HasConversion(stringSetConverter, stringSetComparer);
                entity.Property(p => p.LikedByUserIds).HasConversion(stringSetConverter, stringSetComparer);
                entity.Property(p => p.ReportReasons).HasConversion(stringListConverter, stringListComparer);
            });

            modelBuilder.Entity<DailyThought>(entity =>
            {
                entity.HasKey(t => t.ThoughtId);
                entity.Property(t => t.ViewerIds).HasConversion(stringSetConverter, stringSetComparer);
            });

            modelBuilder.Entity<SongTrack>().HasKey(s => s.SongId);
            modelBuilder.Entity<ContentReport>().HasKey(r => r.ReportId);
            modelBuilder.Entity<ChatMessage>().HasKey(m => m.MessageId);

            modelBuilder.Entity<GroupSpace>(entity =>
            {
                entity.HasKey(g => g.GroupId);
                entity.Property(g => g.MemberIds).HasConversion(stringSetConverter, stringSetComparer);
            });

            modelBuilder.Entity<CallSession>().HasKey(c => c.CallId);
        }
    }
}
