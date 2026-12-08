// src/Application/Authors/Queries/GetAllAuthors/GetAllAuthorsQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Authors.Queries.GetAllAuthors;

public sealed record GetAllAuthorsQuery : IRequest<IReadOnlyList<AuthorDto>>;
