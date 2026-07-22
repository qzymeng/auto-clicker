namespace AutoFlow.Storage.Configuration;

public sealed class UnsupportedDataSchemaException : Exception
{
    public UnsupportedDataSchemaException(string dataKind, int foundVersion, int supportedVersion)
        : base($"{dataKind} Schema {foundVersion} 高于当前支持的版本 {supportedVersion}，已停止写入。")
    {
        DataKind = dataKind;
        FoundVersion = foundVersion;
        SupportedVersion = supportedVersion;
    }

    public string DataKind { get; }

    public int FoundVersion { get; }

    public int SupportedVersion { get; }
}
