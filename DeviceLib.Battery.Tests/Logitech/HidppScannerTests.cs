namespace DeviceLib.Battery.Logitech;

using DeviceLib.Battery.Hid;

public sealed class HidppScannerTests
{
    [Fact]
    public async Task CanceledScanIsOperationCanceledException()
    {
        // Arrange
        await using var fake = new FakeHidDevice(BoltReceiver.ProductId, 7, static _ => null);
        var hidpp = new HidppInterface(fake.Collection, fake.Collection, null, "USB Receiver");
        using var channel = hidpp.Open(null);
        using var cts = new CancellationTokenSource();

        // Act
        var targets = HidppScanner.ResolveAsync(hidpp, channel, cts.Token);
        await fake.Requested.WaitAsync(TestContext.Current.CancellationToken);
        await cts.CancelAsync();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await targets);
    }
}
