using System.Text.Json;

namespace Codemetr.CSharp.Cover.Tool;

internal static class ReportOutput
{
    internal static string? Resolve(CliOptions options)
    {
        if (options.Output is null) return null;

        var request = options.Request;
        var root = Path.GetFullPath(request.Root);
        var output = ResolveLinks(Path.GetFullPath(options.Output, root));
        string[] policyFiles = [
            Path.Combine(root, CoverConfig.FileName), Path.Combine(root, CoverBaseline.FileName),
            request.ResolveConfig(root), request.ResolveBaseline(root),
        ];
        var comparer = new PathMapper(root).Comparer;
        if (policyFiles.Distinct(comparer).Any(path => comparer.Equals(ResolveLinks(path), output)))
            throw new CoverInputException(InputErrorCodes.Usage,
                "--output must use a different file from the coverage rules and baseline.",
                "Choose a report path such as TestResults/cover-report.json.");
        return output;
    }

    private static string ResolveLinks(string path, int remainingLinks = 40)
    {
        var parent = Path.GetDirectoryName(path);
        if (parent is null) return path;

        var entryPath = Path.Combine(ResolveLinks(parent, remainingLinks), Path.GetFileName(path));
        FileSystemInfo entry = Directory.Exists(entryPath) ? new DirectoryInfo(entryPath) : new FileInfo(entryPath);
        if (entry.LinkTarget is null) return entryPath;
        if (remainingLinks == 0) throw new IOException("Too many symbolic links in a report or policy path.");
        return ResolveLinks(entry.ResolveLinkTarget(returnFinalTarget: false)!.FullName, remainingLinks - 1);
    }

    internal static async Task WriteAsync(string path, CoverReport report, JsonSerializerOptions options)
    {
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, Path.GetRandomFileName());
        var stream = File.Open(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            await using (stream)
            {
                await JsonSerializer.SerializeAsync(stream, report, options);
                await stream.WriteAsync("\n"u8.ToArray());
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
