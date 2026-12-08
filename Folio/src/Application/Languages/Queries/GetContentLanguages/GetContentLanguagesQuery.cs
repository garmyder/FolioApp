// src/Application/Languages/Queries/GetContentLanguages/GetContentLanguagesQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Languages.Queries.GetContentLanguages;

/// <summary>Returns all content languages present in the library (i.e. languages
/// that have at least one book). Used to populate language dropdowns in the UI.</summary>
public sealed record GetContentLanguagesQuery : IRequest<IReadOnlyList<LanguageDto>>;
