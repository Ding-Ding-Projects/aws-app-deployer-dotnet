# Changelog

## Unreleased

### Deployment activity and records

- Added a local catalog for deployments created by the application. A deployment is recorded only after the service, load-balancer targets, and application health endpoint pass their checks. The catalog stores deployment details and the last successful health result, not AWS credentials.
- Added an Activity view for recorded deployments. It can open a saved endpoint and run a live health check against the recorded ECS service, load-balancer target group, and application endpoint. A record is refreshed only when every check succeeds; a failed check preserves the previous successful record. The application does not discover or adopt other AWS resources.

- 新增本機部署目錄，只記錄由應用程式建立的部署。服務、負載平衡器目標及應用程式健康端點全部通過檢查後，才會儲存部署資料。目錄保存部署資料及最近一次成功的健康檢查結果，不會保存 AWS 憑證。
- 新增部署活動頁面，可開啟已記錄的端點，並對已記錄的 ECS 服務、負載平衡器目標群組及應用程式端點執行即時健康檢查。只有全部檢查成功，才會更新記錄；檢查失敗時，會保留上一筆成功記錄。應用程式不會搜尋或接管其他 AWS 資源。

### Documentation PDF layout

- Updated the feature-table value column sizing so long titles can wrap within the narrow PDF page width. The installer build for source `dbda3b9c0bcd930fe6d2f73d1c48e01fd2d214a9` stopped during compilation with 21 errors and 0 warnings, so no PDF or installer outputs were produced for that candidate. The source change has not been confirmed in a rebuilt PDF.

- 調整功能表格內容欄的寬度設定，讓較長的標題可在較窄的 PDF 頁面內換行。源碼 `dbda3b9c0bcd930fe6d2f73d1c48e01fd2d214a9` 的安裝程式建置在編譯階段停止，出現 21 個錯誤及 0 個警告，因此沒有為該候選版本產生 PDF 或安裝程式輸出。尚未透過重新建置的 PDF 確認換行效果。

### Verification and remaining work

- The corrected catalog source remains unbuilt. No tests or application screenshots were run, and no AWS resources were created.
- Starting, stopping, restarting, updating, duplicating, log retrieval, and removal actions are unavailable.
- The 121-item completeness inventory remains authoritative. Partial, pending, in-progress, and incomplete items remain open; this entry does not claim that the product is complete.

- 修正後的目錄源碼尚未建置。沒有執行測試或擷取應用程式畫面，亦沒有建立 AWS 資源。
- 目前未提供啟動、停止、重新啟動、更新、複製、讀取日誌或移除部署的操作。
- 121 項完整度清單仍是準則。部分完成、待處理、進行中及未完成的項目全部保持開啟；本記錄不代表產品已完成。
