# Closeout prompt

Continue the full C# AWS deployment application scope. Do not claim completion while applicable features or required proof remain open.

## Latest verified source and build

- Public repository: `Ding-Ding-Projects/aws-app-deployer-dotnet`.
- Task ref: `ai/feature/20261129-aws-deployer`. Source SHA `666bd15d8b3b3ce6c73d36a9ba91f817248362e9` is on the ref; `git ls-remote` returned the same SHA.
- `build.bat /s` and `build-installer.bat /s` completed for that exact source. The application compile had 0 warnings and 0 errors, and the 0.2.0 unsigned Squirrel installer was verified.
- PDF: 1,691,781 bytes, 150 articles, 5 prepared wiki pages, SHA-256 `94AD89AB638DFBF4B1A70DEA934844EF08DFC3436B1D56218D9899F15B6EBCB6`.
- Setup.exe: 65,170,432 bytes, SHA-256 `68E9B0F973C898BBA0D99B3B86DD8CBDB49987000200E587ABB6A2E002F82521`.
- RELEASES: 84 bytes, SHA-256 `240DB5842874052A93D3ED9C09811B8148FDC3EF881AC64B8878F9BDEEAD5DF6`.
- Full package: 64,265,276 bytes, SHA-256 `5DBADD3D3D774FFC941FC256444E3FF46E8A838C28CAA8043BAEE72F83D654BD`.
- Input package SHA-256: `3211DB1D1A64A0854B099120FB87960B049AE307D76D43065C6EE2790D16D899`.
- Package advisories remain unmitigated: three moderate SharpCompress advisories and one DeltaCompressionDotNet compatibility warning. NuGet also reports a missing package readme.

## Current unbuilt source work

- Added an `ApplicationLanguageMode` model and local versioned store for English, Cantonese, and bilingual modes.
- Added a generic version-1 personal-wording validator and local cache. It enforces a strict UTF-8 size limit of 256 KiB, JSON depth of 8, 160 Unicode code points per key, 1,000 per replacement value, dynamic entry count, duplicate and unsafe-key rejection, string-only replacements, supported fields and version, atomic persistence, cache revalidation, and clear-to-original behavior. No real mappings are included or loaded during development.
- These foundations have not been built or tested. The visible language selector, Settings upload control, window drop handler, integration with displayed text, status/replace/clear controls, search and regex-builder integration, localization resources, and celebrations remain unfinished. The design-board tool is unavailable; the title-bar and PDF layout findings remain visually unverified.

## Feature inventory and remaining proof

At verified source `666bd15d8b3b3ce6c73d36a9ba91f817248362e9`, the public inventory recorded 97 Incomplete and 6 Partial items. The current unbuilt working copy moves REQ-002, REQ-004, and REQ-005 to Partial for the source foundation above, so it now records 94 Incomplete, 9 Partial, 9 In progress, 2 Pending, 1 Conditional, 1 Dormant, and 5 Not applicable. No item is complete because of this source-only work.

No tests, application screenshots, installer execution, application launch, or AWS resource operations occurred. No release or documentation-site deployment exists for this source. The public issue and rolling Discussion updates have been read back.

Continue the remaining application scope while keeping each incomplete UI, runtime, visual, packaging, and release requirement visible. Do not treat a successful earlier build as proof for the newer unbuilt source.

## 中文摘要

繼續完成 C# AWS 部署應用程式的完整範圍。適用功能或所需證據仍有未完成項目時，不可宣稱已完成。

- 公開專案為 `Ding-Ding-Projects/aws-app-deployer-dotnet`，工作 ref 為 `ai/feature/20261129-aws-deployer`。源碼 SHA `666bd15d8b3b3ce6c73d36a9ba91f817248362e9` 已位於該 ref；`git ls-remote` 讀回相同 SHA。
- `build.bat /s` 及 `build-installer.bat /s` 均以此精確源碼成功完成。應用程式編譯為 0 個警告、0 個錯誤，0.2.0 unsigned Squirrel 安裝包已核實。
- PDF 大小 1,691,781 位元組，包含 150 篇文章及 5 頁準備中的 wiki，SHA-256 `94AD89AB638DFBF4B1A70DEA934844EF08DFC3436B1D56218D9899F15B6EBCB6`。
- Setup.exe 大小 65,170,432 位元組，SHA-256 `68E9B0F973C898BBA0D99B3B86DD8CBDB49987000200E587ABB6A2E002F82521`。RELEASES 大小 84 位元組，SHA-256 `240DB5842874052A93D3ED9C09811B8148FDC3EF881AC64B8878F9BDEEAD5DF6`。
- 完整套件大小 64,265,276 位元組，SHA-256 `5DBADD3D3D774FFC941FC256444E3FF46E8A838C28CAA8043BAEE72F83D654BD`。輸入套件 SHA-256 `3211DB1D1A64A0854B099120FB87960B049AE307D76D43065C6EE2790D16D899`。
- 套件警告仍未處理：三項 SharpCompress 中度安全公告及一項 DeltaCompressionDotNet 相容性警告。NuGet 亦提示套件缺少 readme。

## 尚未建置的源碼工作

- 新增 `ApplicationLanguageMode` 資料模型及本機版本化儲存，提供英文、粵語及雙語模式。
- 新增通用版本 1 個人文字驗證器及本機快取，限制嚴格 UTF-8 內容為 256 KiB、JSON 深度為 8、每鍵 160 個 Unicode 碼點、每個替換值 1,000 個碼點，動態接受項目數量，拒絕重複鍵、不安全鍵、非字串替換值、未知欄位或版本，並執行原子儲存、載入時重新驗證及清除後還原原始文字。源碼不包含真實對照內容，開發時亦沒有載入任何使用者資料。
- The current implementation remains unverified pending a source-bound build and the required user-facing evidence.

## 功能清單與尚缺證據

在已驗證源碼 `666bd15d8b3b3ce6c73d36a9ba91f817248362e9`，公開清單記錄 97 項 Incomplete、6 項 Partial。此未建置工作副本將 REQ-002、REQ-004、REQ-005 因源碼基礎改列 Partial；目前為 94 項 Incomplete、9 項 Partial、9 項 In progress、2 項 Pending、1 項 Conditional、1 項 Dormant、5 項 Not applicable。沒有任何項目因只有源碼修改而完成。

沒有執行測試、應用程式畫面擷取、實際安裝、應用程式啟動或 AWS 資源操作。此源碼尚未發布版本或部署文件網站。公開 issue 及進度 Discussion 已讀回確認。

繼續剩餘應用程式範圍，並保留所有未完成的介面、執行時、視覺、封裝及發布要求。較早的成功建置不能作為更新後未建置源碼的證據。
