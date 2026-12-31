using System.IO.Pipes;
using System.Text;

namespace Rekliq.App.Services;

public sealed class SingleInstance : IDisposable
{
    private static readonly string Name = $"{AppInfo.FolderName}.{Environment.UserName}";
    private readonly Mutex mutex;
    private readonly CancellationTokenSource stop = new();

    private SingleInstance(Mutex mutex) => this.mutex = mutex;

    public static SingleInstance? TryAcquire()
    {
        var mutex = new Mutex(true, $@"Local\{Name}", out var created);
        if (created) return new SingleInstance(mutex);
        mutex.Dispose();
        return null;
    }

    public static void NotifyRunning(IEnumerable<string> files)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", Name, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(3000);
            using var writer = new StreamWriter(pipe, new UTF8Encoding(false));
            foreach (var file in files) writer.WriteLine(Path.GetFullPath(file));
        }
        catch (Exception e) when (e is IOException or TimeoutException or UnauthorizedAccessException)
        {
        }
    }

    public async Task ListenAsync(Action<IReadOnlyList<string>> onActivated)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(
                    Name, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(stop.Token);
                using var reader = new StreamReader(pipe, Encoding.UTF8);
                var text = await reader.ReadToEndAsync(stop.Token);
                onActivated(text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (IOException)
            {
                await Task.Delay(200);
            }
        }
    }

    public void Dispose()
    {
        stop.Cancel();
        mutex.ReleaseMutex();
        mutex.Dispose();
    }
}
