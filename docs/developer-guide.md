# Developer guide

This guide covers building, testing, packaging and the internal layout of the
NZART quiz application. For using the application, see the
[user guide](user-guide.md).

## Requirements

- .NET SDK 10.0 or later (`dotnet --version`).
- A desktop session (X11 or Wayland) to run the graphical application.

No system GUI packages (GTK, Qt) are required — Avalonia renders via Skia.

## Build and run

```bash
# From the repository root
dotnet run                      # build and launch
```

To produce a release build and run it:

```bash
dotnet build -c Release
dotnet bin/Release/net10.0/nzart-quiz.dll
```

To publish a self-contained binary for distribution:

```bash
dotnet publish -c Release -r linux-x64 --self-contained
```

Optionally pass a path to a different question bank as the first argument:

```bash
dotnet run -- /path/to/nzart.json
```

Passing `--stats` opens the application on the statistics screen instead of the
quiz.

## Running the tests

The test harness is a dependency-free console program; it needs no test
framework.

```bash
dotnet run --project tests/SmokeTests -c Release
```

It groups checks by area — loader, figures, store, migration, quiz engine, exam
building, exam scoring, the view models and the shared components — and prints a
heading and a pass or fail count per group, then a total. It exits non-zero when
any check fails.

Each group is a small static class with a `Run(TestRunner, TestContext)` method in
`tests/SmokeTests/`, and they are listed in `Program.cs`. To test a new behaviour,
add `runner.Check("what it should do", condition)` to the matching group, or
`runner.CheckThrows<TException>("...", () => ...)` for an expected failure.

Every behaviour change needs a check. Keep tests independent of the machine: use
`TestContext.NewDatabasePath()` for temporary databases and fixed seeds for
anything random, as the existing groups do.

## Layout

```
nzart-quiz/
├── Models/              Question model
├── Services/            Data loading, statistics store, quiz selection, embedded resources
├── ViewModels/          MVVM view models (no Avalonia dependency — unit-testable)
├── Views/               Avalonia XAML views
├── data/                nzart.json (question bank) and figure-descriptions.json
├── figures/             SVG masters for the question figures (source of truth)
├── images/              Figure images: rendered .png plus the original .jpg scans
├── Assets/              Application icons
├── docs/                This guide, the user guide and design notes
├── packaging/           Installer scripts, version helper, screenshot and figure tools
├── tools/               Developer utilities (screenshot data seeder)
├── .github/workflows/   Release pipeline
└── tests/SmokeTests/    Test harness
```

The question bank and figures are compiled into the binary as embedded
resources, so an installed copy runs without any nearby data folder. They are
still read from disk when an explicit path is supplied.

## Keyboard shortcuts

The quiz's keyboard shortcuts — answer with a number key (1-9, top row or numeric
keypad) or a letter key (a-f), **S** to skip, and **Enter** or **Space** to
continue — are declared as `KeyBinding` components in `Views/MainWindow.axaml`
rather than handled in code. They are set on the window so that they work
whatever currently has focus, and they call the quiz view model's commands.

Because they are window-wide, each command is gated on the quiz being the screen
on display (`QuizViewModel.IsActive`, kept in step by `MainViewModel`), so the
shortcuts do nothing while the statistics or practice exam screen is showing.
Commands that also have a button carry a `CanExecute` condition — for example
*next question* only runs once the question has been answered.

The top navigation buttons also have access keys (`Alt+P`, `Alt+E`, `Alt+S`),
declared with an underscore in their `Content` and described with
`AutomationProperties.AccessKey`.

## Accessibility

The app exposes itself to assistive technology through Avalonia's automation
peers. Keep these points in mind when changing the views:

- **Accessible names.** Any control whose content is not plain text needs an
  explicit `AutomationProperties.Name`. The choice buttons hold a letter and the
  choice text in a panel, so they bind to `ChoiceOption.AutomationName`. The
  arrow-bearing Previous/Next/Skip buttons are named, and the Focus combo box is
  tied to its label with `AutomationProperties.LabeledBy`.
- **Live regions.** Text that changes at runtime — the answer feedback, the exam
  progress, the unanswered warning and the result — is marked
  `AutomationProperties.LiveSetting="Polite"`, so a screen reader announces it
  when it appears.
