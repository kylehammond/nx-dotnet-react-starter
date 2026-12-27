using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Connectors.Postgres.Users;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.HasKey(u => u.Id);
        b.Property(u => u.GitHubId).HasColumnName("github_id");
        b.HasIndex(u => u.GitHubId).IsUnique();
        b.Property(u => u.Login).HasMaxLength(100).IsRequired();
    }
}
