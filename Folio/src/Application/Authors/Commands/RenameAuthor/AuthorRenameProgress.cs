// src/Application/Authors/Commands/RenameAuthor/AuthorRenameProgress.cs

namespace Folio.Application.Authors.Commands.RenameAuthor;

/// <summary>Progress snapshot reported while renaming an author's book files.</summary>
public readonly record struct AuthorRenameProgress(int Processed, int Total);