- **Landmarks and headings.** The top bar is a `Navigation` landmark, the active
  screen is `Main`, and the screen titles, the question prompt and the Review
  heading carry a heading level, so users can jump between regions and headings.
- **Colour contrast.** Text and surface colours are theme resources in `App.axaml`.
  The feedback and topic text (`QuizCorrectBrush`, `QuizWrongBrush`,
  `QuizSkippedBrush`, `QuizTopicBrush`) is chosen to meet the WCAG AA 4.5:1 ratio
  for normal text in both themes, and the choice and navigation colours
  (`ChoiceBorderBrush`, `ChoiceCorrectBorderBrush`, `ChoiceSelectedBorderBrush`,
  `NavBackgroundBrush`, `SubtleBorderBrush`, and the rest) live there too. Do not
  hard-code a colour in a view; add a themed resource instead.
- **Focus.** When a new question is shown, focus moves to the question heading (a
  focusable, non-tab-stop `TextBlock`), so a keyboard or screen-reader user
  starts at the question. The confirmation dialogs default to the safe action
  and take focus when they open.
- **Statistics tables.** The lists are named and their column-heading rows
  labelled, but they are plain grids, so a screen reader reads each row as loose
  text. Moving to `Avalonia.Controls.DataGrid` would give real table semantics if
  the tables ever need to be read column by column.

Test with the platform screen reader — **Orca** on Linux or **Narrator** on
Windows — and keep the keyboard path working for every action.

## Data

The question bank in `data/nzart.json` and the figures in `images/` are the
public NZART exam questions, taken from the
[`nzham-exam-prep`](https://github.com/ZL2ST/nzham-exam-prep) project. Do not edit
them; they are authoritative content.

Two details matter when working with the data:

- A question's `answer` is a **1-based** index into its `choices` (for example
  `"answer": 3` means the third choice).
- Question `id` values are only unique *within* a topic, so the application keys
  everything on a global id of the form `<topic-slug>-<id>` (for example
  `regulations-3`). Never key statistics on the local `id`.

## Figure images

Some questions show a figure. The originals are low-resolution greyscale JPEG
scans in `images/*.jpg`; they are the authoritative content, so do not edit them.

Every figure has an SVG master under `figures/`.
`packaging/build-figures.sh` renders each master twice, on a transparent
background, so the diagram reads cleanly on either theme:

| File | Ink | Shown on |
| --- | --- | --- |
| `images/<name>.light.png` | black | light themes |
| `images/<name>.dark.png` | white | dark themes |

The script also writes the accessibility descriptions to
`data/figure-descriptions.json` from each SVG's `<desc>` element, so the SVG
stays the single source of truth for the figure. The PNGs and the descriptions
file are generated — edit the SVG and re-run the script, never edit the generated
files by hand. The masters are monochrome, so the script swaps the ink colour
(`#000000`) to make the dark variant.

At runtime `Services/PathResolver` loads the rendering for the requested
`FigureTheme`, falling back to the original `.jpg` scan where no master exists
yet. The views pick the variant from the window's actual theme and re-render when
it changes. The descriptions are read by `Services/FigureDescriptions` and bound
to the figure's `AutomationProperties.Name`, so a screen reader announces what
the diagram shows. Reproduce every label in a redrawn figure exactly — terminal
numbers, element letters and block names are all referenced by the questions and
their answers. The [figure recreation review](figure-review.md) shows the
originals and the recreated renderings side by side.

## The practice exam

