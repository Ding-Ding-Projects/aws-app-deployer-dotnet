# REQ-091: Root build.bat and build-installer.bat

**Applies to:** repository records

**Current state:** Partial.

## Current verification

The root application build succeeded at commit 6b7e3f4dbe9248319e7ef2829dea379f76b9f85b with 0 warnings and 0 errors. The installer workflow produced AwsAppDeployer.0.2.0.nupkg but did not produce Setup.exe or RELEASES. The Releasify process reported a path truncated at a directory containing spaces.

scripts/package-squirrel.ps1 now builds a quoted ProcessStartInfo command line, waits for Squirrel.Windows, and reads its exit code directly. This correction has not been rebuilt. Fresh-host dependency acquisition and installer installation remain open.

## Completion evidence

A finished item needs a fresh-host build, a successful installer run through the root entrypoint, artifact hashes, and installation verification. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-091).