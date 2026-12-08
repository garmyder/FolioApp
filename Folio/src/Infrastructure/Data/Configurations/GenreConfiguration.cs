// Folio.Infrastructure/Data/Configurations/GenreConfiguration.cs

using Folio.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Folio.Infrastructure.Data.Configurations;

internal sealed class GenreConfiguration : IEntityTypeConfiguration<Genre> {
    public void Configure(EntityTypeBuilder<Genre> b) {
        b.ToTable("Genres");

        b.HasKey(x => x.GenreId);

        b.Property(x => x.Code)
            .IsRequired()
            .HasMaxLength(100);

        b.Property(x => x.Status).IsRequired();

        b.HasIndex(x => x.Code).IsUnique();

        b.HasOne(x => x.Parent)
            .WithMany(x => x.SubGenres)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Translations)
            .WithOne(x => x.Genre)
            .HasForeignKey(x => x.GenreId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.Aliases)
            .WithOne(x => x.Genre)
            .HasForeignKey(x => x.GenreId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
