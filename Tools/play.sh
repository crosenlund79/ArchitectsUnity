#!/usr/bin/env bash
# Drives the game in Play Mode: Tools/play.sh "<verb args>" [wait seconds] [screenshot.png]. Verbs are listed in AgentScripts/Play.cs.
echo "$1" > Temp/play.txt; unity command --project-path . script eval --file AgentScripts/Play.cs --timeout 60 2>&1 | cut -c1-1400; sleep "${2:-0}"; [ -n "$3" ] && Tools/ucmd.sh shot "$3" >/dev/null
