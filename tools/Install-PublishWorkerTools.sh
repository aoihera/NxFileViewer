#!/bin/sh
# Installs missing build tools in the SSH user's home directory.
set -eu
umask 077
tool_dir=$(CDPATH= cd -- "$(dirname "$0")" && pwd)
export PATH="$HOME/.local/bin:$HOME/.dotnet:$HOME/.dotnet/tools:/opt/homebrew/bin:/usr/local/bin:/snap/bin:$PATH"

if [ "${1:-}" = --local ]; then
    case "${2:-}" in
        '') appimage=0 ;;
        --appimage) appimage=1 ;;
        *) echo "Use --local [--appimage]." >&2; exit 1 ;;
    esac
    os=$(uname -s)
    if [ "$appimage" = 1 ] && [ "$os" != Linux ]; then
        echo "AppImage setup requires Linux." >&2
        exit 1
    fi
    global_json="$tool_dir/../src/global.json"
    sdk=$(sed -n 's/^[[:space:]]*"version"[[:space:]]*:[[:space:]]*"\([0-9][0-9.]*\)".*/\1/p' "$global_json")
    if ! printf '%s\n' "$sdk" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+$'; then
        echo "Local setup requires a stable SDK version in src/global.json." >&2
        exit 1
    fi
    stage=$(mktemp -d "${TMPDIR:-/tmp}/nxfv-tool-setup.XXXXXXXX")
    trap 'rm -rf -- "$stage"' 0
    cp "$tool_dir/Install-PublishWorkerTools.sh" "$stage/install-tools.sh"
    cp "$global_json" "$stage/global.json"
    /bin/sh "$stage/install-tools.sh" "$os" "$sdk" "$appimage"
    exit
fi
cd "$tool_dir"

expected_os=$1
sdk_version=$2
need_appimage=$3
os=$(uname -s)
if [ "$os" != "$expected_os" ]; then
    echo "Expected a $expected_os worker, got $os." >&2
    exit 1
fi

if command -v pwsh >/dev/null 2>&1 &&
   dotnet --version >/dev/null 2>&1 &&
   { [ "$need_appimage" != 1 ] || command -v appimagetool >/dev/null 2>&1; }; then
    exit 0
fi

for tool in curl tar; do
    command -v "$tool" >/dev/null 2>&1 || { echo "Install $tool on the worker before provisioning build tools." >&2; exit 1; }
done
case "$(uname -m)" in
    x86_64) arch=x64; image_arch=x86_64 ;;
    aarch64|arm64) arch=arm64; image_arch=aarch64 ;;
    *) echo "Automatic worker setup requires an x64 or ARM64 host." >&2; exit 1 ;;
esac
case "$os" in
    Linux) platform=linux ;;
    Darwin) platform=osx ;;
    *) exit 1 ;;
esac

bin="$HOME/.local/bin"
cache="$HOME/.local/share/nxfv-build-tools"
mkdir -p "$bin" "$cache"
lock="$cache/install.lock"
if ! mkdir "$lock"; then
    echo "Another worker setup is using $lock." >&2
    exit 1
fi
trap 'rmdir "$lock"' 0

download_checked() {
    curl --fail --location --retry 3 "$1" --output "$2"
    if command -v sha256sum >/dev/null 2>&1; then
        printf '%s  %s\n' "$3" "$2" | sha256sum -c
    else
        printf '%s  %s\n' "$3" "$2" | shasum -a 256 -c
    fi
}

if ! command -v pwsh >/dev/null 2>&1; then
    version=7.6.7
    case "$platform-$arch" in
        linux-x64) digest=6896f9e3a6b0a354bf470835a96da76d2f801cd50dcf047ad7c4563bf93bf431 ;;
        linux-arm64) digest=ba465efdfb0984c1c5dc5ed9eb0b79a7e91a1b52c45f99377058c0659b84d3f1 ;;
        osx-x64) digest=c354ca845cb81f9239bc0c6fbfd14256056400e4b269bd7a6373d113ad94c1e3 ;;
        osx-arm64) digest=50dde99bb066adacbb9a748182d09eb9beff25119dc3b12e85c84b6b6b1c5da9 ;;
    esac
    install_dir="$cache/powershell-$version"
    echo "Installing PowerShell $version in $install_dir"
    if [ ! -x "$install_dir/pwsh" ]; then
        download_checked "https://github.com/PowerShell/PowerShell/releases/download/v$version/powershell-$version-$platform-$arch.tar.gz" powershell.tar.gz "$digest"
        mkdir powershell
        tar -xzf powershell.tar.gz -C powershell
        chmod +x powershell/pwsh
        if [ -e "$install_dir" ]; then
            echo "Incomplete PowerShell installation at $install_dir." >&2
            exit 1
        fi
        mv powershell "$install_dir"
    fi
    ln -s "$install_dir/pwsh" "$bin/pwsh"
fi

if ! dotnet --version >/dev/null 2>&1; then
    echo "Installing .NET SDK $sdk_version in $HOME/.dotnet"
    curl --fail --location --retry 3 https://dot.net/v1/dotnet-install.sh --output dotnet-install.sh
    bash ./dotnet-install.sh --version "$sdk_version" --install-dir "$HOME/.dotnet" --no-path --skip-non-versioned-files
fi

if [ "$need_appimage" = 1 ] && ! command -v appimagetool >/dev/null 2>&1; then
    case "$image_arch" in
        x86_64) digest=ed4ce84f0d9caff66f50bcca6ff6f35aae54ce8135408b3fa33abfc3cb384eb0 ;;
        aarch64) digest=f0837e7448a0c1e4e650a93bb3e85802546e60654ef287576f46c71c126a9158 ;;
    esac
    echo "Installing appimagetool in $bin"
    download_checked "https://github.com/AppImage/appimagetool/releases/download/1.9.1/appimagetool-$image_arch.AppImage" appimagetool "$digest"
    chmod +x appimagetool
    mv appimagetool "$bin/appimagetool"
fi

pwsh -NoLogo -NoProfile -Command '$PSVersionTable.PSVersion.ToString()'
dotnet --version
