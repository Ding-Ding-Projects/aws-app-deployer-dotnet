# Closeout prompt

Continue the complete C# deployment manager requested for `Ding-Ding-Projects/aws-app-deployer-dotnet`. The product publishes container images to Amazon ECR and creates ECS Fargate services behind an Application Load Balancer. The requested product-specific title bar remains in scope. Apply every applicable item in the 121-row product inventory, keep genuinely inapplicable items with specific reasons, and never describe incomplete behavior as finished.

## Source and current work

- Public `main` and the live documentation source are at `6c9b995e74423f7505beecfc93d518fcc1a76bf7`.
- Task ref `ai/feature/20261129-aws-deployer` is pushed through `eafb4b339929c5334726c4a1e8acbfc73e440081`.
- The latest source changes are local and uncommitted. They add catalog-owned start, stop, restart, same-stack image update, duplicate-as-new, recent log retrieval, and confirmation-gated removal. Every action validates the saved stack, ECS service, and target-group identifiers against current AWS state before it is offered and again before execution. Failed actions preserve the catalog record; removal deletes it only after stack deletion is confirmed. These source changes and the CloudWatch Logs package have not been built or exercised.
- Source `801f538ff2fdf397c1f80bb5d2d869659e75c2b9` compiled and packaged. Its PDF has 212 pages at 270 x 480 points, 150 named destinations, 298 internal links, and 123 external links; size is 1,449,802 bytes and SHA-256 is `681F5E87C6A6F7BC81D75352CFD288C1D828E7E625F51169CF3FB2B1B4EE8C62`. Page 16 still clips the final character of the `REQ-005` title. The original cell content is now wrapped in a shrinkable value container in `scripts/build-docs-pdf.ps1`; this source correction remains unbuilt.
- `docs/deployment/managed-deployments.md` was corrected to match its public export. Newly changed public Markdown still requires the canonical export review and publication-language scan before preservation. No public push has occurred for the current changes.

## Changed paths awaiting preservation

- `CHANGELOG.md`
- `CLOSEOUT_PROMPT.md`
- `HANDOFF.md`
- `ROADMAP.md`
- `build-installer.bat`
- `docs/completeness/feature-status.md`
- `src/AwsAppDeployer/AwsAppDeployer.csproj`
- `src/AwsAppDeployer/Services/ManagedDeploymentManager.cs`
- `src/AwsAppDeployer/packages.lock.json`

## Verification and remaining work

