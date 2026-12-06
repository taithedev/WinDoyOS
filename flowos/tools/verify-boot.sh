#!/bin/bash
set -euo pipefail
iso=$(realpath "$1")
mode=${2:-uefi}
case "$mode" in uefi|bios) ;; *) exit 2;; esac
logs=$(dirname "$iso")/boot-$mode
mkdir -p "$logs"
firmware=/usr/share/OVMF/OVMF_CODE_4M.fd
vars=/usr/share/OVMF/OVMF_VARS_4M.fd
tmp=$(mktemp -d)
firmware_args=()
if [[ "$mode" == uefi ]]; then
    test -r "$firmware" && test -r "$vars"
    cp "$vars" "$tmp/vars.fd"
    firmware_args=(-drive "if=pflash,format=raw,readonly=on,file=$firmware" -drive "if=pflash,format=raw,file=$tmp/vars.fd")
fi
accel=tcg
cpu=max
if test -r /dev/kvm && test -w /dev/kvm; then accel=kvm; cpu=host; fi
echo "Starting $mode ISO boot using $accel"
qemu-system-x86_64 -machine q35,accel="$accel" -cpu "$cpu" -m 4096 -smp 2 "${firmware_args[@]}" -cdrom "$iso" -boot order=d,menu=off -vga std -display none -serial "file:$logs/boot-serial.log" -monitor "unix:$tmp/monitor.sock,server=on,wait=off" -no-reboot -nic user,model=virtio-net-pci >"$logs/qemu.log" 2>&1 &
pid=$!
snapshot(){ python3 - "$tmp/monitor.sock" "$logs/$1.ppm" <<'PY'
import socket,sys,time
try:
    with socket.socket(socket.AF_UNIX,socket.SOCK_STREAM) as s:
        s.settimeout(3)
        s.connect(sys.argv[1])
        s.recv(4096)
        s.sendall(("screendump "+sys.argv[2]+"\n").encode())
        time.sleep(1)
except OSError as e:
    print("Screenshot unavailable:",e)
PY
}
cleanup(){ kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; rm -rf "$tmp"; }
trap cleanup EXIT
for i in $(seq 1 180); do
  if grep -q FLOWOS_DESKTOP_READY "$logs/boot-serial.log" 2>/dev/null; then
    snapshot boot-success
    echo "$mode live Plasma session reached"
    exit 0
  fi
  if grep -q FLOWOS_DESKTOP_TIMEOUT "$logs/boot-serial.log" 2>/dev/null || ! kill -0 "$pid" 2>/dev/null; then break; fi
  if (( i == 5 || i % 12 == 0 )); then
    echo "Boot test: $((i*5)) seconds elapsed"
    tail -n 12 "$logs/boot-serial.log" || true
    snapshot "boot-$((i*5))s"
  fi
  sleep 5
done
snapshot boot-failure
tail -n 200 "$logs/boot-serial.log" || true
cat "$logs/qemu.log"
echo "No verified graphical desktop reached."
exit 1
