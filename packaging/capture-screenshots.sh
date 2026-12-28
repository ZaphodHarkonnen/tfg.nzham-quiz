#!/usr/bin/env bash
#
# Captures the screenshots used in docs/user-guide.md.
#
# Run from the repository root on a machine with a display:
#
#   packaging/capture-screenshots.sh
#
# Requirements: a running display (or Xvfb), xdotool, xwininfo, ImageMagick's
# 'import', Python with Pillow, and the sqlite3 command-line tool.
#
# The application picks a random question each time, so the script runs several
# attempts and keeps a correct-answer, a wrong-answer and a figure-question
# example. Which answer was right is read from the statistics database rather
# than guessed from the picture. Click targets are found in the screenshot
# itself (packaging/shots.py), so the script does not rely on a fixed layout.
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUT="$REPO_ROOT/docs/images"
SHOTS="$REPO_ROOT/packaging/shots.py"
WINDOW_TITLE="NZART Amateur Radio Quiz"

# Private data folder so the statistics screenshots are reproducible and the
# developer's own statistics are not touched.
export XDG_DATA_HOME="/tmp/nzart-quiz-screenshots"
DB="$XDG_DATA_HOME/nzart-quiz/stats.db"

mkdir -p "$OUT"

: "${DISPLAY:?DISPLAY must be set (run under a desktop session or Xvfb)}"
for tool in xdotool import sqlite3; do
  command -v "$tool" >/dev/null || { echo "$tool is required" >&2; exit 1; }
done
python3 -c "import PIL" 2>/dev/null || { echo "Python Pillow is required" >&2; exit 1; }

echo ">> Building the application"
dotnet build "$REPO_ROOT/nzart-quiz.csproj" -c Release --nologo >/dev/null
APP="$REPO_ROOT/bin/Release/net10.0/nzart-quiz.dll"

APP_PID=""
WID=""

start_app() {
  dotnet "$APP" "$@" >/tmp/nzart-quiz-capture.log 2>&1 &
  APP_PID=$!
  for _ in $(seq 1 40); do
    WID="$(xdotool search --name "$WINDOW_TITLE" 2>/dev/null | head -1 || true)"
    [ -n "$WID" ] && { sleep 1; return 0; }
    sleep 0.5
  done
  echo "the application window did not appear" >&2
  return 1
}

stop_app() {
  [ -n "$APP_PID" ] && kill "$APP_PID" 2>/dev/null || true
  wait "$APP_PID" 2>/dev/null || true
  APP_PID=""; WID=""
}

click_at() {
  eval "$(xdotool getwindowgeometry --shell "$WID")"
  xdotool mousemove --sync "$((X + $1))" "$((Y + $2))"
  sleep 0.3
  xdotool click 1
  sleep 0.8
}

shot() { import -window "$WID" "$OUT/$1"; echo "   saved $1"; }

# Click the nth answer row (1-based), located from a fresh screenshot.
click_row() {
  local tmp y
  tmp="$(mktemp --suffix=.png)"
  import -window "$WID" "$tmp"
  y="$(python3 "$SHOTS" rows "$tmp" | sed -n "$1p")"
  rm -f "$tmp"
  [ -n "$y" ] && click_at 460 "$y"
}

# Click the Skip/Next button row, located from a fresh screenshot.
click_button() {
  local tmp y
  tmp="$(mktemp --suffix=.png)"
  import -window "$WID" "$tmp"
  y="$(python3 "$SHOTS" button "$tmp")"
  rm -f "$tmp"
  [ -n "$y" ] && click_at "$1" "$y"
}

# The y of the first answer row, used to spot figure questions (which push the
# answers much further down the window).
first_row_y() {
  local tmp y
  tmp="$(mktemp --suffix=.png)"
  import -window "$WID" "$tmp"
  y="$(python3 "$SHOTS" rows "$tmp" | head -1)"
  rm -f "$tmp"
  echo "$y"
}

# Whether the most recent recorded attempt was correct (1) or wrong (0).
last_attempt_was_correct() {
  sqlite3 "$DB" "SELECT correct FROM attempts ORDER BY id DESC LIMIT 1;" 2>/dev/null
}

# --- quiz screens ---------------------------------------------------------

echo ">> Quiz screen"
start_app
shot "quiz-question.png"
stop_app

echo ">> Answer feedback"
have_correct=0
have_wrong=0
for attempt in $(seq 1 40); do
  [ "$have_correct" = "1" ] && [ "$have_wrong" = "1" ] && break
  start_app
  click_row 1
  result="$(last_attempt_was_correct)"
  if [ "$result" = "1" ] && [ "$have_correct" = "0" ]; then
    shot "quiz-answer-correct.png"; have_correct=1
  elif [ "$result" = "0" ] && [ "$have_wrong" = "0" ]; then
    shot "quiz-answer-wrong.png"; have_wrong=1
  fi
  stop_app
done

echo ">> Figure question"
for attempt in $(seq 1 40); do
  start_app
  if [ "$(first_row_y)" -gt 300 ] 2>/dev/null; then
    click_row 1
    shot "quiz-figure-question.png"
    stop_app
    break
  fi
  stop_app
done

echo ">> Skipped question"
start_app
click_button 110
shot "quiz-skipped.png"
stop_app

echo ">> Practice exam"
start_app
click_at 738 30     # the "Practice exam" button in the navigation bar
shot "exam-start.png"
click_at 72 229     # the "Start exam" button
shot "exam-question.png"
stop_app

# --- statistics -----------------------------------------------------------

echo ">> Statistics"
rm -rf "$XDG_DATA_HOME"
dotnet run --project "$REPO_ROOT/tools/SeedScreenshots" -c Release -- \
  "$DB" "$REPO_ROOT/data/nzart.json"

start_app --stats
# The guide uses the "By topic" view, which is more meaningful to a reader.
click_at 166 222   # the "By topic" tab
shot "statistics-by-topic.png"
# Blur the database path line so no local username is published. The line sits
# between the buttons and the tabs.
python3 "$SHOTS" blur "$OUT/statistics-by-topic.png" 18 180 420 197
stop_app

echo ">> Done. Review the files in $OUT before committing."
