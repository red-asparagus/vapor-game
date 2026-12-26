#!/bin/sh
# Regenerates Assets/Vapor/Art/VaporIcons.png.   Usage: build.sh [contact-sheet-folder]
# Python packages go in a private venv; set VAPOR_ICONS_VENV to choose where.
set -e
here=$(cd "$(dirname "$0")" && pwd)
venv=${VAPOR_ICONS_VENV:-${TMPDIR:-/tmp}/vapor-icons-venv}
if ! "$venv/bin/python" -c "import PIL, numpy, scipy, resvg_py" 2>/dev/null; then
    python3 -m venv "$venv"
    "$venv/bin/pip" install -q pillow numpy scipy resvg_py
fi
PYTHONDONTWRITEBYTECODE=1 exec "$venv/bin/python" "$here/build.py" "$@"
