// src/Plugins/LibraryChangedMessage.cs

namespace Folio.Plugins;

/// <summary>
/// Sent through the messenger when a plugin operation changed library data behind the UI's back
/// (e.g. File Organizer deleting books), so the open views know they must reload.
/// </summary>
public sealed record LibraryChangedMessage;
