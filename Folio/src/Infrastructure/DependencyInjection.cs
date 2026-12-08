// src/Infrastructure/DependencyInjection.cs

using Folio.Core.Interfaces;
using Folio.Infrastructure.Data;
using Folio.Infrastructure.Scanning;
using Folio.Infrastructure.Scanning.Parsers;
using Folio.Infrastructure.Scanning.Writers;
using Folio.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Infrastructure;

public static class DependencyInjection {
    /// <summary>
    /// Registers the infrastructure services.
    /// </summary>
    /// <param name="services"> Service collection</param>
    /// <param name="libraryContext">
    /// Already constructed with the startup library path — see <see cref="ICurrentLibraryContext"/>.
    /// Registered as the singleton read by the scoped DbContext options callback below,
    /// so every new <see cref="IServiceScopeFactory"/> scope picks up the current connection
    /// without requiring the container to be rebuilt.
    /// </param>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, ICurrentLibraryContext libraryContext) {
        services.AddSingleton(libraryContext);

        services.AddDbContext<LibraryDbContext>((sp, opt) =>
            opt.UseSqlite(sp.GetRequiredService<ICurrentLibraryContext>().ConnectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Scanning
        services.AddSingleton<IFileHasher, FileHasher>();
        services.AddSingleton<IMetadataParser, RegistryMetadataParser>();
        services.AddTransient<IBookScanner, BookScanner>();
        services.AddScoped<IImportService, ImportService>();
        services.AddSingleton<IEncodingDetector, EncodingDetector>();
        services.AddTransient<IArchiveScanner, ZipArchiveScanner>();

        services.AddSingleton<IAppLanguageService, AppLanguageService>();

        // Writers
        services.AddTransient<IBookFileService, BookFileService>();
        services.AddSingleton<Fb2TitleInfoWriter>();
        services.AddSingleton<BookFileWriter>();
        services.AddScoped<IBookFileMetadataService, BookFileMetadataService>();
        services.AddScoped<Fb2CoverWriter>();

        return services;
    }
}
