// src/Application/Books/Queries/GetBookCount/GetBookCountQuery.cs

using MediatR;

namespace Folio.Application.Books.Queries.GetBookCount;

public sealed record GetBookCountQuery : IRequest<int>;
