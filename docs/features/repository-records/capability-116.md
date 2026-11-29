# REQ-116: Wiki and documentation website source kept current

**Applies to:** public documentation website, repository records

**Current state:** Partial.

## Current delivery

GitHub Pages is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. The documentation site contains the current deployment guide, security notes, feature pages, and prepared wiki content.

The installer entrypoint calls a PDF builder that consumes the generated documentation pages. Its first run at source `f5dba470daea596f3efffba43e97d97e6dc6b341` stopped because `docs/api/README.md` was not copied into the composed site. Candidate `ab53451680f377f0568505f54eb22784be422522` included the API category in the composed output, then stopped when the PowerShell host could not resolve the PDF hash cmdlet. The .NET hash fix, complete page inventory, internal links, phone-size layout, and final PDF output remain unverified.

## What remains

The complete article and wiki inventory, internal routes, anchors, and required assets have not been verified on the live site. The GitHub Wiki is enabled but has no first page, so prepared pages remain under docs/wiki/pending/ and are not published wiki content.

The Windows static-site composer previously read UTF-8 source with the default encoding and could produce corrupted Cantonese labels. It now explicitly reads UTF-8; the local site output has not yet been rebuilt and deployed from this correction.

## Completion evidence

A finished item needs a readback of the live home page, all article and wiki routes, internal links, required assets, deployment source, and the exact repository homepage setting. The PDF must also be inspected for its page size, contents links, complete article and wiki inventory, and legibility. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-116).
