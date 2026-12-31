#!/usr/bin/env bash
# Play Mode must be running. The test bot plays each seed through the real presentation: Tools/soak.sh <timescale> <seed>[:Entity[:team size[:Aim[:Site[:bound|meeting]]]]]...
s=$1; shift; mkdir -p Temp/auto; rm -f Temp/auto/*; touch Temp/auto/log.txt; n=0
for seed in "$@"; do echo "${seed%%:*} $s $( [ "${seed#*:}" != "$seed" ] && echo ${seed#*:} | tr : " ")" > Temp/auto.txt; Tools/ucmd.sh eval AgentScripts/AutoPlay.cs 60 | head -3; n=$((n+1)); for i in $(seq 1 150); do [ "$(wc -l < Temp/auto/log.txt)" -ge $n ] && break; sleep 1; done; done; cat Temp/auto/log.txt
