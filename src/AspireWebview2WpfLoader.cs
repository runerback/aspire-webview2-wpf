using System.Diagnostics;
using System.IO;
using System.Reactive.Linq;
using System.Windows;
using Microsoft.Extensions.Logging;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace aspire_webview2_wpf;

public sealed partial class AspireWebview2WpfLoader(IAspireUrlResolver urlResolver, ILogger<AspireWebview2WpfLoader> logger) : IAspireWebview2WpfLoader
{
    private bool disposed;
    private Process? host;

    private readonly ILogger logger = logger;

    public async Task<bool> Run(string aspireProjectPath, AspireWebview2WpfLoaderSettings settings = default, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, nameof(AspireWebview2WpfLoader));
        ArgumentException.ThrowIfNullOrWhiteSpace(aspireProjectPath);
        if (!File.Exists(aspireProjectPath))
        {
            throw new FileNotFoundException(aspireProjectPath);
        }

        try
        {
            AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            {
                Dispose(true);
            };
            IntPtr hWnd = settings.KeepConsole ? default : PInvoke.GetConsoleWindow();
            cancellationToken.Register(() => { try { Dispose(true); } catch { } });
            logger.LogInformation("Loading host . . .");
            string? hostUrl = default, webUrl = default;
            host = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"run --project \"{aspireProjectPath}\" /p:DefineConstants=\"LOADER\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                },
            };
            cancellationToken.Register(host.Kill);
            host.Start();
            var messages = new HostMessageObservable();
            void OnOutputDataReceived(object sender, DataReceivedEventArgs e)
            {
                if (e.Data is { Length: > 0 } message)
                {
                    LogHostMessage(message);
                    messages.OnMessage(message);
                }
            }
            host.OutputDataReceived += OnOutputDataReceived;
            cancellationToken.Register(() => { try { host.OutputDataReceived -= OnOutputDataReceived; } catch { } });
            cancellationToken.Register(() => { try { host.CancelOutputRead(); } catch { } });
            host.BeginOutputReadLine();
            using (var hostCts = new CancellationTokenSource())
            {
                cancellationToken.Register(() => { try { hostCts.Cancel(); } catch { } });
                host.Exited += (_, _) =>
                {
                    try { hostCts.Cancel(); } catch { }
                };
                (hostUrl, webUrl) = await urlResolver.Resolve(messages, timeout: settings.Timeout, cancellationToken: hostCts.Token);
            }
            host.CancelOutputRead();
            logger.LogInformation("host detached");
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(hostUrl) && string.IsNullOrWhiteSpace(webUrl))
            {
                logger.LogWarning("Something went wrong with host process, maybe");
                return false;
            }
            if (!settings.KeepConsole)
            {
                if (hWnd == IntPtr.Zero)
                {
                    logger.LogInformation("Console window not found, could not hide");
                }
                else
                {
                    PInvoke.ShowWindow((HWND)hWnd, Windows.Win32.UI.WindowsAndMessaging.SHOW_WINDOW_CMD.SW_HIDE);
                    logger.LogInformation("Console window hidden");
                }
            }
            cancellationToken.ThrowIfCancellationRequested();
            var uiFailedToLaunch = false;
            var sta = new Thread(() =>
            {
                var app = new Application();
                cancellationToken.Register(() =>
                {
                    try
                    {
                        logger.LogInformation("Shuting down UI thread");
                        app.Dispatcher.BeginInvoke(() => app.Shutdown());
                    }
                    catch (Exception exp)
                    {
                        logger.LogInformation(exp, "Failed to shutdown ui thread, close UI window to exit");
                    }
                });
                app.LoadCompleted += (_, _) =>
                {
                    app.MainWindow.BringIntoView();
                    app.MainWindow.Focus();
                };
                app.Exit += (_, _) =>
                {
                    Dispose(true);
                };
                try
                {
                    app.Run(new MainWindow
                    {
                        DataContext = new MainViewModel(title: settings.Title, uiAddress: webUrl!, hostAddress: hostUrl!, icon: settings.Icon),
                    });
                }
                catch (Exception exp)
                {
                    logger.LogWarning(exp, "Failed to launch UI");
                    uiFailedToLaunch = true;
                }
            });
            sta.TrySetApartmentState(ApartmentState.STA);
            sta.Start();
            logger.LogInformation("ui thread started");
            sta.Join();
            if (uiFailedToLaunch)
            {
                return false;
            }
            logger.LogInformation("ui thread exited");
            return true;
        }
        catch (Exception exp)
        {
            logger.LogError(exp, "");
            return false;
        }
    }

    private void Dispose(bool disposing)
    {
        if (!disposed)
        {
            if (disposing)
            {
                try
                {
                    if (host != null)
                    {
                        try
                        {
                            try { PInvoke.GenerateConsoleCtrlEvent(0, (uint)host.Id); } catch { }
                            host.Kill();
                        }
                        finally
                        {
                            host = null;
                            logger.LogInformation("host process exited");
                        }
                    }
                }
                catch { }
            }

            disposed = true;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    [LoggerMessage(LogLevel.Information, "🖥️ {message}")]
    private partial void LogHostMessage(string message);

    private sealed class HostMessageObservable : IObservable<string>
    {
        private Action<string>? onMessage;

        private readonly IObservable<string> messages;

        public HostMessageObservable()
        {
            messages = Observable.FromEvent<string>(
                addHandler: handler => onMessage += handler,
                removeHandler: handler => onMessage -= handler);
        }

        public IDisposable Subscribe(IObserver<string> observer)
        {
            return messages.Subscribe(observer);
        }

        public void OnMessage(string message)
        {
            if (message?.Trim() is { Length: > 0 } trimmed)
            {
                onMessage?.Invoke(trimmed);
            }
        }
    }
}