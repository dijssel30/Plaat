using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Plaat.Db.Models;

namespace Plaat.Db.Configurations;

public sealed class CorruptFileConfiguration : IEntityTypeConfiguration<CorruptFile>
{
    public void Configure(EntityTypeBuilder<CorruptFile> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .ValueGeneratedOnAdd();

        builder.Property(t => t.Path)
            .HasMaxLength(512);

        builder.HasIndex(t => t.Path)
            .IsUnique();
    }
}
