namespace aspire_webview2_wpf;

/// <summary>
/// some settings
/// </summary>
/// <param name="title"></param>
/// <param name="icon"></param>
/// <param name="timeout"></param>
/// <param name="keepConsole">whether keep console window visible after UI launched</param>
public readonly struct AspireWebview2WpfLoaderSettings(
    string? title = default,
    string? icon = default,
    int timeout = default,
    bool keepConsole = default)
{
    public string? Title { get; } = title;
    public string? Icon { get; } = icon;
    public int Timeout { get; } = timeout;
    public bool KeepConsole { get; } = keepConsole;
}