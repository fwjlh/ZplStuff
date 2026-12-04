namespace ZplStuff.Web.Templates;

internal static class TemplateStorageSafety
{
    public static void ValidateDefinition(TemplateDefinition definition, string expectedId, int? expectedVersion)
    {
        if (!string.Equals(definition.Id, expectedId, StringComparison.Ordinal)
            || !Guid.TryParseExact(definition.Id, "N", out _)
            || definition.Version is < 1 or > 100
            || expectedVersion is not null && definition.Version != expectedVersion
            || definition.UpdatedUtc == default)
            throw new InvalidDataException("The saved template metadata does not match its storage path.");

        try
        {
            TemplateDefinitionStore.ValidateRequest(new TemplateSaveRequest(
                definition.Id, definition.Name, definition.Zpl, definition.WidthInches,
                definition.HeightInches, definition.Dpi, definition.SampleData));
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException("The saved template contains invalid or unsafe data.", exception);
        }
    }

    public static void EnsureNoReparsePoints(string trustedRoot, string targetPath)
    {
        var root = Path.GetFullPath(trustedRoot);
        var target = Path.GetFullPath(targetPath);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var prefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
        if (!target.StartsWith(prefix, comparison))
            throw new InvalidDataException("Template storage resolved outside its configured data directory.");

        var current = root;
        foreach (var segment in Path.GetRelativePath(root, target).Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            var fileInfo = new FileInfo(current);
            var directoryInfo = new DirectoryInfo(current);
            if (fileInfo.LinkTarget is not null || directoryInfo.LinkTarget is not null)
                throw new InvalidDataException("Template storage cannot contain symbolic links or reparse points.");
            if ((File.Exists(current) || Directory.Exists(current))
                && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Template storage cannot contain symbolic links or reparse points.");
        }
    }

    public static void EnsureSafeVersionDeletionTree(string trustedRoot, string directory)
    {
        var entries = Directory.EnumerateFileSystemEntries(directory).ToArray();
        if (entries.Length > 100)
            throw new InvalidDataException("Saved template history contains too many filesystem entries to delete safely.");
        foreach (var entry in entries)
        {
            EnsureNoReparsePoints(trustedRoot, entry);
            if ((File.GetAttributes(entry) & FileAttributes.Directory) != 0)
                throw new InvalidDataException("Saved template history contains an unexpected nested directory.");
        }
    }
}
