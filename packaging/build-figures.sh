#!/usr/bin/env bash
#
# Renders the SVG figure sources in figures/ to high-resolution PNGs in images/,
# and writes the accessibility descriptions in data/figure-descriptions.json from
# each SVG's <desc> element.
#
# The SVGs are the source of truth for the question figures: edit those and
# re-run this script. Never edit the generated PNGs or figure-descriptions.json
# by hand.
#
# ImageMagick's 'convert' is used, matching the screenshot tooling. The figures
# are rendered several times larger than the original scans so they stay crisp on
# high-DPI displays.
#
# Usage:
#   ./packaging/build-figures.sh
set -euo pipefail

cd "$(dirname "$0")/.."

shopt -s nullglob
figures=(figures/*.svg)
if [ "${#figures[@]}" -eq 0 ]; then
  echo "build-figures: no SVG files found in figures/" >&2
  exit 1
fi

for svg in "${figures[@]}"; do
  name="$(basename "${svg%.svg}")"
  out="images/${name}.png"
  convert -density 576 "${svg}" -background white -flatten "${out}"
  echo "rendered ${svg} -> ${out} ($(identify -format '%wx%h' "${out}"))"
done

# Derive the screen-reader descriptions from each SVG's <desc> (or <title>).
python3 - <<'PY'
import glob
import json
import os
import xml.etree.ElementTree as ElementTree

NS = {"svg": "http://www.w3.org/2000/svg"}
descriptions = {}

for path in sorted(glob.glob("figures/*.svg")):
    name = os.path.splitext(os.path.basename(path))[0]
    root = ElementTree.parse(path).getroot()
    node = root.find("svg:desc", NS)
    if node is None:
        node = root.find("svg:title", NS)
    text = " ".join((node.text or "").split()) if node is not None else ""
    if not text:
        raise SystemExit(f"build-figures: {path} has no <desc> or <title>")
    descriptions[name] = text

os.makedirs("data", exist_ok=True)
with open("data/figure-descriptions.json", "w", encoding="utf-8") as handle:
    json.dump(descriptions, handle, ensure_ascii=False, indent=2, sort_keys=True)
    handle.write("\n")

print(f"wrote data/figure-descriptions.json ({len(descriptions)} figure(s))")
PY
