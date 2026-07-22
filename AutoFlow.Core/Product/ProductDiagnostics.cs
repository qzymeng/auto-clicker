using System.Text;

namespace AutoFlow.Core.Product;

public sealed record ProductDiagnostics(
    string ProductVersion,
    string FileVersion,
    string RuntimeVersion,
    string OperatingSystem,
    string ProcessArchitecture,
    string DataMode,
    string DataDirectory,
    string LogDirectory)
{
    public string ToClipboardText()
    {
        var builder = new StringBuilder();
        builder.AppendLine($"AutoFlow {ProductVersion}");
        builder.AppendLine($"文件版本：{FileVersion}");
        builder.AppendLine($"运行时：{RuntimeVersion}");
        builder.AppendLine($"操作系统：{OperatingSystem}");
        builder.AppendLine($"进程架构：{ProcessArchitecture}");
        builder.AppendLine($"数据模式：{DataMode}");
        builder.AppendLine($"数据目录：{DataDirectory}");
        builder.Append($"日志目录：{LogDirectory}");
        return builder.ToString();
    }
}
