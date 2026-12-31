namespace DeviceLib.Battery.Bluetooth;

public sealed class BluetoothBatteryReaderTests
{
    [Theory]
    [InlineData(null, null, null)]
    [InlineData(null, false, false)]
    [InlineData(null, true, true)]
    [InlineData(false, null, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, null, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    public void ConnectedIsCombined(bool? current, bool? connected, bool? expected)
    {
        // Act & Assert
        Assert.Equal(expected, BluetoothBatteryReader.CombineConnected(current, connected));
    }
}