The practice exam (`Services/ExamBuilder.cs`) draws a random sample of
`Topic.Weight` questions from each topic, then shuffles them. Because the 30
topic weights sum to 60, every paper has exactly 60 questions and every topic is
represented. This matches the rule used by the printable paper generator in the
[nzham-exam-prep](https://github.com/ZL2ST/nzham-exam-prep) project.

`Models/ExamPaper.cs` holds the questions and the answers chosen so far, and
knows its score and whether it passed. The pass mark is `ExamRules.PassMark`
(40 of 60).

When an exam is submitted, each answer is recorded against the normal
per-question statistics (blank answers count as skips), and the score and
duration are added to the `exam_attempts` table for the statistics screen.

## Statistics storage

Statistics live in a SQLite database at:

```
~/.local/share/nzart-quiz/stats.db
```

(respecting `XDG_DATA_HOME`). Deleting the file, or using *Reset all statistics*,
starts again. The schema keeps a running per-question total (correct, wrong and
skipped), an append-only attempt log, and a record of completed practice exams
(`exam_attempts`). Databases created by earlier versions are upgraded in place on
first open, so do not drop user data when the schema changes — bump the schema
version and add a migration.

## Packaging and releases

Releases use [Semantic Versioning](https://semver.org) (`MAJOR.MINOR.PATCH`,
optionally with a `-prerelease` suffix), for both the codebase and the release
automation.

Installers are built automatically by GitHub Actions whenever a version tag is
pushed. The workflow is [`.github/workflows/release.yml`](../.github/workflows/release.yml);
for a tag such as `v1.2.3` it produces and attaches these files to a GitHub
Release:

| File | Platform |
| --- | --- |
| `nzart-quiz_1.2.3_amd64.deb` | Debian/Ubuntu/Pop!_OS package |
| `nzart-quiz_1.2.3_x86_64.AppImage` | Portable Linux AppImage |
| `nzart-quiz_1.2.3_linux-x64.tar.gz` | Portable Linux archive |
| `nzart-quiz-1.2.3-win-x64-setup.exe` | Windows installer |
| `nzart-quiz_1.2.3_win-x64.zip` | Portable Windows archive |

The tag is validated as SemVer before anything is built, so a mistyped tag fails
the run instead of producing a bad package. A pre-release tag such as
`v1.2.0-rc.1` is marked as a pre-release on GitHub.

To cut a release:

```bash
git tag v1.2.3
git push origin v1.2.3
git push github v1.2.3
```

Through GitHub, the workflow can also be started manually from the **Actions**
tab (it builds a `0.0.0-dev` pre-release unless a version is entered).

To build the Linux packages locally:

```bash
./packaging/build-deb.sh 1.2.3 linux-x64
./packaging/build-appimage.sh 1.2.3 linux-x64
```

`build-deb.sh` stages an FHS layout and calls `dpkg-deb`; `build-appimage.sh`
assembles an AppDir and calls `appimagetool`, downloading it once into
`artifacts/` (set `APPIMAGETOOL` to reuse an existing copy). Neither script needs
root.

### Installing without administrator rights

[`packaging/install-user.sh`](../packaging/install-user.sh) is the supported
no-root install path. It accepts a `.deb`, a portable `.tar.gz`, or a published
build directory and lays the program, a `~/.local/bin` launcher and an
application-menu entry under a prefix (default `~/.local`):

```bash
./packaging/install-user.sh ~/Downloads/nzart-quiz_1.2.3_amd64.deb
./packaging/install-user.sh --uninstall
```

Because the application stores its statistics under `XDG_DATA_HOME` and reads
only its own files, nothing in the install or the running program touches a
privileged location. The AppImage and portable archive follow the same idea:
they run in place with no installation step.

The question figures are regenerated from their SVG masters, and the
accessibility descriptions refreshed, with:

```bash
./packaging/build-figures.sh
```

Version handling lives in [`packaging/version.sh`](../packaging/version.sh),
which all builds and the workflow share. The canonical version is the `<Version>`
property in `nzart-quiz.csproj`.

The Windows installer is compiled with [Inno Setup](https://jrsoftware.org/isinfo.php)
from [`packaging/installer.iss`](../packaging/installer.iss); the workflow
installs Inno Setup and runs `ISCC.exe`. The application icon in `Assets/` is
generated by [`packaging/make-icon.py`](../packaging/make-icon.py) (requires
Python with Pillow).

## Screenshots

The images in the [user guide](user-guide.md) are captured from the running
application. To regenerate them:

```bash
./packaging/capture-screenshots.sh
```

The script builds the application, seeds a sample statistics database with
[`tools/SeedScreenshots`](../tools/SeedScreenshots), drives the app with
`xdotool` and captures each screen with ImageMagick's `import`. Click positions
are found in the screenshots themselves by
[`packaging/shots.py`](../packaging/shots.py), so the capture does not depend on
a fixed layout. It needs a display, `xdotool`, `xwininfo`, ImageMagick and Python
with Pillow.
