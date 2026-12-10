# NxFileViewer im Browser mit noVNC

## Fertiges Image aus GHCR starten

Der Workflow **Publish Docker image to GHCR** veröffentlicht Images für
`linux/amd64` und `linux/arm64`. Versions-Tags erhalten ihren Git-Tag als
Image-Tag. Stabile Versions-Tags aktualisieren außerdem `latest`. Ein
manueller Lauf auf dem Standardbranch aktualisiert `edge`.

Zusätzlich gibt es eine schlankere Alpine-Variante mit denselben Funktionen:
`latest-alpine`, `edge-alpine` sowie `<Versions-Tag>-alpine`. Sie kann auf
einzelnen NAS-Systemen wegen der musl-basierten Laufzeit weniger kompatibel
sein; das normale Image bleibt deshalb die Standardempfehlung. Zum Starten
der Alpine-Variante in `.env` setzen:

```env
NXFV_IMAGE_TAG=latest-alpine
```

### Vorlage für NAS und Docker-Host

Die Vorlage benötigt nur Docker Compose. Erstelle auf dem Docker-Host einen
eigenen Ordner, kopiere beide Vorlagendateien hinein und passe `.env` an:

```sh
mkdir nxfileviewer && cd nxfileviewer
cp /pfad/zu/NxFileViewer/docker/docker-compose.example.yml compose.yaml
cp /pfad/zu/NxFileViewer/docker/.env.example .env
# .env bearbeiten: NXFV_GAMES_DIR, PUID und PGID anpassen
docker compose up -d --pull always
```

Die Vorlage hält Einstellungen und die Support-ID im Docker-Volume `viewer-data`.
`viewer-home` bewahrt bei Bedarf Schlüssel und weitere Benutzerdateien. Der
Spieleordner wird unter `/games` schreibgeschützt
eingebunden. Zum Umbenennen, Verschieben oder Löschen von Dateien entferne in `compose.yaml` das Suffix `:ro` und
gib dem Containerbenutzer Schreibrechte auf dem Host. Für einen Prerelease
setze `NXFV_IMAGE_TAG` in `.env` auf dessen Git-Tag.

Die Vorlage verwendet keine Docker-Neustartrichtlinie. Dadurch beendet
**Container herunterfahren** den Container dauerhaft. Eine Richtlinie wie
`restart: unless-stopped` startet ihn nach jedem Viewer-Ende erneut.

`PUID` und `PGID` müssen dem NAS-Benutzer entsprechen, der den Spieleordner
lesen darf. Die Werte zeigt der Docker-Host mit `id -u benutzername` und
`id -g benutzername`. Der Container verwendet diese Kennung für den Zugriff auf
`/games`; seine eigenen Daten-Volumes werden beim Start passend eingerichtet.

**Im Explorer öffnen** zeigt den Speicherort in Thunar innerhalb der noVNC-Sitzung.

## Lesezeichen im Dateidialog

`NXFV_BOOKMARKS` fügt gemappte Containerordner in der linken Leiste des
Dateidialogs hinzu. Das Format ist `container-pfad|Name`, mehrere Einträge
werden mit Semikolon getrennt. Für jeden zusätzlichen Ordner muss auch ein
Volume-Mount in `compose.yaml` vorhanden sein.

```env
NXFV_BOOKMARKS=/games|Games;/firmware|Firmware
```

```yaml
volumes:
  - "/volume1/media/switch:/games:ro"
  - "/volume1/media/firmware:/firmware:ro"
```

Falls das GHCR-Paket privat ist, vor dem Start bei `ghcr.io` anmelden.

## Lokal bauen

Im Repository-Ordner auf dem Docker-Host ausführen. Für `NXFV_GAMES_DIR` den
absoluten Pfad zum eigenen Spieleordner angeben.

```sh
NXFV_GAMES_DIR=/pfad/zu/spielen docker compose -f docker/compose.yaml up --build -d
```

Im Browser `http://localhost:6080` öffnen. NxFileViewer sieht den
Spieleordner unter `/games`. Der Mount ist
schreibgeschützt. Zum Umbenennen, Verschieben oder Löschen von Dateien in `compose.yaml` das Suffix `:ro`
entfernen und dem Containerbenutzer Schreibrechte auf dem Host geben.

## Direkter Zugriff im LAN

Standardmäßig sind noVNC auf Port 6080 und VNC auf Port 5900 nur auf dem
Docker-Host erreichbar. Mit der folgenden Umgebungsvariable bindet Compose
beide Ports an alle Netzwerkschnittstellen:

```sh
NXFV_GAMES_DIR=/pfad/zu/spielen NXFV_BIND_ADDRESS=0.0.0.0 docker compose -f docker/compose.yaml up -d
```

noVNC erreichst du dann direkt über `http://nas-hostname:6080`. Einen
VNC-Client verbindest du mit `nas-hostname:5900`. Beide Zugänge steuern
denselben Viewer und haben keine eigene Anmeldung.

Beim Schließen des Viewer-Fensters bleibt noVNC geöffnet und zeigt eine Auswahl.
**App starten** öffnet nur den Viewer erneut. **Container neu starten** startet
Viewer, X11, VNC und noVNC innerhalb desselben Containers neu.
**Container herunterfahren** beendet den Container.

Einstellungen und Benutzerdateien bleiben in den benannten Docker-Volumes
erhalten. Schlüssel lassen sich über die Viewer-Einstellungen laden. Dazu
kannst du einen separaten Schlüsselordner schreibgeschützt einbinden und seine
Dateien im Viewer auswählen.

Für ein NAS kannst du den lokalen Port über SSH weiterleiten.

```sh
ssh -L 6080:127.0.0.1:6080 benutzer@nas
```

Für direkten Browserzugriff im Netz einen Reverse Proxy mit Anmeldung und TLS
vorschalten, der auch WebSockets weiterleitet. Mit `NXFV_PORT` und
`NXFV_VNC_PORT` lassen sich die Host-Ports ändern.
