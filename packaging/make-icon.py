#!/usr/bin/env python3
"""Generate the application icon (PNG sizes + Windows .ico).

Draws a simple emblem: a radio antenna mast with concentric signal waves and a
check mark, on a deep navy rounded square. Run from the repo root:

    python3 packaging/make-icon.py
"""
from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageDraw

ASSETS = Path(__file__).resolve().parent.parent / "Assets"
NAVY = (31, 41, 55, 255)      # #1F2937
GREEN = (22, 163, 74, 255)    # #16A34A
WHITE = (255, 255, 255, 255)

# Render large, then downscale for smooth edges.
SIZE = 1024
SS = 2  # supersample factor
W = SIZE * SS


def rounded_square(draw: ImageDraw.ImageDraw, box: tuple[int, int, int, int], radius: int, fill):
    draw.rounded_rectangle(box, radius=radius, fill=fill)


def draw_emblem(scale: int) -> Image.Image:
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    margin = int(W * 0.06)
    rounded_square(d, (margin, margin, W - margin, W - margin), int(W * 0.18), NAVY)

    cx = W // 2

    # Antenna mast: a slim vertical bar near the top centre.
    mast_w = int(W * 0.055)
    mast_top = int(W * 0.20)
    mast_bottom = int(W * 0.50)
    d.rounded_rectangle(
        (cx - mast_w // 2, mast_top, cx + mast_w // 2, mast_bottom),
        radius=mast_w // 2,
        fill=WHITE,
    )

    # Signal waves: concentric arcs opening upward from the mast top.
    origin_y = mast_top + int(W * 0.02)
    for i, r in enumerate((int(W * 0.14), int(W * 0.22), int(W * 0.30))):
        width = int(W * 0.022)
        bbox = (cx - r, origin_y - r, cx + r, origin_y + r)
        # Arc spanning roughly 200 degrees around the top.
        d.arc(bbox, start=200, end=340, fill=WHITE if i % 2 == 0 else GREEN, width=width)

    # Check mark: bold green tick in the lower area.
    pts = [
        (int(W * 0.32), int(W * 0.66)),
        (int(W * 0.45), int(W * 0.78)),
        (int(W * 0.70), int(W * 0.52)),
    ]
    d.line(pts, fill=GREEN, width=int(W * 0.075), joint="curve")
    for p in pts:
        r = int(W * 0.037)
        d.ellipse((p[0] - r, p[1] - r, p[0] + r, p[1] + r), fill=GREEN)

    return img.resize((SIZE, SIZE), Image.LANCZOS)


def main() -> None:
    ASSETS.mkdir(parents=True, exist_ok=True)
    base = draw_emblem(SS)

    # Linux: a set of PNG sizes.
    for size in (16, 24, 32, 48, 64, 128, 256, 512):
        base.resize((size, size), Image.LANCZOS).save(ASSETS / f"icon-{size}.png")

    # Generic icon used by the .desktop file and window.
    base.resize((256, 256), Image.LANCZOS).save(ASSETS / "icon.png")

    # Windows: a multi-resolution ICO.
    base.save(ASSETS / "icon.ico", sizes=[(16, 16), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])

    # Avalonia window icon already referenced as avalonia-logo.ico; also emit our own.
    print("Wrote icon.png, icon-*.png and icon.ico to", ASSETS)


if __name__ == "__main__":
    main()
