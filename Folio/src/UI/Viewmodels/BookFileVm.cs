// src/UI/ViewModels/BookFileVm.cs

using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.Input;

namespace Folio.UI.ViewModels;

/// <summary>
/// Physical file of a book (plain ebook or archive) as shown in the details panel.
/// </summary>
/// <param name="path">Absolute path to the file on disk, without an archive entry part.</param>
public sealed partial class BookFileVm(string path) {
    /// <summary>Normalized full path; Explorer's /select switch requires backslashes.</summary>
    public string FullPath { get; } = Path.GetFullPath(path);

    // Read on first access only, so loading the book list causes no disk IO.
    private readonly Lazy<string> _sizeText = new(() => FormatSize(path));

    /// <summary>File size in kilobytes, or a marker when the file is missing.</summary>
    public string SizeText => _sizeText.Value;

    /// <summary>
    /// Opens Explorer with the file selected; falls back to its folder if the file is missing.
    /// </summary>
    [RelayCommand]
    private void ShowInExplorer() {
        var arguments = File.Exists(FullPath)
            ? $"/select,\"{FullPath}\""
            : Path.GetDirectoryName(FullPath) is { } folder && Directory.Exists(folder)
                ? $"\"{folder}\""
                : null;

        if (arguments is not null)
            Process.Start("explorer.exe", arguments)?.Dispose();
    }

    /// <summary>Formats the size of the file, rounding up to whole kilobytes.</summary>
    private static string FormatSize(string filePath) {
        var file = new FileInfo(filePath);
        return file.Exists ? $"{Math.Ceiling(file.Length / 1024d):0} Kb" : "file not found";
    }
}
