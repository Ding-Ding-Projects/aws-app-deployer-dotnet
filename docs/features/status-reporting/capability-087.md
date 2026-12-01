# REQ-087: Status Hub registration and status surface

**Applies to:** desktop application, public documentation website, repository records

**Current state:** Partial.

## What remains

The WPF source now includes the C# Status Hub client, a Settings status panel, session start and operation updates, reply polling, and a bounded terminal update when the window closes. The client requires an explicitly configured `STATUS_HUB_URL`; it remains unconfigured by default and fails closed when preflight or the ingest credential is missing. Credentials are not stored in application settings.

The current source candidate has not been rebuilt or connected to an authorized live Status Hub session. A usable reply workflow, accepted status readback, built-app interaction, and the complete localized and accessible surface remain unverified or incomplete.

## Completion evidence

A finished item needs the real user workflow, complete settings and failure behavior, localized copy, persistence where state exists, accessibility, focused verification including a negative regression, and inspection of the built surface. This article and the linked status row are not evidence that those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-087).
