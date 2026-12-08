// Folio.Infrastructure/Data/Configurations/GenreAliasConfiguration.cs

using Folio.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Folio.Infrastructure.Data.Configurations;

internal sealed class GenreAliasConfiguration : IEntityTypeConfiguration<GenreAlias> {
    public void Configure(EntityTypeBuilder<GenreAlias> b) {
        b.ToTable("GenreAliases");

        b.HasKey(x => x.AliasCode);

        b.Property(x => x.AliasCode)
            .IsRequired()
            .HasMaxLength(100);

        b.HasOne(x => x.Genre)
            .WithMany(g => g.Aliases)
            .HasForeignKey(x => x.GenreId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
