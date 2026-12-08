// src/UI/About/RuntimeInfoSection.cs

using System.Runtime.InteropServices;

namespace Folio.UI.About;

/// <summary>Runtime environment details. WPF ships inside .NET, so the runtime version is the WPF version.</summary>
public sealed class RuntimeInfoSection : IAboutSection {
    public string Title => "Environment";

    public ValueTask<IReadOnlyList<AboutEntry>> GetEntriesAsync(CancellationToken ct = default) =>
        ValueTask.FromResult<IReadOnlyList<AboutEntry>>([
            new("Runtime", $"{RuntimeInformation.FrameworkDescription} (WPF)"),
            new("OS", RuntimeInformation.OSDescription),
            new("Architecture", RuntimeInformation.ProcessArchitecture.ToString())
        ]);
}
