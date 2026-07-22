namespace AutoFlow.Storage.Paths;

public static class ApplicationDataPathResolver
{
    public static ApplicationDataPaths ResolveDefault() => Resolve(
        AppContext.BaseDirectory,
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    public static ApplicationDataPaths Resolve(
        string applicationDirectory,
        string localApplicationDataDirectory,
        Func<string, bool>? canWrite = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(localApplicationDataDirectory);

        var portableRoot = Path.GetFullPath(applicationDirectory);
        var localRoot = Path.Combine(
            Path.GetFullPath(localApplicationDataDirectory),
            "AutoFlow");
        var writableProbe = canWrite ?? CanWriteDirectory;

        if (writableProbe(portableRoot))
        {
            return new ApplicationDataPaths(
                portableRoot,
                ApplicationDataMode.Portable,
                hasReadOnlyPortableData: false,
                readOnlyPortableRoot: null);
        }

        if (!writableProbe(localRoot))
        {
            throw new UnauthorizedAccessException(
                $"程序目录和本机用户数据目录均不可写：{portableRoot}；{localRoot}");
        }

        var hasPortableData = HasPortableData(portableRoot);
        return new ApplicationDataPaths(
            localRoot,
            ApplicationDataMode.LocalUser,
            hasPortableData,
            hasPortableData ? portableRoot : null);
    }

    private static bool CanWriteDirectory(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var probePath = Path.Combine(
                directory,
                $".autoflow-write-test-{Guid.NewGuid():N}.tmp");
            using (File.Create(probePath))
            {
            }

            File.Delete(probePath);
            return true;
        }
        catch (Exception exception) when (
            exception is UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    private static bool HasPortableData(string portableRoot)
    {
        foreach (var name in new[] { "Config", "Presets" })
        {
            var directory = Path.Combine(portableRoot, name);
            try
            {
                if (Directory.Exists(directory) &&
                    Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Any())
                {
                    return true;
                }
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or IOException)
            {
                return true;
            }
        }

        return false;
    }
}
