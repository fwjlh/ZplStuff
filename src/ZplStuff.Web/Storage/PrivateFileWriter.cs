namespace ZplStuff.Web.Storage;

internal static class PrivateFileWriter
{
    private const int BufferSize = 8192;
    private static readonly UnixFileMode PrivatePermissions = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    public static async Task WriteNewAsync(
        string path,
        ReadOnlyMemory<byte> content,
        CancellationToken cancellationToken)
    {
        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            BufferSize = BufferSize,
            Options = FileOptions.Asynchronous | FileOptions.WriteThrough
        };
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS() || OperatingSystem.IsFreeBSD())
            options.UnixCreateMode = PrivatePermissions;

        await using var stream = new FileStream(path, options);
        await stream.WriteAsync(content, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        stream.Flush(flushToDisk: true);
    }
}
