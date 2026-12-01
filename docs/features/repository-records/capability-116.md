# REQ-116: Wiki and documentation website source kept current

**Applies to:** public documentation website, repository records

**Current state:** Partial.

## Current delivery

GitHub Pages is deployed at https://ding-ding-projects.github.io/aws-app-deployer-dotnet/. The repository homepage field was read back as that exact URL. The documentation site contains the current deployment guide, security notes, feature pages, and prepared wiki content.

The installer entrypoint calls a PDF builder that consumes the generated documentation pages. Source `f5dba470daea596f3efffba43e97d97e6dc6b341` stopped because `docs/api/README.md` was not copied into the composed site. Candidate `ab53451680f377f0568505f54eb22784be422522` included that category but stopped at PDF hashing. Candidate `a98962b7b70ba97393bf52a4231df0757adc6335` generated a 1423367-byte PDF with 149 articles and 5 prepared wiki pages, then stopped in installer restore. The PDF hash is `1BEA29A74C2D15322BEECCCB98CB56DCAD930DD534604CB41DE0B369E0709203`; its page size, links, inventory completeness, and legibility remain unverified.

## What remains

The complete article and wiki inventory, internal routes, anchors, and required assets have not been verified on the live site. The GitHub Wiki is enabled but has no first page, so prepared pages remain under docs/wiki/pending/ and are not published wiki content.

The Windows static-site composer previously read UTF-8 source with the default encoding and could produce corrupted Cantonese labels. It now explicitly reads UTF-8; the local site output has not yet been rebuilt and deployed from this correction.

Candidate `f1d5c47dfc868f3f40543747f16b3daf7f988493` generated a 1428248-byte PDF with 149 articles and 5 prepared wiki pages, SHA-256 `405BEAD599A16477E5B35ABA70E6B941E5B50B7546D9C848072652930BCA0D6F`. Its phone page size, contents destinations, internal links, complete source inventory, and legibility remain unverified. Installer packaging stopped with NU1005.

## Completion evidence

A finished item needs a readback of the live home page, all article and wiki routes, internal links, required assets, deployment source, and the exact repository homepage setting. The PDF must also be inspected for its page size, contents links, complete article and wiki inventory, and legibility. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-116).
