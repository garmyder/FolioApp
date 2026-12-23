// src/Core/Interfaces/IImportReport.cs

namespace Folio.Core.Interfaces;

public sealed record IImportReport(
    int Added,
    int Updated,
    int Skipped,
    int Removed,
    int Failed,
    IReadOnlyList<string> Errors);
