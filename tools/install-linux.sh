#!/usr/bin/env bash
# Copy Userland to ~/Games/Userland and add it to the app launcher (Linux, freedesktop launchers).
# The game is one offline HTML file opened as a Chrome app; the native Linux build is added too when it was built
# (node tools/build.mjs --linux).
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
dest="$HOME/Games/Userland"
apps="$HOME/.local/share/applications"
icons="$HOME/.local/share/icons/hicolor"
mkdir -p "$dest" "$apps" "$icons/scalable/apps" "$icons/512x512/apps"
install -m 644 "$here/userland.html" "$dest/userland.html"
install -m 644 "$here/icon/userland.svg" "$icons/scalable/apps/userland-game.svg"
install -m 644 "$here/icon/userland-512.png" "$icons/512x512/apps/userland-game.png"
browser="$(command -v google-chrome || command -v chromium || command -v chromium-browser || true)"
if [ -n "$browser" ]; then exec_line="$browser --app=file://$dest/userland.html --start-maximized"; else exec_line="xdg-open $dest/userland.html"; fi
cat > "$apps/userland-game.desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Userland
GenericName=Linux exploration adventure
Comment=A Red Hat adventure: a new process explores a Linux system, finds commands as tools and calms a hung daemon
Exec=$exec_line
Icon=userland-game
Terminal=false
Categories=Game;AdventureGame;
Keywords=game;adventure;Linux;systemd;RHEL;Red Hat;
DESKTOP
cat > "$apps/userland-booth.desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Userland Booth
GenericName=Userland in booth mode
Comment=Full-screen booth mode for events: attract screen, a 3-minute route, today's top 10, idle reset. Leave with Alt+F4; staff menu Ctrl+Alt+S
Exec=${browser:-google-chrome} --kiosk "--app=file://$dest/userland.html?booth"
Icon=userland-game
Terminal=false
Categories=Game;AdventureGame;
Keywords=game;booth;kiosk;event;Red Hat;
DESKTOP
if [ -x "$here/build/linux/Userland.x86_64" ]; then
  rm -rf "$dest/native"; mkdir -p "$dest/native"; cp -a "$here/build/linux/." "$dest/native/"
  cat > "$apps/userland-native.desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Userland (native)
GenericName=Linux exploration adventure
Comment=Userland as a native Linux app, no browser needed
Exec=$dest/native/Userland.x86_64
Icon=userland-game
Terminal=false
Categories=Game;AdventureGame;
DESKTOP
fi
command -v update-desktop-database >/dev/null && update-desktop-database "$apps" || true
command -v gtk-update-icon-cache >/dev/null && gtk-update-icon-cache -f -t "$icons" 2>/dev/null || true
echo "Installed to $dest. Look for Userland and Userland Booth in your app launcher."
