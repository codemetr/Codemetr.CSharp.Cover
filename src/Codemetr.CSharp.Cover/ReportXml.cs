using System.Xml;
using System.Xml.Linq;

namespace Codemetr.CSharp.Cover;

/// <summary>Loads XML evidence without resolving external resources or processing a DTD.</summary>
internal static class ReportXml
{
    internal static XDocument Read(string path, string description)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            return XDocument.Load(reader);
        }
        catch (XmlException error)
        {
            throw new InvalidDataException($"{description} is not valid XML: {path}: {error.Message}");
        }
    }
}
