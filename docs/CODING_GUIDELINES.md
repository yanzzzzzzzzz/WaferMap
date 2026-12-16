# 程式碼規範

> 能交給工具檢查的規則，都已經寫進 `.editorconfig`、`Directory.Build.props` 和分析器裡，**違反就會編譯失敗**（`TreatWarningsAsErrors`）。
> 這份文件說明工具管不到的設計規則，以及各項規定的原因。

---

## 1. 命名

### 1.1 套件、組件與命名空間
| 項目 | 規則 | 範例 |
|---|---|---|
| NuGet 套件 ID、組件名稱、專案資料夾 | `yentsaidev.WaferMap.<模組>` | `yentsaidev.WaferMap.Core` |
| 命名空間 | `YentsaiDev.WaferMap[.<平台>]`，**Core 不加 `.Core`** | `YentsaiDev.WaferMap`、`YentsaiDev.WaferMap.WinForms` |

- 命名空間不帶 `.Core`：使用者只要寫 `using YentsaiDev.WaferMap;` 就能用全部的模型型別。
- 命名空間依照 .NET 慣例用 PascalCase，所以跟全小寫的套件 ID 不一樣，這是刻意的。

### 1.2 型別名稱不可以跟命名空間同名
命名空間的最後一段是 `WaferMap`，所以**不要建立名為 `WaferMap` 的類別**，否則使用者會被迫寫成 `WaferMap.WaferMap`，而且編譯器容易回報型別名稱模稜兩可。
- 晶圓的資料模型類別命名為 **`Wafer`**。
- UI 控制項命名為 `WaferMapControl`（有後綴，不會衝突）。

### 1.3 程式碼內的命名
| 種類 | 規則 | 範例 |
|---|---|---|
| 型別、方法、屬性、事件、常數 | PascalCase | `BinTable`、`GetByCode`、`MaxDepth` |
| 介面 | `I` + PascalCase | `IWaferRenderer` |
| private / internal 欄位 | `_camelCase` | `_byCode` |
| private static readonly | PascalCase | `DefaultColor` |
| 參數、區域變數 | camelCase | `binCode` |
| 事件 | 進行中用 `-ing`，完成後用 `-ed` | `DieClicking`（可取消）、`DieChanged` |
| 布林 | `Is` / `Has` / `Can` 開頭 | `IsLocked`、`IsPass` |
| 長度單位 | 屬性名稱加上單位後綴 | `DiameterMm`、`MinMarkableDieSizePx` |

### 1.4 領域用語（統一用字）
| 用這個 | 不要用 |
|---|---|
| `Die` | Chip、Cell、Dice |
| `Bin`、`BinCode` | Grade、Category、Result |
| `Wafer` | Map（指資料模型時） |
| `OriginalBin` / `CurrentBin` | MachineBin、OpBin |
| `Edge` die | Partial、Incomplete |
| `OrientationMark`（`Notch` / `Flat`） | Cut、Mark |

---

## 2. 格式（由 `.editorconfig` 強制）
- 縮排 4 個空白，換行用 LF，檔案編碼 UTF-8，檔尾留一個空行。
- 使用 file-scoped namespace（`namespace X;`）。
- `if`、`for`、`while` 一律加大括號，即使只有一行。
- 大括號另起一行（Allman 風格）。
- 不寫 `this.`。
- 使用 `int`、`string`，不使用 `Int32`、`String`。
- `var` 只用在型別一眼就看得出來的地方（例如 `var list = new List<Bin>();`）。
- 每個檔案只放一個公開型別，檔名就是型別名稱。
- 成員順序：常數 → 欄位 → 建構式 → 屬性 → 事件 → 公開方法 → 私有方法 → 巢狀型別。

提交程式碼前執行：
```bash
dotnet format          # 自動修正格式
dotnet build           # 有任何警告就會失敗
dotnet test
```

---

## 3. 公開 API 設計

### 3.1 每次變更公開 API 都要登記
- 使用 `Microsoft.CodeAnalysis.PublicApiAnalyzers`。新增公開成員卻沒有登記，就會編譯失敗（RS0016）。
- **新增**的 API 寫進 `PublicAPI.Unshipped.txt`。可以在 IDE 裡用 code fix 自動加入，也可以執行：
  ```bash
  dotnet format analyzers --diagnostics RS0016
  ```
- 發佈正式版本時，把 Unshipped 的內容搬到 `PublicAPI.Shipped.txt`。
- **在 PR 裡看到 PublicAPI 檔有變動，就代表公開 API 改了**，審查時要特別注意。

### 3.2 預設 internal
- 只有使用者需要用到的型別才設成 `public`，其他一律 `internal`。
- 公開類別**預設 `sealed`**，除非一開始就是設計來讓人繼承的。之後要拿掉 `sealed` 不會破壞相容性，但反過來加上 `sealed` 會。
- 測試可以存取 internal 成員（`InternalsVisibleTo` 已經在 `src/Directory.Build.props` 裡設定好）。

### 3.3 XML 文件註解
- **所有公開成員都必須寫 XML 註解**（缺少會產生 CS1591，導致編譯失敗），這些註解會變成使用者在 IntelliSense 裡看到的說明。
- **一律用英文撰寫**，因為套件發佈在 nuget.org，使用者來自世界各地。
- 會拋出例外的方法要寫 `<exception>`。
- 覆寫基底成員時用 `<inheritdoc/>`。

