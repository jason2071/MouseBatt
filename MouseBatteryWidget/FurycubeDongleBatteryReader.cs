using HidSharp;

namespace MouseBatteryWidget;

internal static class FurycubeDongleBatteryReader
{
    private const int VendorId = 0x1D57;
    private const int ProductId = 0xFA60;

    // G9 Pro and G13S share this receiver id and collection; the frame names the model.
    public static Task<(string Model, int Level)?> ReadAsync() => Task.Run(Read);

    private static (string Model, int Level)? Read()
    {
        foreach (var device in DeviceList.Local.GetHidDevices(VendorId, ProductId))
        {
            if (!device.DevicePath.Contains("mi_02&col03", StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                using var stream = device.Open();
                stream.ReadTimeout = 3000;
                for (var attempt = 0; attempt < 3; attempt++)
                {
                    if (FurycubeStatus.Parse(stream.Read()) is { } status) return status;
                }
            }
            catch (IOException) { }
            catch (TimeoutException) { }
            catch (UnauthorizedAccessException) { }
        }

        return null;
    }
}
