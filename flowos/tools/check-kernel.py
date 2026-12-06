import hashlib
import pathlib
import re
import sys
import struct

live = pathlib.Path(sys.argv[1])
bios = pathlib.Path(sys.argv[2])
kernels = sorted(live.glob("vmlinuz*"))
if len(kernels) != 1:
    raise SystemExit(f"Expected exactly one live amd64 kernel, found {kernels}")
kernel = kernels[0]
with kernel.open("rb") as stream:
    header = stream.read(4096)
if len(header) < 1024 or header[510:512] != b"\x55\xaa" or header[514:518] != b"HdrS":
    raise SystemExit("Invalid Linux x86 boot protocol header")
if not struct.unpack_from("<H", header, 0x236)[0] & 1:
    raise SystemExit("Kernel does not advertise 64-bit support")
version = kernel.name.removeprefix("vmlinuz-")
initrd = live / ("initrd.img-" + version)
if not initrd.is_file() or initrd.stat().st_size < 1048576:
    raise SystemExit("Matching initramfs missing or truncated")
for item in (kernel, initrd):
    with item.open("rb") as stream:
        sha = hashlib.file_digest(stream, "sha256").hexdigest()
    print(f"{item.name}: {item.stat().st_size} bytes SHA256 {sha}")
print("Linux x86-64 boot protocol header verified")
configs = list(bios.glob("*.cfg")) + [pathlib.Path(p) for p in sys.argv[3:]]
for conf in configs:
    body = conf.read_text(errors="replace")
    for ref in re.findall(r"/live/(?:vmlinuz|initrd)[a-zA-Z0-9.+_-]*", body):
        if not (live / pathlib.PurePosixPath(ref).name).is_file():
            raise SystemExit(f"{conf.name}: missing boot payload {ref}")
if not any(kernel.name in p.read_text(errors="replace") for p in bios.glob("*.cfg")):
    raise SystemExit("BIOS config does not refer to the validated kernel")
print("Boot configuration live kernel references verified")
