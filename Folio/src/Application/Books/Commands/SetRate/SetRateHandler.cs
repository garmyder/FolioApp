// src/Application/Books/Commands/SetRate/SetRateHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Commands.SetRate;

internal sealed class SetRateHandler(IUnitOfWork uow) : IRequestHandler<SetRateCommand, int> {
    public async Task<int> Handle(SetRateCommand request, CancellationToken ct) {
        if (request.BookIds.Count == 0)
            return 0;

        var books = await uow.Books.GetByIdsAsync(request.BookIds, ct);

        foreach (var book in books)
            book.SetRate(request.Rate);

        return await uow.SaveChangesAsync(ct);
    }
}
