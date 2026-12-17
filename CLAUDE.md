# CLAUDE.md

yentsaidev.WaferMap：讓 OP 點選 wafer map 並標記 bin 的 WinForms / WPF 控制項，以 NuGet 套件發佈（MIT）。

- 需求與設計決定：`docs/SPEC.md`（先讀這份；第 14 節是待定問題）
- 程式碼規範一律由 lint 強制（`.editorconfig` + .NET analyzers + StyleCop + PublicApiAnalyzers，警告即錯誤），不另寫規範文件。新增公開 API 要登記到 `PublicAPI.Unshipped.txt`。
- 使用者偏好繁體中文溝通；XML 文件註解與例外訊息用英文。

## 指令
```bash
dotnet build                                   # 警告即錯誤
dotnet test                                    # xUnit v3 + Microsoft.Testing.Platform
dotnet format --verify-no-changes
dotnet format analyzers --diagnostics RS0016   # 自動登記新公開 API
```

- `tests/yentsaidev.WaferMap.Compat.CSharp73`：以 C# 7.3 + net48 只編譯不執行，確保公開 API 在 VS2019 也能用（不可用 `init`／`required`）。新增公開 API 時在這裡呼叫一次。
- 測試專案關閉了反射式 JSON 序列化；JSON 一律走 source generator（`WaferJson.JsonContext`）。

## 目前進度
- M1 Core 完成：模型、空白 map 產生、座標轉換與命中判定、Undo/Redo、JSON、統計，106 個測試。
- 下一步：M2 Rendering（SkiaSharp）。
- WinForms / WPF 專案要在 Windows 上建立與驗證。
