namespace TicketSystem.Shared.Infrastructure.Configuration;

/// <summary>
/// Reads the <c>.env</c> file at the root of the repository: the one file that holds every local secret, for Docker
/// Compose and for the API alike (B11). Syntax: one <c>KEY=VALUE</c> per line; blank lines and lines starting with
/// <c>#</c> are skipped; one pair of matching quotes around the value is removed. No variable expansion and no
/// multi-line values: what is written is what is read.
/// </summary>
public static class DotEnvFile
{
    /// <summary>Name of the file.</summary>
    public const string FileName = ".env";

    /// <summary>
    /// Walks up from <paramref name="startDirectory"/> to the root of the drive and returns the first <c>.env</c>
    /// found, or <c>null</c>. Walking up lets the API (content root <c>backend/src/Host/TicketSystem.Api</c>) and the
    /// tests (<c>bin/Debug/net10.0</c>) find the same file at the root of the repository.
    /// </summary>
    public static string? Find(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, FileName);
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    /// <summary>
    /// The pairs of the file, keys as written. A line without <c>=</c> or with an empty key is skipped. When a key
    /// appears twice, the last one wins, as in Docker Compose.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Read(string path)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var separator = line.IndexOf('=', StringComparison.Ordinal);
            if (separator <= 0)
            {
                continue;
            }

            var key = line[..separator].Trim();
            var value = Unquote(line[(separator + 1)..].Trim());
            values[key] = value;
        }

        return values;
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2
            && (value[0] == '"' || value[0] == '\'')
            && value[^1] == value[0])
        {
            return value[1..^1];
        }

        return value;
    }
}
