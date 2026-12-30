#!/usr/bin/env bash
# Thin wrappers around the Unity CLI. usage: Tools/ucmd.sh compile | eval <file> [timeout] | shot <out.png> [w h] | errors | test | only <name>
P="--project-path ."
idle() { for i in $(seq 1 280); do s=$(unity command $P editor status 2>/dev/null); if echo "$s" | grep -q "compiling: false" && echo "$s" | grep -q "domainReloadInProgress: false"; then return; fi; sleep 1; done; }
case "$1" in
  compile) unity command $P script recompile >/dev/null 2>&1; sleep 2; idle; unity command $P script recompile_status | grep -v "warnings: \[\]" | cut -c1-5000 ;;
  eval) unity command $P script eval --file "$2" --timeout "${3:-600}" ${4:-} 2>&1 | cut -c1-12000 ;;
  shot) unity command $P capture game_view --output-path "$2" --width "${3:-1920}" --height "${4:-1080}" 2>&1 | tail -2 ;;
  errors) unity command $P console get --level error 2>&1 | grep -oE '"message":"([^"\\]|\\.){0,600}' | tail -${2:-5} ;;
  only) unity command $P test run --mode editor --filter "$2" 2>&1 | grep -vi "passed" | cut -c1-900 | tail -${3:-25} ;;   # one class or test, e.g. Architects.Tests.SiteTests
  test) unity command $P test run --mode editor --filter-type assembly --filter Architects.Tests.EditMode 2>&1 | tail -${2:-25} ;;
esac
