// Folio.Plugins.Opds/Client/OpdsException.cs

namespace Folio.Plugins.Opds.Client;

/// <summary>A failure to talk to an OPDS catalog; the message is written for the user.</summary>
public sealed class OpdsException(string message, Exception? innerException = null)
    : Exception(message, innerException);
