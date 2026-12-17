#!/bin/bash

set -euo pipefail

REPO_ROOT="$(git rev-parse --show-toplevel)"
cd "$REPO_ROOT"

if [ -z "${1:-}" ]; then
    echo "Error: Version parameter is required"
    echo "Usage: ./scripts/Release/Release.sh <version>"
    echo "Examples: 1.0.0, 1.2.3-alpha, 0.1.0-preview.1"
    exit 1
fi

VERSION="$1"

if ! [[ "$VERSION" =~ ^([0-9]+)\.([0-9]+)\.([0-9]+)(-[a-zA-Z0-9.]+)?$ ]]; then
    echo "Error: Invalid version format. Expected: X.Y.Z or X.Y.Z-prerelease"
    exit 1
fi

MAJOR="${BASH_REMATCH[1]}"
MINOR="${BASH_REMATCH[2]}"
BRANCH_NAME="release/$MAJOR.$MINOR.x"
TAG_NAME="v$VERSION"

echo "SMAWKSharp release: version $VERSION, branch $BRANCH_NAME, tag $TAG_NAME"

if [ -n "$(git status --porcelain)" ]; then
    echo "Error: You have uncommitted changes. Commit or stash them first."
    git status --short
    exit 1
fi

git fetch origin --tags

# Check the tag before switching branches, so a rejected release leaves you where you started.
if [ -n "$(git tag --list "$TAG_NAME")" ] || git ls-remote --exit-code --tags origin "refs/tags/$TAG_NAME" >/dev/null 2>&1; then
    echo "Error: Tag '$TAG_NAME' already exists!"
    exit 1
fi

if [ -n "$(git branch --list "$BRANCH_NAME")" ]; then
    git checkout "$BRANCH_NAME"
elif [ -n "$(git branch -r --list "origin/$BRANCH_NAME")" ]; then
    git checkout -b "$BRANCH_NAME" "origin/$BRANCH_NAME"
else
    git checkout -b "$BRANCH_NAME"
fi

echo "Building and running unit tests locally before tagging..."
dotnet build -c Release --nologo -v quiet
dotnet test -c Release --no-build --project tests/SMAWKSharp.Tests

echo "Commit: $(git log -1 --format='%h %s')"
echo "Remote: $(git config --get remote.origin.url)"
echo "This will tag $TAG_NAME, push $BRANCH_NAME and the tag to origin, and trigger the release workflow that publishes to nuget.org."

read -r -p "Proceed with the release? [y/N]: " CONFIRMATION
if [ "$CONFIRMATION" != "y" ] && [ "$CONFIRMATION" != "Y" ]; then
    echo "Release cancelled."
    exit 0
fi

git tag -a "$TAG_NAME" -m "Release $VERSION"
git push -u origin "$BRANCH_NAME"
git push origin "$TAG_NAME"

echo "Done. Branch '$BRANCH_NAME' and tag '$TAG_NAME' pushed; the GitHub Actions release workflow will build, test and publish."
