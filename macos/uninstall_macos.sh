#!/usr/bin/env bash
set -euo pipefail

pkill -x PiggyBar >/dev/null 2>&1 || true

PLIST="$HOME/Library/LaunchAgents/com.piggybar.agent.plist"
if [ -f "$PLIST" ]; then
  launchctl unload "$PLIST" >/dev/null 2>&1 || true
  rm -f "$PLIST"
fi

rm -rf "$HOME/Applications/PiggyBar.app"

if [ "${1:-}" = "--remove-settings" ]; then
  defaults delete com.piggybar.macos >/dev/null 2>&1 || true
fi

echo "[+] PiggyBar uninstalled cleanly."
