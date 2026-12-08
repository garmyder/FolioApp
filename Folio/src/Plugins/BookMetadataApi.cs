// src/Plugins/BookMetadataApi.cs

using Folio.Application.Authors.Commands.DeleteAuthor;
using Folio.Application.Authors.Commands.RenameAuthor;
using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using Folio.PluginApi;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Plugins;

public sealed class BookMetadataApi(IServiceScopeFactory scopeFactory) : IBookMetadataApi {
    public async Task<BookTitleMetadataDto> GetTitleMetadataAsync(long bookId, CancellationToken ct = default) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<IBookFileMetadataService>();
        return await service.GetTitleMetadataAsync(bookId, ct);
    }

    public async Task<OperationResult> UpdateTitleMetadataAsync(
        long bookId, BookTitleMetadataDto metadata, CancellationToken ct = default) {
        try {
            await using var scope = scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IBookFileMetadataService>();
            await service.UpdateTitleMetadataAsync(bookId, metadata, ct);
            return OperationResult.Ok();
        } catch (Exception ex) {
            return OperationResult.Fail(ex.Message);
        }
    }

    public async Task<BatchOperationResult> UpdateTitleMetadataBatchAsync(
        IReadOnlyDictionary<long, BookTitleMetadataDto> updates, CancellationToken ct = default) {
        var results = new Dictionary<long, OperationResult>();
        foreach (var (bookId, dto) in updates)
            results[bookId] = await UpdateTitleMetadataAsync(bookId, dto, ct);

        return new BatchOperationResult(results);
    }

    public async Task<OperationResult> RenameAuthorAsync(
        long authorId, string firstName, string lastName, string? middleName, CancellationToken ct = default) {
        try {
            await using var scope = scopeFactory.CreateAsyncScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var result = await mediator.Send(
                new RenameAuthorCommand(authorId, firstName, lastName, middleName), ct);

            return result.FileSyncFailedCount > 0
                ? OperationResult.Fail(
                    $"Renamed, but {result.FileSyncFailedCount} of {result.TotalBookCount} file(s) could not be updated. See log.")
                : OperationResult.Ok();
        } catch (Exception ex) {
            return OperationResult.Fail(ex.Message);
        }
    }

    public async Task<OperationResult> DeleteAuthorAsync(long authorId, CancellationToken ct = default) {
        try {
            await using var scope = scopeFactory.CreateAsyncScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var result = await mediator.Send(new DeleteAuthorsCommand([authorId]), ct);

            return result.DeletedAuthorIds.Count > 0
                ? OperationResult.Ok()
                : OperationResult.Fail($"Author {authorId} not found.");
        } catch (Exception ex) {
            return OperationResult.Fail(ex.Message);
        }
    }

    public async Task<OperationResult> UpdateCoverAsync(
        long bookId, byte[] imageBytes, string mimeType, CancellationToken ct = default) {
        try {
            await using var scope = scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IBookFileMetadataService>();
            await service.UpdateCoverAsync(bookId, imageBytes, mimeType, ct);
            return OperationResult.Ok();
        } catch (Exception ex) {
            return OperationResult.Fail(ex.Message);
        }
    }
}
