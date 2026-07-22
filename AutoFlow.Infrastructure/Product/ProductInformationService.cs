using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using AutoFlow.Core.Product;

namespace AutoFlow.Infrastructure.Product;

public static class ProductInformationService
{
    public static ProductDiagnostics Create(
        Assembly assembly,
        string dataMode,
        string dataDirectory,
        string logDirectory)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataMode);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory);

        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        var productVersion = string.IsNullOrWhiteSpace(informationalVersion)
            ? assembly.GetName().Version?.ToString(3) ?? "0.0.0"
            : informationalVersion.Split('+')[0];
        var fileVersion = string.IsNullOrWhiteSpace(assembly.Location)
            ? assembly.GetName().Version?.ToString() ?? productVersion
            : FileVersionInfo.GetVersionInfo(assembly.Location).FileVersion ?? productVersion;

        return new ProductDiagnostics(
            productVersion,
            fileVersion,
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.OSDescription,
            RuntimeInformation.ProcessArchitecture.ToString(),
            dataMode,
            Path.GetFullPath(dataDirectory),
            Path.GetFullPath(logDirectory));
    }
}
