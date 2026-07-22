using AutoFlow.Storage.Paths;

namespace AutoFlow.Tests;

[TestClass]
public sealed class ApplicationDataPathResolverTests
{
    private string _root = null!;

    [TestInitialize]
    public void Initialize()
    {
        _root = Path.Combine(Path.GetTempPath(), $"autoflow-paths-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_root);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [TestMethod]
    public void Resolve_WhenApplicationDirectoryIsWritable_UsesOnePortableRoot()
    {
        var applicationDirectory = Path.Combine(_root, "便携版");
        var localDirectory = Path.Combine(_root, "LocalAppData");

        var result = ApplicationDataPathResolver.Resolve(
            applicationDirectory,
            localDirectory,
            _ => true);

        Assert.AreEqual(ApplicationDataMode.Portable, result.Mode);
        Assert.AreEqual(Path.GetFullPath(applicationDirectory), result.RootDirectory);
        Assert.AreEqual(Path.Combine(result.RootDirectory, "Config"), result.ConfigDirectory);
        Assert.AreEqual(Path.Combine(result.RootDirectory, "Presets"), result.PresetsDirectory);
        Assert.AreEqual(Path.Combine(result.RootDirectory, "Logs"), result.LogsDirectory);
        Assert.AreEqual(Path.Combine(result.RootDirectory, "Backups"), result.BackupsDirectory);
        Assert.IsFalse(result.HasReadOnlyPortableData);
    }

    [TestMethod]
    public void Resolve_WhenApplicationDirectoryIsNotWritable_UsesOneLocalUserRoot()
    {
        var applicationDirectory = Path.Combine(_root, "Program Files", "AutoFlow");
        var localDirectory = Path.Combine(_root, "LocalAppData");

        var result = ApplicationDataPathResolver.Resolve(
            applicationDirectory,
            localDirectory,
            path => !Path.GetFullPath(path).StartsWith(
                Path.GetFullPath(applicationDirectory),
                StringComparison.OrdinalIgnoreCase));

        Assert.AreEqual(ApplicationDataMode.LocalUser, result.Mode);
        Assert.AreEqual(
            Path.Combine(Path.GetFullPath(localDirectory), "AutoFlow"),
            result.RootDirectory);
        Assert.AreEqual(Path.Combine(result.LogsDirectory, "Executions"), result.ExecutionsDirectory);
    }

    [TestMethod]
    public void Resolve_WhenReadOnlyPortableDataExists_ReportsAttentionWithoutMovingIt()
    {
        var applicationDirectory = Path.Combine(_root, "AutoFlow");
        Directory.CreateDirectory(Path.Combine(applicationDirectory, "Presets"));
        File.WriteAllText(
            Path.Combine(applicationDirectory, "Presets", "existing.autoflow"),
            "{}");

        var result = ApplicationDataPathResolver.Resolve(
            applicationDirectory,
            Path.Combine(_root, "LocalAppData"),
            path => !Path.GetFullPath(path).StartsWith(
                Path.GetFullPath(applicationDirectory),
                StringComparison.OrdinalIgnoreCase));

        Assert.IsTrue(result.HasReadOnlyPortableData);
        Assert.AreEqual(Path.GetFullPath(applicationDirectory), result.ReadOnlyPortableRoot);
        Assert.AreEqual(ApplicationDataMode.LocalUser, result.Mode);
    }
}
