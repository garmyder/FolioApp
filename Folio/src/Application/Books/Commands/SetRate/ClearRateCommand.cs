// src/Application/Books/Commands/SetRate/ClearRateCommand.cs

using MediatR;

namespace Folio.Application.Books.Commands.SetRate;

/// <summary>Clears the rating for one or more books.</summary>
public sealed record ClearRateCommand(IReadOnlyList<long> BookIds) : IRequest<int>;
