# nzart-quiz

A desktop application for practising the **NZART Amateur Radio Operator
Certificate of Competency** exam. It shows one random question at a time, tells
you whether you were right and what the correct answer was, and keeps statistics
so you can track your progress. It runs on Linux and Windows.

Built with C# / .NET 10 and Avalonia UI.

## Features

- **Random questions** from all 600 in the NZART question bank, including
  figure questions shown as diagrams.
- **Clear, accessible figures** — the diagrams are redrawn as scalable images
  that stay crisp at any size, suit the light and dark themes, and are described
  for screen readers.
- **Instant feedback** — the correct answer is highlighted and named, and a wrong
  answer is marked so you can see where you went astray.
- **Skip a question** you do not know, without it counting as a wrong answer.
- **Keyboard shortcuts** — letter or number keys to answer, **S** to skip,
  **Enter** to continue, and **Alt+P**, **Alt+E**, **Alt+S** to move between the
  practice, exam and statistics screens.
- **Assistive-technology support** — the question, each answer and the feedback
  are announced by screen readers, and the whole program can be used from the
  keyboard.
- **Statistics** per question and per topic, kept between runs.
- **Focus filters** — practise a single topic, or only questions you have not
  seen yet.
- **Practice exam** — a 60-question paper in the same proportions as the real
  exam, marked at the end against the 40-of-60 pass mark, with a review of every
  answer.

## Getting started

Prebuilt installers are published on the
[Releases page](https://github.com/ZaphodHarkonnen/tfg.nzham-quiz/releases):

- **Windows** — run the `nzart-quiz-<version>-win-x64-setup.exe` installer.
- **Linux (Debian, Ubuntu, Pop!_OS)** — install the package:
  ```bash
  sudo apt install ./nzart-quiz_<version>_amd64.deb
  ```
- **Linux (any distribution)** — extract the
  `nzart-quiz_<version>_linux-x64.tar.gz` archive and run the `nzart-quiz` file
  inside.

Each download is self-contained; the .NET runtime does not need to be installed
separately.

To learn how to use the program, see the [user guide](docs/user-guide.md).

## Documentation

- [User guide](docs/user-guide.md) — using the application, written for
  non-technical readers.
- [Developer guide](docs/developer-guide.md) — building, testing, packaging and
  the code layout.
- [Framework options](docs/framework-options.md) — the GUI stacks considered and
  why Avalonia was chosen.

## Acknowledgements

This application's source code was generated with the assistance of an AI
language model: **DeepSeek V4.1 Flash** (model ID `deepseek-v4.1-flash`, served
via the `llmgateway` provider), working under human direction and review.

The question bank and figures are the public NZART exam material, taken from the
[`nzham-exam-prep`](https://github.com/ZL2ST/nzham-exam-prep) project, and the
original project author is credited in [LICENSE](LICENSE).

## License

See [LICENSE](LICENSE).
