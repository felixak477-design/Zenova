using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Zenova.Core.Models;

namespace Zenova.Core.Data
{
    public sealed class ZenovaPersistenceService
    {
        private readonly IDbContextFactory<ZenovaDbContext> _dbFactory;

        public ZenovaPersistenceService(IDbContextFactory<ZenovaDbContext> dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task InitializeDatabaseAsync()
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            await db.Database.EnsureCreatedAsync();

            if (!await db.Songs.AnyAsync())
            {
                db.Songs.AddRange(
                    new SongTrack { Title = "Nairobi Sunset", Artist = "Zenova Studio", AudioStreamUrl = "https://cdn.zenova.app/audio/nairobi-sunset.mp3", DurationSeconds = 30 },
                    new SongTrack { Title = "Midnight Study", Artist = "LoFi Waves", AudioStreamUrl = "https://cdn.zenova.app/audio/midnight-study.mp3", DurationSeconds = 45 },
                    new SongTrack { Title = "Campus Vibes", Artist = "Amapiano Pulse", AudioStreamUrl = "https://cdn.zenova.app/audio/campus-vibes.mp3", DurationSeconds = 30 }
                );
                await db.SaveChangesAsync();
            }
        }

        public async Task UpsertUserAsync(UserProfile user)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var existing = await db.Users.FirstOrDefaultAsync(u => u.UserId == user.UserId);
            if (existing == null)
            {
                db.Users.Add(user);
            }
            else
            {
                db.Entry(existing).CurrentValues.SetValues(user);
            }
            await db.SaveChangesAsync();
        }

        public async Task SavePostAsync(PostItem post)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            var existing = await db.Posts.FirstOrDefaultAsync(p => p.PostId == post.PostId);
            if (existing == null)
            {
                db.Posts.Add(post);
            }
            else
            {
                db.Entry(existing).CurrentValues.SetValues(post);
            }
            await db.SaveChangesAsync();
        }

        public async Task SaveThoughtAsync(DailyThought thought)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            db.DailyThoughts.Add(thought);
            await db.SaveChangesAsync();
        }

        public async Task SaveMessageAsync(ChatMessage message)
        {
            await using var db = await _dbFactory.CreateDbContextAsync();
            db.ChatMessages.Add(message);
            await db.SaveChangesAsync();
        }
    }
}
