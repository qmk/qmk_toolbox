#!/usr/bin/env bash
# check-format.sh: Check the QmkToolbox solution against `dotnet format` inside Docker.
#
# Fails if formatting would change any file; nothing is rewritten.
#
# Usage:  ./scripts/check-format.sh [extra dotnet-format args...]
# Deps:   Docker (mcr.microsoft.com/dotnet/sdk:10.0)

set -eEuo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
REPO_ROOT="$(git -C "$SCRIPT_DIR" rev-parse --show-toplevel)"

if [ "$(id -u)" -ne 0 ]; then
    DOCKER_RUN_USER="-u $(id -u):$(id -g)"
else
    DOCKER_RUN_USER=""
fi

cd "${REPO_ROOT}"
docker run --rm \
    ${DOCKER_RUN_USER} \
    -e HOME=/tmp \
    -v "${REPO_ROOT}":/app \
    -w /app \
    mcr.microsoft.com/dotnet/sdk:10.0 \
    dotnet format QmkToolbox.slnx --verify-no-changes "$@"
