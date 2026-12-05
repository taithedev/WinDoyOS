# WinDoyOS

A native C# / WPF desktop environment running inside Windows 10/11. Inspired by macOS, with original branding and a procedural pink ASCII flower boot animation.

## Run
Install the .NET 8 SDK on Windows, then:
```powershell
dotnet run --project WinDoyOS.csproj
```
Approve the standard Windows UAC prompt when launching the executable. For a published executable:
```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
The output is under bin/Release/net8.0-windows/win-x64/publish/.

## Features
- 30-second animated boot presentation with skip option.
- Desktop, menu bar, dock, launchpad, clock and draggable internal windows.
- Minimize, maximize, close and reopen windows; F11 fullscreen toggle.
- File browser with directory navigation, small text-file previews and empty-file creation.
- Persistent notes, theme and wallpaper preferences.
- Calculator, built-in terminal commands, network interface information and read-only process viewer.
- Control Center, restart presentation and exit back to Windows.

Close other applications manually if you want a cleaner session. WinDoyOS never kills other applications, replaces Explorer or changes Windows boot settings. The administrator prompt is requested by the application manifest; no actual kernel or macOS environment is installed. The boot sequence is a visual presentation, not a real operating-system boot.

Windows runtime testing is required. Version 0.1.0 is a foundation, not a complete macOS replacement.
