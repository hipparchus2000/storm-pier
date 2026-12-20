#!/bin/sh
# Import generated shared assets into the Unity project (Linux/macOS).
# Source: ../shared-new-assets (generator + design.json committed there,
# generated binaries gitignored). Destination: ../Assets/SharedNewAssets
# (gitignored - never commit the import). The game runs without this step;
# it only makes the shared assets visible in Unity's Project window.
#
# Usage:  sh unity/import-shared-assets.sh [--link]
set -eu

unity_dir=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
repo_root=$(dirname -- "$unity_dir")
source="$repo_root/shared-new-assets"
dest="$repo_root/Assets/SharedNewAssets"

if [ ! -d "$source" ]; then
  echo "shared-new-assets not found at $source" >&2
  echo "Pull the latest repo (the generator + design.json live there)," >&2
  echo "run its generator if the binaries are missing, then re-run this." >&2
  exit 1
fi

if [ "${1:-}" = "--link" ]; then
  rm -rf "$dest"
  ln -s "$source" "$dest"
  echo "Linked $dest -> $source"
else
  mkdir -p "$dest"
  # Copy contents, excluding VCS metadata; --delete keeps the import in sync
  # when rsync is available, plain cp -R otherwise.
  if command -v rsync >/dev/null 2>&1; then
    rsync -a --delete --exclude '.git' "$source/" "$dest/"
  else
    cp -R "$source/." "$dest/"
    rm -rf "$dest/.git"
  fi
  echo "Copied $source -> $dest"
fi
echo "Open Unity and let it import Assets/SharedNewAssets."
