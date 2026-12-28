#!/usr/bin/env bash
#
# Works out the application version for a build.
#
# The versioning scheme is Semantic Versioning 2.0.0 (https://semver.org):
#
#     MAJOR.MINOR.PATCH[-PRERELEASE][+BUILD]
#
# Releases are cut by pushing a tag of the form vMAJOR.MINOR.PATCH, for
# example v1.2.3 or v1.2.0-rc.1. The leading "v" is stripped to give the
# version used in the assembly and the package file names.
#
# Usage:
#   version.sh                 # derive from the current git tag / ref
#   version.sh 1.2.3           # use the given version (validated)
#
# Prints the version on stdout. Exits non-zero if the version is not valid
# SemVer, so a mistyped tag fails the build instead of producing a bad package.
#
set -euo pipefail

# SemVer 2.0.0, without the leading "v".
SEMVER_RE='^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z.-]+)?(\+[0-9A-Za-z.-]+)?$'

if [ "$#" -ge 1 ] && [ -n "${1:-}" ]; then
  VERSION="$1"
elif [ "${GITHUB_REF_TYPE:-}" = "tag" ] && [ -n "${GITHUB_REF_NAME:-}" ]; then
  VERSION="${GITHUB_REF_NAME#v}"
elif TAG="$(git describe --tags --abbrev=0 2>/dev/null)"; then
  VERSION="${TAG#v}"
else
  # No tag available (for example a local build or a manual run): fall back to
  # a clearly-marked pre-release so it never looks like a real release.
  VERSION="0.0.0-dev"
fi

# Strip a build-metadata suffix for the file/assembly version, but keep the
# pre-release part, which is meaningful for ordering.
FILE_VERSION="${VERSION%%+*}"

if ! printf '%s' "$VERSION" | grep -Eq "$SEMVER_RE"; then
  echo "error: '$VERSION' is not a valid semantic version (expected MAJOR.MINOR.PATCH[-pre][+build])" >&2
  exit 1
fi

printf '%s' "$FILE_VERSION"
