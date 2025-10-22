namespace aspire_webview2_wpf;

public interface IAspireWebview2WpfLoader : IDisposable
{
    Task<bool> Run(
        string aspireProjectPath,
        AspireWebview2WpfLoaderSettings settings = default,
        CancellationToken cancellationToken = default);
}