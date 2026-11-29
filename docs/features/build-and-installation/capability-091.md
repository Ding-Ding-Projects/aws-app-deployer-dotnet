# REQ-091: Root build.bat and build-installer.bat

**Applies to:** repository records

**Current state:** Partial.

## Current verification

The root application build and Squirrel packaging succeeded at source `b5816f19b2c5bfef25020dfefb3400bcfd989c26` with 0 warnings and 0 errors. Version 0.2.0 produced `Setup.exe`, `RELEASES`, and `AwsAppDeployer-0.2.0-full.nupkg`; the `RELEASES` SHA-1 and byte count match the full package.

At source `f5dba470daea596f3efffba43e97d97e6dc6b341`, the application compile succeeded with 0 warnings and 0 errors, but PDF generation stopped because `docs/api/README.md` had no generated `_site/docs/api/README.html`. The installer entrypoint exited 1 before Squirrel packaging, so no installer outputs were produced for that source.

The current working tree adds the API documentation category to site composition and preserves the locked runtime dependency graph during build restore. The output verification, corrected PDF build, and Squirrel packaging still need a new source-bound run. Fresh-host dependency acquisition and installer installation remain open.

## Completion evidence

A finished item needs a fresh-host build, a successful installer run through the root entrypoint, artifact hashes, and installation verification. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-091).
