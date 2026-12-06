#!/bin/bash
set -euo pipefail
iso=$(realpath "$1")
out=$(dirname "$iso")
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
xorriso -indev "$iso" -report_el_torito plain > "$out/boot-report.txt" 2>&1
cat "$out/boot-report.txt"
grep -Eq 'El Torito boot img.*UEFI' "$out/boot-report.txt"
grep -Eq 'El Torito boot img.*BIOS' "$out/boot-report.txt"
xorriso -osirrox on -indev "$iso" -extract /efi.img "$tmp/efi.img"
mdir -i "$tmp/efi.img" ::/EFI/BOOT > "$out/efi-files.txt"
cat "$out/efi-files.txt"
mcopy -i "$tmp/efi.img" ::/EFI/BOOT/BOOTX64.EFI "$tmp/BOOTX64.EFI"
test -s "$tmp/BOOTX64.EFI"
file "$tmp/BOOTX64.EFI" | tee -a "$out/efi-files.txt"
grep -qi 'PE32+' "$out/efi-files.txt"
xorriso -osirrox on -indev "$iso" -extract /boot/grub/grub.cfg "$tmp/grub.cfg" -extract /boot/grub/config.cfg "$tmp/config.cfg"
cat "$tmp/grub.cfg" "$tmp/config.cfg" > "$out/grub-config.txt"
grep -q '^set timeout=5$' "$tmp/config.cfg"
grep -Eq 'linux[[:space:]].*/live/' "$tmp/grub.cfg" || grep -Eq 'source|configfile' "$tmp/grub.cfg"
xorriso -indev "$iso" -ls /live > "$out/live-files.txt" 2>&1
cat "$out/live-files.txt"
grep -q 'vmlinuz' "$out/live-files.txt"
grep -q 'initrd' "$out/live-files.txt"
grep -q 'filesystem.squashfs' "$out/live-files.txt"

mkdir -p "$tmp/live"
while IFS= read -r name; do
    xorriso -osirrox on -indev "$iso" -extract "/live/$name" "$tmp/live/$name"
done < <(sed -nE "s/^'(vmlinuz[^']*|initrd[^']*)'$/\\1/p" "$out/live-files.txt")
xorriso -osirrox on -indev "$iso" -extract /isolinux "$tmp/isolinux"
python3 /src/tools/check-kernel.py "$tmp/live" "$tmp/isolinux" "$tmp/grub.cfg" "$tmp/config.cfg" | tee "$out/kernel-report.txt"
