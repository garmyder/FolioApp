// Folio.Core/Domain/ILibraryItem.cs

namespace Folio.Core.Domain;

public interface ILibraryItem {
    string Name { get; }
    LibraryItemType Type { get; }
}
