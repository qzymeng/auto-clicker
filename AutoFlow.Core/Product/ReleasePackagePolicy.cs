namespace AutoFlow.Core.Product;

public static class ReleasePackagePolicy
{
    public static IReadOnlyList<string> Validate(IEnumerable<string> relativeFiles)
    {
        ArgumentNullException.ThrowIfNull(relativeFiles);
        var files = relativeFiles
            .Select(path => path.Replace('\\', '/').TrimStart('/'))
            .ToArray();
        var issues = new List<string>();

        if (!files.Contains("AutoFlow.App.exe", StringComparer.OrdinalIgnoreCase))
        {
            issues.Add("发布包缺少 AutoFlow.App.exe。");
        }

        if (!files.Contains("coreclr.dll", StringComparer.OrdinalIgnoreCase))
        {
            issues.Add("发布包缺少自包含运行时 coreclr.dll。");
        }

        if (files.Any(path => path.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add("发布包不能包含调试符号 PDB。");
        }

        if (files.Any(path =>
                Path.GetFileName(path).StartsWith("AutoFlow.Tests", StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add("发布包不能包含测试程序集。");
        }

        var userDataRoots = new[] { "Config/", "Presets/", "Logs/", "Backups/" };
        if (files.Any(path => userDataRoots.Any(root =>
                path.StartsWith(root, StringComparison.OrdinalIgnoreCase))))
        {
            issues.Add("发布包不能包含 Config、Presets、Logs 或 Backups 用户数据。");
        }

        return issues;
    }
}
