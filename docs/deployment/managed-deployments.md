# Review a managed deployment

## What appears in the list

After a new service reaches the application's success criteria, the desktop application records its stack identity, selected profile and region, image URI, network choices, service URL, task counts, and health-check result in a local JSON catalog under the current user's local application data directory. The catalog contains no AWS access keys or session credentials.

The Activity view displays only records written after successful deployment by this application. It does not discover or adopt resources from the account. Select **Open endpoint** to open the saved HTTP or HTTPS address in the system browser.

## Refresh and health state

Refresh reads the local catalog only. The task count and health timestamp are the values from the last successful endpoint check; refreshing the list does not contact AWS. **Check live health** uses the saved profile and region to inspect the recorded ECS service and target group, then requests the configured application health path through the saved endpoint. It updates the catalog only when task counts, target health, and the endpoint all meet the success criteria. A failed check reports the observed service or endpoint condition and leaves the previous successful record unchanged.

Catalog writes use a temporary file and replace the destination after serialization. If the catalog cannot be read or saved, the application reports the local-history issue separately from AWS service health and preserves the existing catalog contents.

## Current lifecycle limits

The current release can list locally recorded deployments and open their endpoint. Live refresh, start, stop, restart, update, duplication, log retrieval, removal, and instance-level ownership validation are not implemented. Existing resources remain in AWS; do not infer their status from a saved record. Inspect the AWS console or CLI using the same named profile before taking an operational action.

## Verification state

Source now records a deployment only after ECS desired-count and pending-count checks, load-balancer target health, and an HTTP response from the configured health path pass. The current source also provides a fresh health-check action for recorded entries. The current source candidate has not been built or exercised against AWS. Catalog persistence, browser launching, health refresh, and real account behavior remain unverified.
