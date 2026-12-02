namespace FclEx.Extensions;

public static class FileInfoExtensions
{
    internal const int DefaultBufferSize = 256 * 1024;

    /// <summary>Gets the base name and extension of the specified file.</summary>
    public static (string Name, string Ext) GetNameAndExtension(this FileInfo file)
    {
        Check.NotNull(file);
        return Path.GetNameAndExtension(file.Name);
    }

    /// <summary>Asynchronously copies a file using the requested conflict behavior.</summary>
    /// <remarks>
    /// Except for <see cref="FileConflictResolution.Overwrite"/>, completed copies and file moves through these
    /// option-based extensions coordinate access to each candidate destination path within this process. File contents
    /// are copied to a temporary file without holding the destination lock. Waiting for the lock is asynchronous and
    /// observes <paramref name="cancellationToken"/>; cancellation is checked again before publication. Temporary files
    /// are removed if copying, waiting for the lock, or publication fails.
    /// Duplicate comparisons and conflict decisions for existing destinations use the same path lock as publication.
    /// Other processes and paths aliased through symbolic links are not coordinated.
    /// </remarks>
    /// <returns>The actual destination, which can differ from <paramref name="destination"/> when auto-renaming.</returns>
    public static async Task<FileInfo> CopyToAsync(
        this FileInfo source,
        FileInfo destination,
        FileTransferOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(source);
        Check.NotNull(destination);

        source.Refresh();
        Check.EqualTo(source.Exists, true);

        options ??= FileTransferOptions.Default;
        options.ValidateForCopy();

        if (FileSystemInfoEqualityComparer.Auto.Equals(source, destination))
            return destination;

        if (options.ConflictResolution == FileConflictResolution.Overwrite)
        {
            destination.Refresh();
            if (IsIgnoredDuplicate(source, destination, options))
                return destination;

            await CopyContentsAsync(source, destination, options.BufferSize, FileMode.Create, cancellationToken).NoCapture();
            destination.Refresh();
            return destination;
        }

        var candidate = destination;
        while (DestinationExists(candidate))
        {
            using var destinationLock = await FileTransferPathLock.AcquireAsync(
                candidate.FullName, cancellationToken).NoCapture();
            // A concurrent transfer can make the destination visible before it is ready to be read.
            // Wait for its path lock before comparing contents or committing to an auto-renamed path.
            if (!DestinationExists(candidate))
                break;

            if (IsIgnoredDuplicate(source, candidate, options))
                return candidate;

            switch (options.ConflictResolution)
            {
                case FileConflictResolution.Cancel:
                    return candidate;
                case FileConflictResolution.Throw:
                    throw new IOException("The destination file already exists: " + candidate.FullName);
                case FileConflictResolution.AutoRename:
                    candidate = GetNextDestination(candidate);
                    break;
                default:
                    throw new UnreachableException();
            }
        }

        var stagingFile = await CreateStagedCopyAsync(source, candidate, options.BufferSize, cancellationToken).NoCapture();
        var moved = false;
        try
        {
            while (true)
            {
                using var destinationLock = await FileTransferPathLock.AcquireAsync(
                    candidate.FullName, cancellationToken).NoCapture();
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    File.Move(stagingFile.FullName, candidate.FullName);
                    moved = true;
                    candidate.Refresh();
                    return candidate;
                }
                catch (IOException) when (DestinationExists(candidate))
                {
                    if (IsIgnoredDuplicate(source, candidate, options))
                        return candidate;

                    switch (options.ConflictResolution)
                    {
                        case FileConflictResolution.Cancel:
                            return candidate;
                        case FileConflictResolution.Throw:
                            throw;
                        case FileConflictResolution.AutoRename:
                            candidate = GetNextDestination(candidate);
                            break;
                        default:
                            throw new UnreachableException();
                    }
                }
            }
        }
        finally
        {
            if (moved == false)
                TryDelete(stagingFile.FullName);
        }
    }

    /// <summary>Asynchronously copies a file into a directory using the requested conflict behavior.</summary>
    public static Task<FileInfo> CopyToAsync(
        this FileInfo source,
        DirectoryInfo destinationDirectory,
        FileTransferOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(source);
        Check.NotNull(destinationDirectory);
        return source.CopyToAsync(destinationDirectory.File(source.Name), options, cancellationToken);
    }

    private static async Task<FileInfo> CreateStagedCopyAsync(
        FileInfo source,
        FileInfo destination,
        int bufferSize,
        CancellationToken cancellationToken)
    {
        var directoryName = destination.DirectoryName
                            ?? throw new InvalidOperationException("The destination has no containing directory.");
        var stagingFile = new FileInfo(Path.Combine(directoryName, $".fclex-{Guid.NewGuid():N}.tmp"));
        await CopyContentsAsync(source, stagingFile, bufferSize, FileMode.CreateNew, cancellationToken).NoCapture();
        return stagingFile;
    }

    private static async Task CopyContentsAsync(
        FileInfo source,
        FileInfo destination,
        int bufferSize,
        FileMode destinationMode,
        CancellationToken cancellationToken)
    {
        var removeOnFailure = false;
        try
        {
#if NET6_0_OR_GREATER
            await
#endif
            using var sourceStream = new FileStream(
                source.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize, true);
#if NET6_0_OR_GREATER
            await
#endif
            using var destinationStream = new FileStream(
                destination.FullName, destinationMode, FileAccess.Write, FileShare.None, bufferSize, true);
            removeOnFailure = destinationMode == FileMode.CreateNew;
            await sourceStream.CopyToAsync(destinationStream, bufferSize, cancellationToken).NoCapture();
        }
        catch
        {
            if (removeOnFailure)
            {
                try
                {
                    File.Delete(destination.FullName);
                }
                catch
                {
                    // Preserve the exception that interrupted the copy.
                }
            }

            throw;
        }
    }

    private static bool DestinationExists(FileInfo destination)
    {
        destination.Refresh();
        return destination.Exists;
    }

    private static bool IsIgnoredDuplicate(FileInfo source, FileInfo destination, FileTransferOptions options)
    {
        if (!options.IgnoreConflictIfDuplicate)
            return false;

        destination.Refresh();

        return destination.Exists
               && TryAreFilesEqual(source, destination);
    }

    private static bool TryAreFilesEqual(FileInfo source, FileInfo destination)
    {
        try
        {
            return File.AreFilesEqual(source, destination);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch
        {
            // Cleanup is best effort and must not hide the operation's result.
        }
    }

    private static FileInfo GetNextDestination(FileInfo destination)
    {
        var directoryName = destination.DirectoryName
                            ?? throw new InvalidOperationException("The destination has no containing directory.");
        return new FileInfo(Path.Combine(directoryName, Path.GetNextFileName(destination.Name)));
    }

#if !NET5_0_OR_GREATER
    private static readonly MethodInfo? _methodMoveTo = typeof(FileInfo).GetMethod(
        name: nameof(FileInfo.MoveTo),
        bindingAttr: BindingFlags.Public | BindingFlags.Instance,
        binder: null,
        types: [typeof(string), typeof(bool)],
        modifiers: null);

    /// <summary>Moves the file to a new location, optionally overwriting the target file.</summary>
    public static void MoveTo(this FileInfo file, string destFileName, bool overwrite)
    {
        if (_methodMoveTo is { } method)
        {
            method.Invoke(file, [destFileName, overwrite]);
        }
        else if (overwrite == false)
        {
            file.MoveTo(destFileName);
        }
        else
        {
            if (File.Exists(destFileName))
                File.Delete(destFileName);

            file.MoveTo(destFileName);
        }
    }
#endif

    /// <summary>Moves a file using the requested conflict behavior.</summary>
    /// <remarks>
    /// Except for <see cref="FileConflictResolution.Overwrite"/>, access to each candidate destination path is
    /// coordinated with file copies and moves through these option-based extensions within this process. A conflict
    /// releases the current path's lock before trying the next name. Other processes and paths aliased through symbolic
    /// links are not coordinated. Moving updates <paramref name="source"/> to refer to its new path; an ignored duplicate
    /// instead deletes the source file.
    /// </remarks>
    /// <returns>The actual destination, which can differ from <paramref name="destination"/> when auto-renaming.</returns>
    public static FileInfo MoveTo(
        this FileInfo source,
        FileInfo destination,
        FileTransferOptions? options = null)
    {
        Check.NotNull(source);
        Check.NotNull(destination);

        options ??= FileTransferOptions.Default;
        options.ValidateForMove();

        if (FileSystemInfoEqualityComparer.Auto.Equals(source, destination))
            return destination;

        if (options.ConflictResolution == FileConflictResolution.Overwrite)
        {
            if (IsIgnoredDuplicate(source, destination, options))
            {
                source.Delete();
                source.Refresh();
                destination.Refresh();
                return destination;
            }

            source.MoveTo(destination.FullName, true);
            destination.Refresh();
            return destination;
        }

        var candidate = destination;
        while (true)
        {
            using var destinationLock = FileTransferPathLock.Acquire(candidate.FullName);
            try
            {
                source.MoveTo(candidate.FullName, false);
                candidate.Refresh();
                return candidate;
            }
            catch (IOException) when (DestinationExists(candidate))
            {
                if (IsIgnoredDuplicate(source, candidate, options))
                {
                    source.Delete();
                    source.Refresh();
                    candidate.Refresh();
                    return candidate;
                }

                switch (options.ConflictResolution)
                {
                    case FileConflictResolution.Cancel:
                        return candidate;
                    case FileConflictResolution.Throw:
                        throw;
                    case FileConflictResolution.AutoRename:
                        candidate = GetNextDestination(candidate);
                        break;
                    default:
                        throw new UnreachableException();
                }
            }
        }
    }

    /// <summary>Moves a file into a directory using the requested conflict behavior.</summary>
    public static FileInfo MoveTo(
        this FileInfo source,
        DirectoryInfo destinationDirectory,
        FileTransferOptions? options = null)
    {
        Check.NotNull(source);
        Check.NotNull(destinationDirectory);
        return source.MoveTo(destinationDirectory.File(source.Name), options);
    }

    /// <summary>Moves a file to a new directory and/or gives it a new name.</summary>
    public static FileInfo MoveTo(
        this FileInfo source,
        DirectoryInfo? destinationDirectory,
        string name,
        bool appendExtension = false,
        FileTransferOptions? options = null)
    {
        Check.NotNull(source);
        Check.NotEmpty(name);

        var directory = destinationDirectory ?? source.Directory
                        ?? throw new InvalidOperationException("The source file has no containing directory.");
        if (appendExtension)
            name += source.Extension;

        return source.MoveTo(directory.File(name), options);
    }

    /// <summary>Renames a file within its current directory.</summary>
    public static FileInfo Rename(
        this FileInfo source,
        string name,
        bool appendExtension = false,
        FileTransferOptions? options = null)
    {
        return source.MoveTo(null, name, appendExtension, options);
    }

    public static FileInfo CopyTo(this FileInfo fileInfo, FileInfo destFileInfo, bool overwrite = false)
    {
        Check.NotNull(fileInfo);
        Check.NotNull(destFileInfo);

        return FileSystemInfoEqualityComparer.Auto.Equals(fileInfo, destFileInfo)
            ? destFileInfo
            : fileInfo.CopyTo(destFileInfo.FullName, overwrite);
    }

    public static Task WriteAllTextAsync(this FileInfo file, string content, Encoding? encoding = null, CancellationToken cancellationToken = default)
    {
        Check.NotNull(file);
        Check.NotNull(content);
        return File.WriteAllTextAsync(file.FullName, content, encoding ?? Encoding.UTF8, cancellationToken);
    }

    public static Task<string> ReadAllTextAsync(this FileInfo file, Encoding? encoding = null, CancellationToken cancellationToken = default)
    {
        Check.NotNull(file);
        return File.ReadAllTextAsync(file.FullName, encoding ?? Encoding.UTF8, cancellationToken);
    }

    public static string ReadAllText(this FileInfo file, Encoding? encoding = null)
    {
        Check.NotNull(file);
        return File.ReadAllText(file.FullName, encoding ?? Encoding.UTF8);
    }

    public static void WriteAllText(this FileInfo file, string content, Encoding? encoding = null)
    {
        Check.NotNull(file);
        Check.NotNull(content);
        File.WriteAllText(file.FullName, content, encoding ?? Encoding.UTF8);
    }

    /// <summary>
    /// Returns a <see cref="FileInfo"/> whose path has <paramref name="insert"/> inserted immediately before the file extension.
    /// </summary>
    /// <param name="file">The source file descriptor. The underlying file on disk is not modified.</param>
    /// <param name="insert">The text to insert before the extension, or before the end of the path when the file has no extension.</param>
    /// <returns>
    /// The original <paramref name="file"/> instance when <paramref name="insert"/> is empty;
    /// otherwise, a new <see cref="FileInfo"/> for the resulting path.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="file"/> or <paramref name="insert"/> is <see langword="null"/>.</exception>
    public static FileInfo InsertBeforeExtension(this FileInfo file, string insert)
    {
        Check.NotNull(file);
        Check.NotNull(insert);

        if (insert.Length == 0)
            return file;

        var path = file.FullName;
        var ext = Path.GetExtension(path);
#if NET5_0_OR_GREATER
        var dir = path.AsSpan(0, path.Length - ext.Length);
#else
        var dir = path[..^ext.Length];
#endif
        var newPath = string.Concat(dir, insert, ext);
        return new FileInfo(newPath);
    }
}
