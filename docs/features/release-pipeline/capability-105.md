# REQ-105: CI workflow prerequisite bootstrap and safe outputs

**Applies to:** repository records

**Current state:** Incomplete.

## Pinned build SDK and restore inputs

The repository pins .NET SDK `10.0.404` with roll-forward disabled in `global.json`. The Pages
workflow installs that SDK through the SHA-pinned `actions/setup-dotnet` action before invoking the
root build. The local bootstrap reads the same version, verifies that exact SDK, and uses the
matching Chocolatey feature-band package at the exact package version when installation is
required. Existing SDKs remain installed. The application and Status Hub lockfiles record the
`Microsoft.NET.ILLink.Tasks` ranges selected by SDK `10.0.404`, so locked restore uses consistent
inputs locally and in the hosted build.

This change addresses SDK and lockfile drift only. It does not complete the broader CI prerequisite
and safe-output requirements below.

## What remains

Implementation, task workflow, configuration and failure handling, localization, persistence where relevant, focused verification, and built-surface evidence remain incomplete.

## Completion evidence

A finished item needs the real user workflow, complete settings and failure behavior, localized copy, persistence where state exists, accessibility, focused verification including a negative regression, and inspection of the built surface. This article and the linked status row are not evidence that those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-105).
