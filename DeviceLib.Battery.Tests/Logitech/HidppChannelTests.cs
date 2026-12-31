namespace DeviceLib.Battery.Logitech;

using DeviceLib.Battery.Hid;

public sealed class HidppChannelTests
{
    [Fact]
    public async Task OtherReportIsSkipped()
    {
        // Arrange
        await using var fake = new FakeHidDevice(0x4093, 20, static x => [0x11, 0x01, 0x05, 0x00, .. new byte[16], .. x[..4], 0x04, 0x05, .. new byte[14]]);
        using var channel = new HidppChannel(null, fake.Collection, null);

        // Act
        var reply = await channel.PingAsync(0xFF, TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(reply.IsSuccess);
        Assert.Equal([0x04, 0x05], reply.Payload[..2]);
    }

    [Fact]
    public async Task TimeoutIsNoReply()
    {
        // Arrange
        await using var fake = new FakeHidDevice(0x4093, 20, static _ => null);
        using var channel = new HidppChannel(null, fake.Collection, null);

        // Act
        var reply = await channel.PingAsync(0xFF, TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HidppReplyStatus.Timeout, reply.Status);
    }

    [Fact]
    public async Task CanceledRequestIsOperationCanceledException()
    {
        // Arrange
        await using var fake = new FakeHidDevice(0x4093, 20, static _ => null);
        using var channel = new HidppChannel(null, fake.Collection, null);
        using var cts = new CancellationTokenSource();

        // Act
        var reply = channel.PingAsync(0xFF, TimeSpan.FromSeconds(5), cts.Token);
        await fake.Requested.WaitAsync(TestContext.Current.CancellationToken);
        await cts.CancelAsync();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await reply);
    }
}
