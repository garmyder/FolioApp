// Folio.Formats.Fb2/RelaxedXmlNamespaceManager.cs

using System.Xml;

namespace Folio.Formats.Fb2;

/// <summary>
/// Resolves any undeclared prefix to the XLink namespace, so that files using "l:href" without
/// declaring "xmlns:l" still parse.
/// </summary>
internal sealed class RelaxedXmlNamespaceManager(XmlNameTable nameTable) : XmlNamespaceManager(nameTable) {
    private const string XLinkNamespace = "http://www.w3.org/1999/xlink";

    public override string? LookupNamespace(string prefix) {
        var ns = base.LookupNamespace(prefix);
        return string.IsNullOrEmpty(ns) ? XLinkNamespace : ns;
    }
}
