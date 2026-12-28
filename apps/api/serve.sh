#!/bin/sh
# Runs the API. If the GitHub login keys are in the macOS Keychain it uses those; the README shows how to save them.
# Otherwise they come from `dotnet user-secrets`, and without any keys everything but signing in still works.
key() { security find-generic-password -s nx-starter-github -a "$1" -w 2>/dev/null; }

if id=$(key ClientId) && secret=$(key ClientSecret); then
  export Connectors__GitHub__ClientId="$id" Connectors__GitHub__ClientSecret="$secret"
  echo "Using the GitHub login keys from Keychain."
fi

cd src && exec dotnet run
