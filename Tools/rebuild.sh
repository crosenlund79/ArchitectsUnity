#!/usr/bin/env bash
# Stop Play Mode, compile, optionally rebuild a scene ("scene Chapel"; Farmhouse when no name is given), then start Play Mode again.
P="--project-path ."; unity command $P editor.playmode stop >/dev/null 2>&1; Tools/ucmd.sh compile | grep errors | cut -c1-2500
[ "$1" = scene ] && unity command $P script eval "return Architects.Editor.SiteBuilder.Build(\"${2:-Farmhouse}\");" --timeout 580 | cut -c1-500
[ "$1" = art ] && unity command $P script eval "return Architects.Editor.PresentationBuilder.Build();" --timeout 580 | cut -c1-500
unity command $P console clear >/dev/null; unity command $P editor.playmode start 2>&1 | head -1 | cut -c1-200; sleep 12
