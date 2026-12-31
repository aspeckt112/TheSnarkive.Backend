using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using TheSnarkive.Backend.Database.Entities;

namespace TheSnarkive.Backend.Database.Configurations;

internal sealed class RawEpisodeConfiguration : IEntityTypeConfiguration<RawEpisode>
{
    public void Configure(EntityTypeBuilder<RawEpisode> builder)
    {
        _ = builder.ToTable("raw_episodes", "public");
        _ = builder.HasKey(episode => episode.Id).HasName("pk_raw_episodes");
        _ = builder.HasIndex(episode => episode.FeedGuid).IsUnique().HasDatabaseName("ux_raw_episodes_feed_guid");
        _ = builder.Property(episode => episode.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        _ = builder.Property(episode => episode.FeedGuid).HasColumnName("feed_guid");
        _ = builder.Property(episode => episode.Title).HasColumnName("title");
        _ = builder.Property(episode => episode.Description).HasColumnName("description");
        _ = builder.Property(episode => episode.PublishedAt).HasColumnName("published_at");
        _ = builder.Property(episode => episode.EpisodeUrl).HasColumnName("episode_url");
        _ = builder.Property(episode => episode.EnclosureUrl).HasColumnName("enclosure_url");
        _ = builder.Property(episode => episode.MediaType).HasColumnName("media_type");
        _ = builder.Property(episode => episode.LengthBytes).HasColumnName("length_bytes");
        _ = builder.Property(episode => episode.DurationSeconds).HasColumnName("duration_seconds");
        _ = builder.Property(episode => episode.ArtworkUrl).HasColumnName("artwork_url");
        _ = builder.Property(episode => episode.EpisodeNumber).HasColumnName("episode_number");
        _ = builder.Property(episode => episode.EpisodeType).HasColumnName("episode_type");
    }
}