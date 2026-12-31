namespace DeviceLib.Battery.Hid;

using System.IO.Pipes;

internal sealed class FakeHidDevice : IAsyncDisposable
{
    private readonly CancellationTokenSource stop = new();

    private readonly TaskCompletionSource requested = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly NamedPipeServerStream pipe;

    private readonly Func<byte[], byte[]?> reply;

    private readonly Task loop;

    public FakeHidDevice(ushort productId, ushort reportLength, Func<byte[], byte[]?> reply)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only.");

        var name = $"DeviceLib.Battery.Tests.{Guid.NewGuid():N}";
        this.reply = reply;
        pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        Collection = new HidCollection($@"\\.\pipe\{name}", 0x046D, productId, 0xFF00, 0x0001, reportLength, reportLength);
        loop = RunAsync(reportLength);
    }

    public HidCollection Collection { get; }

    public Task Requested => requested.Task;

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        await loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await pipe.DisposeAsync();
        stop.Dispose();
    }

    private async Task RunAsync(int reportLength)
    {
        await pipe.WaitForConnectionAsync(stop.Token);
        while (!stop.IsCancellationRequested)
        {
            var request = new byte[reportLength];
            await pipe.ReadExactlyAsync(request, stop.Token);
            requested.TrySetResult();
            if (reply(request) is { } response)
            {
                await pipe.WriteAsync(response, stop.Token);
            }
        }
    }
}
