#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
"$SCRIPT_DIR/build_macos.sh"

TARGET_APPS="$HOME/Applications"
mkdir -p "$TARGET_APPS"
DST_APP="$TARGET_APPS/PiggyBar.app"

pkill -x PiggyBar >/dev/null 2>&1 || true
sleep 0.3

rm -rf "$DST_APP"
cp -R "$SCRIPT_DIR/build/PiggyBar.app" "$DST_APP"

PLIST="$HOME/Library/LaunchAgents/com.piggybar.agent.plist"
mkdir -p "$(dirname "$PLIST")"
cat > "$PLIST" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>Label</key>
    <string>com.piggybar.agent</string>
    <key>ProgramArguments</key>
    <array>
        <string>$DST_APP/Contents/MacOS/PiggyBar</string>
    </array>
    <key>RunAtLoad</key>
    <true/>
</dict>
</plist>
EOF

launchctl unload "$PLIST" >/dev/null 2>&1 || true
launchctl load "$PLIST" >/dev/null 2>&1 || true
open "$DST_APP"

echo "[+] Installed and started: $DST_APP"
