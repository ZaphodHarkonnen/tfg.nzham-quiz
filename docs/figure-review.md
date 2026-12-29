# Figure recreation review

Some NZART exam questions show a figure. The originals are low-resolution
greyscale JPEG scans; each one has been recreated as a scalable SVG master so it
stays crisp and can be rendered for both the light and dark themes.

This page shows every figure side by side for review:

1. the **original scan** (`images/<name>.jpg`, untouched and authoritative),
2. the recreated illustration for the **light theme** (`images/<name>.light.png`), and
3. the recreated illustration for the **dark theme** (`images/<name>.dark.png`),
   shown on a dark background because it is white ink on a transparent
   background.

The SVG master for each figure lives in `figures/`. The Python-free build script
`packaging/build-figures.sh` renders the two PNGs and the accessibility
descriptions, so edit the SVG and re-run the script rather than editing the PNGs.
See the [developer guide](developer-guide.md) for the full pipeline.

Review the recreated figure against the original, paying particular attention to
the labels: the questions and their answers refer to the numbers, letters and
block names inside the figure, so these must match exactly.

## cwtx — CW transmitter

Master: `figures/cwtx.svg`

![cwtx: original, light theme and dark theme](images/figure-review/cwtx.png)

## digista — digital station

Master: `figures/digista.svg`

![digista: original, light theme and dark theme](images/figure-review/digista.png)

## dipole — dipole antenna

Master: `figures/dipole.svg`

![dipole: original, light theme and dark theme](images/figure-review/dipole.png)

## fmrx — FM receiver

Master: `figures/fmrx.svg`

![fmrx: original, light theme and dark theme](images/figure-review/fmrx.png)

## fmtx — FM transmitter

Master: `figures/fmtx.svg`

![fmtx: original, light theme and dark theme](images/figure-review/fmtx.png)

## hfsta — HF station

Master: `figures/hfsta.svg`

![hfsta: original, light theme and dark theme](images/figure-review/hfsta.png)

## jfet — N-channel junction FET

Master: `figures/jfet.svg`

![jfet: original, light theme and dark theme](images/figure-review/jfet.png)

## mosfet — dual-gate MOSFET

Master: `figures/mosfet.svg`

![mosfet: original, light theme and dark theme](images/figure-review/mosfet.png)

## npn — NPN transistor

Master: `figures/npn.svg`

![npn: original, light theme and dark theme](images/figure-review/npn.png)

## pnp — PNP transistor

Master: `figures/pnp.svg`

![pnp: original, light theme and dark theme](images/figure-review/pnp.png)

## regps — regulated power supply

Master: `figures/regps.svg`

![regps: original, light theme and dark theme](images/figure-review/regps.png)

## ssbrx — SSB/CW receiver

Master: `figures/ssbrx.svg`

![ssbrx: original, light theme and dark theme](images/figure-review/ssbrx.png)

## ssbtx — SSB transmitter

Master: `figures/ssbtx.svg`

![ssbtx: original, light theme and dark theme](images/figure-review/ssbtx.png)

## tetrode — tetrode valve

Master: `figures/tetrode.svg`

![tetrode: original, light theme and dark theme](images/figure-review/tetrode.png)

## yagi — Yagi antenna

Master: `figures/yagi.svg`

![yagi: original, light theme and dark theme](images/figure-review/yagi.png)
