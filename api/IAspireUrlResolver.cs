namespace aspire_webview2_wpf;

public interface IAspireUrlResolver
{
    Task<(string? hostUrl, string? webUrl)> Resolve(
        IObservable<string> hostMessages,
        int timeout = default,
        CancellationToken cancellationToken = default);
}