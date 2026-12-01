# REQ-004: Local personal-vocabulary JSON upload

**Applies to:** desktop application, public documentation website, browser extension

**Current state:** Partial.

## Implemented foundation

The source now has a generic version-1 JSON validator and atomic local cache service. It accepts a dynamic string-to-string entry map up to 256 KiB of strict UTF-8, depth 8, 160 Unicode code points per key, and 1,000 per value. It rejects unknown fields or versions, duplicate keys, unsafe object keys, non-string replacements, and invalid value controls. Validation completes before cache replacement; cache bytes are revalidated on every load, and clear removes the cache so consumers can return to original wording. No replacement data is bundled in application source.

This foundation is not connected to a visible upload control or any wording consumer. File-picker states, replace and reset UI, localization, accessibility, no-network and no-log runtime proof, persistence and corruption recovery, and built-interface verification remain incomplete.

## 中文狀態

源碼已加入通用版本 1 JSON 驗證器及原子本機快取服務。服務接受不超過 256 KiB 的嚴格 UTF-8 字串對照表，最大深度為 8，每個鍵最多 160 個 Unicode 碼點，每個值最多 1,000 個。未知欄位或版本、重複鍵、不安全物件鍵、非字串替換值及違規控制字元都會被拒絕。只有完整驗證成功才會替換快取，每次載入都會重新驗證；清除會刪除快取，讓使用端回復原始文字。沒有讀取或嵌入任何使用者檔案或替換值。

此基礎尚未接駁可見上傳控制或文字消費端。檔案選取狀態、替換和重設介面、本地化、無障礙、無網絡及不記錄內容的執行證據、持久化和損壞復原，以及建置介面驗證仍未完成。

## Completion evidence

A finished item needs the real user workflow, complete settings and failure behavior, localized copy, persistence where state exists, accessibility, focused verification including a negative regression, and inspection of the built surface. This article and the linked status row are not evidence that those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-004).
