#!/bin/bash
# Compiles the real game sources against a minimal UnityEngine stub and runs every suite.
cd "$(dirname "$0")"
status=0
for t in test:build.sh grid:build_grid.sh card:build_card.sh entropy:build_entropy.sh citadel:build_citadel.sh ui:build_ui.sh fit:build_fit.sh world:build_world.sh; do
  name=${t%%:*}; script=${t##*:}
  bash $script | head -5
  result=$(mono $name.exe 2>&1 | tail -1)
  echo "== $name: $result"
  [ "$result" = "ALL PASSED" ] || status=1
done
exit $status
