# REQ-096: Genuine Squirrel.Windows installers

**Applies to:** desktop application, repository records

**Current state:** Partial.

## Current candidate

The 0.1.0 baseline produced Setup.exe, RELEASES, and a full package. The successful 0.2.0 installer run at source `b5816f19b2c5bfef25020dfefb3400bcfd989c26` produced Setup.exe, RELEASES, and AwsAppDeployer-0.2.0-full.nupkg. The RELEASES SHA-1 and byte count match the full package. The exact SHA-256 values are recorded in HANDOFF.md.

The `f5dba470daea596f3efffba43e97d97e6dc6b341` and `ab53451680f377f0568505f54eb22784be422522` installer runs stopped before Squirrel packaging. Candidate `a98962b7b70ba97393bf52a4231df0757adc6335` generated the PDF but stopped in package-project restore with MSB5029, so it produced no installer outputs. The current restore fix is unbuilt. Installation, launch, update, uninstall, and security verification remain open. The packaging tool has SharpCompress 0.17.1 advisories and a DeltaCompressionDotNet compatibility warning.

## Completion evidence

A finished item needs the real installer workflow, exact source provenance, expected output files and hashes, installation, update, uninstall, and a reviewed dependency inventory. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-096).
