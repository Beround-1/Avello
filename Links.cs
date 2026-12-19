using System.IO.Pipes;
using System.Text;

namespace Avello;
sealed partial class Browser
{
    static readonly string Pipe = "Avello-Links-" + System.Diagnostics.Process.GetCurrentProcess().SessionId;
    readonly Queue<string> links = new();
    public static bool SendLink(string url)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", Pipe, PipeDirection.Out);
            client.Connect(4000);
            client.Write(Encoding.UTF8.GetBytes(url));
            return true;
        }
        catch (Exception e) when (e is IOException or TimeoutException or UnauthorizedAccessException)
        { return false; }
    }

    public async Task Listen(string? url)
    {
        if (Web(url)) links.Enqueue(url!);
        while (!exiting)
        {
            try
            {
                using var server = new NamedPipeServerStream(Pipe, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await server.WaitForConnectionAsync();
                using var timeout = new CancellationTokenSource(3000);
                using var reader = new StreamReader(server);
                var buffer = new char[32768];
                int n = await reader.ReadBlockAsync(buffer.AsMemory(), timeout.Token);
                string link = new(buffer, 0, n);
                if (!exiting && n < buffer.Length && Web(link))
                {
                    links.Enqueue(link);
                    OpenLinks();
                    ShowExisting();
                }
            }
            catch (OperationCanceledException) { }
            catch (IOException) { await Task.Delay(100); }
        }
    }

    void OpenLinks()
    {
        if (!ready || exiting) return;
        while (links.TryDequeue(out var link))
        {
            if (tabs.Count == 1 && selected.Url == "") Navigate(selected, link);
            else NewTab(link);
        }
    }
}
