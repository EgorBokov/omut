#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
# Launch Services would otherwise activate an older process after a rebuild.
exec /usr/bin/open -n "$PWD/Builds/macOS/Omut.app" --args "$@"
