# Handoff

## Current source state

- Public repository: Ding-Ding-Projects/aws-app-deployer-dotnet.
- Public main and the live documentation source are at 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer.
- The latest committed source is 6b7e3f4dbe9248319e7ef2829dea379f76b9f85b. It is local and has not been published.
- The current working tree contains a path-argument correction in scripts/package-squirrel.ps1 and documentation that has not been committed.
- The app source includes ECR image publishing, ECS Fargate and Application Load Balancer CloudFormation stack creation, target health polling, Status Hub reporting, build provenance, documentation updates, and the branded top bar.
- The top bar has a product mark, ECR to ECS Fargate to load-balancer route, live region label, and native caption controls. A local design handoff is in design/topbar-handoff.md.
- The design-board canvas is unavailable in this development session. The local reference is not a reviewed board and does not prove the built interface.
- Public documentation is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. The documentation and wiki inventory remain incomplete.
- The 121-item feature inventory still has many unfinished items. No feature is waived.
- No AWS credentials were entered and no cloud resources were created.

## Build and packaging state

- Build through build.bat succeeded at commit 6b7e3f4dbe9248319e7ef2829dea379f76b9f85b on 2026-11-29T14:37:42.9716355+00:00 with 0 warnings and 0 errors. Static documentation was assembled.
- The generated executable is src/AwsAppDeployer/bin/Release/net10.0-windows/AwsAppDeployer.exe, 162304 bytes, SHA-256 E53A0FE053F2391237D2B383345974FE3DF2FBF5D7007285F78308FDB36D79D1. The app assembly is 121344 bytes, SHA-256 08E30E0EE8DCF931CCE2C9CFE757713040531C889E50DCAAF89CE19A7F9F8E9D.
- Installer packaging at the same source created artifacts/nuget/AwsAppDeployer.0.2.0.nupkg, 63895888 bytes, SHA-256 33EC435F674A51FB81870D4579129353169B69543F022032279EDD13B0472E2A.
- Squirrel.Windows Releasify stopped with an access exception after splitting path-valued arguments at a space. Setup.exe and RELEASES were not produced. scripts/package-squirrel.ps1 now builds a quoted ProcessStartInfo command line, waits for the process, and reads its exit code directly; this fix has not been rebuilt.
- Packaging restore reported NU1902 advisories for SharpCompress 0.17.1 and a NU1701 compatibility warning for DeltaCompressionDotNet 1.1.0. No mitigation is verified. The application runtime does not reference Squirrel.Windows.
- No application test suite, installer installation, live AWS deployment, or built-interface screenshots were run in this task pass.

## Remaining work

1. Scan and preserve the Squirrel argument-handling correction, then rerun build-installer.bat against the exact source commit.
2. Verify Setup.exe, RELEASES, package inventory, source provenance, and hashes.
3. Keep the full feature inventory open and report every unbuilt or unverified item accurately.
4. Preserve the design-board and built-interface verification gaps. Do not claim visual acceptance from source inspection.
5. Read back the public task branch, normal release, and every downloadable release asset before claiming delivery.