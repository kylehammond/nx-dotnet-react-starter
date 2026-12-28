using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Connectors.Postgres.Places;

public sealed class SavedPlaceConfiguration : IEntityTypeConfiguration<SavedPlace>
{
    public const int MaxText = 200;

    public void Configure(EntityTypeBuilder<SavedPlace> b)
    {
        b.ToTable("saved_places");
        b.HasKey(p => p.Id);
        b.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Property(p => p.Name).HasMaxLength(MaxText);
        b.Property(p => p.Region).HasMaxLength(MaxText);
        b.Property(p => p.Country).HasMaxLength(MaxText);
        b.HasIndex(p => new { p.UserId, p.Latitude, p.Longitude }).IsUnique();
    }
}
