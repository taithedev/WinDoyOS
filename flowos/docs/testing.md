# Test matrix

CI compiles the Qt application and shader, builds the live ISO, emits a SHA-256 checksum, and checks ISO UEFI boot metadata. This is not proof of a successful boot.

Manual tests in a new UEFI virtual machine: start the live session, inspect Plymouth, verify keyboard and mouse, launch Firefox and Dolphin, inspect top panel and dock, open Flow Center, check animated shader and volume information, verify Wine's prefix and run a known benign test executable. Test lock/unlock, shutdown, reboot, and suspend. Test the installer only on a disposable virtual disk. Verify native app window decoration and multi-monitor behavior. Never use an existing data disk for an unvalidated build.

Known gaps: 32-bit Wine compatibility, Secure Boot, NVIDIA hardware-specific testing, system-wide refractive glass, account linking, accessibility and installer QA.
