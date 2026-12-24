using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Storage.Streams;

namespace MouseBatteryWidget;

internal static class BluetoothBatteryReader
{
    private static readonly Guid BatteryService = Guid.Parse("0000180f-0000-1000-8000-00805f9b34fb");
    private static readonly Guid BatteryLevel = Guid.Parse("00002a19-0000-1000-8000-00805f9b34fb");

    public static async Task<string> DiagnoseAsync(params string[] deviceNames)
    {
        var devices = await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true));
        var results = new List<string>();
        foreach (var candidate in devices.Where(d => deviceNames.Contains(d.Name, StringComparer.OrdinalIgnoreCase)))
        {
            using var device = await BluetoothLEDevice.FromIdAsync(candidate.Id);
            if (device is null) { results.Add($"{candidate.Name}: unavailable"); continue; }
            var services = await device.GetGattServicesForUuidAsync(BatteryService, BluetoothCacheMode.Uncached);
            results.Add($"{candidate.Name}: {device.ConnectionStatus}, battery-service={services.Status}, count={services.Services.Count}");
            foreach (var service in services.Services) service.Dispose();
        }
        return results.Count == 0 ? "no paired match" : string.Join("; ", results);
    }

    public static async Task<int?> ReadAsync(params string[] deviceNames)
    {
        var devices = await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true));
        foreach (var candidate in devices.Where(d => deviceNames.Contains(d.Name, StringComparer.OrdinalIgnoreCase)))
        {
            using var device = await BluetoothLEDevice.FromIdAsync(candidate.Id);
            if (device is null) continue;

            var services = await device.GetGattServicesForUuidAsync(BatteryService, BluetoothCacheMode.Uncached);
            if (services.Status != GattCommunicationStatus.Success) continue;

            foreach (var service in services.Services)
            {
                using (service)
                {
                    var characteristics = await service.GetCharacteristicsForUuidAsync(BatteryLevel, BluetoothCacheMode.Uncached);
                    if (characteristics.Status != GattCommunicationStatus.Success) continue;

                    foreach (var characteristic in characteristics.Characteristics)
                    {
                        var result = await characteristic.ReadValueAsync(BluetoothCacheMode.Uncached);
                        if (result.Status != GattCommunicationStatus.Success || result.Value.Length < 1) continue;
                        var value = DataReader.FromBuffer(result.Value).ReadByte();
                        if (value <= 100) return value;
                    }
                }
            }
        }

        return null;
    }
}
