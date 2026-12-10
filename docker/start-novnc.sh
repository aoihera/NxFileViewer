#!/usr/bin/env bash
set -euo pipefail

if [[ "$(id -u)" == 0 ]]; then
    PUID="${PUID:-1654}"
    PGID="${PGID:-1654}"
    if ! [[ "$PUID" =~ ^[0-9]+$ && "$PGID" =~ ^[0-9]+$ ]]; then
        echo "PUID and PGID must be numeric." >&2
        exit 1
    fi
    chown -R "$PUID:$PGID" /opt/nxfileviewer/NxFileViewerFork-Daten /home/app
    exec setpriv --reuid="$PUID" --regid="$PGID" --clear-groups "$0" "$@"
fi

configure_file_chooser_bookmarks() {
    local bookmark_file path label entry
    bookmark_file="$HOME/.config/gtk-3.0/bookmarks"
    mkdir -p "$(dirname "$bookmark_file")"
    touch "$bookmark_file"
    IFS=';' read -ra bookmarks <<< "${NXFV_BOOKMARKS:-/games|Games}"
    for entry in "${bookmarks[@]}"; do
        path="${entry%%|*}"
        label="${entry#*|}"
        if [[ "$label" == "$entry" ]]; then label="$(basename "$path")"; fi
        if [[ -d "$path" ]] && ! grep -Fqx "file://$path $label" "$bookmark_file"; then
            printf 'file://%s %s\n' "$path" "$label" >> "$bookmark_file"
        fi
    done
}

configure_file_chooser_bookmarks

children=()
session_bus_dir=
cleanup() {
    if (("${#children[@]}" > 0)); then
        kill "${children[@]}" 2>/dev/null || true
        wait "${children[@]}" 2>/dev/null || true
        children=()
    fi
    if [[ -n "$session_bus_dir" ]]; then
        rmdir "$session_bus_dir" 2>/dev/null || true
        unset DBUS_SESSION_BUS_ADDRESS
        session_bus_dir=
    fi
}
trap cleanup EXIT
trap 'exit 0' TERM INT

if [[ -z "${DBUS_SESSION_BUS_ADDRESS:-}" ]]; then
    session_bus_dir="$(mktemp -d)"
    export DBUS_SESSION_BUS_ADDRESS="unix:path=$session_bus_dir/bus"
    dbus-daemon --session --nofork --address="$DBUS_SESSION_BUS_ADDRESS" &
    children+=("$!")
fi

Xvfb "$DISPLAY" -screen 0 "${NXFV_SCREEN_SIZE:-1600x900x24}" -nolisten tcp &
xvfb_pid=$!
children+=("$xvfb_pid")
for ((attempt = 0; attempt < 100; attempt++)); do
    if xdpyinfo >/dev/null 2>&1; then
        break
    fi
    kill -0 "$xvfb_pid"
    sleep 0.1
done
if ! xdpyinfo >/dev/null 2>&1; then
    echo "Xvfb did not become ready" >&2
    exit 1
fi

openbox &
children+=("$!")
x11vnc -display "$DISPLAY" -rfbport 5900 -nopw -forever -shared &
children+=("$!")
websockify --web /usr/share/novnc 6080 127.0.0.1:5900 &
children+=("$!")
while true; do
    dotnet /opt/nxfileviewer/NxFileViewerFork.dll "$@" &
    viewer=$!
    set +e
    wait "$viewer"
    set -e

    set +e
    xmessage -center -buttons "App starten:0,Container neu starten:75,Container herunterfahren:1" \
        "NxFileViewer wurde geschlossen.\n\nApp starten startet nur den Viewer erneut.\nContainer neu starten startet Viewer, X11, VNC und noVNC erneut."
    action=$?
    set -e
    case "$action" in
        0) continue ;;
        75) cleanup; exec "$0" "$@" ;;
        *) exit 0 ;;
    esac
done
