using System.ComponentModel;
using System.IO;
using AutoFlow.Core.Execution.Preflight;

namespace AutoFlow.App.Notifications;

public sealed class UserFacingErrorMapper
{
    public UserFacingError FromException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception switch
        {
            Win32Exception => new(
                "Windows 操作失败",
                "系统拒绝了本次操作或所需资源正被占用。",
                "请检查权限和快捷键冲突后重试。",
                exception.ToString()),
            UnauthorizedAccessException => new(
                "权限不足",
                "AutoFlow 无法访问所需的本地资源。",
                "请检查目录权限，或保存后以管理员身份重试。",
                exception.ToString()),
            IOException => new(
                "本地文件操作失败",
                "配置或日志文件暂时无法读写。",
                "请检查磁盘空间、目录权限和文件占用。",
                exception.ToString()),
            _ => new(
                "操作失败",
                "AutoFlow 未能完成本次操作。",
                "请重试；若问题持续，请复制详情并查看日志。",
                exception.ToString())
        };
    }

    public UserFacingError FromPreflight(ExecutionPreflightReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var blocking = report.Issues.Where(issue => issue.Severity == PreflightSeverity.Blocking).ToArray();
        return new(
            "执行前检查未通过",
            string.Join(Environment.NewLine, blocking.Select(issue => issue.Message)),
            string.Join(Environment.NewLine, blocking.Select(issue => issue.SuggestedAction).Where(value => value is not null)),
            string.Join(Environment.NewLine, blocking.Select(issue => $"[{issue.Code}] {issue.Message}")));
    }
}
