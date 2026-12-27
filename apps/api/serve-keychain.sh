#!/bin/sh
# Runs the API with the GitHub login keys from the macOS Keychain. The README shows how to save them.
set -e
key() { security find-generic-password -s nx-starter-github -a "$1" -w; }

Auth__GitHub__ClientId=$(key ClientId)
Auth__GitHub__ClientSecret=$(key ClientSecret)
export Auth__GitHub__ClientId Auth__GitHub__ClientSecret

exec dotnet run
