// src/Application/Books/Commands/SetRate/ClearRateHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Commands.SetRate;

internal sealed class ClearRateHandler(IUnitOfWork uow)
    : IRequestHandler<ClearRateCommand, int> {
    public async Task<int> Handle(ClearRateCommand request, CancellationToken ct) {
        if (request.BookIds.Count == 0)
            return 0;

        var books = await uow.Books.GetByIdsAsync(request.BookIds, ct);

        foreach (var book in books)
            book.ClearRate();

        return await uow.SaveChangesAsync(ct);
    }
}
