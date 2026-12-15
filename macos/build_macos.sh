#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
SRC_DIR="$SCRIPT_DIR/Sources"
BUILD_DIR="$SCRIPT_DIR/build"
APP_DIR="$BUILD_DIR/PiggyBar.app"
CONTENTS_DIR="$APP_DIR/Contents"
MACOS_DIR="$CONTENTS_DIR/MacOS"

if ! command -v swiftc >/dev/null 2>&1; then
  echo "[!] swiftc not found. Install macOS Command Line Tools via: xcode-select --install"
  exit 1
fi

rm -rf "$APP_DIR"
mkdir -p "$MACOS_DIR"

SWIFT_FILES=(
  "$SRC_DIR/Models.swift"
  "$SRC_DIR/PixelPigs.swift"
  "$SRC_DIR/MacSystemControls.swift"
  "$SRC_DIR/MacTelemetry.swift"
  "$SRC_DIR/StatusBarView.swift"
  "$SRC_DIR/QuickControlsPopover.swift"
  "$SRC_DIR/StudioWindow.swift"
  "$SRC_DIR/UpdateChecker.swift"
  "$SRC_DIR/main.swift"
)

FRAMEWORKS=(
  -framework AppKit
  -framework Foundation
  -framework CoreGraphics
  -framework IOKit
  -framework CoreAudio
  -framework AudioToolbox
  -framework CoreWLAN
)

ARCH="$(uname -m)"
echo "[*] Compiling PiggyBar.app ($ARCH)..."
swiftc -O -target "${ARCH}-apple-macos12.0" "${FRAMEWORKS[@]}" -o "$MACOS_DIR/PiggyBar" "${SWIFT_FILES[@]}"
cp "$SCRIPT_DIR/Info.plist" "$CONTENTS_DIR/Info.plist"
chmod +x "$MACOS_DIR/PiggyBar"

if command -v codesign >/dev/null 2>&1; then
  codesign --force --deep --sign - "$APP_DIR" >/dev/null 2>&1 || true
fi

echo "[+] Built: $APP_DIR"
