#!/usr/bin/env bash
# Windows x64 player into Builds/Windows; waits for the result. Tools/build.sh [dev]
o='["DetailedBuildReport"]'; [ "$1" = dev ] && o='["Development","DetailedBuildReport"]'
[ "$1" = wait ] || unity command --project-path . build run --target StandaloneWindows64 --output-path Builds/Windows/TheArchitects.exe --options "$o" --confirm 2>&1 | head -5
# The first build on a machine compiles shaders for an hour or more; progress is in Logs/Editor.log ("variants ready"). Tools/build.sh wait: only wait for a build already running.
for i in $(seq 1 720); do sleep 10; s=$(unity command --project-path . build status 2>/dev/null); echo "$s" | grep -qiE "^status: *(succeeded|failed|completed|cancel|error)" && break; done; echo "$s" | head -30
echo "$s" | grep -qiE "^status: *(succeeded|completed)" || { echo "NOT BUILT"; exit 1; }
