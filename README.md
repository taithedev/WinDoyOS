# FlowOS — 0.3 developer preview

FlowOS is a bootable desktop Linux distribution based on Debian 13 (trixie), KDE Plasma 6, KWin and Wine. It is no longer designed solely as a Windows application. The previous Windows desktop application and Neon account backend remain in desktop/ and server/ as separate legacy projects.

## Build and try
GitHub Actions: FlowOS ISO → successful build artifacts. The ISO is a live x86-64 system intended for UEFI virtual machines first. The build includes Debian's live installer configuration; installation and hardware support are not yet validated. Use a new virtual disk and avoid modifying existing disks.

For an isolated local build on a Linux host with Docker:
```sh
docker build -t flowos-builder -f flowos/Dockerfile flowos
mkdir -p out
docker run --rm --privileged -v "$PWD/flowos:/src:ro" -v "$PWD/out:/out" flowos-builder
```

## Architecture
- Debian kernel, systemd, live boot, filesystem, network and hardware stack.
- KDE Plasma desktop and KWin compositor, floating dock, top status panel, real native application windows.
- FlowGlass: independent Qt Quick GPU shader with texture sampling, edge distortion, RGB dispersion, soft lighting, blur, and rounded masks. Flow Center demonstrates this on a live scene. KWin provides desktop-wide compositor blur separately.
- Firefox ESR, Dolphin, Konsole, Kate, system settings, disk and filesystem tools.
- Wine prefix at ~/.local/share/flowos/compat/default, containing Wine's virtual C: drive and System32 after initialization. Not Microsoft's System32. Windows compatibility is application-dependent; Windows drivers and many anti-cheat systems are unsupported.
- Local Linux user accounts, normal user privileges, separate per-user files. The old Neon web account service is not yet wired into this OS.

No fixed boot delay. Startup duration depends on hardware. This is an early distribution, not a new kernel or a tested replacement for a production operating system. No claim of Secure Boot support, universal Windows compatibility, or system-wide FlowGlass refraction.

## Source
See flowos/docs/architecture.md and flowos/docs/testing.md. The previous WinDoyOS application remains buildable via its own workflow.
