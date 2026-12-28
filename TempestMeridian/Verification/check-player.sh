#!/bin/bash
# Build the interactive smoke test in an isolated project, never in the distributed player.
set -euo pipefail
cd "$(dirname "$0")/.."
project="$PWD"
case "${1:-}" in
    --preview) capture=-recordLever ;;
    --profile) capture=-profileStation ;;
    "") capture= ;;
    *) echo "Use check-player.sh [--preview|--profile]"; exit 2 ;;
esac
version=$(awk '/^m_EditorVersion:/ {print $2}' ProjectSettings/ProjectVersion.txt)
editor="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
work=$(mktemp -d "${TMPDIR:-/tmp}/TempestTest.XXXXXXXX")
echo "Test project and logs: $work"
rsync -a Assets Packages ProjectSettings "$work/"
cp Verification/PlayCheck.cs Verification/TouchCheck.cs Verification/PerformanceCheck.cs "$work/Assets/Tempest/Core/"
"$editor" -batchmode -nographics -projectPath "$work" -buildTarget StandaloneOSX -executeMethod Tempest.Editor.QuestBuild.Mac -quit -logFile "$work/build.log"
if grep -E "Shader error|error CS[0-9]" "$work/build.log"; then
    echo "Unity reported an invalid shader or script."
    exit 1
fi
cd "$work"
app="./Builds/TEMPEST Meridian.app"
executable=$(/usr/libexec/PlistBuddy -c "Print :CFBundleExecutable" "$app/Contents/Info.plist")
"$app/Contents/MacOS/$executable" -screen-width 1600 -screen-height 1000 -screen-fullscreen 0 -tempestCheck ${capture:+"$capture"} -logFile "$work/player.log"
grep 'TEMPEST PLAY CHECK COMPLETE. Errors: 0' "$work/player.log"
if [[ "$capture" == "-profileStation" ]]; then
    grep -E '^(PROFILE|COST) ' "$work/player.log"
    exit 0
fi
mkdir -p "$project/Builds/Captures"
rsync -a Builds/Captures/ "$project/Builds/Captures/"
if [[ "$capture" == "-recordLever" ]]; then
    swift -suppress-warnings "$project/Verification/ReleasePreview.swift" \
        "$work/Builds/LeverCheck" "$work/Builds/78-vypust.mp4"
    cp "$work/Builds/78-vypust.mp4" "$project/Builds/Captures/"
fi
