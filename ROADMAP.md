# Roadmap

## Core deployment workflow

- [ ] Re-run the exact root installer entrypoint against a clean source candidate after the locked runtime graph repair. `build-installer.bat /s` passed locked restore, compiled with 0 warnings and 0 errors, and produced PDF/installer outputs in a dirty working copy whose HEAD was `b406fca01ee36007bd3c9b75d17750c03c9a655d`; those outputs are not source-bound. The first compile after the restore correction reported five nullable/CloudWatch Logs type errors and one obsolete-property warning in `ManagedDeploymentManager.cs`; they are fixed in the working copy. Three moderate SharpCompress advisories and one DeltaCompressionDotNet compatibility warning remain. 乾淨源碼候選版本仍須重新執行根安裝程式入口。`build-installer.bat /s` 已通過鎖定還原，編譯為 0 個警告、0 個錯誤，並在 HEAD 為 `b406fca01ee36007bd3c9b75d17750c03c9a655d` 的未提交工作副本中產生 PDF 和安裝程式輸出；該輸出並未與固定源碼版本綁定。還原修正後首次編譯在 `ManagedDeploymentManager.cs` 發現的五個 nullable／CloudWatch Logs 型別錯誤及一項過時屬性警告已在工作副本修正。三項 SharpCompress 中度安全公告及一項 DeltaCompressionDotNet 相容性警告仍未處理。
- [ ] Rebuild and package the current table-wrapping correction through the root entrypoints. Source `801f538ff2fdf397c1f80bb5d2d869659e75c2b9` compiled and packaged successfully, but its 212-page PDF (270 x 480 points, 150 named destinations, 298 internal links, 123 external links, 1,449,802 bytes, SHA-256 `681F5E87C6A6F7BC81D75352CFD288C1D828E7E625F51169CF3FB2B1B4EE8C62`) still clips the final character of the `REQ-005` title on page 16. The HTML transform now wraps original cell nodes in a shrinkable value container. Rebuild and confirm the PDF before marking this layout item complete.
- [ ] Build and verify the configurable desired task count. Source accepts 1 to 10 Fargate tasks and includes the selection in deployment review; compiled and live AWS behavior remain unverified.
- [ ] Verify new ECS/Fargate service creation, public load-balancer routing, target health, HTTPS redirect, and rollback using a real deployment.
- [ ] Add network discovery and preflight for VPCs, Availability Zones, subnet routes, NAT, and ECR endpoints.
- [ ] Verify logs, service health, cancellation, and deployment recovery from the built desktop application.
- [ ] Build and verify local deployment history persistence, endpoint opening, catalog recovery, and an actual live status refresh. The current source writes only after successful deployment or a successful live health check; AWS behavior and persistence remain unverified.
- [ ] Build and verify catalog-owned start, stop, restart, same-stack image update, duplicate-as-new, recent log retrieval, and confirmation-gated removal. Source checks saved CloudFormation, ECS service, target-group, and log-group identifiers before enabling actions; live operation, cancellation, rollback, and deletion behavior remain unverified. Drift review and broader recovery are not implemented. 建置後驗證只針對目錄內部署的啟動、停止、重新啟動、同一堆疊映像更新、複製為新部署、近期日誌檢視及確認後移除；即時操作、取消、回滾及刪除行為尚未驗證，漂移檢查及更完整的復原流程仍未實作。

## Required product coverage

- [ ] Complete every applicable product, documentation, and repository requirement in the feature coverage record. No item is waived.
- [ ] Implement the remaining application workflows and settings with localization, persistence, accessibility, built-interface verification, and evidence.
- [ ] Replace the current local top bar handoff with a reviewed design-board handoff and inspect the real built interface. The design-board control is unavailable in the current development session.
- [ ] Deliver and verify the public documentation website, complete articles, wiki content, internal navigation, and the repository homepage address.
- [ ] Generate and verify a phone-size documentation PDF from the same reviewed documentation source, including its linked contents, every article and prepared wiki page, and all internal links.
- [ ] Verify the setup wizard, Squirrel installer, app update path, build companion, and all required deployment forms.
- [ ] Resolve the transitive installer-tool advisories and prove the final installer dependency inventory.
- [ ] Verify actual Status Hub integration, release publication, and required evidence.

## Release and recovery

- [ ] Add the pinned GitHub Actions build, Pages deployment, and normal release workflows with source-bound assets.
- [ ] Build and inspect the installer, then publish a normal release with the expected assets.
- [ ] Verify the live documentation home and its exact repository homepage setting.
- [ ] Preserve current captures and historical references separately after built-interface acceptance.
