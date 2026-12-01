# REQ-005: Drop a personal-vocabulary JSON onto the application

**Applies to:** desktop application, browser extension

**Current state:** Partial.

## Implemented foundation

The same bounded version-1 validator and local cache used by the Settings upload foundation is available to a future drop handler. It validates the entire UTF-8 payload, rejects duplicate and unsafe keys, persists only valid payload bytes, revalidates the cache on load, and clears to the original-wording state. The application window does not yet accept dropped files or apply replacements.

## What remains

Window drop-target wiring, immediate integration with text consumers, localized refusal and success states, persistence through the visible flow, accessibility, keyboard and screen-reader support, and runtime evidence remain incomplete. The separate Settings upload fallback and its controls are also not implemented.

## 中文狀態

未來的拖放處理器可使用設定上傳基礎共用的版本 1 有界驗證器及本機快取。它會完整驗證 UTF-8 內容、拒絕重複鍵和不安全鍵、只保存有效資料、每次載入重新驗證快取，並可清除以回復原始文字。目前應用程式視窗尚未接受拖放檔案或套用替換文字。

視窗拖放目標、即時文字消費端整合、本地化拒絕及成功狀態、可見流程的持久化、無障礙、鍵盤及螢幕閱讀器支援，以及執行證據仍未完成。設定上傳備援及其控制項亦尚未實作。

## Completion evidence

A finished item needs the real user workflow, complete settings and failure behavior, localized copy, persistence where state exists, accessibility, focused verification including a negative regression, and inspection of the built surface. This article and the linked status row are not evidence that those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-005).
