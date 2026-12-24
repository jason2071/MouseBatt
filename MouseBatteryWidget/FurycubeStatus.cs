namespace MouseBatteryWidget;

// Shared 1D57:FA60 dongle family: byte 1 of the status frame names the model.
internal static class FurycubeStatus
{
    private static readonly Dictionary<byte, string> Models = new() { [0xC9] = "G9 Pro", [0x9F] = "G13S" };

    public static (string Model, int Level)? Parse(byte[] report)
    {
        if (report.Length < 5 || report[0] != 0x03 || report[2] != 0x40 ||
            report[3] is not (0x01 or 0x03) || report[4] > 100) return null;
        return Models.TryGetValue(report[1], out var model) ? (model, report[4]) : null;
    }
}
