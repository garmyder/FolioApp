// Folio.Plugins.MetadataEditor/CoverPreviewVm.cs

using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.PluginApi;

namespace Folio.Plugins.MetadataEditor;

/// <summary>
/// Shows a preview of a newly selected cover image and writes it to the book's FB2 file
/// on confirmation. Single-book only — a cover is a per-book identity, not a shared field.
/// </summary>
public sealed partial class CoverPreviewVm : ObservableObject {
    private readonly IPluginHostContext _host;
    private readonly long _bookId;
    private readonly string _mimeType;

    public byte[] ImageBytes { get; }

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private bool _isBusy;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public bool Confirmed { get; private set; }
    public event Action? CloseRequested;

    public CoverPreviewVm(IPluginHostContext host, long bookId, byte[] imageBytes, string mimeType) {
        _host = host;
        _bookId = bookId;
        ImageBytes = imageBytes;
        _mimeType = mimeType;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync(CancellationToken ct = default) {
        IsBusy = true;
        ErrorMessage = null;
        try {
            var result = await _host.Metadata.UpdateCoverAsync(_bookId, ImageBytes, _mimeType, ct);
            if (!result.Success) {
                ErrorMessage = result.Error;
                return;
            }

            Confirmed = true;
            CloseRequested?.Invoke();
        } catch (Exception ex) {
            ErrorMessage = ex.Message;
        } finally {
            IsBusy = false;
        }
    }

    private bool CanSave() => !IsBusy;

    [RelayCommand]
    private void Cancel() {
        Confirmed = false;
        CloseRequested?.Invoke();
    }
}
