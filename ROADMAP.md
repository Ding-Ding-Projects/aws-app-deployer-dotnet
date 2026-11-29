# Roadmap

## Core deployment workflow

- [ ] Restore the exact container-publish workflow against local Docker, private ECR, and a disposable AWS account.
- [ ] Verify new ECS/Fargate service creation, public load balancer routing, target health, HTTPS redirect, and rollback using a real deployment.
- [ ] Add network discovery and preflight for VPCs, Availability Zones, subnet routes, NAT, and ECR endpoints.
- [ ] Add safe stack update, drift review, recovery, and explicit removal workflows with cost and deletion confirmation.
- [ ] Verify logs, service health, and deployment recovery from the built desktop application.

## Required product coverage

- [ ] Complete every applicable product, documentation, and repository requirement in [the feature coverage record](docs/completeness/feature-status.md). No item is waived.
- [ ] Implement the remaining application workflows and settings with localization, persistence, accessibility, built-interface verification, and evidence.
- [ ] Replace the current visual draft with the reviewed design-board handoff and inspect the real built interface.
- [ ] Deliver and verify the public documentation website, complete articles, wiki content, internal navigation, and the repository homepage address.
- [ ] Verify the setup wizard, Squirrel installer, app update path, build companion, and all required deployment forms.
- [ ] Resolve the transitive installer-tool advisories and prove the final installer dependency inventory.
- [ ] Verify actual Status Hub integration, release publication, and required evidence.

## Release and recovery

- [ ] Add the pinned GitHub Actions build, Pages deployment, and normal release workflows with source-bound assets.
- [ ] Build and inspect the installer, then publish a normal release with the expected assets.
- [ ] Verify the live documentation home and its exact repository homepage setting.
- [ ] Preserve current captures and historical references separately after built-interface acceptance.
