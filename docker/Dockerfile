FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /source
COPY . .
WORKDIR /source/src
ARG NXFV_SOURCE_COMMIT
ARG NXFV_SOURCE_STATE
ARG NXFV_SOURCE_ID
RUN dotnet publish NxFileViewer/NxFileViewer.csproj -c Release -o /publish \
    --use-current-runtime --self-contained false -p:UseAppHost=false -p:DebugType=None -p:DebugSymbols=false

FROM mcr.microsoft.com/dotnet/runtime:10.0-noble
RUN apt-get update && apt-get install -y --no-install-recommends \
    dbus libglib2.0-bin thunar fonts-dejavu-core libfontconfig1 libgl1 libice6 libsm6 libx11-6 libxext6 libxi6 \
    libxrandr2 novnc openbox util-linux websockify x11-utils x11vnc xvfb \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /opt/nxfileviewer
COPY --from=build /publish/ ./
COPY docker/start-novnc.sh /usr/local/bin/start-novnc
COPY docker/index.html /usr/share/novnc/index.html
RUN sed -i 's/\r$//' /usr/local/bin/start-novnc \
    && chmod 755 /usr/local/bin/start-novnc \
    && sed -i \
        -e 's/const PAGE_TITLE = "noVNC";/const PAGE_TITLE = "NxFileViewer";/' \
        -e 's/document.title = e.detail.name + " - " + PAGE_TITLE;/document.title = PAGE_TITLE;/' \
        -e 's/document.title = e.detail.name + " - noVNC";/document.title = "NxFileViewer";/' \
        /usr/share/novnc/app/ui.js \
    && install -d -m 1777 /tmp/.X11-unix \
    && install -d -o app -g app NxFileViewerFork-Daten /home/app/.switch /games
ENV HOME=/home/app DISPLAY=:99 NXFV_CONTAINER=docker NXFV_DATA_DIRECTORY=/opt/nxfileviewer/NxFileViewerFork-Daten
USER root
EXPOSE 5900 6080
ENTRYPOINT ["/usr/local/bin/start-novnc"]
