#!/bin/bash
# Build the interactive smoke test in an isolated project, never in the distributed player.
set -euo pipefail
cd "$(dirname "$0")/.."
project="$PWD"
version=$(awk '/^m_EditorVersion:/ {print $2}' ProjectSettings/ProjectVersion.txt)
editor="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
work=$(mktemp -d "${TMPDIR:-/tmp}/TempestTest.XXXXXXXX")
echo "Test project and logs: $work"
rsync -a Assets Packages ProjectSettings "$work/"
cp Verification/PlayCheck.cs "$work/Assets/Tempest/Core/"
"$editor" -batchmode -nographics -projectPath "$work" -buildTarget StandaloneOSX -executeMethod Tempest.Editor.QuestBuild.Mac -quit -logFile "$work/build.log"
cd "$work"
app="./Builds/TEMPEST Meridian.app"
executable=$(/usr/libexec/PlistBuddy -c "Print :CFBundleExecutable" "$app/Contents/Info.plist")
"$app/Contents/MacOS/$executable" -screen-width 1600 -screen-height 1000 -screen-fullscreen 0 -tempestCheck -logFile "$work/player.log"
grep 'TEMPEST PLAY CHECK COMPLETE. Errors: 0' "$work/player.log"
mkdir -p "$project/Builds/Captures"
rsync -a Builds/Captures/ "$project/Builds/Captures/"
