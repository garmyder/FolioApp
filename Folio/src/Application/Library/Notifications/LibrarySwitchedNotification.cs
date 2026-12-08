// src/Application/Library/Notifications/LibrarySwitchedNotification.cs

using MediatR;

namespace Folio.Application.Library.Notifications;

/// <summary>
/// Published after a hot-swap library switch completes successfully, so already-open
/// ViewModels (authors list, Books/Collections tabs) know to reload their data from the new library.
/// </summary>
public sealed record LibrarySwitchedNotification(string DbFilePath) : INotification;
