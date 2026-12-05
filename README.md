# WinDoyOS 0.2.0
A native Windows desktop environment, built with .NET WinForms and Microsoft WebView2. WPF v0.1 source is retained for history; current builds use desktop/WinDoyOS.csproj.

## Download
Extract the entire Windows ZIP from Releases, then run WinDoyOS.exe. Requires Windows 10/11 x64 and Microsoft Edge WebView2 Runtime. Do not move the EXE away from its UI files.

## Features
15-second procedural ASCII flower boot (skippable), full-screen shell, custom SVG icons, live backdrop blur and saturation, draggable/resizable windows, animated dock, launchpad, control center, 100 wallpaper profiles, local notes, text-file creation, read-only activity monitor, calculator and built-in command terminal. Launch installed Firefox and other native Windows applications, or manually select a trusted EXE. Windows programs open as independent Windows windows; this is not a VM or a kernel replacement.

System67 is created at %LOCALAPPDATA%/WinDoyOS/System67 with user-writable folders. Normal Windows user privileges are intentional; apps must not inherit an unnecessarily elevated shell token. No Explorer replacement or forced process termination.

## Accounts
Optional WinDoy ID uses a separate Vercel server and dedicated Neon PostgreSQL database. Passwords are salted scrypt hashes, session tokens are hashed in the database, and the database URL is server-only. Wallpaper preferences sync after login. Guest mode remains usable offline. Account sessions are memory-only in the desktop host; sign in after restarting. Local Windows access is not isolated by cloud accounts.

## Build
dotnet publish desktop/WinDoyOS.csproj -c Release -r win-x64 --self-contained true -o publish

The GitHub workflow validates the theme catalog and JavaScript, compiles the Windows build and packages it into a ZIP. Runtime testing on Windows remains required.
