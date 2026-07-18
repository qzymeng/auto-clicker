using System.ComponentModel;
using System.Runtime.InteropServices;

namespace AutoFlow.Windows.Native;

internal sealed class SendInputNativeSender : INativeInputSender
{
    public void Send(NativeInput[] inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        if (inputs.Length == 0)
        {
            return;
        }

        var sentCount = NativeMethods.SendInput(
            (uint)inputs.Length,
            inputs,
            Marshal.SizeOf<NativeInput>());

        if (sentCount == inputs.Length)
        {
            return;
        }

        var errorCode = Marshal.GetLastWin32Error();
        throw new Win32Exception(
            errorCode,
            $"SendInput 仅发送了 {sentCount}/{inputs.Length} 条输入。目标程序权限可能高于 AutoFlow。Win32 错误码：{errorCode}。");
    }
}
