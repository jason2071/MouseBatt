using HidSharp;

namespace MouseBatteryWidget;

internal static class DongleBatteryReader
{
    private const int VendorId = 0xA8A5;
    private const int ProductId = 0x2255;

    // Captured from KYSONA Space Series Driver 1.2 while it reads Mercury SE status.
    // This is a read-only status request on the vendor HID interface (MI_02).
    private static readonly byte[] StatusRequest = CreateStatusRequest();

    public static Task<int?> ReadAsync() => Task.Run(Read);

    private static int? Read()
    {
        foreach (var device in DeviceList.Local.GetHidDevices(VendorId, ProductId))
        {
            if (!device.DevicePath.Contains("mi_02", StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                using var stream = device.Open();
                stream.ReadTimeout = 1500;
                stream.WriteTimeout = 1500;
                stream.Write(StatusRequest);

                // The reply may be preceded by an unsolicited telemetry packet.
                for (var attempt = 0; attempt < 3; attempt++)
                {
                    var report = stream.Read();
                    if (report.Length >= 10 && report[0] == 0 && report[1] == 0xAA &&
                        report[2] == 0x30 && report[3] == 0xA5 && report[4] == 0x2E)
                    {
                        return report[9] <= 100 ? report[9] : null;
                    }
                }
            }
            catch (IOException) { }
            catch (TimeoutException) { }
            catch (UnauthorizedAccessException) { }
        }

        return null;
    }

    private static byte[] CreateStatusRequest()
    {
        var report = new byte[65];
        report[1] = 0x55;
        report[2] = 0x30;
        report[3] = 0xA5;
        report[4] = 0x2E;
        report[5] = 0x2E;
        return report;
    }
}
