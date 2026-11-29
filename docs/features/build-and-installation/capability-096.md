# REQ-096: Genuine Squirrel.Windows installers

**Applies to:** desktop application, repository records

**Current state:** Partial.

## Current candidate

The 0.1.0 baseline produced Setup.exe, RELEASES, and a full package. The 0.2.0 installer run produced Setup.exe, RELEASES, and AwsAppDeployer-0.2.0-full.nupkg. The RELEASES SHA-1 and byte count match the full package. The exact SHA-256 values are recorded in HANDOFF.md.

The packaging script now verifies the Setup.exe header and version, the single full-package entry in RELEASES, its SHA-1 and byte count, and SHA-256 values for the installer files. This verification has not been rerun after the script change. Installation, launch, update, uninstall, and security verification remain open. The packaging tool has SharpCompress 0.17.1 advisories and a DeltaCompressionDotNet compatibility warning.

## Completion evidence

A finished item needs the real installer workflow, exact source provenance, expected output files and hashes, installation, update, uninstall, and a reviewed dependency inventory. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-096).