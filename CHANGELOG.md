# Changelog

## Unreleased

### Deployment activity and records

- Added a local catalog for deployments created by the application. A deployment is recorded only after the service, load-balancer targets, and application health endpoint pass their checks. The catalog stores deployment details and the last successful health result, not AWS credentials.
- Added an Activity view for recorded deployments. It can open a saved endpoint and run a live health check against the recorded ECS service, load-balancer target group, and application endpoint. A record is refreshed only when every check succeeds; a failed check preserves the previous successful record. The application does not discover or adopt other AWS resources.
- Added lifecycle controls for catalog-owned deployments: start, stop, restart, update to a newly published image, duplicate into a separately reviewed stack, view recent CloudWatch Logs output, and remove after an exact deployment-specific confirmation. Actions check stack ownership tags and saved stack, service, target-group, and log-group identifiers against current AWS state. Removal keeps the ECR repository and image and removes the local record only after stack deletion is confirmed.

- 新增本機部署目錄，只記錄由應用程式建立的部署。服務、負載平衡器目標及應用程式健康端點全部通過檢查後，才會儲存部署資料。目錄保存部署資料及最近一次成功的健康檢查結果，不會保存 AWS 憑證。
- 新增部署活動頁面，可開啟已記錄的端點，並對已記錄的 ECS 服務、負載平衡器目標群組及應用程式端點執行即時健康檢查。只有全部檢查成功，才會更新記錄；檢查失敗時，會保留上一筆成功記錄。應用程式不會搜尋或接管其他 AWS 資源。
- 新增只適用於目錄內已記錄部署的操作：啟動、停止、重新啟動、更新至新發布的映像、複製為另一個需審核的堆疊、檢視近期 CloudWatch Logs 輸出，以及經部署名稱確認後移除。啟用操作前會把堆疊擁有權標籤，以及堆疊、服務、目標群組及日誌群組識別碼與目前 AWS 狀態核對。移除時會保留 ECR 儲存庫和映像，並只在確認堆疊刪除後移除本機記錄。
- Added a reviewed desired task count from 1 to 10 for new Fargate deployments. The selected count is sent to CloudFormation and included in the cost confirmation.
- 新增建立 Fargate 服務時選擇 1 至 10 個目標工作數量的設定。所選數量會傳送至 CloudFormation，並列入費用確認內容。

### Documentation PDF layout

- Updated PDF table transformation to preserve each cell's original content inside a shrinkable value container with text wrapping. Source `801f538ff2fdf397c1f80bb5d2d869659e75c2b9` compiled and packaged; its 212-page PDF at 270 x 480 points has 150 named destinations, 298 internal links, 123 external links, 1,449,802 bytes, and SHA-256 `681F5E87C6A6F7BC81D75352CFD288C1D828E7E625F51169CF3FB2B1B4EE8C62`. Page 16 still clips the final character of the `REQ-005` title. The new source correction has not been rebuilt.

- 更新 PDF 表格轉換，將每個儲存格原有內容保留在可收縮並支援換行的容器內。源碼 `801f538ff2fdf397c1f80bb5d2d869659e75c2b9` 已成功編譯及打包；其 PDF 共 212 頁，頁面尺寸為 270 x 480 點，包含 150 個命名目的地、298 個內部連結及 123 個外部連結，大小為 1,449,802 位元組，SHA-256 為 `681F5E87C6A6F7BC81D75352CFD288C1D828E7E625F51169CF3FB2B1B4EE8C62`。第 16 頁仍然裁掉 `REQ-005` 標題的最後一個字元。新的源碼修正尚未重新建置。

### Locked restore and installer entrypoint

- Fixed the NU1004 locked-restore mismatch by declaring `win-x64` in the application project and regenerating the package lock with the runtime, self-contained, and single-file properties used by dependency bootstrap. `build-installer.bat /s` now treats `/s` as the silent switch and selects version 0.2.0 by default. The root installer route then completed: application compilation reported 0 warnings and 0 errors, documentation composition succeeded, and PDF plus installer outputs were generated.
- The first compile after the lock repair reported five errors and one warning in `ManagedDeploymentManager.cs`: nullable termination-protection values needed explicit Boolean handling, `FilterLogEventsRequest.StartTime` needed Unix milliseconds, and obsolete `Interleaved` usage was removed. These were corrected before the successful compile with 0 warnings and 0 errors.
- The successful run used a dirty working copy at HEAD `b406fca01ee36007bd3c9b75d17750c03c9a655d`; its embedded source identifier therefore does not prove source-bound outputs. The PDF log reported 150 articles, 5 prepared wiki pages, 1,650,561 bytes, and SHA-256 `CACF2929E04E9F5F24396C08829F4EF9A412BFEB631387BE732249623BE10575`. Setup.exe is 65,170,432 bytes with SHA-256 `ECD3A74FC163858EA507D14F28439379CE0D592AB6D67A1135A81878ED3E416B`; RELEASES is 84 bytes with SHA-256 `722100C0AAFC84B2A678043BA40FD9A1713FF8325BA69DB62C26137A5578ED74`; the full package is 64,265,260 bytes with SHA-256 `27488F6B769B243E40506AB19F524F9657029C070E374ECCCFFD828BEC1D01F6`; the input package SHA-256 is `DE68567AC26F061007356BD8533FF734F610DA465917326531411B75F9E1B69E`.
- Packaging advisories remain unmitigated: three moderate SharpCompress advisories and one DeltaCompressionDotNet compatibility warning. No tests, application screenshots, or AWS resources were used for this run.

