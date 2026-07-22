using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using AutoFlow.Core.Product;
using AutoFlow.Infrastructure.Localization;
using AutoFlow.Storage.Configuration;
using AutoFlow.Storage.Paths;
using AutoFlow.Storage.Scheduling;

namespace AutoFlow.App.Release;

internal static class ReleaseSmokeTest
{
    public static async Task<int> RunAsync()
    {
        try
        {
            var baseDirectory = AppContext.BaseDirectory;
            var files = Directory.EnumerateFiles(
                    baseDirectory,
                    "*",
                    SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(baseDirectory, path));
            var issues = ReleasePackagePolicy.Validate(files);
            if (issues.Count > 0)
            {
                throw new InvalidDataException(string.Join(Environment.NewLine, issues));
            }

            var paths = ApplicationDataPathResolver.ResolveDefault();
            var configurationService = JsonConfigurationService.Create(paths);
            var configuration = (await configurationService.LoadAsync().ConfigureAwait(false))
                .Configuration;
            _ = new ResourceLocalizationService(configuration.Language)
                .GetString("SettingsAboutSectionTitle");
            _ = await JsonScheduleRepository.Create(paths).ListAsync().ConfigureAwait(false);

            var user32 = NativeLibrary.Load("user32.dll");
            NativeLibrary.Free(user32);
            return 0;
        }
        catch (Exception exception)
        {
            Trace.TraceError("AutoFlow Release 冒烟测试失败：{0}", exception);
            return 1;
        }
    }
}
