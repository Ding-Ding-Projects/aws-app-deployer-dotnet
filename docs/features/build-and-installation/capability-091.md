# REQ-091: Root build.bat and build-installer.bat

**Applies to:** repository records

**Current state:** Partial.

## Current verification

The root application build and Squirrel packaging succeeded at source `b5816f19b2c5bfef25020dfefb3400bcfd989c26` with 0 warnings and 0 errors. Version 0.2.0 produced `Setup.exe`, `RELEASES`, and `AwsAppDeployer-0.2.0-full.nupkg`; the `RELEASES` SHA-1 and byte count match the full package.

At source `f5dba470daea596f3efffba43e97d97e6dc6b341`, the application compile succeeded with 0 warnings and 0 errors, but PDF generation stopped because `docs/api/README.md` had no generated `_site/docs/api/README.html`. The installer entrypoint exited 1 before Squirrel packaging, so no installer outputs were produced for that source.

At source `ab53451680f377f0568505f54eb22784be422522`, the application compile and documentation composition succeeded, but PDF generation stopped when the invoked PowerShell host could not resolve `Get-FileHash`. No PDF or installer outputs were produced for that source.

At source `a98962b7b70ba97393bf52a4231df0757adc6335`, PDF generation produced 149 article entries and 5 prepared wiki pages, but installer packaging stopped with MSB5029 because the package-project restore omitted `PublishFolder`. The current working tree fixes the restore ordering; PDF link and layout review, Squirrel packaging, fresh-host dependency acquisition, and installer installation remain open.

At source `f1d5c47dfc868f3f40543747f16b3daf7f988493`, the PDF was generated with 149 articles and 5 prepared wiki pages, 1428248 bytes, SHA-256 `405BEAD599A16477E5B35ABA70E6B941E5B50B7546D9C848072652930BCA0D6F`. The next installer restore failed with NU1005 because `RestorePackagesWithLockFile=false` conflicted with an existing lock file; no installer outputs were produced. The new separate package lock and locked restore remain unbuilt.

## Completion evidence

A finished item needs a fresh-host build, a successful installer run through the root entrypoint, artifact hashes, and installation verification. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-091).
