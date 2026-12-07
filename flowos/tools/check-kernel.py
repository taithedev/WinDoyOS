import hashlib
import pathlib
import re
import struct
import sys


def fail(message):
    raise SystemExit(message)


def digest(path):
    if not path.is_file():
        fail(f"Missing boot payload: {path.name}")
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def validate_aliases(paths, minimum_size):
    hashes = {}
    for path in paths:
        if not path.is_file() or path.stat().st_size < minimum_size:
            fail(f"Missing or truncated boot payload: {path.name}")
        hashes[path.name] = digest(path)
        print(f"{path.name}: {path.stat().st_size} bytes SHA256 {hashes[path.name]}", flush=True)
    if len(set(hashes.values())) != 1:
        fail(f"Boot aliases contain different payloads: {hashes}")
    return set(hashes)


live = pathlib.Path(sys.argv[1])
bios = pathlib.Path(sys.argv[2])
versioned = sorted(live.glob("vmlinuz-*"))
generic = live / "vmlinuz"

if len(versioned) > 1:
    fail(f"Multiple distinct versioned live kernels: {versioned}")
if not versioned and not generic.is_file():
    fail("No live kernel found")

kernel = versioned[0] if versioned else generic
kernels = [kernel]
if versioned and (generic.exists() or generic.is_symlink()):
    kernels.append(generic)

with kernel.open("rb") as stream:
    header = stream.read(4096)
if len(header) < 1024 or header[510:512] != b"\x55\xaa" or header[514:518] != b"HdrS":
    fail("Invalid Linux x86 boot protocol header")
if not struct.unpack_from("<H", header, 0x236)[0] & 1:
    fail("Kernel does not advertise 64-bit support")

generic_initrd = live / "initrd.img"
versioned_initrds = sorted(live.glob("initrd.img-*"))
if versioned:
    version = kernel.name.removeprefix("vmlinuz-")
    initrd = live / ("initrd.img-" + version)
    if not initrd.is_file():
        fail(f"Matching initramfs missing: {initrd.name}")
    if any(path != initrd for path in versioned_initrds):
        fail(f"Unexpected versioned initramfs: {versioned_initrds}")
    initrds = [initrd]
    if generic_initrd.exists() or generic_initrd.is_symlink():
        initrds.append(generic_initrd)
else:
    if versioned_initrds:
        fail("Versioned initramfs present without a matching versioned kernel")
    initrds = [generic_initrd]

kernel_names = validate_aliases(kernels, 4096)
initrd_names = validate_aliases(initrds, 1048576)
print("Linux x86-64 boot protocol header and boot payload aliases verified", flush=True)

bios_configs = sorted(bios.glob("*.cfg"))
configs = bios_configs + [pathlib.Path(p) for p in sys.argv[3:]]
pattern = re.compile(r"/live/((?:vmlinuz|initrd)[a-zA-Z0-9.+_-]*)")
bios_kernel = False
bios_initrd = False
for conf in configs:
    body = conf.read_text(errors="replace")
    refs = set(pattern.findall(body))
    for ref in sorted(refs):
        if ref not in kernel_names | initrd_names:
            fail(f"{conf.name}: missing or unvalidated boot payload /live/{ref}")
    if conf in bios_configs:
        bios_kernel |= bool(refs & kernel_names)
        bios_initrd |= bool(refs & initrd_names)
if not bios_kernel or not bios_initrd:
    fail("BIOS configs do not refer to the validated kernel and initramfs")
print("Boot configuration live kernel references verified", flush=True)
