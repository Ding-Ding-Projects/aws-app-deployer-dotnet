# REQ-015: Workflow navigation and window chrome

**Applies to:** desktop application, public documentation website, browser extension

**Current state:** Partial.

## Implemented source

The WPF shell uses a 54-pixel branded title bar with an orange container-stack mark, the AWS App Deployer name, and a compact ECR, ECS Fargate, and load-balancer route. The selected AWS region remains visible and follows the existing region field. The main page heading and operation status remain separate, so the title bar does not invent a second operation state. Native caption buttons and resize support remain provided by WPF WindowChrome.

The local design reference is in design/topbar-handoff.md. Its route chips are explanatory labels, not interactive controls.

## What remains

The duplicate TopbarRegion name found by the first build attempt has been removed from the page heading. The root build succeeded at commit 8fb450b1760bb20d7a40e5ea53d64508817d964f with 0 warnings and 0 errors. The title bar has not been visually inspected in the built application. Keyboard and screen-reader behavior, Snap layouts, high display scales, narrow layouts, theme behavior, localization, reduced motion, and design-board parity remain unverified or incomplete. The design-board canvas is unavailable in this session.

## Completion evidence

A finished item needs the real user workflow, complete settings and failure behavior, localized copy, persistence where state exists, accessibility, focused verification including a negative regression, and inspection of the built surface. The current implementation pass does not include screenshots, so this article and the linked status row do not claim visual acceptance.

[Return to the full feature status table](../../completeness/feature-status.md#req-015).