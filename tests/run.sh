#!/usr/bin/env bash
# Builds and runs all test programs. Output and pictures go to tests/out (not to bin)
# so that a running Snipnote does not lock the build.
cd "$(dirname "$0")" || exit 1
DOTNET="/c/Program Files/dotnet/dotnet.exe"
failed=0
for name in ${@:-Aufnahme Auswahl Countdown Einstellungen Editor Werkzeuge Sprechblasen Anker Farben Rand Anhaengen Texterkennung Kopfzeile Sprache}; do
  echo "== $name"
  mkdir -p "out/$name/bilder"
  "$DOTNET" build "$name" -o "out/$name" -v q 2>&1 | grep -E "error" | sort -u
  "out/$name/$name.exe" "$(cygpath -w "$PWD/out/$name/bilder")" || failed=1
done
exit $failed
