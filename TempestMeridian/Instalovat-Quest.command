#!/bin/bash
# Double-click to deploy the local test build to one authorized Quest over USB.
set -euo pipefail
cd "$(dirname "$0")"
version=$(awk '/^m_EditorVersion:/ {print $2}' ProjectSettings/ProjectVersion.txt)
adbTool="${ADB:-/Applications/Unity/Hub/Editor/$version/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb}"
if [[ ! -x "$adbTool" ]]; then adbTool=$(command -v adb || true); fi
if [[ ! -x "$adbTool" ]]; then echo "Chybí Android Platform Tools. Doinstaluj podporu Androidu v Unity Hubu."; exit 1; fi
apk="Builds/TEMPEST Meridian.apk"
if [[ ! -s "$apk" ]]; then echo "Chybí $apk. V Unity spusť TEMPEST: Meridian > Build Quest APK."; exit 1; fi
if [[ $# -gt 1 || ( $# -eq 1 && $1 != --check ) ]]; then echo "Použití: $0 [--check]"; exit 1; fi
devices=$("$adbTool" devices -l)
if grep -q 'unauthorized' <<<"$devices"; then
    echo "V brýlích povol ladění přes USB tomuto počítači a spusť instalaci znovu."
    exit 2
fi
count=$(awk '$2=="device" {n++} END {print n+0}' <<<"$devices")
if [[ "$count" != 1 ]]; then
    echo "Připoj jeden Quest datovým kabelem, zapni vývojářský režim a povol ladění USB v brýlích."
    exit 2
fi
serial=$(awk '$2=="device" {print $1}' <<<"$devices")
model=$("$adbTool" -s "$serial" shell getprop ro.product.model | tr -d '\r')
case "$model" in
    "Quest 2"|"Quest 3"|"Quest 3S"|"Meta Quest 2"|"Meta Quest 3"|"Meta Quest 3S"|"Oculus Quest 2") ;;
    *) echo "Připojené zařízení není rozpoznané jako Quest 2 nebo 3. Instalace se nespustila."; exit 3 ;;
esac
echo "Připojeno: $model"
if [[ "${1:-}" == "--check" ]]; then exit 0; fi
echo "TEMPEST: Meridian"
echo "Poslední meteorologická stanice"
echo "Instaluji hru…"
"$adbTool" -s "$serial" install -r "$apk"
echo "Spouštím TEMPEST: Meridian. Nová hra začíná ve věži."
"$adbTool" -s "$serial" shell am start -n studio.cirrus.tempestworks/com.unity3d.player.UnityPlayerGameActivity
