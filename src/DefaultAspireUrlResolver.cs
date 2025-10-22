using System.Text.RegularExpressions;

namespace aspire_webview2_wpf;

public partial class DefaultAspireUrlResolver : IAspireUrlResolver
{
    private const string HostFailedToStart = "Hosting failed to start";

    public async Task<(string? hostUrl, string? webUrl)> Resolve(IObservable<string> hostMessages, int timeout = 0, CancellationToken cancellationToken = default)
    {
        string? hostUrl = default, webUrl = default;
        var tcs = new TaskCompletionSource();
        using (hostMessages.Subscribe(message =>
        {
            if (cancellationToken.IsCancellationRequested)
            {
                tcs.TrySetResult();
                return;
            }
            if (!string.IsNullOrWhiteSpace(message))
            {
                if (message == HostFailedToStart)
                {
                    tcs.TrySetResult();
                    return;
                }
                if (string.IsNullOrWhiteSpace(hostUrl) &&
                    HostAddrPattern().Match(message) is { Success: true } hostAddrMatch &&
                    hostAddrMatch.Groups["addr"] is { Success: true } hostAddrGroup)
                {
                    hostUrl = hostAddrGroup.Value;
                }
                if (string.IsNullOrWhiteSpace(webUrl) &&
                    UIAddrPattern().Match(message) is { Success: true } uiAddrMatch &&
                    uiAddrMatch.Groups["addr"] is { Success: true } uiAddrGroup)
                {
                    webUrl = uiAddrGroup.Value;
                    tcs.TrySetResult();
                }
            }
        }))
        {
            if (timeout > 0)
            {
                await Task.WhenAny(tcs.Task, Task.Delay(timeout, cancellationToken));
                tcs.TrySetResult();
            }
            else
            {
                await tcs.Task;
            }
        }
        return (hostUrl, webUrl);
    }

    [GeneratedRegex(@".*Login\s+to\s+the\s+dashboard\s+at\s+(?<addr>http.+login\?t\=\w+)")]
    private static partial Regex HostAddrPattern();
    [GeneratedRegex(@".*The\s+UI\s+address\s+is\:\s+(?<addr>http.+)", RegexOptions.IgnoreCase)]
    private static partial Regex UIAddrPattern();
}