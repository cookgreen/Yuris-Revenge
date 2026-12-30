#!/usr/bin/env bash
# Exercise the actual client and installer with an empty support directory.
set -euo pipefail
cd "$(dirname "$0")/.."
support=$(mktemp -d)
log="$support/launch.log"
trap 'cat "$log"; rm -rf "$support"' EXIT
export LIBGL_ALWAYS_SOFTWARE=1 ALSOFT_DRIVERS=null
timeout -k 5s 45s ./launch-game.sh Engine.SupportDir="$support" \
    Graphics.Mode=Windowed Graphics.WindowedSize=1024,768 Sound.Mute=true >"$log" 2>&1 &
pid=$!
for ((i = 0; i < 100; i++)); do
    if grep -qx 'Loading mod: yr-content' "$log"; then break; fi
    if ! kill -0 "$pid" 2>/dev/null; then wait "$pid"; exit 1; fi
    sleep 0.25
done
grep -qx 'Loading mod: yr' "$log"
grep -qx 'Loading mod: yr-content' "$log"
sleep 3
kill -0 "$pid"
# The content prompt binds Escape to Quit when required files are missing.
python3 - <<'PY'
import ctypes as c
x = c.CDLL("libX11.so.6")
xt = c.CDLL("libXtst.so.6")
x.XOpenDisplay.restype = c.c_void_p
d = c.c_void_p(x.XOpenDisplay(None))
if not d.value:
    raise RuntimeError("No X display")
key = x.XKeysymToKeycode(d, 0xff1b)
for down in (1, 0):
    xt.XTestFakeKeyEvent(d, key, down, 0)
x.XSync(d, 0)
x.XCloseDisplay(d)
PY
wait "$pid"
echo "Installer opened and exited normally."
