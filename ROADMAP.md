# Roadmap

## Core deployment workflow

- [ ] Rebuild and package the corrected task candidate through the root entrypoints. `build-installer.bat` for `dbda3b9c0bcd930fe6d2f73d1c48e01fd2d214a9` exited 1 with 21 compiler errors and 0 warnings because `DeploymentCatalog.cs` lacked `using System.IO;`. That directive has been added locally. No PDF or installer outputs were produced for the failed candidate; build the corrected source before claiming package output.
- [ ] Verify new ECS/Fargate service creation, public load-balancer routing, target health, HTTPS redirect, and rollback using a real deployment.
- [ ] Add network discovery and preflight for VPCs, Availability Zones, subnet routes, NAT, and ECR endpoints.
- [ ] Add safe stack update, drift review, recovery, and explicit removal workflows with cost and deletion confirmation.
- [ ] Verify logs, service health, and deployment recovery from the built desktop application.
- [ ] Build and verify local deployment history persistence, endpoint opening, catalog recovery, and an actual live status refresh. The current source writes only after successful deployment or a successful live health check; AWS behavior and persistence remain unverified.
- [ ] Add instance lifecycle actions with ownership checks: start, stop, restart, update, duplicate, logs, and removal. The current Activity view lists locally recorded entries only.

## Required product coverage

- [ ] Complete every applicable product, documentation, and repository requirement in the feature coverage record. No item is waived.
- [ ] Implement the remaining application workflows and settings with localization, persistence, accessibility, built-interface verification, and evidence.
- [ ] Replace the current local top bar handoff with a reviewed design-board handoff and inspect the real built interface. The design-board control is unavailable in the current development session.
- [ ] Deliver and verify the public documentation website, complete articles, wiki content, internal navigation, and the repository homepage address.
- [ ] Generate and verify a phone-size documentation PDF from the same reviewed documentation source, including its linked contents, every article and prepared wiki page, and all internal links.
- [ ] Verify the setup wizard, Squirrel installer, app update path, build companion, and all required deployment forms.
- [ ] Resolve the transitive installer-tool advisories and prove the final installer dependency inventory.
- [ ] Verify actual Status Hub integration, release publication, and required evidence.

## Release and recovery

- [ ] Add the pinned GitHub Actions build, Pages deployment, and normal release workflows with source-bound assets.
- [ ] Build and inspect the installer, then publish a normal release with the expected assets.
- [ ] Verify the live documentation home and its exact repository homepage setting.
- [ ] Preserve current captures and historical references separately after built-interface acceptance.
