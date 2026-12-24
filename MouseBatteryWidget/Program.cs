namespace MouseBatteryWidget;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--probe")
        {
            try
            {
                var mercuryDongle = DongleBatteryReader.ReadAsync().GetAwaiter().GetResult();
                var furycubeDongle = FurycubeDongleBatteryReader.ReadAsync().GetAwaiter().GetResult();
                var mercuryBluetooth = BluetoothBatteryReader.ReadAsync("Mercury SE").GetAwaiter().GetResult();
                var g9Bluetooth = BluetoothBatteryReader.ReadAsync("G9 PRO BT1", "G9 PRO BT2").GetAwaiter().GetResult();
                var g9BluetoothDetails = BluetoothBatteryReader.DiagnoseAsync("G9 PRO BT1", "G9 PRO BT2").GetAwaiter().GetResult();
                File.WriteAllText(args[1], $"mercury-dongle={mercuryDongle?.ToString() ?? "unavailable"}; furycube-dongle={(furycubeDongle is { } d ? $"{d.Model} {d.Level}%" : "unavailable")}; mercury-bluetooth={mercuryBluetooth?.ToString() ?? "unavailable"}; g9-bluetooth={g9Bluetooth?.ToString() ?? "unavailable"}; g9-bluetooth-details={g9BluetoothDetails}");
            }
            catch (Exception ex)
            {
                File.WriteAllText(args[1], $"{ex.GetType().Name}: {ex.Message}");
            }
            return;
        }
        using var singleInstance = new Mutex(true, "Local\\KYSONA_Mercury_SE_Battery_Widget", out var firstInstance);
        if (!firstInstance) return;
        ApplicationConfiguration.Initialize();
        Application.Run(new BatteryWidget());
    }
}
