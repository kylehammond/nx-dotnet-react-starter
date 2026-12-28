using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Connectors.Postgres.Items;

public sealed class WantedItemConfiguration : IEntityTypeConfiguration<WantedItem>
{
    /// <summary>Links to shops can be long.</summary>
    public const int MaxText = 2000;
    public const int MaxNote = 1000;
    public const int PricePrecision = 10;
    public const int PriceScale = 2;

    public void Configure(EntityTypeBuilder<WantedItem> b)
    {
        b.ToTable("wanted_items");
        b.HasKey(i => i.Id);
        b.HasOne(i => i.User).WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Property(i => i.Text).HasMaxLength(MaxText);
        b.Property(i => i.Note).HasMaxLength(MaxNote);
        b.Property(i => i.TargetPrice).HasPrecision(PricePrecision, PriceScale);
    }
}
