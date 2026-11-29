# REQ-002: Language modes

**Applies to:** desktop application, public documentation website, browser extension

**Current state:** Partial.

## Implemented foundation

The source now defines a persisted language-mode model with English, Cantonese, and bilingual choices, plus a versioned local preference store. Invalid or unsupported stored settings fall back to English without logging their contents. This is a non-UI foundation and has not been built or exercised.

## What remains

A visible Settings selector, integration with application text consumers, localized strings, persistence verification, reset and recovery controls, accessibility, all three modes throughout the application, and built-interface evidence remain incomplete. Funny-level controls and the rest of the language contract remain separate unfinished work.

## 中文狀態

源碼已加入可保存的語言模式資料模型及本機偏好設定服務，提供英文、粵語及雙語模式。已損壞或不支援的設定會回退至英文，不會記錄其內容。此項目只完成非介面基礎，尚未建置或操作驗證。設定介面、文字消費端接駁、本地化字串、重設及復原、無障礙和介面證據仍未完成。

## Completion evidence

A finished item needs the real user workflow, complete settings and failure behavior, localized copy, persistence where state exists, accessibility, focused verification including a negative regression, and inspection of the built surface. This article and the linked status row are not evidence that those steps have passed.

[Return to the full feature status table](../../completeness/feature-status.md#req-002).
