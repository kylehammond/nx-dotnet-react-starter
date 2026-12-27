#!/bin/sh
# Runs the API with the GitHub login keys from the macOS Keychain. The README shows how to save them.
set -e
key() { security find-generic-password -s nx-starter-github -a "$1" -w; }

Connectors__GitHub__ClientId=$(key ClientId)
Connectors__GitHub__ClientSecret=$(key ClientSecret)
export Connectors__GitHub__ClientId Connectors__GitHub__ClientSecret

cd src
exec dotnet run
