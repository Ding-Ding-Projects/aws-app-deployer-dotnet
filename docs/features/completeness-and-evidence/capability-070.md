# REQ-070: Front-screen version and updated-at provenance

**Applies to:** desktop application, public documentation website, browser extension

**Current state:** Partial.

## Implemented source

The root build scripts now pass the source commit, source branch, and a UTC build timestamp into assembly metadata. The WPF front screen reads that metadata and displays the version, local-time update stamp with timezone, and source identifier. When provenance is absent, the screen reports that the build time or source is unavailable instead of using an executable file timestamp.

## What remains

The current source candidate has not been rebuilt. The runtime display, exact source binding, timestamp conversion, unavailable-provenance state, and bundled installer output remain unverified. No tests or screenshots were run under the active ultra-speed feature-or-fix release pass.

## Completion evidence

A finished item needs the real user workflow, complete settings and failure behavior, localized copy, persistence where state exists, accessibility, focused verification including a negative regression, and inspection of the built surface. This article and the linked status row are not evidence that those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-070).
