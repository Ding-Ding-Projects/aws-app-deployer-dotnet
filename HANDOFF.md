# Handoff

## Current source state

- Public repository: Ding-Ding-Projects/aws-app-deployer-dotnet.
- Public main and the live documentation source are at 6c9b995e74423f7505beecfc93d518fcc1a76bf7.
- Task branch: ai/feature/20261129-aws-deployer.
- The latest committed source is 0f07b1d485040ff74ac517942d2b1ee95cd518e7. It is local and has not been published.
- The current working tree includes source changes that are not committed yet.
- The app source includes ECR image publishing, ECS Fargate and Application Load Balancer CloudFormation stack creation, target health polling, Status Hub reporting, build provenance, documentation updates, and the branded top bar.
- The top bar has a product mark, ECR to ECS Fargate to load-balancer route, live region label, and native caption controls. A local design handoff is in design/topbar-handoff.md.
- The design-board canvas is unavailable in this development session. The local reference is not a reviewed board and does not prove the built interface.
- Public documentation is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. The documentation and wiki inventory remain incomplete.
- The 121-item feature inventory still has many unfinished items. No feature is waived.
- No AWS credentials were entered and no cloud resources were created.

## Build and verification state

- Build attempt 48575c133acd7ebf834bd566aa8cd54a7c5a2145 restored dependencies but stopped at source provenance. Commit 789a24d666996ba1c5386c18cb3b48ffede65281 corrected the trailing-slash lookup.
- Build attempt 0f07b1d485040ff74ac517942d2b1ee95cd518e7 compiled the separate Status Hub client, then stopped with 4 compiler errors and 12 nullable warnings. Commit b8797300213e2e8e894453d9a5f8e0b8c6d00c2d addressed the reported tag, count, and nullable-source causes.
- Build attempt b8797300213e2e8e894453d9a5f8e0b8c6d00c2d then compiled StatusHubClient but stopped in WPF compilation with 8 duplicate assembly attribute errors and no warnings.
- The current working change excludes nested Status Hub bin and obj source files from the WPF compile. It has not been rebuilt yet.
- No successful application build or current installer exists. The earlier 0.1.0 installer baseline is not proof for this candidate.
- The Squirrel.Windows 2.0.1 packaging tool restores SharpCompress 0.17.1, which produced NuGet NU1902 warnings for GHSA-6c8g-7p36-r338, GHSA-fxh6-w476-hgr4, and GHSA-jp7f-grcv-6mjf. No mitigation is verified. The application runtime does not reference Squirrel.Windows.
- No application test suite, installer installation, live AWS deployment, or built-interface screenshots were run in this task pass.
- The current working changes need a fresh publication-language scan before the next commit or public publication.

## Remaining work

1. Scan and preserve the current build-boundary correction, then create a source commit.
2. Run the root build entrypoint against the exact new source commit and retain its build log and output hash.
3. Run the root installer entrypoint for the same source and version, then verify the produced package inventory and hashes.
4. Keep the full feature inventory open and report every unbuilt or unverified item accurately.
5. Preserve the design-board and built-interface verification gaps. Do not claim visual acceptance from source inspection.
6. Read back the public task branch, normal release, and every downloadable release asset before claiming delivery.