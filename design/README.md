# Desktop workflow design notes

This repository-owned design record explains the current WPF workflow and its local top bar handoff. It is not a reviewed design-board export and it does not prove the built interface.

## Main workflow

1. Select a named AWS profile and region, then verify the account identity.
2. Build a local container or pull an image the Docker engine can already access.
3. Create or reuse a private ECR repository and publish an immutable image tag.
4. Configure public load-balancer subnets, private task subnets, container health, and an optional ACM certificate.
5. Review the resource list and cost categories before creating a protected CloudFormation stack.
6. Follow operation output and verify target-group health before sharing the endpoint.

## Top bar handoff

The WPF top bar uses the local product identity, a three-stage ECR to ECS Fargate to load-balancer route, and the current AWS region. See topbar-handoff.md for its layout, states, accessibility, and unsupported verification claims.

## States that need a reviewed board

- First launch with no AWS profiles.
- Invalid profile, expired IAM Identity Center session, and offline AWS endpoint.
- Docker missing, Docker engine stopped, failed build, failed image pull, and rejected ECR push.
- Network preflight failure, CloudFormation progress, cancellation after submission, rollback, success, and unhealthy target.
- Existing stack name, unsupported stack update or removal action, and a service URL without TLS.
- Narrow layouts, high display scales, keyboard-only use, and English, Cantonese, and bilingual presentation.

The design-board canvas was unavailable in this session. Reviewed boards, animation and accessibility details, rendered frames, and inspection of the real built WPF interface remain incomplete.