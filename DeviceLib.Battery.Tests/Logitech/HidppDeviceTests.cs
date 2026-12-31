namespace DeviceLib.Battery.Logitech;

using DeviceLib.Battery.Hid;

public sealed class HidppDeviceTests
{
    //--------------------------------------------------------------------------------
    // Status
    //--------------------------------------------------------------------------------

    [Theory]
    [InlineData(0x00, BatteryStatus.Discharging)]
    [InlineData(0x01, BatteryStatus.Charging)]
    [InlineData(0x02, BatteryStatus.Charging)]
    [InlineData(0x03, BatteryStatus.Full)]
    [InlineData(0x04, BatteryStatus.Error)]
    [InlineData(0x08, BatteryStatus.Unknown)]
    public void UnifiedStatusIsMapped(byte state, BatteryStatus expected)
    {
        // Act & Assert
        Assert.Equal(expected, HidppDevice.StatusFromUnifiedState(state));
    }

    [Theory]
    [InlineData(0x00, BatteryStatus.Discharging)]
    [InlineData(0x01, BatteryStatus.Charging)]
    [InlineData(0x02, BatteryStatus.Charging)]
    [InlineData(0x03, BatteryStatus.Full)]
    [InlineData(0x04, BatteryStatus.Charging)]
    [InlineData(0x05, BatteryStatus.Error)]
    [InlineData(0x06, BatteryStatus.Error)]
    [InlineData(0x07, BatteryStatus.Error)]
    [InlineData(0x08, BatteryStatus.Unknown)]
    public void LevelStatusIsMapped(byte state, BatteryStatus expected)
    {
        // Act & Assert
        Assert.Equal(expected, HidppDevice.StatusFromLevelState(state));
    }

    [Theory]
    [InlineData(0x00, BatteryStatus.Discharging)]
    [InlineData(0x07, BatteryStatus.Discharging)]
    [InlineData(0x80, BatteryStatus.Charging)]
    [InlineData(0x88, BatteryStatus.Charging)]
    [InlineData(0x81, BatteryStatus.Full)]
    [InlineData(0x82, BatteryStatus.NotCharging)]
    [InlineData(0x83, BatteryStatus.Unknown)]
    [InlineData(0x87, BatteryStatus.Error)]
    public void VoltageStatusIsMapped(byte flags, BatteryStatus expected)
    {
        // Act & Assert
        Assert.Equal(expected, HidppDevice.StatusFromVoltageFlags(flags));
    }

    //--------------------------------------------------------------------------------
    // Battery
    //--------------------------------------------------------------------------------

    [Fact]
    public async Task VoltageIsRead()
    {
        // Arrange
        await using var fake = new FakeHidDevice(0x4093, 20, static x => Reply(x, 0x1001, static _ => [0x0F, 0x3C, 0x80]));
        using var channel = new HidppChannel(null, fake.Collection, null);
        var device = new HidppDevice(channel, 0xFF);

        // Act
        var battery = await device.ReadBatteryAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(battery);
        Assert.Equal(3.9, battery.Voltage);
        Assert.Null(battery.Percent);
        Assert.Equal(BatteryStatus.Charging, battery.Status);
    }

    [Fact]
    public async Task UnifiedBatteryIsRead()
    {
        // Arrange
        await using var fake = new FakeHidDevice(0x4093, 20, static x => Reply(x, 0x1004, static function => function == 0 ? [0x0F, 0x02] : [80, 0x04, 0x04]));
        using var channel = new HidppChannel(null, fake.Collection, null);
        var device = new HidppDevice(channel, 0xFF);

        // Act
        var battery = await device.ReadBatteryAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(battery);
        Assert.Equal(80, battery.Percent);
        Assert.Equal(BatteryLevel.Good, battery.Level);
        Assert.Equal(BatteryStatus.Error, battery.Status);
        Assert.Null(battery.Voltage);
    }

    [Fact]
    public async Task LevelBatteryIsRead()
    {
        // Arrange
        await using var fake = new FakeHidDevice(0x4093, 20, static x => Reply(x, 0x1000, static _ => [50, 20, 0x04]));
        using var channel = new HidppChannel(null, fake.Collection, null);
        var device = new HidppDevice(channel, 0xFF);

        // Act
        var battery = await device.ReadBatteryAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(battery);
        Assert.Equal(50, battery.Percent);
        Assert.Equal(BatteryStatus.Charging, battery.Status);
    }

    [Fact]
    public async Task IdentityIsRead()
    {
        // Arrange
        await using var fake = new FakeHidDevice(0x4093, 20, static x => Reply(x, 0x0005, function => function switch
        {
            0 => [18],
            1 => "Wireless Mouse ABC"u8[x[4]..Math.Min(x[4] + 16, 18)].ToArray(),
            _ => [0x03]
        }));
        using var channel = new HidppChannel(null, fake.Collection, null);
        var device = new HidppDevice(channel, 0xFF);

        // Act
        var identity = await device.ReadIdentityAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(new HidppIdentity("Wireless Mouse ABC", DeviceKind.Mouse, null), identity);
    }

    private static byte[] Reply(byte[] request, ushort featureId, Func<int, byte[]> payload)
    {
        const byte featureIndex = 0x05;
        var report = new byte[20];
        request.AsSpan(0, 4).CopyTo(report);
        if (request[2] == featureIndex)
        {
            payload(request[3] >> 4).CopyTo(report, 4);
        }
        else if (((request[4] << 8) | request[5]) == featureId)
        {
            report[4] = featureIndex;
        }
        return report;
    }
}
