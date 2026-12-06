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
mkdir -p config/bootloaders/grub-pc
cp /usr/share/live/build/bootloaders/grub-pc/config.cfg config/bootloaders/grub-pc/config.cfg
cat >> config/bootloaders/grub-pc/config.cfg <<'EOF'

set default=0
set timeout_style=menu
set timeout=5
EOF
mkdir -p config/bootloaders/isolinux
cp /usr/share/live/build/bootloaders/isolinux/isolinux.cfg config/bootloaders/isolinux/isolinux.cfg
sed -i -E '/^[[:space:]]*timeout[[:space:]]/Id' config/bootloaders/isolinux/isolinux.cfg
printf '\nTIMEOUT 50\n' >> config/bootloaders/isolinux/isolinux.cfg
lb config --distribution trixie --architectures amd64 --linux-flavours amd64 --binary-images iso-hybrid --bootloaders "syslinux grub-efi" --uefi-secure-boot enable --debian-installer live --archive-areas "main contrib non-free-firmware" --iso-application "FlowOS" --iso-volume "FlowOS 0.4.2" --bootappend-live "boot=live components splash username=flow hostname=flowos console=tty0 console=ttyS0,115200n8 systemd.show_status=1" --apt-recommends true
lb build
iso=$(find . -maxdepth 1 -name '*.iso' -type f -print -quit)
test -n "$iso"
cp "$iso" /out/FlowOS-amd64.iso
cd /out
sha256sum FlowOS-amd64.iso > SHA256SUMS
xorriso -indev FlowOS-amd64.iso -report_el_torito plain > boot-report.txt 2>&1
grep -qi 'UEFI' boot-report.txt
bash /src/tools/inspect-iso.sh /out/FlowOS-amd64.iso
