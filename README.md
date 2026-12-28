# nzart-quiz

A Linux desktop application for practising the **NZART Amateur Radio Operator
Certificate of Competency** exam. It presents a random question from the NZART
question bank, tells you whether you were right (and what the correct answer was
if you were not), and keeps statistics so you can track your progress.

Built with **C# / .NET 10 and Avalonia UI**. See
[`docs/framework-options.md`](docs/framework-options.md) for the GUI stacks that
were considered before settling on Avalonia.

## Features

- **Random question practice** — one question at a time, drawn from all 600
  questions in the bank.
- **Instant feedback** — after you answer, the correct choice is highlighted and
  named; if you were wrong, the answer you gave is marked too.
- **Skip a question** — pass on a question you do not know; the correct answer is
  still shown, and the skip is recorded separately from a wrong answer so it does
  not lower your success rate.
- **Keyboard shortcuts** — number keys pick an answer, **S** skips, and
  **Enter**/**Space** moves to the next question.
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

## Layout

```
nzart-quiz/
├── Models/            Question model
├── Services/          Data loading, statistics store, quiz selection, path resolution
├── ViewModels/        MVVM view models (no Avalonia dependency — unit-testable)
├── Views/             Avalonia XAML views
├── data/nzart.json    Question bank (600 questions, 30 topics)
├── images/            Figure images referenced by some questions
├── docs/              Design notes, including the framework comparison
└── tests/SmokeTests/  Test harness
```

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

## License

See [LICENSE](LICENSE).
