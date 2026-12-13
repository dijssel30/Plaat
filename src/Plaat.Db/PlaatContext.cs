using Microsoft.EntityFrameworkCore;
using Plaat.Db.Models;

namespace Plaat.Db;

public class PlaatContext(DbContextOptions<PlaatContext> options) : DbContext(options)
{
    public DbSet<Track> Tracks => Set<Track>();
    public DbSet<Artist> Artists => Set<Artist>();
    public DbSet<Album> Albums => Set<Album>();
    public DbSet<CoverArt> CoverArts => Set<CoverArt>();
    public DbSet<Playlist> Playlists => Set<Playlist>();
    public DbSet<SmartPlaylist> SmartPlaylists => Set<SmartPlaylist>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<TrackLocation> TrackLocations => Set<TrackLocation>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ConvertQueueItem> ConvertQueueItems => Set<ConvertQueueItem>();
    public DbSet<Play> Plays => Set<Play>();
    public DbSet<MonitoredFolder> MonitoredFolders => Set<MonitoredFolder>();
    public DbSet<LogEntry> LogEntries => Set<LogEntry>();
    public DbSet<CorruptFile> CorruptFiles => Set<CorruptFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlaatContext).Assembly);
    }
}
