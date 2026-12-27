#!/bin/sh
# Keep the old entry point for build scripts.
exec "$(dirname "$0")/../macos/buildpackage.sh" "$@"