### 3.4 Core 不可以有 UI 相依
- Core（`netstandard2.0`）**不可以**參考 `System.Drawing`、WinForms、WPF 或 SkiaSharp。
- 顏色使用 `WaferColor`，座標和尺寸使用 Core 內自訂的 struct。
- 轉換到各平台型別的擴充方法，放在各自的 UI 套件裡（例如 `WaferColor.ToDrawingColor()`）。

### 3.5 不可變優先
- `Bin`、`BinTable`、`WaferGeometry` 這類定義性的資料，建立之後就不能修改。
- 會變動的狀態（die 的 `CurrentBin`）只能透過 `Wafer` 上的方法修改，不可以直接改 `Die`。這樣才能保證所有變更都會進入 Undo 歷史、都會觸發事件。

### 3.6 公開型別不使用 `record`
`record` 會自動產生 `EqualityContract`、`<Clone>$` 等成員，讓公開 API 清單變得很雜，也很容易在無意中破壞相容性。公開型別請用 `sealed class` 或 `readonly struct`，需要相等比較時自己實作 `IEquatable<T>`。internal 型別可以使用 `record`。

---

## 4. 錯誤處理
| 情況 | 處理方式 |
|---|---|
| 公開方法收到 null 參數 | `ArgumentNullException`，用 `nameof(param)` 指出是哪個參數 |
| 參數值不合法 | `ArgumentException` 或 `ArgumentOutOfRangeException` |
| 用代碼查詢但找不到 | `GetXxx` 拋出 `KeyNotFoundException`；另外提供 `TryGetXxx` 回傳 bool |
| 檔案格式錯誤 | `FormatException`，或之後定義的 `WaferFormatException` |
| OP 的操作被規則擋下（例如 die 已鎖住） | **不拋例外**，忽略這次操作並透過事件通知，因為這不是程式錯誤 |

- 例外訊息用英文，要具體指出錯在哪裡，例如：`"Duplicate bin code 3."`。
- `netstandard2.0` 沒有 `ArgumentNullException.ThrowIfNull`，所以直接寫 `if (x is null) throw ...`。
- 不要吞掉例外（空的 `catch`）。

---

## 5. 執行緒與事件
- **Core 不保證執行緒安全**，所有修改都應該在 UI 執行緒上進行。這一點要寫在相關型別的 XML 註解裡。
- 事件使用標準的 `EventHandler<TEventArgs>` 模式，`TEventArgs` 繼承 `EventArgs`。
- 可以取消的事件（`-ing`）提供 `bool Cancel { get; set; }`。
- 頻繁觸發的事件（`SummaryChanged`）要做節流（throttle），避免使用者連續點擊時一直重算。

---

## 6. 相容性（net48 與 netstandard2.0）
- C# 語言版本設成 `latest`。`init`、`required`、`NotNullWhen` 這些新功能透過 **PolySharp** 在舊框架上也能用。PolySharp 是 source generator，**不會**出現在使用者的套件相依清單裡。
- 執行時期才需要的新 API（`HashCode`、`Span` 相關、`string.Contains(char)`…）在 `netstandard2.0` 上不存在。請改用替代寫法，不要為了這種小事加套件相依。
- 新增套件相依前要先討論：每多一個相依，使用者在封閉的工廠環境裡就多一個部署風險。

---

## 7. 套件版本管理
- 版本號只寫在 `Directory.Packages.props`（中央套件管理），csproj 裡的 `PackageReference` 不寫 `Version`。
- 只在建置時用到的套件（分析器、source generator）要加上 `PrivateAssets="all"`。

---

## 8. 測試
- 框架：xUnit v3，搭配 Microsoft.Testing.Platform（在 `global.json` 中設定）。
- 測試專案名稱：`<被測專案>.Tests`，命名空間：`YentsaiDev.WaferMap.Tests`。
- 方法命名：`方法名稱_情境_預期結果`，例如 `GetByCode_MissingCode_ThrowsKeyNotFoundException`。
- 內容分成三段：Arrange、Act、Assert，段落之間空一行。
- Core 的公開 API 都要有測試；修 bug 時要先寫一個能重現問題的測試。
- 測試不可以依賴執行順序、目前時間或系統語系（需要時把時間或語系當成參數注入）。

---

## 9. Git
- 主要分支是 `main`，一律透過 PR 合併。分支命名：`feat/xxx`、`fix/xxx`、`docs/xxx`。
- Commit 訊息採用 [Conventional Commits](https://www.conventionalcommits.org/)：
  ```
  feat(core): add BinTable lookup by code
  fix(winforms): die hit-test off by one when rotated 90°
  docs: describe JSON format v1
  ```
  type：`feat`、`fix`、`docs`、`test`、`refactor`、`perf`、`build`、`ci`、`chore`
  scope：`core`、`render`、`winforms`、`wpf`、`samples`
- 破壞相容性的變更要在 commit 內文加上 `BREAKING CHANGE:`。

---

## 10. 版本號
- 採用 SemVer，版本號定義在 `Directory.Build.props` 的 `VersionPrefix`。
- `1.0.0` 之前，minor 版本可以有破壞性變更；`1.0.0` 之後，只有 major 版本可以。
- 所有套件一起發版，使用同一個版本號，避免出現「Core 0.3 搭 WPF 0.2」這種組合問題。
