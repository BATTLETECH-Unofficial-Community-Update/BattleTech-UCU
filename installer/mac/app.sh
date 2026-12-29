#!/bin/bash
# Signs the ucu tools that build.ps1 published and wraps each in "BattleTech UCU Setup.app", the download a Mac player
# double-clicks: no Terminal. macOS only (the public repository's .github/workflows/mac-setup.yml runs it).
#   bash app.sh <folder build.ps1 wrote> <out folder, new>
# Out: osx-arm64/ and osx-x64/, each with the signed ucu and ucu-setup-macos-<arm64|intel>.zip, where the Release Manager's
# Mac release tab looks for both (PublishCli.PrepareMac).
# UCU_UNITY7=true: the Unity 7 tool only (Apple silicon), as ucu-setup-macos-arm64-u7.zip.
# Notarized when MAC_SIGN_IDENTITY ("Developer ID Application: ..." in the keychain), NOTARY_KEY (a .p8 file) and
# NOTARY_KEY_ID are set, with NOTARY_ISSUER for a team key (an individual key has none). Without an identity everything
# is signed ad-hoc: that checks the build, and PrepareMac refuses such a zip (it has no stapled ticket).
set -euo pipefail
BUILD=$(cd "$1" && pwd); mkdir -p "$2"; OUT=$(cd "$2" && pwd); HERE=$(cd "$(dirname "$0")" && pwd)
NAME="BattleTech UCU Setup.app"
VERSION=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$HERE/UcuMac.csproj")
[ -n "$VERSION" ] || { echo "no <Version> in UcuMac.csproj"; exit 1; }
IDENTITY=${MAC_SIGN_IDENTITY:-}
NOTARIZE=0
if [ -n "$IDENTITY" ]; then
    : "${NOTARY_KEY:?a signing identity without NOTARY_KEY: a signed but unnotarized app is not made}"
    : "${NOTARY_KEY_ID:?}"
    AUTH=(--key "$NOTARY_KEY" --key-id "$NOTARY_KEY_ID")
    [ -z "${NOTARY_ISSUER:-}" ] || AUTH+=(--issuer "$NOTARY_ISSUER")
    NOTARIZE=1
fi
sign() {
    if [ $NOTARIZE = 1 ]; then codesign --force --options runtime --timestamp --sign "$IDENTITY" "$@"
    else codesign --force --options runtime --sign - "$@"; fi
}
# Runs a command that must stop at the tool's usage message (exit 64): it started, so .NET runs under the hardened runtime.
usage() {
    local code=0 text
    text=$("$@" 2>&1) || code=$?
    if [ $code = 64 ] && printf '%s' "$text" | grep -q 'Usage:'; then echo "ok   started: ${*: -2}"
    else echo "FAIL exit $code from $*"; printf '%s\n' "$text"; exit 1; fi
}

ROWS=("osx-arm64 arm64 arm64" "osx-x64 x86_64 intel")
[ "${UCU_UNITY7:-}" != true ] || ROWS=("osx-arm64 arm64 arm64-u7")
for row in "${ROWS[@]}"; do
    read -r rid arch label <<< "$row"
    echo "== $label"
    dir="$OUT/$rid"; app="$dir/app/$NAME"; zip="$dir/ucu-setup-macos-$label.zip"
    mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
    cp "$HERE/app/ucu.icns" "$app/Contents/Resources/ucu.icns"   # Info.plist's CFBundleIconFile; sealed with the app
    cp "$BUILD/$rid/ucu" "$dir/ucu"
    chmod 755 "$dir/ucu"
    sign --identifier org.btucu.ucu --entitlements "$HERE/app/ucu.entitlements" "$dir/ucu"
    cp "$dir/ucu" "$app/Contents/MacOS/ucu"
    clang -arch "$arch" -mmacosx-version-min=14.0 -O2 -Wall -Wextra -Werror "$HERE/app/setup-stub.c" -o "$app/Contents/MacOS/setup"
    sed "s/@VERSION@/$VERSION/g" "$HERE/app/Info.plist" > "$app/Contents/Info.plist"
    plutil -lint "$app/Contents/Info.plist" "$HERE/app/ucu.entitlements"
    sign "$app"   # signs the stub (the main executable) and seals ucu as nested code, unchanged
    cmp "$dir/ucu" "$app/Contents/MacOS/ucu"
    if [ $NOTARIZE = 1 ]; then
        ditto -c -k --norsrc --keepParent "$app" "$dir/submit.zip"
        xcrun notarytool submit "$dir/submit.zip" "${AUTH[@]}" --wait --timeout 30m --output-format json | tee "$dir/notary.json"
        echo
        if ! grep -q '"status" *: *"Accepted"' "$dir/notary.json"; then
            id=$(sed -n 's/.*"id" *: *"\([0-9a-f-]*\)".*/\1/p' "$dir/notary.json" | head -1)
            [ -n "$id" ] && xcrun notarytool log "$id" "${AUTH[@]}" || true
            echo "FAIL notarization"; exit 1
        fi
        rm "$dir/submit.zip"
        xcrun stapler staple "$app"
        xcrun stapler validate "$app"
        [ -f "$app/Contents/CodeResources" ] || { echo "FAIL stapled, but no Contents/CodeResources ticket (PrepareMac looks for it)"; exit 1; }
    fi
    ditto -c -k --norsrc --keepParent "$app" "$zip"

    # What a player gets: the zip, unpacked.
    fresh=$(mktemp -d)
    ditto -x -k "$zip" "$fresh"
    codesign --verify --deep --strict --verbose=2 "$fresh/$NAME"
    cmp "$dir/ucu" "$fresh/$NAME/Contents/MacOS/ucu"
    if [ $NOTARIZE = 1 ]; then
        xattr -w com.apple.quarantine "0081;00000000;Safari;" "$fresh/$NAME"
        spctl -a -vv -t exec "$fresh/$NAME"   # fails the run unless Gatekeeper accepts a quarantined copy
        xattr -d com.apple.quarantine "$fresh/$NAME"
    else
        echo "ad-hoc: Gatekeeper is not asked (it refuses every ad-hoc download)"
    fi
    if [ "$arch" = "$(uname -m)" ] || arch -"$arch" /usr/bin/true 2>/dev/null; then
        usage "$dir/ucu"
        usage "$fresh/$NAME/Contents/MacOS/setup" --bogus
        # The launcher ucu puts into an install (MacLauncher.PlaceBundle): this app's files under the launcher's name.
        copy="$fresh/copy/BattleTech UCU Launcher.app"
        mkdir -p "$fresh/copy" && cp -R "$fresh/$NAME" "$copy"
        codesign --verify --deep --strict "$copy"
        usage "$copy/Contents/MacOS/setup" --bogus
    else
        echo "skip: this runner can't run $arch"
    fi
    if [ "$arch" = "$(uname -m)" ]; then
        open -n "$fresh/$NAME"
        sleep 20
        pgrep -f "$fresh/$NAME/Contents/MacOS/ucu" >/dev/null || pgrep -f "$NAME/Contents/MacOS/ucu" >/dev/null || { echo "FAIL the opened app isn't running"; exit 1; }
        echo "ok   the opened app is running"
        screencapture -x "$OUT/window-$label.png" || echo "no screenshot on this runner"
        pkill -f "$NAME/Contents/MacOS/ucu" || true
    fi
    rm -rf "$dir/app" "$fresh"
    shasum -a 256 "$dir/ucu" "$zip"
done
if [ $NOTARIZE = 1 ]; then echo "NOTARIZED"; else echo "AD-HOC: not for release"; fi
