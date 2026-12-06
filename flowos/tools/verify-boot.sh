#!/bin/bash
set -euo pipefail
iso=$(realpath "$1")
logs=$(dirname "$iso")
firmware=/usr/share/OVMF/OVMF_CODE_4M.fd
vars=/usr/share/OVMF/OVMF_VARS_4M.fd
test -r "$firmware" && test -r "$vars"
cp "$vars" "$logs/OVMF_VARS.fd"
accel=tcg
cpu=max
if test -r /dev/kvm && test -w /dev/kvm; then accel=kvm; cpu=host; fi
qemu-system-x86_64 -machine q35,accel="$accel" -cpu "$cpu" -m 4096 -smp 2 -drive if=pflash,format=raw,readonly=on,file="$firmware" -drive if=pflash,format=raw,file="$logs/OVMF_VARS.fd" -cdrom "$iso" -boot d -vga std -display none -serial "file:$logs/boot-serial.log" -no-reboot -nic user,model=virtio-net-pci >"$logs/qemu.log" 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; rm -f "$logs/OVMF_VARS.fd"' EXIT
for i in $(seq 1 180); do
  if grep -q FLOWOS_DESKTOP_READY "$logs/boot-serial.log" 2>/dev/null; then echo "UEFI live Plasma session reached"; exit 0; fi
  if grep -q FLOWOS_DESKTOP_TIMEOUT "$logs/boot-serial.log" 2>/dev/null || ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 5
done
tail -n 100 "$logs/boot-serial.log" || true
cat "$logs/qemu.log"
exit 1
