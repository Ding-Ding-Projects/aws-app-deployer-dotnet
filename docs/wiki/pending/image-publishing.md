# Image publishing

Choose a local Dockerfile folder or an existing image reference. The tool authenticates to the selected account's ECR registry with a short-lived token sent to Docker through standard input, then pushes the destination tag.

New repositories use immutable tags, image scanning on push, and AES-256 encryption. Reusing an immutable tag is refused. Cross-account and multi-platform image behavior remain unverified.
