# nzart-quiz

A Linux desktop application for practising the **NZART Amateur Radio Operator
Certificate of Competency** exam. It presents a random question from the NZART
question bank, tells you whether you were right (and what the correct answer was
if you were not), and keeps statistics so you can track your progress.

Built with **C# / .NET 10 and Avalonia UI**. See
[`docs/framework-options.md`](docs/framework-options.md) for the GUI stacks that
were considered before settling on Avalonia.

## Downloading and installing

Prebuilt installers are published on the
[Releases page](https://github.com/ZaphodHarkonnen/tfg.nzham-quiz/releases):

- **Windows** — download the `nzart-quiz-<version>-win-x64-setup.exe` installer
  and run it. It installs the app with a Start-menu (and optional desktop)
  shortcut and an uninstaller.
- **Linux (Debian / Ubuntu / Pop!_OS and similar)** — download the
  `nzart-quiz_<version>_amd64.deb` package and install it:
  ```bash
  sudo apt install ./nzart-quiz_<version>_amd64.deb
  ```
- **Linux (any distribution)** — download the
  `nzart-quiz_<version>_linux-x64.tar.gz` archive, extract it, and run the
  `nzart-quiz` file inside.

Each installer is self-contained; the .NET runtime does not need to be installed
separately.

## Features

- **Random question practice** — one question at a time, drawn from all 600
  questions in the bank.
- **Instant feedback** — after you answer, the correct choice is highlighted and
  named; if you were wrong, the answer you gave is marked too.
- **Skip a question** — pass on a question you do not know; the correct answer is
  still shown, and the skip is recorded separately from a wrong answer so it does
  not lower your success rate.
- **Keyboard shortcuts** — letter keys (**a**–**d**) or number keys pick an
  answer, **S** skips, and **Enter**/**Space** moves to the next question.
- **Next question** — loads another random question, avoiding an immediate repeat.
- **Statistics** — per question and per topic: number correct, wrong and skipped,
  success rate, and last-seen date. Stored in SQLite and kept between runs.
- **Focus filters** — restrict questions to a single topic, and/or show only
  questions you have not answered yet.
- **Figure questions** — circuit and block-diagram questions display their image.

The "focus on a section" feature was a stated future improvement; it is already
implemented in the filter bar and the underlying `QuestionFilter` type.

## Documentation

- [User guide](docs/user-guide.md) — how to use the application, written for
  non-technical readers.
- [Framework options](docs/framework-options.md) — the GUI stacks considered and
  why Avalonia was chosen.

## Screens

- **Quiz** — topic, question, image (when present), selectable choices, feedback,
  a *Skip this question* button, and a *Next question* button.
- **Statistics** — an overall summary plus two tables: by question and by topic.
  Includes a *Reset all statistics* action (with confirmation).

## Requirements

- .NET SDK 10.0 or later (`dotnet --version`).
- A desktop session (X11 or Wayland).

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

## Running the tests

A dependency-free smoke-test harness covers the data loader, the statistics
store, the quiz selection logic, and the full answer/feedback/next-question flow.

```bash
cd tests/SmokeTests
dotnet run
```

It prints a `PASS`/`FAIL` line per check and exits non-zero on failure.

## Packaging and releases

Releases use [Semantic Versioning](https://semver.org) (`MAJOR.MINOR.PATCH`,
optionally with a `-prerelease` suffix), for both the codebase and the release
automation.

Installers are built automatically by GitHub Actions whenever a version tag is
pushed. The workflow is [`.github/workflows/release.yml`](.github/workflows/release.yml);
for a tag such as `v1.2.3` it produces and attaches these files to a GitHub
Release:

| File | Platform |
| --- | --- |
| `nzart-quiz_1.2.3_amd64.deb` | Debian/Ubuntu/Pop!_OS package |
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

To build the Linux package locally:

```bash
./packaging/build-deb.sh 1.2.3 linux-x64
```

Version handling lives in [`packaging/version.sh`](packaging/version.sh), which
all builds and the workflow share. The canonical version is the `<Version>`
property in `nzart-quiz.csproj`.

The Windows installer is compiled with [Inno Setup](https://jrsoftware.org/isinfo.php)
from [`packaging/installer.iss`](packaging/installer.iss); the workflow installs
Inno Setup and runs `ISCC.exe`. The application icon in `Assets/` is generated by
[`packaging/make-icon.py`](packaging/make-icon.py) (requires Python with Pillow).

## Layout

```
nzart-quiz/
├── Models/              Question model
├── Services/            Data loading, statistics store, quiz selection, embedded resources
├── ViewModels/          MVVM view models (no Avalonia dependency — unit-testable)
├── Views/               Avalonia XAML views
├── data/nzart.json      Question bank (600 questions, 30 topics)
├── images/              Figure images referenced by some questions
├── Assets/              Application icons
├── docs/                Design notes and the user guide
├── packaging/           Installer scripts (.deb, Inno Setup, icon generator)
├── .github/workflows/   Release pipeline
└── tests/SmokeTests/    Test harness
```

The question bank and figures are compiled into the binary as embedded
resources, so an installed copy runs without any nearby data folder. They are
still read from disk when an explicit path is supplied.

## Data

The question bank in `data/nzart.json` and the figures in `images/` are the public
NZART exam questions, taken from the
[`nzham-exam-prep`](https://github.com/ZL2ST/nzham-exam-prep) project. In the
source JSON, a question's `answer` is a **1-based** index into its `choices`
(e.g. `"answer": 3` means the third choice). Question `id` values are only unique
*within* a topic, so the app keys everything on a global id of the form
`<topic-slug>-<id>` (e.g. `regulations-3`).

## Statistics storage

Statistics live in a SQLite database at:

```
~/.local/share/nzart-quiz/stats.db
```

(respecting `XDG_DATA_HOME`). Delete this file, or use *Reset all statistics*, to
start again. The schema keeps a running per-question total (correct, wrong and
skipped) plus an append-only attempt log, leaving room for future analytics.
Databases created by earlier versions are upgraded in place on first open.

## Acknowledgements

This application's source code was generated with the assistance of an AI
language model: **DeepSeek V4.1 Flash** (model ID `deepseek-v4.1-flash`, served
via the `llmgateway` provider), working under human direction and review.

The question bank and figures are from the NZART exam material — see
[Data](#data) above — and the original project author is credited in
[LICENSE](LICENSE).

## License

See [LICENSE](LICENSE).
