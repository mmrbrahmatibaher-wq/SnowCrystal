#!/bin/sh
# Renders every 3D sprite with Blender (headless, Cycles CPU) into $1 (default /workspace/deskfx-r3d), then packs them.
set -e
OUT=${1:-/workspace/deskfx-r3d}; mkdir -p "$OUT"; cd "$(dirname "$0")"
B3D_SS=3 blender -b -P penguin3d.py -- "$OUT" walk slide
B3D_SS=2 blender -b -P snow3d.py -- "$OUT"
B3D_SS=2 blender -b -P santa3d.py -- "$OUT"
B3D_SS=2 blender -b -P props3d.py -- "$OUT"
python3 pack3d.py "$OUT"
