#!/usr/bin/env bash
set -euo pipefail

children=()
cleanup() {
    if (("${#children[@]}" > 0)); then
        kill "${children[@]}" 2>/dev/null || true
        wait "${children[@]}" 2>/dev/null || true
    fi
}
trap cleanup EXIT
trap 'exit 0' TERM INT

Xvfb "$DISPLAY" -screen 0 "${NXFV_SCREEN_SIZE:-1600x900x24}" -nolisten tcp &
children+=("$!")
for ((attempt = 0; attempt < 100; attempt++)); do
    if xdpyinfo >/dev/null 2>&1; then
        break
    fi
    kill -0 "${children[0]}"
    sleep 0.1
done
if ! xdpyinfo >/dev/null 2>&1; then
    echo "Xvfb did not become ready" >&2
    exit 1
fi

openbox &
children+=("$!")
x11vnc -display "$DISPLAY" -localhost -rfbport 5900 -nopw -forever -shared &
children+=("$!")
websockify --web /usr/share/novnc 6080 127.0.0.1:5900 &
children+=("$!")
dotnet /opt/nxfileviewer/NxFileViewerFork.dll "$@" &
children+=("$!")
wait -n "${children[@]}"
