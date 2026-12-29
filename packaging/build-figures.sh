#!/usr/bin/env bash
#
# Renders the SVG figure sources in figures/ to high-resolution PNGs in images/,
# and writes the accessibility descriptions in data/figure-descriptions.json from
# each SVG's <desc> element.
#
# Two themed variants are produced for each figure, on a transparent background,
# so the diagram reads cleanly on either theme without a hard white box:
#
#   <name>.light.png   black ink, for light themes
#   <name>.dark.png    white ink, for dark themes
#
# The SVG masters are monochrome, so the build swaps the ink colour (#000000) to
# make the dark variant. The SVGs are the source of truth for the question
# figures: edit those and re-run this script. Never edit the generated PNGs or
# figure-descriptions.json by hand.
#
# ImageMagick's 'convert' is used, matching the screenshot tooling. The figures
# are rendered several times larger than the original scans so they stay crisp on
# high-DPI displays.
#
# Usage:
#   ./packaging/build-figures.sh
set -euo pipefail

cd "$(dirname "$0")/.."

INK_LIGHT="#000000"
INK_DARK="#ffffff"

shopt -s nullglob
figures=(figures/*.svg)
if [ "${#figures[@]}" -eq 0 ]; then
  echo "build-figures: no SVG files found in figures/" >&2
  exit 1
fi

render() {
  local svg="$1" ink="$2" out="$3" tmp
  tmp="$(mktemp --suffix=.svg)"
  sed "s/${INK_LIGHT}/${ink}/g" "${svg}" > "${tmp}"
  convert -background none -density 576 "${tmp}" "${out}"
  rm -f "${tmp}"
}

for svg in "${figures[@]}"; do
  name="$(basename "${svg%.svg}")"
  render "${svg}" "${INK_LIGHT}" "images/${name}.light.png"
  render "${svg}" "${INK_DARK}" "images/${name}.dark.png"
  echo "rendered ${svg} -> images/${name}.light.png, images/${name}.dark.png" \
       "($(identify -format '%wx%h' "images/${name}.light.png"))"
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
