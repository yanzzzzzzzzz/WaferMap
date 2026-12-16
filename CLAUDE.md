# CLAUDE.md

yentsaidev.WaferMap：讓 OP 點選 wafer map 並標記 bin 的 WinForms / WPF 控制項，以 NuGet 套件發佈（MIT）。

- 需求與設計決定：`docs/SPEC.md`（先讀這份；第 14 節是待定問題）
- 程式碼規範：`docs/CODING_GUIDELINES.md`（重點：Core 不可有 UI 相依；公開 API 要登記到 PublicAPI.Unshipped.txt；模型類別叫 `Wafer`，不可叫 `WaferMap`）
- 使用者偏好繁體中文溝通；XML 文件註解與例外訊息用英文。

## 指令
```bash
dotnet build                                   # 警告即錯誤
dotnet test                                    # xUnit v3 + Microsoft.Testing.Platform
dotnet format --verify-no-changes
dotnet format analyzers --diagnostics RS0016   # 自動登記新公開 API
```

## 目前進度
- M1 Core 進行中：已完成 `WaferColor`、`Bin`、`BinTable`。
- WinForms / WPF 專案要在 Windows 上建立與驗證。
