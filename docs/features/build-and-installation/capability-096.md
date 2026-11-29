# REQ-096: Genuine Squirrel.Windows installers

**Applies to:** desktop application, repository records

**Current state:** Partial.

## Current candidate

The 0.1.0 baseline produced Setup.exe, RELEASES, and a full package. The 0.2.0 root installer run produced AwsAppDeployer.0.2.0.nupkg, 63895888 bytes, SHA-256 33EC435F674A51FB81870D4579129353169B69543F022032279EDD13B0472E2A. Squirrel.Windows Releasify stopped with an access exception on a path truncated at a directory containing spaces, so Setup.exe and RELEASES were not produced for 0.2.0.

scripts/package-squirrel.ps1 now uses ProcessStartInfo with quoted package and release paths, then reads the process exit code directly. The corrected packaging path has not been rebuilt. Installation, launch, update, uninstall, and security verification remain open. The packaging tool also reports SharpCompress 0.17.1 security advisories and a DeltaCompressionDotNet compatibility warning.

## Completion evidence

A finished item needs the real installer workflow, exact source provenance, expected output files and hashes, installation, update, uninstall, and a reviewed dependency inventory. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-096).