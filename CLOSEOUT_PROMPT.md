# Closeout prompt

Continue the full C# desktop application request for `Ding-Ding-Projects/aws-app-deployer-dotnet`. The application must publish an existing or locally built container image to private Amazon ECR and deploy it as an ECS Fargate service behind an Application Load Balancer. The user confirmed that the requested scope is the complete application and all 121 applicable product requirements. Do not describe the product as complete while any applicable requirement or required evidence remains open.

## Source and delivery state

- Current task source is `47c8d56ad9e38684f1a013581bf49e33da023728` on `ai/feature/20261129-aws-deployer`. The public `main` branch remains at `6c9b995e74423f7505beecfc93d518fcc1a76bf7`.
- The task checkout was clean at the current source. No product source files changed during this preservation pass.
- `build.bat /s` and `build-installer.bat /s` completed against source `47c8d56ad9e38684f1a013581bf49e33da023728`. The application compile reported 0 warnings and 0 errors. The root installer entrypoint verified an unsigned Squirrel.Windows installer for version 0.2.0.
- The source-bound PDF contains 150 articles and 5 prepared wiki pages, is 1,781,505 bytes, and has SHA-256 `40F72F80FB0F5E1867B21352DA400B9604101FF75BDF44617DF6DB7378F2D8C9`.
- `Setup.exe` is 65,181,184 bytes, SHA-256 `E27C9191A5D100C07008100BE5A115AD2D2953E06713048A2496BBC98DE5CB3D`. `RELEASES` is 84 bytes, SHA-256 `319689C484187E3C5EC99D094FC83E42DF3820976224851FA7164E86B4C341D7`. The full package is 64,276,154 bytes, SHA-256 `A39EAFF305BA9E648774DCF8406D6BD396138131C1E19A7D3F598B8CEC7B7C6B`. Input package SHA-256 is `2960CB922C10869EFEE1C0F2A00329CD0B283CD0327A3F6D4F37C60AD4BBE93E`.
- Package restore still reports three moderate SharpCompress advisories, one DeltaCompressionDotNet compatibility warning, and a missing package readme. No mitigation is verified.
- The task source has no release, no default-branch integration, and no documentation-site deployment. The live documentation site remains at `https://ding-ding-projects.github.io/aws-app-deployer-dotnet/` from the earlier public `main` source.

## Product state

The 121-item inventory records 94 Incomplete, 9 Partial, 9 In progress, 2 Pending, 1 Conditional, 1 Dormant, and 5 Not applicable. The source includes ECR publishing, protected Fargate stack creation, health checks, a local deployment catalog, and catalog-owned lifecycle controls.

The personal-wording JSON validator and local cache are present in source, but the Settings controls, application text integration, and drag-and-drop flow remain incomplete. The source has a branded ECR-to-Fargate-to-load-balancer title bar; its built appearance and the PDF title wrapping remain visually unverified. The design-board tool was unavailable. Network-topology preflight was identified as the next source lane, but no implementation was started in this preservation pass.

## Public-record and verification state

A fresh source scan checked 220 tracked files and 26 commit messages, with zero findings. After three progress comments were corrected, the current hosted-record scan covered one issue with 28 comments, one Discussion with 45 comments, no pull requests, no releases, and no additional pages. The final publication-language scan passed with zero findings. No commit history was rewritten.

No application tests, screenshots, installer installation, application launch, or AWS resource operations were run. The Status Hub record remains unavailable after the service rejected the current metadata shape; no retry was made. These limits do not constitute product acceptance.

## Next work

Resume the complete application scope from the task source after work can safely continue. Complete the network-topology preflight and the remaining applicable product requirements, including the missing settings and language workflows. Keep all AWS credentials out of source and logs. Preserve the task changes, update the issue and progress Discussion, run the required publication scan before any new push, and integrate the completed application into `main` only when the claimed work is actually complete. Any build after this documentation update must be pinned to its exact source; the existing build and package results remain bound to `47c8d56ad9e38684f1a013581bf49e33da023728`.

## 中文交接

請繼續完成 `Ding-Ding-Projects/aws-app-deployer-dotnet` 的完整 C# 桌面應用程式。應用程式須將現有或本機建置的容器映像發布到私人 Amazon ECR，再建立位於 Application Load Balancer 後方的 ECS Fargate 服務。使用者已確認範圍包含完整應用程式及 121 項適用要求。只要仍有要求或證據未完成，就不可稱產品已完成。

目前工作源碼為 `47c8d56ad9e38684f1a013581bf49e33da023728`，位於 `ai/feature/20261129-aws-deployer`；公開 `main` 仍是 `6c9b995e74423f7505beecfc93d518fcc1a76bf7`。此來源的兩個根建置入口已完成，應用程式編譯為 0 個警告、0 個錯誤，並核實 0.2.0 unsigned Squirrel.Windows 安裝包。PDF、安裝輸出、大小與 SHA-256 已於英文部分記錄。三項 SharpCompress 中度安全公告、一項 DeltaCompressionDotNet 相容性警告及缺少 package readme 仍未處理，亦未核實緩解方式。

121 項清單記錄 94 項 Incomplete、9 項 Partial、9 項 In progress、2 項 Pending、1 項 Conditional、1 項 Dormant 及 5 項 Not applicable。ECR 發布、受保護的 Fargate 堆疊、健康檢查、本機部署目錄及生命週期控制已有源碼。個人文字 JSON 驗證與本機快取尚未接上設定介面、應用程式文字及拖放流程。標題列有產品路線設計，但建置外觀與 PDF 標題換行仍未目視核實；設計畫板不可用。網絡拓撲預檢是下一項源碼工作，但本次保存階段未開始實作。

來源掃描檢查 220 個追蹤檔案及 26 個 commit 訊息，0 項發現。三則進度留言修正後，GitHub 紀錄掃描涵蓋 1 個 issue、28 則 comments、1 個 Discussion、45 則 comments，沒有 pull requests、release 或額外分頁。最終公開用語掃描通過，0 項發現。沒有改寫提交歷史。

本次沒有執行應用程式測試、畫面擷取、安裝、啟動或 AWS 資源操作。狀態服務因不接受目前的 metadata 格式而未能建立任務記錄，沒有重試。這些限制不代表產品已驗收。

待後續恢復工作時，從上述工作源碼繼續完成網絡拓撲預檢及所有適用產品要求，包括尚缺的設定與語言流程。AWS 憑證不得放入源碼或日誌。保留工作，更新 issue 與進度 Discussion，任何新 push 前先執行公開用語掃描；只有在實際完成所聲稱工作後才整合至 `main`。此文件更新後的任何建置都須綁定精確源碼；現有建置與安裝結果仍只對應 `47c8d56ad9e38684f1a013581bf49e33da023728`。
