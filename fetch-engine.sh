#!/bin/sh
# Stage a pinned SDK engine. Never discard a developer's existing checkout.
set -eu
cd "$(dirname "$0")"
. ./mod.config
if [ -f ./user.config ]; then . ./user.config; fi

fail() { printf '%s\n' "$*" >&2; exit 1; }
[ "$ENGINE_DIRECTORY" = "./engine" ] || fail 'The solution requires ./engine. Link your engine tree there.'
if [ -e engine ] || [ -L engine ]; then
	[ -f engine/Directory.Build.props ] && [ -f engine/OpenRA.sln ] &&
		[ "$(cat engine/VERSION 2>/dev/null)" = "$ENGINE_VERSION" ] && exit 0
	fail "Existing engine directory preserved. Move it aside or provide $ENGINE_VERSION in ./engine."
fi
[ "$AUTOMATIC_ENGINE_MANAGEMENT" = True ] || fail "Supply $ENGINE_VERSION in ./engine."
stage=$(mktemp -d ./.engine-stage.XXXXXXXX)
trap 'rm -rf "$stage"' EXIT
trap 'exit 1' HUP INT TERM
url="https://github.com/OpenRA/OpenRA/archive/$ENGINE_COMMIT.zip"
if command -v curl >/dev/null 2>&1; then
	curl -fsSL --retry 2 -o "$stage/src.zip" "$url"
else
	wget -q -O "$stage/src.zip" "$url"
fi
unzip -q "$stage/src.zip" -d "$stage"
src="$stage/OpenRA-$ENGINE_COMMIT"
[ -f "$src/OpenRA.sln" ] && [ -f "$src/Directory.Build.props" ] || fail 'Unexpected engine archive layout.'
make -C "$src" version VERSION="$ENGINE_VERSION"
[ "$(cat "$src/VERSION")" = "$ENGINE_VERSION" ] || fail 'Engine version stamping failed.'
[ ! -e engine ] && [ ! -L engine ] || fail 'Another build created ./engine.'
mv "$src" engine
