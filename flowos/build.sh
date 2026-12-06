#!/bin/bash
set -euo pipefail
umask 022
work=$(mktemp -d /tmp/flowos-build.XXXXXX)
mkdir -p "$work/image/config" /out
cmake -S /src/glass -B "$work/glass" -G Ninja -DCMAKE_BUILD_TYPE=Release
cmake --build "$work/glass" --parallel 2
cp -a /src/image/config/. "$work/image/config/"
target="$work/image/config/includes.chroot"
install -Dm755 "$work/glass/flow-center" "$target/usr/local/bin/flow-center"
find "$target/usr/local/bin" -type f -exec chmod 755 {} +
chmod 755 "$work/image/config/hooks/live/"*.hook.chroot
python3 /src/tools/boot_frames.py "$target/usr/share/plymouth/themes/flowos"
cd "$work/image"
lb config --distribution trixie --architectures amd64 --binary-images iso-hybrid --bootloaders "grub-pc grub-efi" --debian-installer live --archive-areas "main contrib non-free-firmware" --iso-application "FlowOS" --iso-volume "FlowOS 0.4" --bootappend-live "boot=live components quiet splash username=flow hostname=flowos console=tty0 console=ttyS0,115200n8" --apt-recommends true
lb build
iso=$(find . -maxdepth 1 -name '*.iso' -type f -print -quit)
test -n "$iso"
cp "$iso" /out/FlowOS-amd64.iso
cd /out
sha256sum FlowOS-amd64.iso > SHA256SUMS
xorriso -indev FlowOS-amd64.iso -report_el_torito plain > boot-report.txt 2>&1
grep -qi 'UEFI' boot-report.txt
