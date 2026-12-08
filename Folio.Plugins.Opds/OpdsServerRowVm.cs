// Folio.Plugins.Opds/OpdsServerRowVm.cs

using CommunityToolkit.Mvvm.ComponentModel;

namespace Folio.Plugins.Opds;

/// <summary>Editable table row for one OPDS catalog.</summary>
public sealed partial class OpdsServerRowVm : ObservableObject {
    private readonly string _id;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Status))] private bool _enabled;
    [ObservableProperty] private string _name;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Status))] private string _url;
    [ObservableProperty] private string _username;

    /// <summary>Plain password, kept in memory only while the window is open; encrypted on save.</summary>
    [ObservableProperty] private string _password;

    /// <summary>UI-only state: whether the credentials panel under the row is open (not persisted).</summary>
    [ObservableProperty] private bool _isExpanded;

    public OpdsServerRowVm(OpdsServer server) {
        _id = server.Id;
        _enabled = server.Enabled;
        _name = server.Name;
        _url = server.Url;
        _username = server.Username;
        _password = CredentialProtector.Unprotect(server.ProtectedPassword);
    }

    /// <summary>Off, Bad URL (not an absolute http/https address) or Ready.</summary>
    public string Status => !Enabled ? "Off" : IsValidUrl ? "Ready" : "Bad URL";

    private bool IsValidUrl => OpdsServer.IsValidUrl(Url);

    /// <summary>Projects the row back to the persisted model, encrypting the password.</summary>
    public OpdsServer ToServer() => new() {
        Id = _id,
        Name = Name.Trim(),
        Url = Url.Trim(),
        Enabled = Enabled,
        Username = Username.Trim(),
        ProtectedPassword = CredentialProtector.Protect(Password)
    };
}