- Source `dbda3b9c0bcd930fe6d2f73d1c48e01fd2d214a9` previously failed compilation with 21 errors and 0 warnings because the deployment catalog lacked `using System.IO;`. The corrected source `801f538ff2fdf397c1f80bb5d2d869659e75c2b9` compiled and packaged successfully. Its source-bound PDF has 212 phone-size pages at 270 x 480 points, 150 named destinations, 298 internal links, and 123 external links. It is 1,449,802 bytes with SHA-256 `681F5E87C6A6F7BC81D75352CFD288C1D828E7E625F51169CF3FB2B1B4EE8C62`.
- The NU1004 mismatch was caused by the app restore lock lacking the `win-x64` runtime graph and its implicit linker dependency while the root dependency bootstrap requested that runtime in locked mode. The project now declares `RuntimeIdentifiers=win-x64`; the lock was regenerated using the installer restore properties, and `/s` now chooses the default application version.
- `build-installer.bat /s` then passed locked restore, compiled with 0 warnings and 0 errors, and produced the PDF and Squirrel installer outputs in the dirty working copy at HEAD `b406fca01ee36007bd3c9b75d17750c03c9a655d`. The outputs are not source-bound. The PDF log reported 150 articles and 5 prepared wiki pages, 1,650,561 bytes, SHA-256 `CACF2929E04E9F5F24396C08829F4EF9A412BFEB631387BE732249623BE10575`. Setup.exe: 65,170,432 bytes, SHA-256 `ECD3A74FC163858EA507D14F28439379CE0D592AB6D67A1135A81878ED3E416B`. RELEASES: 84 bytes, SHA-256 `722100C0AAFC84B2A678043BA40FD9A1713FF8325BA69DB62C26137A5578ED74`. Full package: 64,265,260 bytes, SHA-256 `27488F6B769B243E40506AB19F524F9657029C070E374ECCCFFD828BEC1D01F6`. Input package SHA-256: `DE68567AC26F061007356BD8533FF734F610DA465917326531411B75F9E1B69E`.
- Packaging reported three moderate SharpCompress advisories and one DeltaCompressionDotNet compatibility warning; neither was mitigated. No tests, reviews, screenshots, or AWS resources were used or created.
- The first compile after the locked-restore repair found five errors and one obsolete-property warning in `ManagedDeploymentManager.cs`: nullable termination-protection values needed explicit handling, CloudWatch Logs `StartTime` needed Unix milliseconds, and `Interleaved` was obsolete. The source corrections were included before the successful 0-warning, 0-error compile.
- 鎖定還原修正後首次編譯在 `ManagedDeploymentManager.cs` 發現五個錯誤及一項過時屬性警告：終止保護 nullable 值需明確處理，CloudWatch Logs `StartTime` 需使用 Unix 毫秒，`Interleaved` 已過時。以上源碼修正已在其後 0 個警告、0 個錯誤的編譯前完成。
- NU1004 的原因是應用程式還原鎖檔欠缺 `win-x64` 執行環境相依圖及其隱含 linker 相依項，但根依賴下載流程在鎖定模式要求該執行環境。專案現已宣告 `RuntimeIdentifiers=win-x64`，並按安裝程式還原屬性更新鎖檔；`/s` 現會選取預設應用程式版本。
- 其後 `build-installer.bat /s` 通過鎖定還原，編譯結果為 0 個警告、0 個錯誤，並在 HEAD `b406fca01ee36007bd3c9b75d17750c03c9a655d` 的未提交工作副本中產生 PDF 及 Squirrel 安裝程式輸出。輸出未與固定源碼版本綁定。PDF 日誌記錄 150 篇文章、5 個待發布維基頁面，大小 1,650,561 位元組，SHA-256 `CACF2929E04E9F5F24396C08829F4EF9A412BFEB631387BE732249623BE10575`。Setup.exe 大小為 65,170,432 位元組，SHA-256 `ECD3A74FC163858EA507D14F28439379CE0D592AB6D67A1135A81878ED3E416B`；RELEASES 大小為 84 位元組，SHA-256 `722100C0AAFC84B2A678043BA40FD9A1713FF8325BA69DB62C26137A5578ED74`；完整套件大小為 64,265,260 位元組，SHA-256 `27488F6B769B243E40506AB19F524F9657029C070E374ECCCFFD828BEC1D01F6`；輸入套件 SHA-256 為 `DE68567AC26F061007356BD8533FF734F610DA465917326531411B75F9E1B69E`。
- 封裝時仍有三項 SharpCompress 中度安全公告及一項 DeltaCompressionDotNet 相容性警告，尚未處理。沒有執行測試、審查或畫面擷取，亦沒有使用或建立 AWS 資源。
- The same PDF still clips the final character of the `REQ-005` title in the page 16 feature-status table. The HTML transform now wraps each original cell node inside a block-level value container with shrinkable minimum sizing and text wrapping. The fix has not been built or confirmed in a new PDF.
- The deployment form now accepts 1 to 10 Fargate tasks, validates the count, submits it as a CloudFormation parameter, and includes it in the cost confirmation. This additional source change also remains unbuilt.
- Activity source now has lifecycle actions for verified catalog entries: start, stop, restart, same-stack image update, duplicate-as-new, recent log retrieval, and confirmation-gated removal. The manager checks stack ownership, identifiers, and live state before enabling each control and rechecks before execution. Cancellation or failed health checks preserve the local record; CloudFormation may continue after local monitoring stops. Removal retains the ECR repository and image and removes the local record only after CloudFormation deletion is confirmed. These controls, package-lock updates, and documentation have not been built or exercised.
- Activity 源碼已為通過目錄核對的部署加入啟動、停止、重新啟動、同一堆疊映像更新、複製為新部署、檢視近期日誌及確認後移除。管理器會在顯示操作前核對堆疊擁有權、識別碼和即時狀態，執行前再次檢查。取消或健康檢查失敗會保留本機記錄；CloudFormation 在本機監察停止後仍可能繼續。移除會保留 ECR 儲存庫和映像，並只在確認堆疊刪除後移除本機記錄。相關操作、套件鎖及文件尚未建置或驗證。
- Package restore reported three moderate SharpCompress advisories and one DeltaCompressionDotNet compatibility warning. No mitigation is verified.
- The feature inventory currently records 97 Incomplete, 6 Partial, 9 In progress, 2 Pending, 1 Conditional, 1 Dormant, and 5 Not applicable items. No waiver is recorded.
- No AWS resources have been created. Installer installation and update behavior, live AWS operation, the built desktop interface, the complete feature inventory, public documentation deployment for the current changes, and GitHub Wiki publication remain incomplete or unverified.
- The current ultra-speed feature-or-fix release pass does not run product tests, linters, static analysis, reviews, or application captures. The PDF page review is document-render inspection, not application acceptance.
- The Status Hub record was not created because the Hub rejected the session update with HTTP 400, `Private emission metadata contains an unssupported field.` No retry of the unchanged request was made.

## Next steps

1. Export and review each changed public Markdown file, then run the complete publication-language scan before staging.
2. Review the exact task-owned paths, stage only those files, create a bilingual public-safe preservation commit, push the task ref, and read back the exact SHA. Run the required global-instructions synchronization once after the push.
3. Build `build-installer.bat` against the exact corrected source SHA. Confirm compilation completes, then read back the PDF and installer outputs. Inspect PDF page 16 and confirm the full `REQ-005` title is visible before closing this layout issue.
4. Continue the complete product scope. Keep all unfinished inventory items visible. Do not publish a release or call the application complete while the requested scope or required product items remain unfinished.
5. Integrate completed work into public `main`, verify the GitHub Pages deployment and homepage field, publish the normal release with source-bound assets, and keep issue #1 and Discussion #2 current. No PR or current-source deployment exists yet.

The last known project issue is open at https://github.com/Ding-Ding-Projects/aws-app-deployer-dotnet/issues/1. The rolling progress Discussion is https://github.com/Ding-Ding-Projects/aws-app-deployer-dotnet/discussions/2.
