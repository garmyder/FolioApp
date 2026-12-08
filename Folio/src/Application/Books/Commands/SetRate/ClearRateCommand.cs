using MediatR;

namespace Folio.Application.Books.Commands.SetRate;

public sealed record ClearRateCommand(long BookId) : IRequest;
