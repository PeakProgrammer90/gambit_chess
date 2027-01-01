#!/bin/bash
# play.sh [demo] [--hud [fps|normal|full]]
# play.sh shaders
#
# Without demo it builds the game the way players get it. With demo it builds a version for showing and testing:
# every door is open, nothing is saved, and H lists extra keys.
# --hud starts it with Apple's performance HUD: only the frame rate (fps), Apple's usual selection (normal),
# or everything it can measure (full), which takes a little time in every frame itself. Without a level it is normal.
# Both wait until the game is closed, and both run as fast as the finished game.
# shaders plays through the whole game by itself, which takes about five minutes, and writes down which shaders it needs,
# so that the game can prepare them at the start. Do this again after adding a shader, a material or an effect.
# Everything else stays in the folder Builds next to this file. Works while the project is open in Unity.
set -euo pipefail

project=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
builds="$project/Builds"
progress="$builds/Progress"
copy="$builds/Unity copy"
log="$builds/build.log"

name=$(sed -n 's/^  productName: //p' "$project/ProjectSettings/ProjectSettings.asset")
version=$(sed -n 's/^m_EditorVersion: //p' "$project/ProjectSettings/ProjectVersion.txt")
unity="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"

show_usage() {
    echo "Use: play.sh [demo] [--hud [fps|normal|full]]"
    echo "     play.sh shaders"
    exit 1
}

demo=0
record=0
hud=0
level=normal
while [ $# -gt 0 ]; do
    case "$1" in
        demo) demo=1 ;;
        shaders) record=1 ;;
        --hud)
            hud=1
            case "${2:-}" in
                fps|normal|full) level=$2; shift ;;
            esac ;;
        *) show_usage ;;
    esac
    shift
done

# The names of the metrics are in "man MetalPerformanceHUD". Its named layouts, such as Full, leave the HUD empty on macOS 27.2.
metrics=device,layersize,memory,gamemode,fps,gputime,frameinterval,frameintervalgraph
timeline=0
case $level in
    fps) metrics=fps ;;
    full)
        metrics=device,rosetta,layersize,layerscale,memory,refreshrate,thermal,gamemode,framenumber,fps,fpsgraph
        metrics=$metrics,gputime,presentdelay,frameinterval,frameintervalgraph,frameintervalhistogram,metalcpu
        metrics=$metrics,shaders,disk,gputimeline,toplabeledcommandbuffers,toplabeledencoders
        timeline=1 ;;
esac

if [ $record = 1 ]; then
    game="$builds/$name Shader Recorder.app"; id="test.your-move-stranger.shaders"; symbols='\n    Standalone: DEMO_BUILD'
elif [ $demo = 1 ]; then
    game="$builds/$name Demo.app"; id="test.your-move-stranger.demo"; symbols='\n    Standalone: DEMO_BUILD'
else
    game="$builds/$name.app"; id="test.your-move-stranger"; symbols="{}"
fi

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
    if [ $record = 1 ]; then
        rm -rf "$system_shaders"
    elif [ -d "$system_shaders" ]; then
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

build=(-quit -buildOSXUniversalPlayer "$game")
if [ $record = 1 ]; then
    build=(-executeMethod YourMoveStranger.Editor.ShaderRecordingBuild.Run -recorder "$game")
fi

start=$SECONDS
if ! "$unity" -batchmode -projectPath "$copy" "${build[@]}" -logFile "$log"; then
    grep -E "error CS|^Error|BuildFailedException" "$log" | sort -u | head -20 || true
    echo "The build failed. The whole log is in $log"
    exit 1
fi
echo "Built in $((SECONDS - start)) seconds."

if [ $record = 1 ]; then
    recording="$builds/Mac.graphicsstate"
    rm -f "$recording"
    echo "The game now plays by itself and closes when it is done. That takes about five minutes."
    open -W "$game" --args -record-shaders "$recording" -logFile "$builds/game.log"
    if [ ! -f "$recording" ]; then
        echo "Nothing was recorded. The whole log is in $builds/game.log"
        exit 1
    fi
    grep "^Recorded" "$builds/game.log" || true
    mv "$recording" "$project/Assets/_Project/Resources/Shaders/Mac.graphicsstate"
    exit 0
fi

if [ $demo = 1 ]; then
    echo "Nothing is saved. Press H in the game for the extra keys."
else
    echo "Progress is kept in $progress"
fi

if [ -d "$shaders" ] && [ ! -d "$system_shaders" ]; then
    mv "$shaders" "$system_shaders"
fi
open -W --env MTL_HUD_ENABLED=$hud --env MTL_HUD_ELEMENTS=$metrics --env MTL_HUD_ENCODER_TIMING_ENABLED=$timeline \
    "$game" --args -logFile "$builds/game.log"
