FROM debian:trixie
ENV DEBIAN_FRONTEND=noninteractive
RUN apt-get update && apt-get install -y --no-install-recommends live-build debootstrap ca-certificates squashfs-tools xorriso grub-pc-bin grub-efi-amd64-bin isolinux syslinux-common syslinux-utils dosfstools mtools file rsync python3 cmake ninja-build g++ qt6-base-dev qt6-declarative-dev qt6-shadertools-dev qt6-shader-baker && rm -rf /var/lib/apt/lists/*
ENTRYPOINT ["/bin/bash","/src/build.sh"]
