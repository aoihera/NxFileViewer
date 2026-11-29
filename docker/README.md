# NxFileViewer im Browser mit noVNC

## Fertiges Image aus GHCR starten

Der Workflow **Publish Docker image to GHCR** veröffentlicht Images für
`linux/amd64` und `linux/arm64`. Versions-Tags erhalten ihren Git-Tag als
Image-Tag. Stabile Versions-Tags aktualisieren außerdem `latest`. Ein
manueller Lauf auf dem Standardbranch aktualisiert `edge`.

Mit der Datei `compose.yaml` kannst du das Image auf dem NAS starten.
Für einen Prerelease kannst du `NXFV_IMAGE_TAG` auf dessen Git-Tag setzen.

```sh
NXFV_GAMES_DIR=/pfad/zu/spielen NXFV_IMAGE_TAG=latest docker compose up -d --no-build --pull always
```

Falls das GHCR-Paket privat ist, vor dem Start bei `ghcr.io` anmelden.

## Lokal bauen

Im Repository-Ordner auf dem Docker-Host ausführen. Für `NXFV_GAMES_DIR` den
absoluten Pfad zum eigenen Spieleordner angeben.

```sh
NXFV_GAMES_DIR=/pfad/zu/spielen docker compose up --build -d
```

Im Browser `http://localhost:6080/vnc.html?autoconnect=true&resize=scale`
öffnen. NxFileViewer sieht den Spieleordner unter `/games`. Der Mount ist
schreibgeschützt. Für Umbenennungen in `compose.yaml` das Suffix `:ro`
entfernen und dem Containerbenutzer Schreibrechte auf dem Host geben.

Einstellungen und Benutzerdateien bleiben in den benannten Docker-Volumes
erhalten. Schlüssel lassen sich über die Viewer-Einstellungen laden. Dazu
kannst du einen separaten Schlüsselordner schreibgeschützt einbinden und seine
Dateien im Viewer auswählen.

Für ein NAS kannst du den lokalen Port über SSH weiterleiten.

```sh
ssh -L 6080:127.0.0.1:6080 benutzer@nas
```

noVNC läuft ohne Anmeldung. Für direkten Browserzugriff im Netz einen
Reverse Proxy mit Anmeldung und TLS vorschalten, der auch WebSockets
weiterleitet. Mit `NXFV_PORT` lässt sich der Host-Port ändern.
