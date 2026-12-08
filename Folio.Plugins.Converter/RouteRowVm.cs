// Folio.Plugins.Converter/RouteRowVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts;
using Folio.Plugins.Converter.Profiles;

namespace Folio.Plugins.Converter;

/// <summary>Editable view of a single converter route (only the arguments can change).</summary>
public sealed partial class RouteRowVm(ProfileRoute route, bool isArgsReadOnly) : ObservableObject {
    [ObservableProperty] private string _args = route.Args;

    public BookFormat From => route.From;
    public BookFormat To => route.To;
    public bool IsArgsReadOnly { get; } = isArgsReadOnly;

    public ProfileRoute ToRoute() => route with { Args = Args };
}
