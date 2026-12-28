# Guidance for AI agents

This file tells AI coding agents (and humans) how to work on this codebase. Read
it before making changes. If something here conflicts with a direct instruction
from the project owner, the owner's instruction wins.

## What this project is

A Linux and Windows desktop application for practising NZART amateur radio exam
questions. It is written in C# on .NET 10 with Avalonia UI, and it keeps
statistics in SQLite. See `README.md` for the user-facing description and
`docs/framework-options.md` for why Avalonia was chosen.

## Language and spelling

- **Use New Zealand English spelling and grammar** in all code, comments, commit
  messages, documentation and user-facing text.
  - `-ise`, not `-ize`: organise, recognise, minimise, prioritise, serialise.
  - `-our`: colour, behaviour, favour, honour.
  - `-re`: centre, metre (length), litre.
  - `licence` (noun) but `license` (verb).
  - `practise` (verb) but `practice` (noun).
  - `towards`, `afterwards`, `forwards`.
  - A **tick**, not a "check mark" (a "check" is a test/verification).
- **Do not edit `data/nzart.json`.** It is the authoritative NZART question bank
  reproduced verbatim; changing spelling would diverge from the official exam
  questions. If it already contains NZ English, leave it alone.
- Third-party API identifiers keep their own spelling even when it looks
  American (for example `.NET`'s `Initialize`, `Color`, `Serialize`). Never rename
  a framework member. Only our own prose, comments and identifiers follow NZ
  English.

## Commits

- **Make small, focused commits.** One logical change per commit.
- Write commit messages in the imperative mood: "Add skip option", not "Added" or
  "Adds".
- Use a short subject line (about 72 characters or fewer). Add a body when the
  change needs explanation: what changed and why.
- Keep unrelated refactors out of a change that fixes a bug or adds a feature.

## Code style and design

- **Follow SOLID principles.**
  - Single responsibility: one class, one reason to change. The service classes
    (`QuestionBankLoader`, `StatsStore`, `QuizEngine`) each do one job.
  - Open/closed: prefer extending behaviour over editing existing branches.
  - Liskov substitution: keep implementations swappable behind their interfaces.
  - Interface segregation: keep interfaces small and focused.
  - Dependency inversion: depend on abstractions. Services are injected into
    view models through their constructors.
- **Keep the MVVM separation.** View models must not depend on Avalonia where
  avoidable. The smoke tests compile the view models without the GUI, so adding
  an Avalonia type to a view model breaks the test build. Put Avalonia-specific
  code (bitmaps, controls, input handling) in the views.
- **Use dependency injection through constructors.** Do not reach for static
  singletons to fetch data or storage.
- Match the existing style: file-scoped namespaces, `required` members on models,
  nullable reference types enabled, `[ObservableProperty]` for view model state.
- Add XML doc comments to public types and non-obvious members. Explain *why*, not
  just *what*.
- Prefer clear names over clever ones. Keep methods short.

## Tests

- The test harness lives in `tests/SmokeTests`. It is a plain console program with
  no test framework; add a `Check("description", condition)` line for each new
  behaviour.
- **Every behaviour change needs a test.** Run them before committing:
  ```bash
  dotnet run --project tests/SmokeTests -c Release
  ```
- Tests must pass with zero warnings. The app must also build cleanly:
  ```bash
  dotnet build -c Release
  ```
- Keep tests independent of the developer's machine: use temporary databases and
  deterministic seeds, as the existing tests do.

## Data and storage

- The question bank and figures are embedded as resources at build time, so an
  installed copy runs without nearby data files. File-based overrides still work.
- Question identity is the global `qid` (`<topic-slug>-<id>`), because the source
  `id` is only unique within a topic. Never key statistics on the local `id`.
- A question's `answer` is a **1-based** index into its `choices`.
- When the SQLite schema changes, bump `SchemaVersion` and add an in-place
  migration, with a test that migrates an old database. Do not drop user data.

## Versioning and releases

- Use **Semantic Versioning 2.0.0** (`MAJOR.MINOR.PATCH[-prerelease][+build]`).
  The canonical version lives in `nzart-quiz.csproj` (`<Version>`).
- Releases are cut by pushing a tag such as `v1.2.3`. The release workflow
  validates the tag with `packaging/version.sh` and fails on a non-SemVer tag, so
  the version must be valid before tagging.
- Do not hard-code versions in multiple places; derive them from the tag or the
  single `<Version>` property.

## Packaging

- Linux packages come from `packaging/build-deb.sh`; the Windows installer comes
  from `packaging/installer.iss` (Inno Setup). The pipeline is
  `.github/workflows/release.yml`.
- After changing packaging, build a package locally before committing:
  ```bash
  ./packaging/build-deb.sh 0.0.0-test linux-x64
  ```

## Documentation

- Keep `README.md`, `docs/user-guide.md`, `docs/developer-guide.md` and
  `docs/framework-options.md` up to date with behaviour changes.
- `README.md` is an introduction for new users and developers; put detail in the
  guides it links to rather than growing the README.
- The user guide is written for a reader of about 13 years old. Use plain words,
  avoid needless abbreviations, and explain any term you introduce.
- When you add a feature a user can see, mention it in the user guide and in the
  README feature list.

## Things not to do

- Do not commit build output (`bin/`, `obj/`) or packaging output (`artifacts/`).
  They are in `.gitignore`.
- Do not add a dependency without a clear reason; prefer the standard library and
  what is already referenced.
- Do not silence warnings to make a build pass; fix the cause.
- Do not rewrite the NZART question bank or its figures.
