# REQ-091: Root build.bat and build-installer.bat

**Applies to:** repository records

**Current state:** Partial.

## Current verification

The root application build and Squirrel packaging succeeded at source `b5816f19b2c5bfef25020dfefb3400bcfd989c26` with 0 warnings and 0 errors. Version 0.2.0 produced `Setup.exe`, `RELEASES`, and `AwsAppDeployer-0.2.0-full.nupkg`; the `RELEASES` SHA-1 and byte count match the full package.

The current source adds an explicit output verification step in `scripts/package-squirrel.ps1` and documentation PDF generation to `build-installer.bat`. Neither addition has been run against the current source. Fresh-host dependency acquisition and installer installation remain open.

## Completion evidence

A finished item needs a fresh-host build, a successful installer run through the root entrypoint, artifact hashes, and installation verification. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-091).
