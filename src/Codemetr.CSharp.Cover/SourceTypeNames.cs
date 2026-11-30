using System.Text;

namespace Codemetr.CSharp.Cover;

/// <summary>Normalizes source type names for configuration and CLI selection.</summary>
internal static class SourceTypeNames
{
    internal static string StripGenerics(string name)
    {
        var result = new StringBuilder(name.Length);
        var depth = 0;
        foreach (var character in name)
        {
            if (character == '<') depth++;
            else if (character == '>') depth--;
            else if (depth == 0) result.Append(character);
        }
        return result.ToString();
    }
}
