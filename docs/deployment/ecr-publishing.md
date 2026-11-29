# Publish an image to ECR

## Before you start

The computer needs Docker Desktop with its engine running and an AWS profile that can create or inspect an ECR repository and upload images. For IAM Identity Center, complete the sign-in with `aws sso login --profile <profile>` before starting the desktop tool.

## Choose an image source

On the deployment workspace, select one source:

1. Select a local folder that contains a `Dockerfile`. The tool builds it with the Docker engine and tags the result for the selected ECR repository.
2. Enter an existing image reference that Docker can pull. The tool pulls it locally, applies the ECR destination tag, and pushes the tagged image.

Choose the AWS profile and region first. The repository is created in that account and region when it does not exist. Repositories use immutable tags, scan-on-push, and AES-256 encryption. Reusing an existing immutable tag fails instead of silently replacing an image.

## Credential handling

The application reads credentials through the AWS SDK profile chain. ECR returns a short-lived registry authorization value; the app passes its password to `docker login --password-stdin` and does not place it in command arguments or the operation log. The Docker engine keeps its own registry credential cache under its normal local configuration.

## Current limits

The first source build of this workflow has not been exercised against a real local Docker daemon or AWS ECR account. Cross-account private registries, multi-platform manifest preservation, and OCI artifact types have not been verified. Image upload may incur data-transfer and registry-storage costs.
