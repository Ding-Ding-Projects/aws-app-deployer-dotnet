# REQ-096: Genuine Squirrel.Windows installers

**Applies to:** desktop application, repository records

**Current state:** Partial.

## Current candidate

The 0.1.0 baseline produced Setup.exe, RELEASES, and a full package. The successful 0.2.0 installer run at source `b5816f19b2c5bfef25020dfefb3400bcfd989c26` produced Setup.exe, RELEASES, and AwsAppDeployer-0.2.0-full.nupkg. The RELEASES SHA-1 and byte count match the full package. The exact SHA-256 values are recorded in HANDOFF.md.

The `f5dba470daea596f3efffba43e97d97e6dc6b341` and `ab53451680f377f0568505f54eb22784be422522` installer runs stopped before Squirrel packaging. Candidate `a98962b7b70ba97393bf52a4231df0757adc6335` generated the PDF but stopped in package-project restore with MSB5029, so it produced no installer outputs. The current restore fix is unbuilt. Installation, launch, update, uninstall, and security verification remain open. The packaging tool has SharpCompress 0.17.1 advisories and a DeltaCompressionDotNet compatibility warning.

The source-bound installer run for `2754f03c6806b80ac6ae5a913c4305ef49aed302` succeeded, but the package-tool security advisories remain unresolved. The locked `squirrel.windows` 2.0.1 package requires `SharpCompress` exactly at 0.17.1. Its published package metadata lists 2.0.1 as the latest version, and the upstream release list also identifies 2.0.1 as latest. The three relevant advisories are [GHSA-fxh6-w476-hgr4](https://github.com/advisories/GHSA-fxh6-w476-hgr4), patched in 0.21.0; [GHSA-jp7f-grcv-6mjf](https://github.com/advisories/GHSA-jp7f-grcv-6mjf), patched in 0.29; and [GHSA-6c8g-7p36-r338](https://github.com/advisories/GHSA-6c8g-7p36-r338), patched in 0.48.0. Version 0.17.1 predates all three fixes. No newer supported Squirrel.Windows package is available to adopt. Overriding its exact dependency or suppressing the warnings would not be a supported resolution, so neither was done. The separate DeltaCompressionDotNet compatibility warning also remains. Security verification stays incomplete until the upstream package supplies a supported dependency update or equivalent documented resolution.

源碼綁定安裝建置 `2754f03c6806b80ac6ae5a913c4305ef49aed302` 已成功，但封裝工具安全公告仍未解決。鎖定的 `squirrel.windows` 2.0.1 套件要求 `SharpCompress` 精確版本為 0.17.1。已發布套件資料及上游發布清單均列 2.0.1 為最新版本。相關公告為 [GHSA-fxh6-w476-hgr4](https://github.com/advisories/GHSA-fxh6-w476-hgr4)，修正版本為 0.21.0；[GHSA-jp7f-grcv-6mjf](https://github.com/advisories/GHSA-jp7f-grcv-6mjf)，修正版本為 0.29；以及 [GHSA-6c8g-7p36-r338](https://github.com/advisories/GHSA-6c8g-7p36-r338)，修正版本為 0.48.0。0.17.1 早於以上全部修正。目前沒有較新的受支援 Squirrel.Windows 套件可採用。強行覆寫精確套件相依版本或隱藏警告均不屬受支援的解決方法，因此沒有採用。DeltaCompressionDotNet 相容性警告亦仍存在。須待上游套件提供受支援的相依版本更新或等效的正式解決方案，安全驗證才能完成。

Candidate `f1d5c47dfc868f3f40543747f16b3daf7f988493` generated the PDF with 149 articles and 5 prepared wiki pages, then failed during package-project restore with NU1005. Squirrel packaging and installer output verification did not run, so no installer outputs were produced. The separate package lock and locked restore fix remain unbuilt.

## Completion evidence

A finished item needs the real installer workflow, exact source provenance, expected output files and hashes, installation, update, uninstall, and a reviewed dependency inventory. This article and the linked status row do not claim those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-096).
