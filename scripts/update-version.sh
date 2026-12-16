#!/usr/bin/env bash
# update-version.sh: Update the app version in every file that embeds it.
#
# Usage: ./scripts/update-version.sh <new-version>
# Example: ./scripts/update-version.sh 0.9.9

set -eEuo pipefail

if [[ $# -ne 1 ]]; then
    echo "Usage: $(basename "$0") <new-version>" >&2
    exit 1
fi

NEW="$1"

if [[ ! "${NEW}" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
    echo "Error: version must be in X.Y.Z format, got: ${NEW}" >&2
    exit 1
fi

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
REPO_ROOT="$(git -C "$SCRIPT_DIR" rev-parse --show-toplevel)"

# The csproj is the source of truth for the current version
CSPROJ="src/QmkToolbox.Desktop/QmkToolbox.Desktop.csproj"
OLD="$(grep '<Version>' "${REPO_ROOT}/${CSPROJ}" | sed 's/.*<Version>\([^<]*\)<.*/\1/')"

if [[ "${OLD}" == "${NEW}" ]]; then
    echo "Already at version ${NEW}, nothing to do."
    exit 0
fi

# Paths are repo-relative so the same value both edits and reports the file. The plist
# carries the version twice, in CFBundleShortVersionString and CFBundleVersion.
FILES=("${CSPROJ}"
       "resources/macos-app-support/Info.plist"
       "resources/windows-installer/qmk_toolbox_install.iss")
FROM=("<Version>${OLD}</Version>"
      "<string>${OLD}</string>"
      "#define MyAppVersion   \"${OLD}\"")
COUNT=(1 2 1)

echo "Updating version: ${OLD} -> ${NEW}"

# Verify every file before touching any, so a file that has drifted off the current
# version aborts the run intact rather than leaving the tree half-bumped.
for i in "${!FILES[@]}"; do
    found="$(grep -c -F -- "${FROM[$i]}" "${REPO_ROOT}/${FILES[$i]}" || true)"
    if [[ "${found}" -ne "${COUNT[$i]}" ]]; then
        echo "Error: ${FILES[$i]} has ${found} occurrence(s) of version ${OLD}, expected ${COUNT[$i]}. Nothing was changed." >&2
        exit 1
    fi
done

for i in "${!FILES[@]}"; do
    sed -i "s|${FROM[$i]}|${FROM[$i]//"${OLD}"/"${NEW}"}|g" "${REPO_ROOT}/${FILES[$i]}"
done

echo "Done. Files updated:"
printf '  %s\n' "${FILES[@]}"
