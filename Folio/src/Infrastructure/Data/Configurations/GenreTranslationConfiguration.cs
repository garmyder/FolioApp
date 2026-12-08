// Folio.Infrastructure/Data/Configurations/GenreTranslationConfiguration.cs

using Folio.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Folio.Infrastructure.Data.Configurations;

internal sealed class GenreTranslationConfiguration : IEntityTypeConfiguration<GenreTranslation> {
    public void Configure(EntityTypeBuilder<GenreTranslation> b) {
        b.ToTable("GenreTranslations");

        b.HasKey(x => new { x.GenreId, x.LanguageCode });

        b.Property(x => x.LanguageCode)
            .IsRequired()
            .HasMaxLength(5);

        b.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(100);

        b.HasOne(x => x.Genre)
            .WithMany(g => g.Translations)
            .HasForeignKey(x => x.GenreId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.LanguageCode);
    }
}
