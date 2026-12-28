#!/usr/bin/env python3
"""Helpers for capturing documentation screenshots.

Two jobs:
  * find the vertical centres of the answer rows in a quiz screenshot, so a
    mouse click can land on a chosen row no matter how the question wraps or
    whether a figure is shown;
  * blur a rectangle (used to hide the local database path).

Usage:
  shots.py rows  <image>            # print the row centres, one per line
  shots.py blur  <image> <x0> <y0> <x1> <y1>   # blur a rectangle in place
"""
from __future__ import annotations

import sys

from PIL import Image, ImageFilter

# The answer boxes are drawn with a light border on a dark background. A
# horizontal scan line across the middle of an answer box is therefore light,
# while the gaps between boxes are dark.
BORDER = (209, 213, 219)


def is_light(px: tuple[int, int, int]) -> bool:
    # Treat near-white/near-grey as a box edge, ignoring the dark background.
    return sum(px) > 520


def find_row_bands(path: str) -> list[tuple[int, int]]:
    """Return (top, bottom) for each answer box, ordered top to bottom.

    Answer boxes have a light border drawn right across the window, so a border
    row is a near-continuous run of light pixels. Text rows have only scattered
    light pixels, which this method ignores.
    """
    im = Image.open(path).convert("RGB")
    width, height = im.size

    # Fraction of the row that must be light to count as a box border.
    def border_row(y: int) -> bool:
        light = 0
        total = 0
        for x in range(20, width - 20, 4):
            total += 1
            if is_light(im.getpixel((x, y))):
                light += 1
        return total > 0 and light / total > 0.8

    bands: list[tuple[int, int]] = []
    start: int | None = None
    for y in range(height):
        if border_row(y):
            if start is None:
                start = y
        elif start is not None:
            bands.append((start, y - 1))
            start = None
    if start is not None:
        bands.append((start, height - 1))

    # Each box gives two borders (top and bottom). Pair them into boxes.
    boxes: list[tuple[int, int]] = []
    i = 0
    while i + 1 < len(bands):
        top_y, _ = bands[i]
        bottom_y, _ = bands[i + 1]
        if 28 <= bottom_y - top_y <= 70:
            boxes.append((top_y, bottom_y))
            i += 2
        else:
            i += 1

    # The filter bar near the top can look like a box; the answer boxes are the
    # last four on the screen.
    return boxes[-4:] if len(boxes) >= 4 else []


def find_row_centres(path: str) -> list[int]:
    """Return the vertical centre of each answer box, ordered top to bottom."""
    return [(top + bottom) // 2 for top, bottom in find_row_bands(path)]


def find_button_row(path: str, x: int = 110) -> int | None:
    """Return the vertical centre of the filled button row, or None.

    Button rows have a filled background (mid grey) rather than just a border.
    Scans the column at x below the answer boxes and returns the middle of the
    longest filled run.
    """
    im = Image.open(path).convert("RGB")
    _, height = im.size

    boxes = find_row_bands(path)
    if not boxes:
        return None
    start_scan = boxes[-1][1] + 2

    best: tuple[int, int] | None = None
    run_start: int | None = None
    for y in range(start_scan, height):
        px = im.getpixel((x, y))
        # The button fill is a mid grey, distinct from the dark page and the
        # bright text.
        filled = 35 <= px[0] <= 90 and 35 <= px[1] <= 90 and 35 <= px[2] <= 90
        if filled and run_start is None:
            run_start = y
        elif not filled and run_start is not None:
            if best is None or (y - run_start) > (best[1] - best[0]):
                best = (run_start, y - 1)
            run_start = None
    if run_start is not None and (best is None or (height - run_start) > (best[1] - best[0])):
        best = (run_start, height - 1)

    if best is None:
        return None
    return (best[0] + best[1]) // 2


def feedback_result(path: str) -> str:
    """Return 'correct', 'wrong' or 'unknown' by the feedback text colour.

    The feedback line sits below the answer boxes. A correct answer uses green
    text, a wrong answer red, a skip amber.
    """
    im = Image.open(path).convert("RGB")
    width, height = im.size

    boxes = find_row_bands(path)
    if not boxes:
        return "unknown"
    # Search the strip just below the last answer box for coloured text.
    top = boxes[-1][1] + 4
    bottom = min(height, top + 90)

    green = red = amber = 0
    for y in range(top, bottom):
        for x in range(20, width - 20, 2):
            r, g, b = im.getpixel((x, y))
            if g > 120 and g > r + 40 and g > b + 40:
                green += 1
            elif r > 120 and r > g + 40 and r > b + 40:
                red += 1
            elif r > 140 and 90 < g < 190 and b < 90:
                amber += 1
    if green > 10 and green >= red:
        return "correct"
    if red > 10:
        return "wrong"
    if amber > 10:
        return "skipped"
    return "unknown"


def blur_region(path: str, x0: int, y0: int, x1: int, y1: int, radius: int = 12) -> None:
    im = Image.open(path).convert("RGB")
    region = im.crop((x0, y0, x1, y1))
    region = region.filter(ImageFilter.GaussianBlur(radius))
    im.paste(region, (x0, y0))
    im.save(path)


def main() -> int:
    if len(sys.argv) < 3:
        print(__doc__)
        return 2

    command = sys.argv[1]
    if command == "rows":
        for centre in find_row_centres(sys.argv[2]):
            print(centre)
        return 0

    if command == "bands":
        for top, bottom in find_row_bands(sys.argv[2]):
            print(f"{top} {bottom}")
        return 0

    if command == "button":
        print(find_button_row(sys.argv[2]))
        return 0

    if command == "result":
        print(feedback_result(sys.argv[2]))
        return 0

    if command == "blur":
        _, _, path, x0, y0, x1, y1 = sys.argv
        blur_region(path, int(x0), int(y0), int(x1), int(y1))
        return 0

    print(f"unknown command: {command}", file=sys.stderr)
    return 2


if __name__ == "__main__":
    raise SystemExit(main())
