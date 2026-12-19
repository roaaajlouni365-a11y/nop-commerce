using System.Diagnostics;
using System.Text.Json;

namespace Nop.Web.Infrastructure;

/// <summary>Starts the installed local AI server for Windows development sessions.</summary>
public sealed class TickOllamaService(ILogger<TickOllamaService> logger) : IHostedService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(2) };

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (await ReadyAsync(cancellationToken)) return;

        var executable = FindExecutable();
        if (executable is null)
        {
            logger.LogWarning("TICK AI: Ollama is not installed. Install Ollama and the gemma3:4b model to enable recommendations.");
            return;
        }

        try
        {
            // No shell or visible console; reuse a running service rather than starting duplicates.
            using var process = Process.Start(new ProcessStartInfo(executable, "serve")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(15));
            while (!deadline.IsCancellationRequested)
            {
                if (await ReadyAsync(deadline.Token))
                {
                    logger.LogInformation("TICK AI: Local Ollama service started automatically.");
                    return;
                }
                await Task.Delay(300, deadline.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("TICK AI: Ollama did not become ready within 15 seconds. The store can still run.");
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            logger.LogWarning(exception, "TICK AI: Could not start the installed Ollama service.");
        }
    }

    private async Task<bool> ReadyAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await Client.GetAsync("http://127.0.0.1:11434/api/tags", cancellationToken);
            if (!response.IsSuccessStatusCode) return false;
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (!json.RootElement.TryGetProperty("models", out var models)) return false;
            if (!models.EnumerateArray().Any(m => m.TryGetProperty("name", out var name) && name.GetString() == "gemma3:4b"))
                logger.LogWarning("TICK AI: Ollama is running, but gemma3:4b is missing. Run 'ollama pull gemma3:4b' once.");
            return true;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return false;
        }
    }

    private static string FindExecutable()
    {
        var candidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Ollama", "ollama.exe")
        }.Concat((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(directory => Path.Combine(directory.Trim('"'), "ollama.exe")));
        return candidates.FirstOrDefault(File.Exists);
    }

    // Ollama may be shared with other local tools. Stopping TICK does not terminate it.
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
