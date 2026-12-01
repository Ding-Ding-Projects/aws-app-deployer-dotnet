# Roadmap

## Core deployment workflow

- [x] Both root entrypoints succeeded for source `77755584bd88761231a6cdb930c4b20dd7703979`; `git ls-remote` returned the same SHA. Application compilation reported 0 warnings and 0 errors, and the unsigned 0.2.0 Squirrel installer was verified. PDF, Setup.exe, RELEASES, and full-package sizes and hashes are recorded in `CLOSEOUT_PROMPT.md`. Three moderate SharpCompress advisories, one DeltaCompressionDotNet compatibility warning, and the missing package readme remain unresolved. No tests, screenshots, installer execution, application launch, or AWS resource operations occurred. 兩個根入口均以源碼 `77755584bd88761231a6cdb930c4b20dd7703979` 成功完成，`git ls-remote` 讀回相同 SHA。應用程式編譯為 0 個警告、0 個錯誤，0.2.0 unsigned Squirrel 安裝包已核實。PDF、Setup.exe、RELEASES 及完整套件的大小與雜湊記錄於 `CLOSEOUT_PROMPT.md`。三項 SharpCompress 中度安全公告、一項 DeltaCompressionDotNet 相容性警告及套件缺少 readme 仍未處理。沒有執行測試、截圖、安裝程式、應用程式或 AWS 資源操作。
- [x] Earlier source `666bd15d8b3b3ce6c73d36a9ba91f817248362e9` also had a successful source-bound build; its separate hashes remain historical evidence in the handoff.
- [ ] Rebuild and package the current table-wrapping correction through the root entrypoints. Source `801f538ff2fdf397c1f80bb5d2d869659e75c2b9` compiled and packaged successfully, but its 212-page PDF (270 x 480 points, 150 named destinations, 298 internal links, 123 external links, 1,449,802 bytes, SHA-256 `681F5E87C6A6F7BC81D75352CFD288C1D828E7E625F51169CF3FB2B1B4EE8C62`) still clips the final character of the `REQ-005` title on page 16. The HTML transform now wraps original cell nodes in a shrinkable value container. Rebuild and confirm the PDF before marking this layout item complete.
- [ ] Build and verify the configurable desired task count. Source accepts 1 to 10 Fargate tasks and includes the selection in deployment review; compiled and live AWS behavior remain unverified.
- [ ] Verify new ECS/Fargate service creation, public load-balancer routing, target health, HTTPS redirect, and rollback using a real deployment.
- [ ] Add and verify network discovery and preflight for VPCs, Availability Zones, subnet routes, NAT, and ECR endpoints. Source now performs a pre-stack read-only subnet check for existence, availability, VPC membership, duplicate IDs, public/private Availability Zone spread, and active internet-gateway default routes on public subnets. Build and real-account verification remain unrun; private subnet NAT/ECR endpoint reachability remains unverified.
- [ ] Verify logs, service health, cancellation, and deployment recovery from the built desktop application.
- [ ] Build and verify local deployment history persistence, endpoint opening, catalog recovery, and an actual live status refresh. The current source writes only after successful deployment or a successful live health check; AWS behavior and persistence remain unverified.
- [ ] Build and verify catalog-owned start, stop, restart, same-stack image update, duplicate-as-new, recent log retrieval, and confirmation-gated removal. Source checks saved CloudFormation, ECS service, target-group, and log-group identifiers before enabling actions; live operation, cancellation, rollback, and deletion behavior remain unverified. Drift review and broader recovery are not implemented. 建置後驗證只針對目錄內部署的啟動、停止、重新啟動、同一堆疊映像更新、複製為新部署、近期日誌檢視及確認後移除；即時操作、取消、回滾及刪除行為尚未驗證，漂移檢查及更完整的復原流程仍未實作。

## Required product coverage

- [ ] Complete every applicable product, documentation, and repository requirement in the feature coverage record. No item is waived.
- [ ] Implement the remaining application workflows and settings with localization, persistence, accessibility, built-interface verification, and evidence.
- [ ] Complete the language-mode and personal-wording workflow. The persisted English/Cantonese/bilingual mode and bounded version-1 local JSON validator/cache compiled at source 777, but Settings selection, upload/drop UI, text-consumer integration, localized results, palette/search and regex support, celebrations, and runtime proof remain incomplete. 語言模式及個人文字流程仍未完成。源碼 777 已編譯包含可保存的英文／粵語／雙語模式及有界版本 1 本機 JSON 驗證／快取；Settings 選擇器、上傳／拖放介面、文字接駁、本地化結果、命令面板／搜尋及 regex、慶祝效果和執行證據仍未完成。
- [ ] Replace the current local top bar handoff with a reviewed design-board handoff and inspect the real built interface. The design-board control is unavailable in the current development session.
- [ ] Deliver and verify the public documentation website, complete articles, wiki content, internal navigation, and the repository homepage address.
- [ ] Generate and verify a phone-size documentation PDF from the same reviewed documentation source, including its linked contents, every article and prepared wiki page, and all internal links.
- [ ] Verify the setup wizard, Squirrel installer, app update path, build companion, and all required deployment forms.
- [ ] Resolve the installer-tool security blocker and complete dependency verification. `squirrel.windows` 2.0.1 pins `SharpCompress` 0.17.1 exactly; the official package/release listings show no newer Squirrel.Windows release, while three advisories are fixed only in later SharpCompress versions. Do not override the exact dependency or suppress warnings. Wait for a supported upstream package update or documented resolution; installation, update, uninstall, and security verification remain incomplete. 解決安裝工具安全阻礙並完成相依清單核實。`squirrel.windows` 2.0.1 精確鎖定 `SharpCompress` 0.17.1；官方套件及發布清單未見較新 Squirrel.Windows 發布，而三項安全公告只在較新 SharpCompress 版本修正。不可覆寫精確相依版本或隱藏警告。待上游提供受支援套件更新或正式解決方案；安裝、更新、解除安裝及安全驗證仍未完成。
- [ ] Verify actual Status Hub integration, release publication, and required evidence.

## Release and recovery

- [ ] Add the pinned GitHub Actions build, Pages deployment, and normal release workflows with source-bound assets.
- [ ] Build and inspect the installer, then publish a normal release with the expected assets.
- [ ] Verify the live documentation home and its exact repository homepage setting.
- [ ] Preserve current captures and historical references separately after built-interface acceptance.
