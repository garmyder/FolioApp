// src/Core/Interfaces/ScannedFile.cs

using Folio.Core.Domain;

namespace Folio.Core.Interfaces;

public sealed record ScannedFile(
    string FilePath,
    string FileHash,
    long FileSize,
    BookMetadata? Metadata,
    string? Error);
