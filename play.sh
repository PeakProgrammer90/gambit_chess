#!/bin/bash
# play.sh       builds the game the way players get it and starts it with Apple's performance HUD.
# play.sh demo  builds it for showing and testing: every door is open, nothing is saved, and H lists extra keys.
# Both wait until the game is closed, and both run as fast as the finished game.
# Everything stays in the folder Builds next to this file. Works while the project is open in Unity.
set -euo pipefail

project=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
builds="$project/Builds"
progress="$builds/Progress"
copy="$builds/Unity copy"
log="$builds/build.log"

name=$(sed -n 's/^  productName: //p' "$project/ProjectSettings/ProjectSettings.asset")
version=$(sed -n 's/^m_EditorVersion: //p' "$project/ProjectSettings/ProjectVersion.txt")
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"

case "${1:-}" in
    "") game="$builds/$name.app"; id="test.your-move-stranger"; hud=1; symbols="{}" ;;
    demo) game="$builds/$name Demo.app"; id="test.your-move-stranger.demo"; hud=0; symbols='\n    Standalone: DEMO_BUILD' ;;
    *) echo "Use play.sh or play.sh demo."; exit 1 ;;
esac

# Unity and macOS name the files they leave outside this folder after the company and the id above.
# With names of its own, this build never touches what the Unity editor or another build of the game has saved.
company="YMS Test Build"

# Graphics code that macOS has prepared for this Mac. Without it, the next start would stutter like the very first.
shaders="$builds/Shader cache"
system_shaders="$(getconf DARWIN_USER_CACHE_DIR)$id"

remove_leftovers() {
    for domain in "$id" "unity.$company.$name"; do
        defaults delete "$domain" >/dev/null 2>&1 || true
        rm -f "$HOME/Library/Preferences/$domain.plist"
    done
    rm -rf "$HOME/Library/Application Support/$company" "$HOME/Library/Application Support/$id"
    if [ -d "$system_shaders" ]; then
        rm -rf "$shaders"
        mv "$system_shaders" "$shaders"
    fi
}

if [ ! -x "$unity" ]; then
    echo "Unity $version is missing. Install it in the Unity Hub."
    exit 1
fi

if pgrep -f "$game/Contents/MacOS/" >/dev/null; then
    echo "The game is still running. Close it first."
    exit 1
fi

mkdir -p "$progress" "$copy"
trap remove_leftovers EXIT

# Unity opens a project only once, so the build uses a copy. Its Library stays, which makes the next build faster.
echo "Building $(basename "$game" .app). Only saved changes are in it."
for folder in Assets Packages ProjectSettings; do
    rsync -a --delete "$project/$folder/" "$copy/$folder/"
done
sed -i '' -e "s/^  companyName: .*/  companyName: $company/" \
    -e "s/^    Standalone: com\\..*/    Standalone: $id/" \
    -e "s/^  scriptingDefineSymbols: {}/  scriptingDefineSymbols: $symbols/" \
    -e 's/^  submitAnalytics: .*/  submitAnalytics: 0/' "$copy/ProjectSettings/ProjectSettings.asset"

start=$SECONDS
if ! "$unity" -batchmode -quit -projectPath "$copy" -buildOSXUniversalPlayer "$game" -logFile "$log"; then
    grep -E "error CS|^Error|BuildFailedException" "$log" | sort -u | head -20 || true
    echo "The build failed. The whole log is in $log"
    exit 1
fi
echo "Built in $((SECONDS - start)) seconds."
if [ "${1:-}" = demo ]; then
    echo "Nothing is saved. Press H in the game for the extra keys."
else
    echo "Progress is kept in $progress"
fi

if [ -d "$shaders" ] && [ ! -d "$system_shaders" ]; then
    mv "$shaders" "$system_shaders"
fi
open -W --env MTL_HUD_ENABLED=$hud "$game" --args -logFile "$builds/game.log"
