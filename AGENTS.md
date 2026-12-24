# Repository Guidelines

## Project Structure & Module Organization

This Windows desktop widget displays battery levels for KYSONA Mercury SE, FURYCUBE G9 Pro, and FURYCUBE G13S mice. `MouseBatteryWidget/` contains the .NET 10 Windows Forms application:

- `Program.cs`: application startup, single-instance handling, and diagnostic mode.
- `BatteryWidget.cs`: widget UI, tray menu, polling, and saved preferences.
- `DongleBatteryReader.cs`, `FurycubeDongleBatteryReader.cs`, and `BluetoothBatteryReader.cs`: device-specific battery access. `FurycubeStatus.cs` decodes the shared FURYCUBE dongle frame, including the model byte.
- `Assets/`: PNG and ICO application artwork.

`tools/generate_icon.py` regenerates artwork using Python and Pillow. Root-level `widget-preview*.png` files illustrate the UI. `dist/` holds published output; `bin/` and `obj/` are generated build directories.

## Build, Test, and Development Commands

Run from the repository root on Windows with the .NET 10 SDK:

```powershell
dotnet build MouseBatteryWidget/MouseBatteryWidget.csproj
dotnet run --project MouseBatteryWidget
dotnet run --project MouseBatteryWidget -- --probe probe.txt
dotnet publish MouseBatteryWidget/MouseBatteryWidget.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist
```

These commands compile, launch locally, write hardware diagnostics, and produce the standalone Windows executable, respectively. Run `python tools/generate_icon.py` only when updating artwork; it overwrites the generated assets.

## Coding Style & Naming Conventions

Match existing C# style: four-space indentation, file-scoped `MouseBatteryWidget` namespaces, and braces on separate lines. Use PascalCase for types and methods, camelCase for parameters and private instance fields, and the `Async` suffix for asynchronous methods. Nullable reference types and implicit usings are enabled. Keep hardware access in reader classes and use English for UI text. No repository formatter or lint configuration is present.

## Testing Guidelines

Run `dotnet run --project tests/MouseBatteryWidget.Checks` on Windows for rendering, opacity, dialog actions, and simulated reader failures. No coverage threshold is configured. Build changes and manually verify affected behavior. For reader changes, use `--probe` with the relevant hardware connected. For UI changes, include an updated screenshot in the review.

## Commit & Pull Request Guidelines

This checkout has no Git metadata, so commit conventions cannot be established from history. Use concise, imperative commit subjects. Pull requests should explain the change, link any related issue, and report build results and manual checks, including device model and connection type for hardware changes.

## Agent Instructions

Limit work to the requested scope. Ask before proceeding when requirements are unclear; do not guess or change unrelated areas. Verify the result before declaring completion and state what was checked.
