# Architecture

FlowOS uses the Debian 13 Linux kernel and userspace, systemd, live-build, and KDE Plasma 6. It is a distribution, not an independently implemented kernel. KWin owns desktop window compositing and input; FlowGlass implements a separate material renderer in Qt Quick. Its shader samples a live scene texture using rounded signed-distance boundaries, edge gradients, offset sampling, spectral dispersion and a 25-tap weighted blur. It does not access other applications' window buffers or bypass Wayland isolation. Native system glass uses KWin blur; global refraction would require a reviewed compositor-level implementation.

The KDE desktop is not the Flow Center application. KDE provides actual window management, lock screen, accessibility, system settings, power, networking and local user accounts. Flow Center is a native utility. Wine uses the current user's rights and an ordinary prefix; neither elevated execution nor kernel-level Windows driver support is provided.

Storage is Linux-native, with UDisks/Partition Manager and mounted volume statistics. Live mode is volatile unless explicitly configured for persistence. A separate VM is the recommended test target.
