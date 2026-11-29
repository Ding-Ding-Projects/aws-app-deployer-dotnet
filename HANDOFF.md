# Handoff

## Current source state

- Public repository: Ding-Ding-Projects/aws-app-deployer-dotnet.
- Public main and the live documentation source are at 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer.
- The latest committed source is b5816f19b2c5bfef25020dfefb3400bcfd989c26. It is local and has not been published.
- The current working tree contains the documentation PDF builder, its installer-entrypoint integration, installer output verification, documentation updates, UTF-8 site reads, and repo-relative PDF build-log paths. These changes have not been committed or built together.
- The app source includes ECR image publishing, ECS Fargate and Application Load Balancer CloudFormation stack creation, target health polling, Status Hub reporting, build provenance, documentation updates, and the branded top bar.
- The top bar has a product mark, ECR to ECS Fargate to load-balancer route, live region label, and native caption controls. A local design handoff is in design/topbar-handoff.md.
- The design-board canvas is unavailable in this development session. The local reference is not a reviewed board and does not prove the built interface.
- Public documentation is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. The complete article and wiki inventory is not verified, and the GitHub Wiki has no first page.
- The Windows composer read UTF-8 source using the default encoding and generated mojibake in local Cantonese labels. scripts/compose-site.ps1 now specifies UTF-8 reads; the generated site has not yet been rebuilt from this fix. No current content update has been deployed.
- The 121-item feature inventory still has many unfinished items. No feature is waived.
- No AWS credentials were entered and no cloud resources were created.

## Build and packaging state

- Build through build.bat succeeded at commit 6b7e3f4dbe9248319e7ef2829dea379f76b9f85b on 2026-11-29T14:37:42.9716355+00:00 with 0 warnings and 0 errors.
- Installer packaging at source b5816f19b2c5bfef25020dfefb3400bcfd989c26 completed the root build with 0 warnings and 0 errors, composed the static documentation, and produced the installer outputs.
- Setup.exe is 64932352 bytes, version 0.2.0, SHA-256 4B35BB699B95627F9A197CE1D261D7200E6B967F8B57D0DC2ED2F8FE2DC7CEA6.
- RELEASES is 84 bytes, SHA-256 847B0B2E80EA5AFF4788715ADF9F79DCF3E10B999B5F404317F00B28BE9A3095. Its SHA-1 and byte count match the full nupkg.
- AwsAppDeployer-0.2.0-full.nupkg is 64027137 bytes, SHA-256 DD31609D5E7401BBA7E5E85C6376647883E5A4C9DAC33A1B012D1A02ECA87AB0.
- AwsAppDeployer.0.2.0.nupkg is 63895819 bytes, SHA-256 A92E009ADB621FF1E75F601E2612DB7E44DBF322781E10EDBFD51B40ED618F9F.
- The self-contained publish executable is 65511761 bytes, SHA-256 8A7AB869F760F758D37EF6FB4C90912D65E4A5EB0B705B2C6C6D606CBD9DDB75.
- scripts/package-squirrel.ps1 now verifies the Setup.exe header and version, the single RELEASES entry, its full-package SHA-1 and byte count, and output SHA-256 values. This verification has not been rerun after the script change.
- Packaging restore reported NU1902 advisories for SharpCompress 0.17.1 and a NU1701 compatibility warning for DeltaCompressionDotNet 1.1.0. No mitigation is verified. The application runtime does not reference Squirrel.Windows.
- No application test suite, installer installation, live AWS deployment, or built-interface screenshots were run in this task pass.

## Remaining work

1. Scan and preserve the site encoding and installer verification changes, then rerun build-installer.bat against the exact source commit.
2. Regenerate the local static documentation and confirm the language labels retain their intended characters.
3. Generate the documentation PDF from the current source and verify its content, internal links, and page layout.
4. Integrate the completed task into public main, verify the live documentation and exact homepage setting, and publish the normal release with its assets.
5. Keep the full feature inventory open and report every unbuilt or unverified item accurately.
6. Preserve the design-board and built-interface verification gaps. Do not claim visual acceptance from source inspection.
