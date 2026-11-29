# Desktop workflow design notes

This repository-owned note describes the current WPF draft. It is not a reviewed design-board export and it does not prove the built interface.

## Main workflow

1. Select a named AWS profile and region, then verify the account identity.
2. Build a local container or pull an image Docker can already access.
3. Create or reuse a private ECR repository and publish an immutable image tag.
4. Configure public load-balancer subnets, private task subnets, container health, and an optional ACM certificate.
5. Review the resource list and cost categories before creating a protected CloudFormation stack.
6. Follow real operation output and verify target-group health before sharing the endpoint.

## States that need a reviewed board

- First launch with no AWS profiles.
- Invalid profile, expired IAM Identity Center session, and offline AWS endpoint.
- Docker missing, Docker engine stopped, failed build, failed image pull, and rejected ECR push.
- Network preflight failure, CloudFormation progress, cancellation after submission, rollback, success, and unhealthy target.
- Existing stack name, unsupported update/removal action, and a service URL without TLS.
- Narrow layouts, high display scales, keyboard-only use, and English, Cantonese, and bilingual presentation.

The Claude Design lane is pending because no canvas control is available in the current session. The task must add the reviewed boards, their animation and accessibility details, render real frames, and recheck the built WPF interface before any visual-completeness claim.
