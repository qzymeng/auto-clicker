using AutoFlow.Core.Automation.Models;
using AutoFlow.Core.Automation.Validation;

namespace AutoFlow.Core.Execution.Preflight;

public sealed class ExecutionPreflightService
{
    public ExecutionPreflightReport Check(
        AutomationPreset preset,
        ExecutionPreflightContext context)
    {
        ArgumentNullException.ThrowIfNull(preset);
        ArgumentNullException.ThrowIfNull(context);
        var report = new ExecutionPreflightReport();
        var validation = new AutomationPresetValidator().Validate(
            preset,
            context.AvailableMonitors);
        foreach (var issue in validation.Issues)
        {
            report.Issues.Add(new(
                issue.Severity == ValidationSeverity.Error
                    ? PreflightSeverity.Blocking
                    : PreflightSeverity.Warning,
                issue.Code,
                issue.Message,
                issue.Severity == ValidationSeverity.Error ? "修正预设后重试。" : "确认风险后继续。"));
        }

        if (context.HasActiveExecution)
        {
            report.Issues.Add(new(
                PreflightSeverity.Blocking,
                "execution-already-active",
                "已有任务正在运行，不能开始新的任务。",
                "请先停止当前任务。"));
        }

        if (context.HasHigherIntegrityTarget)
        {
            report.Issues.Add(new(
                PreflightSeverity.Blocking,
                "target-higher-integrity",
                "目标程序权限高于 AutoFlow，无法可靠发送输入。",
                "请保存预设后以管理员身份重新启动 AutoFlow。"));
        }

        if (context.IsWindowTargetUnavailable)
        {
            report.Issues.Add(new(
                PreflightSeverity.Warning,
                "window-target-unavailable",
                "目标窗口当前不存在，任务启动后将等待窗口出现。"));
        }
        else if (context.IsWindowTargetAmbiguous)
        {
            report.Issues.Add(new(
                PreflightSeverity.Warning,
                "window-target-ambiguous",
                "找到多个匹配窗口，任务将等待目标变为唯一。"));
        }

        if (context.IsUnsavedVersion)
        {
            report.Issues.Add(new(
                PreflightSeverity.Information,
                "unsaved-version",
                "本次运行使用编辑器中的未保存版本。"));
        }

        return report;
    }
}
