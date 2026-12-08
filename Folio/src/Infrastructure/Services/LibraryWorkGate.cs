// src/Infrastructure/Services/LibraryWorkGate.cs

using Folio.Core.Interfaces;

namespace Folio.Infrastructure.Services;

/// <summary>Default <see cref="ILibraryWorkGate"/>: a single-slot semaphore with idempotent release.</summary>
internal sealed class LibraryWorkGate : ILibraryWorkGate {
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    /// <inheritdoc />
    public async Task<IDisposable> EnterAsync(CancellationToken ct = default) {
        await _semaphore.WaitAsync(ct);
        return new Lease(_semaphore);
    }

    /// <inheritdoc />
    public IDisposable? TryEnter() =>
        _semaphore.Wait(0) ? new Lease(_semaphore) : null;

    private sealed class Lease(SemaphoreSlim semaphore) : IDisposable {
        private int _released;

        public void Dispose() {
            if (Interlocked.Exchange(ref _released, 1) == 0)
                semaphore.Release();
        }
    }
}
