namespace AutoFlow.Storage.Presets;

public sealed class PresetFileException : IOException
{
    public PresetFileException(string message)
        : base(message)
    {
    }

    public PresetFileException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
