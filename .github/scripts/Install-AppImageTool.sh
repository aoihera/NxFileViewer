#!/usr/bin/env bash
set -euo pipefail
tool_dir="$RUNNER_TEMP/appimage-tools"
mkdir -p "$tool_dir"
curl --fail --location --retry 3 \
  https://github.com/AppImage/appimagetool/releases/download/1.9.1/appimagetool-x86_64.AppImage \
  --output "$tool_dir/appimagetool"
echo "ed4ce84f0d9caff66f50bcca6ff6f35aae54ce8135408b3fa33abfc3cb384eb0  $tool_dir/appimagetool" | sha256sum --check
chmod +x "$tool_dir/appimagetool"
echo "$tool_dir" >> "$GITHUB_PATH"

# Provide pinned runtimes so appimagetool never fetches a moving release in CI.
runtime_dir="$tool_dir/runtimes"
mkdir -p "$runtime_dir"
download_runtime() {
  local asset="$1" digest="$2" attempt
  for attempt in 1 2 3; do
    # A unique query avoids a cached redirect to an expired asset URL.
    if curl --fail --location --silent --show-error \
      "https://github.com/AppImage/type2-runtime/releases/download/20251108/$asset?ci=${GITHUB_RUN_ID:-local}-${GITHUB_RUN_ATTEMPT:-0}-${RANDOM}-$attempt" \
      --output "$runtime_dir/$asset"; then
      echo "$digest  $runtime_dir/$asset" | sha256sum --check
      return
    fi
    sleep "$attempt"
  done
  return 1
}
download_runtime runtime-x86_64 2fca8b443c92510f1483a883f60061ad09b46b978b2631c807cd873a47ec260d
download_runtime runtime-aarch64 00cbdfcf917cc6c0ff6d3347d59e0ca1f7f45a6df1a428a0d6d8a78664d87444
echo "NXFV_APPIMAGE_RUNTIME_DIR=$runtime_dir" >> "$GITHUB_ENV"
