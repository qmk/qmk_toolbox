#!/usr/bin/env bash
# make-release-artifacts.sh: Assemble all release artifacts from existing publish-<rid>/ outputs.
#
# Expects publish-* directories to already exist (run publish-all.sh first).
# Clears and recreates artifacts/, then:
#   - Builds the macOS .app bundle + ZIP   (make-macos-app.sh)
#   - Builds the macOS .dmg                (make-macos-dmg.sh)
#   - Copies Linux and Windows executables
#   - Builds the Windows installer         (make-win-installer.sh)
#
# Usage:  ./scripts/make-release-artifacts.sh
# Deps:   Docker (ghcr.io/tzarc/qmk_toolchains:builder, amake/innosetup:64bit-bullseye)
set -eEuo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
REPO_ROOT="$(git -C "$SCRIPT_DIR" rev-parse --show-toplevel)"

ARTIFACTS_DIR="${REPO_ROOT}/artifacts"
rm -rf "${ARTIFACTS_DIR}"
mkdir -p "${ARTIFACTS_DIR}"

"${REPO_ROOT}/scripts/make-macos-app.sh"
"${REPO_ROOT}/scripts/make-macos-dmg.sh"

[ -f "${REPO_ROOT}/publish-linux-x64/qmk_toolbox"   ] && cp "${REPO_ROOT}/publish-linux-x64/qmk_toolbox"    "${ARTIFACTS_DIR}/qmk_toolbox-linux-x64"
[ -f "${REPO_ROOT}/publish-linux-arm64/qmk_toolbox" ] && cp "${REPO_ROOT}/publish-linux-arm64/qmk_toolbox"  "${ARTIFACTS_DIR}/qmk_toolbox-linux-arm64"
[ -f "${REPO_ROOT}/publish-win-x64/qmk_toolbox.exe" ] && cp "${REPO_ROOT}/publish-win-x64/qmk_toolbox.exe"  "${ARTIFACTS_DIR}/qmk_toolbox.exe"

if [ -f "${REPO_ROOT}/publish-win-x64/qmk_toolbox.exe" ]; then
    "${REPO_ROOT}/scripts/make-win-installer.sh"
fi
