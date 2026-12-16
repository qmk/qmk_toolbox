#!/usr/bin/env bash
# run-tests.sh: Run the QmkToolbox test suite inside Docker.
#
# Collects cobertura coverage via coverlet (coverage.runsettings) and renders
# it with ReportGenerator into coveragereport/ at the repo root (gitignored):
# an HTML report, a GitHub-flavoured markdown summary (CI appends it to the job
# summary), and a text summary printed at the end of the run.
#
# Usage:  ./scripts/run-tests.sh [extra dotnet-test args...]
#         e.g. ./scripts/run-tests.sh --configuration Release   (as CI does)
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
rm -rf "${REPO_ROOT}/TestResults" "${REPO_ROOT}/coveragereport"
docker run --rm \
    ${DOCKER_RUN_USER} \
    -e HOME=/tmp \
    -v "${REPO_ROOT}":/app \
    -w /app \
    mcr.microsoft.com/dotnet/sdk:10.0 \
    sh -c '
        set -e
        dotnet test QmkToolbox.slnx \
            --collect:"XPlat Code Coverage" \
            --settings coverage.runsettings \
            --results-directory /app/TestResults \
            "$@"
        dotnet tool restore >/dev/null
        dotnet tool run reportgenerator \
            "-reports:/app/TestResults/*/coverage.cobertura.xml" \
            -targetdir:/app/coveragereport \
            "-reporttypes:HtmlInline;MarkdownSummaryGithub;TextSummary" >/dev/null
    ' sh "$@"

echo
cat "${REPO_ROOT}/coveragereport/Summary.txt"
echo
echo "HTML report: ${REPO_ROOT}/coveragereport/index.html"
