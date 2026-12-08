// src/Application/Authors/Queries/GetAllAuthors/GetAllAuthorsHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Authors.Queries.GetAllAuthors;

internal sealed class GetAllAuthorsHandler(IUnitOfWork uow)
    : IRequestHandler<GetAllAuthorsQuery, IReadOnlyList<AuthorDto>> {
    public async Task<IReadOnlyList<AuthorDto>> Handle(GetAllAuthorsQuery request, CancellationToken ct) {
        var authors = await uow.Authors.GetAllWithBookCountAsync(ct);

        return authors
            .Select(a => new AuthorDto( a.AuthorId, a.FirstName, a.LastName, a.MiddleName, a.BookCount, a.Rating))
            .ToList();
    }
}
