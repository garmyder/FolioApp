// src/Application/Books/Commands/SetRate/SetRateCommand.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Books.Commands.SetRate;

/// <summary>Sets a rating (1–5) for one or more books.</summary>
public sealed record SetRateCommand(IReadOnlyList<long> BookIds, BookRating Rate) : IRequest<int>;
