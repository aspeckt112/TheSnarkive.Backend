using System.Diagnostics;

namespace TheSnarkive.Backend.Api.IntegrationTests;

internal sealed class NativeApiProcess(string executable, string connectionString, string feedUrl) : IAsyncDisposable
{
    private readonly TaskCompletionSource<Uri> _address = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Process? _process;

    internal async Task<Uri> StartAsync(CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(Path.GetFullPath(executable))
        {
            UseShellExecute = false,
            RedirectStandardOutput = true
        };
        startInfo.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        startInfo.Environment["ConnectionStrings__thesnarkive"] = connectionString;
        startInfo.Environment["PatreonRss__FeedUrl"] = feedUrl;
        startInfo.Environment["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information";

        var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        process.OutputDataReceived += (_, args) =>
        {
            const string prefix = "Now listening on: ";
            if (args.Data?.TrimStart() is { } line
                && line.StartsWith(prefix, StringComparison.Ordinal)
                && Uri.TryCreate(line[prefix.Length..], UriKind.Absolute, out Uri? address))
            {
                _ = _address.TrySetResult(address);
            }
        };
        process.Exited += (_, _) => _address.TrySetException(
            new InvalidOperationException($"The native API exited during startup (code {process.ExitCode})."));

        try
        {
            _ = process.Start();
        }
        catch
        {
            process.Dispose();
            throw;
        }

        _process = process;
        process.BeginOutputReadLine();
        return await _address.Task.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_process is not { } process)
        {
            return;
        }

        using (process)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException) when (process.HasExited)
            {
            }

            await process.WaitForExitAsync();
        }
    }
}