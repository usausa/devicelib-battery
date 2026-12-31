namespace DeviceLib.Battery.Interop;

using System.Reflection;
using System.Runtime.InteropServices;

public sealed class NativeMethodsTests
{
    [Fact]
    public void BooleanIsOneByte()
    {
        // Arrange
        var methods = typeof(NativeMethods).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(static x => x.ReturnType == typeof(bool)).ToArray();

        // Assert
        Assert.Equal(4, methods.Length);
        Assert.All(methods, static x => Assert.Equal(UnmanagedType.U1, x.ReturnParameter.GetCustomAttribute<MarshalAsAttribute>()?.Value));
    }
}
