#!/usr/bin/env bash
# Windows x64 player into Builds/Windows; waits for the result. Tools/build.sh [dev]
o='["DetailedBuildReport"]'; [ "$1" = dev ] && o='["Development","DetailedBuildReport"]'
unity command --project-path . build run --target StandaloneWindows64 --output-path Builds/Windows/TheArchitects.exe --options "$o" --confirm 2>&1 | head -5
for i in $(seq 1 400); do sleep 5; s=$(unity command --project-path . build status 2>/dev/null); echo "$s" | grep -qiE "succeeded|failed|completed|error" && break; done; echo "$s" | head -30
