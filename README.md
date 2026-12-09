# FlowOS — 0.4.3 developer preview

FlowOS is a bootable desktop Linux distribution based on Debian 13 (trixie), KDE Plasma 6, KWin and Wine. It is no longer designed solely as a Windows application. The previous Windows desktop application and Neon account backend remain in desktop/ and server/ as separate legacy projects.

## Build and try
[Download the latest verified ISO from GitHub Actions](https://github.com/taithedev/WinDoyOS/actions/workflows/flowos.yml). Open a successful run and download its FlowOS-amd64 artifact. Extract the ZIP on Windows and select FlowOS-amd64.iso in your virtual machine. No local Linux, WSL, or Docker is required to use the ISO. The ISO is a live x86-64 system intended for UEFI virtual machines first. The build includes Debian's live installer configuration; installation and hardware support are not yet validated. Use a new virtual disk and avoid modifying existing disks.

For an isolated local build on a Linux host with Docker:
```sh
docker build -t flowos-builder -f flowos/Dockerfile flowos
mkdir -p out
docker run --rm --privileged -v "$PWD/flowos:/src:ro" -v "$PWD/out:/out" flowos-builder
```

### Verify on Windows
After extracting the artifact, run the following in PowerShell inside the extracted folder:
```powershell
Get-FileHash .\FlowOS-amd64.iso -Algorithm SHA256
Get-Content .\SHA256SUMS
```
The hashes must match. Alternatively run the repository's `flowos/tools/Verify-ISO.ps1` with `-Directory` pointing to the extracted folder. Test in a new 64-bit UEFI VM with no existing data disk; 4 GB RAM is recommended for initial testing.

## Architecture
- Debian kernel, systemd, live boot, filesystem, network and hardware stack.
- KDE Plasma desktop and KWin compositor, floating dock, top status panel, real native application windows.
- FlowGlass: independent Qt Quick GPU shader with texture sampling, edge distortion, RGB dispersion, soft lighting, blur, and rounded masks. Flow Center demonstrates this on a live scene. KWin provides desktop-wide compositor blur separately.
- Firefox ESR, Dolphin, Konsole, Kate, system settings, disk and filesystem tools.
- Wine prefix at ~/.local/share/flowos/compat/default, containing Wine's virtual C: drive and System32 after initialization. Not Microsoft's System32. Windows compatibility is application-dependent; Windows drivers and many anti-cheat systems are unsupported.
- Local Linux user accounts, normal user privileges, separate per-user files. Flow ID connects to the existing Neon-backed HTTPS account service in Flow Center. Sign in, create an account, sync appearance or sign out. Cloud accounts are optional and separate from Linux users.

No fixed boot delay. Startup duration depends on hardware. This is an early distribution, not a new kernel or a tested replacement for a production operating system. No claim of Secure Boot support, universal Windows compatibility, or system-wide FlowGlass refraction.

## Source
See flowos/docs/architecture.md and flowos/docs/testing.md. The previous WinDoyOS application remains buildable via its own workflow.

## Boot verification
CI now starts the generated ISO using QEMU and OVMF, waits for a live Plasma desktop and a successful Flow Center startup smoke test in both UEFI and BIOS modes and uploads the ISO only if that check passes. This is not hardware or installer certification. Cloud session credentials stay in memory and the database password stays server-side.