- 修正 NU1004 鎖定還原不一致：在應用程式專案中宣告 `win-x64`，並按依賴下載流程使用的執行環境、自包含及單一檔案屬性重新產生套件鎖。`build-installer.bat /s` 現在會把 `/s` 視為靜默開關，並預設使用版本 0.2.0。之後根安裝程式流程完成：應用程式編譯為 0 個警告、0 個錯誤，文件組合成功，並產生 PDF 及安裝程式輸出。
- 鎖檔修正後首次編譯在 `ManagedDeploymentManager.cs` 發現五個錯誤及一項警告：終止保護 nullable 值需要明確轉為布林值，`FilterLogEventsRequest.StartTime` 需要使用 Unix 毫秒，並移除了已過時的 `Interleaved` 用法。以上問題在後續 0 個警告、0 個錯誤的編譯前已修正。
- 成功執行時的工作目錄有未提交修改，HEAD 為 `b406fca01ee36007bd3c9b75d17750c03c9a655d`；因此內嵌的源碼識別碼不代表輸出已與單一源碼版本綁定。PDF 日誌記錄 150 篇文章、5 個待發布維基頁面、1,650,561 位元組及 SHA-256 `CACF2929E04E9F5F24396C08829F4EF9A412BFEB631387BE732249623BE10575`。Setup.exe 大小為 65,170,432 位元組，SHA-256 `ECD3A74FC163858EA507D14F28439379CE0D592AB6D67A1135A81878ED3E416B`；RELEASES 大小為 84 位元組，SHA-256 `722100C0AAFC84B2A678043BA40FD9A1713FF8325BA69DB62C26137A5578ED74`；完整套件大小為 64,265,260 位元組，SHA-256 `27488F6B769B243E40506AB19F524F9657029C070E374ECCCFFD828BEC1D01F6`；輸入套件 SHA-256 為 `DE68567AC26F061007356BD8533FF734F610DA465917326531411B75F9E1B69E`。
- 套件封裝警告尚未處理：SharpCompress 有三項中度安全公告，DeltaCompressionDotNet 有一項相容性警告。本次沒有執行測試或擷取應用程式畫面，亦沒有連接 AWS 或建立任何資源。

### Verification and remaining work

- The lock repair, lifecycle controls, CloudWatch Logs package, table-transform, and desired-task-count source changes are present in the working copy. The root installer run completed on the dirty copy but is not source-bound. No tests or application screenshots were run, and no AWS resources were created.
- Lifecycle actions are present in source but remain unbuilt and unverified against AWS. Start, stop, restart, image update, duplicate-as-new, recent logs, and confirmation-gated removal are restricted to entries whose saved stack, ECS service, target group, and log group match live AWS state.
- The 121-item completeness inventory remains authoritative. Partial, pending, in-progress, and incomplete items remain open; this entry does not claim that the product is complete.

- 鎖定還原修正、生命週期操作、CloudWatch Logs 套件、表格轉換及目標工作數量源碼修改已在工作副本中。根安裝程式流程雖然完成，但輸出並未與乾淨源碼版本綁定。沒有執行測試或擷取應用程式畫面，亦沒有建立 AWS 資源。
- 生命週期操作已加入源碼，但尚未建置或透過 AWS 即時狀態驗證。啟動、停止、重新啟動、更新映像、複製為新部署、檢視近期日誌及確認後移除，只適用於本機記錄中堆疊、ECS 服務、目標群組及日誌群組識別碼均與 AWS 即時狀態吻合的項目。
- 121 項完整度清單仍是準則。部分完成、待處理、進行中及未完成的項目全部保持開啟；本記錄不代表產品已完成。
