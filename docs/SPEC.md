# yentsaidev.WaferMap 規格文件 v0.1

> 來源：2026-12-16 需求訪談（grill me）結果整理。
> 標示 **【決定】** 的是已確認的事項，**【預設】** 是我先代為決定、可以再調整的，**【待定】** 是還沒回答的問題。

---

## 1. 目標與範圍

一套讓 OP 在畫面上點選晶圓圖（wafer map）、把每顆 die 標記成某個 bin（OK、NG1、NG2…）的 UI 控制項。以 NuGet 套件發佈，開發者裝好之後能直接放進自己的 WinForms 或 WPF 程式。

### 範圍內（v1）
- 顯示 wafer map，支援縮放、平移、旋轉
- 點擊 die 標記 bin（多個 bin code）
- 資料模型、Undo/Redo、JSON 存讀檔
- 從 wafer 幾何參數自動產生空白 map
- 統計 API，加上一個可選用的統計和圖例元件

### 範圍外（v1 不做）
- 設備檔案格式（SINF、KLARF、SEMI E142…），之後以擴充套件提供，例如 `yentsaidev.WaferMap.Formats.Sinf`
- 資料庫、MES 串接、使用者權限系統（透過事件交給開發者自己實作）
- 觸控操作、框選、刷塗（留到後續版本）

---

## 2. 套件與平台

**【決定】** 拆成多個套件，multi-target `net48` 和 `net10.0-windows`（.NET 8 已於 2026-11 結束支援，改用 .NET 10 LTS），以 MIT 授權發佈到 nuget.org。

| 套件 | 內容 | 相依 |
|---|---|---|
| `yentsaidev.WaferMap.Core` | 資料模型、座標轉換、map 產生、命中判定、Undo/Redo、JSON、統計 | 不依賴任何 UI（`netstandard2.0` + `System.Text.Json`） |
| `yentsaidev.WaferMap.Rendering.Skia` | 共用的 SkiaSharp 繪圖引擎 | Core、SkiaSharp |
| `yentsaidev.WaferMap.WinForms` | `WaferMapControl`、`BinSummaryControl`（WinForms 版） | Rendering.Skia、SkiaSharp.Views.WindowsForms |
| `yentsaidev.WaferMap.WPF` | `WaferMapControl`、`BinSummaryControl`（WPF 版） | Rendering.Skia、SkiaSharp.Views.WPF |

- 以上套件名稱已於 2026-12-16 查過 nuget.org，都還沒被使用。發佈前要在 nuget.org **申請保留 `yentsaidev.` 前綴（ID prefix reservation）**，避免別人搶註。
- **【預設】** Core 指定 `netstandard2.0`，這樣 net48 和 net10 都能用，也方便在 Mac 和 Linux 上跑單元測試。
- **【預設】** 把繪圖獨立成 `Rendering.Skia` 套件，讓 Core 保持零原生相依。開發者如果只用 Core 做後端計算，就不會被拖進 SkiaSharp。

---

## 3. 資料模型（Core）

```csharp
public sealed class Bin
{
    public int Code { get; }          // 唯一識別，例如 1、2、99
    public string Name { get; }       // "OK"、"NG-Scratch"
    public WaferColor Color { get; }  // Core 內自訂的 RGBA struct，不依賴 System.Drawing
    public bool IsPass { get; }       // 用來算良率
}

public sealed class BinTable : IReadOnlyList<Bin> { /* 由開發者定義 */ }

public sealed class Die
{
    public int X { get; }             // 資料座標，可以是負數，原點任意
    public int Y { get; }
    public int? OriginalBin { get; }  // 設備給的結果；空白 map 時為 null
    public int? CurrentBin { get; }   // 目前的結果（OP 可修改）
    public bool IsLocked { get; }     // 鎖住後不能修改
    public bool IsEdge { get; }       // partial die
    public bool IsModified => CurrentBin != OriginalBin;
}

public sealed class Wafer   // 不叫 WaferMap，避免和命名空間 YentsaiDev.WaferMap 同名
{
    public WaferGeometry Geometry { get; }
    public BinTable Bins { get; }
    public IReadOnlyCollection<Die> Dies { get; }
    public UndoHistory History { get; }

    public Die? GetDie(int x, int y);
    public void SetBin(int x, int y, int? binCode);   // 會進入 Undo 歷史
    public event EventHandler<DieChangedEventArgs> DieChanged;
}
```

**【決定】** 每顆 die 同時保留 `OriginalBin` 和 `CurrentBin`，修改過的 die 在畫面上要有標示，並支援 `IsLocked`。

**【預設】** 只有存在的 die 才放進集合。wafer 範圍外的位置就是「沒有 die」，不另外設一個 `None` 狀態。

---

## 4. 座標系與顯示

**【決定】** 資料座標和顯示方式要分開處理。

### 4.1 資料座標
- 照資料來源給的值保留，允許負數，原點任意。
- 匯出時會原封不動寫回去，確保跟設備對得上。

### 4.2 顯示設定
| 屬性 | 選項 | 預設 |
|---|---|---|
| `OriginLocation` | TopLeft、TopRight、BottomLeft、BottomRight、Center | **TopLeft** |
| `XAxisDirection` | Right、Left | **Right** |
| `YAxisDirection` | Down、Up | **Down** |
| `OrientationMark` | Notch、Flat、None | **Notch** |
| `OrientationMarkPosition` | Top、Bottom、Left、Right | **Bottom** |
| `Rotation` | 0、90、180、270 | **0** |

- **【決定】** 旋轉只改畫面，不改資料：轉過之後，die (3,5) 還是 (3,5)。
- **【預設】** v1 的旋轉只支援以 90 度為單位。任意角度會讓 die 變成斜的方塊，命中判定和可讀性都會變差，等有實際需求再做。

---

## 5. 空白 map 產生

**【決定】** 兩種來源都要支援：
1. **開發者自己給 die 清單**：用於設備吐出的 map
2. **依幾何參數自動產生**：用於空白 map

```csharp
var geometry = new WaferGeometry
{
    DiameterMm      = 300,
    DieWidthMm      = 5.0,
    DieHeightMm     = 5.0,
    StreetWidthMm   = 0.1,   // 切割道寬度
    EdgeExclusionMm = 3.0,
    // 選用：die 格線相對於 wafer 中心的偏移，用來對齊設備
    GridOffsetXMm   = 0,
    GridOffsetYMm   = 0,
};
var wafer = WaferBuilder.FromGeometry(geometry, bins);
```

- 整顆落在有效區域內的 die 是一般 die；只吃到邊緣一部分的 die 標記 `IsEdge = true`。
- **【決定】** Edge die 預設要畫、預設不能點；可以用 `EdgeDieMode` 改成 `Clickable`、`ReadOnly` 或 `Hidden`。

---

## 6. 互動

**【決定】** 所有操作都要能設定，以下是預設值。

### 6.1 預設操作對應
| 動作 | 預設手勢 |
|---|---|
| 標記 die（套用 `ActiveBin`） | 左鍵單擊 |
| 縮放 | 滾輪（以游標為中心） |
| 平移 | 中鍵拖曳、右鍵拖曳 |
| 縮放到整片 wafer | 雙擊空白處、Home 鍵 |
| Undo / Redo | Ctrl+Z / Ctrl+Y |
| 顯示 die 資訊 | 游標停留時顯示 tooltip |

### 6.2 設定方式
```csharp
waferMap.Input.Bind(WaferAction.MarkDie,  MouseGesture.Left);
waferMap.Input.Bind(WaferAction.Pan,      MouseGesture.MiddleDrag);
waferMap.Input.Bind(WaferAction.Pan,      MouseGesture.LeftDrag | Modifier.Ctrl);
waferMap.Input.Unbind(WaferAction.Pan,    MouseGesture.RightDrag);
waferMap.Input.Bind(WaferAction.Undo,     KeyGesture.Ctrl(Key.Z));
```
- 一個動作可以綁多個手勢。如果兩個動作綁到同一個手勢，要拋出例外，不要默默覆蓋。
- 拖曳的判定門檻（移動幾個 pixel 才算拖曳）也可以設定，避免單擊被誤判成拖曳。

### 6.3 標記規則
- **Bin 選擇**：OP 先選「目前的 bin」（`ActiveBin`），再點 die 套用。
- **內建調色盤**：控制項內建一個簡易調色盤，可以用 `ShowPalette = false` 隱藏，改由開發者自己做 UI，再設定 `ActiveBin`。
- **縮太小時不能標記**：**【預設】** 畫面上的 die 小於 `MinMarkableDieSizePx`（預設 6px）時只能看、不能標，tooltip 會提示 OP 先放大。設成 0 可以關掉這個限制。
- **鎖住的 die、不能點的 edge die**：點了沒有反應，游標顯示禁止符號。

### 6.4 事件
| 事件 | 說明 |
|---|---|
| `DieClicking` | 標記前觸發，可以取消（`e.Cancel = true`）。用來做權限檢查，例如「只有工程師能改 Pass die」 |
| `DieChanged` | 標記後觸發，包含 Undo 和 Redo 造成的變更 |
| `DieHovered` | 游標移到某顆 die 上時觸發 |
| `ViewChanged` | 縮放、平移、旋轉後觸發 |

---

## 7. Undo / Redo

**【決定】** 第一版就要做。

- 在 Core 裡用 command pattern 實作（`SetBinCommand`），預留批次指令（`CompositeCommand`），之後做框選時可以一次 Undo 一整批。
- `History.MaxDepth` 可以設定，**【預設】** 1000 步。
- 呼叫 `Load` 或 `FromJson` 時會清空歷史。
- **【預設】** Undo 回到原值時，`IsModified` 會跟著變回 false。

---

## 8. JSON 存讀檔

**【決定】** Core 提供 `wafer.ToJson()` 和 `Wafer.FromJson(json)`。格式要寫成文件並帶版本號。

```json
{
  "formatVersion": 1,
  "geometry": { "diameterMm": 300, "dieWidthMm": 5, "dieHeightMm": 5,
                "streetWidthMm": 0.1, "edgeExclusionMm": 3 },
  "display":  { "origin": "TopLeft", "xAxis": "Right", "yAxis": "Down",
                "orientationMark": "Notch", "markPosition": "Bottom" },
  "bins": [
    { "code": 1, "name": "OK", "color": "#2ECC71", "isPass": true },
    { "code": 2, "name": "NG", "color": "#E74C3C", "isPass": false }
  ],
  "dies": [
    { "x": -3, "y": 5, "orig": 1, "cur": 2, "locked": false, "edge": false }
  ]
}
```

- 讀到較新的 `formatVersion` 時，要拋出明確的例外，不要硬讀。
- **【預設】** `Rotation`、縮放比例這類「目前畫面狀態」不存進檔案，因為它們屬於檢視，不屬於資料。

---

## 9. 統計

**【決定】** Core 提供統計 API；另外做一個可選用的元件。開發者可以直接用這個元件，也可以只拿 API 和事件自己做統計面板。

### 9.1 Core API
```csharp
BinSummary s = wafer.GetBinSummary();
s.Total;            // 有效 die 總數（可以設定要不要算 edge die）
s.Yield;            // IsPass 的顆數 ÷ 已判定的總數
s.Untested;         // CurrentBin == null 的顆數
s.ModifiedCount;
foreach (var item in s.Items) { item.Bin; item.Count; item.Percentage; }

wafer.SummaryChanged += ...;   // 任何 die 改變後觸發（做 throttle，避免連續點擊時一直觸發）
```

### 9.2 元件 `BinSummaryControl`（WinForms 和 WPF 各一個）
- 顯示圖例：色塊、bin 名稱、顆數、百分比、良率。
- 用 `Wafer` 屬性指定要連到哪一個 Wafer，之後自動更新。
- 點圖例上的 bin 可以設成 `ActiveBin`，所以也可以拿來當調色盤用。這是選用功能，可以關掉。

---

## 10. 平台 API

### 10.1 WinForms
```csharp
var wafer = WaferBuilder.FromGeometry(geometry, bins);
waferMapControl1.Wafer = wafer;
waferMapControl1.ActiveBin = 2;
waferMapControl1.DieClicking += (s, e) => { if (!user.IsEngineer && e.Die.OriginalBin == 1) e.Cancel = true; };
binSummaryControl1.Wafer = wafer;
```

### 10.2 WPF（MVVM）
以下屬性都做成 DependencyProperty，可以雙向綁定：`Wafer`、`ActiveBin`、`SelectedDie`、`HoveredDie`、`Rotation`、`ShowPalette`。

```xml
<wm:WaferMapControl Wafer="{Binding CurrentWafer}"
                    ActiveBin="{Binding SelectedBin, Mode=TwoWay}"
                    Rotation="{Binding ViewRotation}" />
<wm:BinSummaryControl Wafer="{Binding CurrentWafer}" />
```

另外提供 `UndoCommand`、`RedoCommand`、`FitToViewCommand` 這幾個 `ICommand`，方便綁到按鈕上。

---

## 11. 效能

- **【待定】** 單片 wafer 的 die 數量上限還沒確認。**【預設】** 目標是 **200,000 顆 die 時，縮放和平移仍然流暢（約 60fps）**。
- 做法：
  - 不幫每顆 die 建立 UI 元素，全部由 Skia 一次畫完。
  - 用格線索引做命中判定，複雜度 O(1)。
  - 只標記一顆 die 時，只重畫有變動的區域。
  - die 小於 1px 時改用點陣快取（bitmap cache）來畫。
- 要支援 High DPI（Per-Monitor V2），不能糊掉。

---

## 12. 專案結構與工程

```
waferMap/
├─ src/
│  ├─ yentsaidev.WaferMap.Core/
│  ├─ yentsaidev.WaferMap.Rendering.Skia/
│  ├─ yentsaidev.WaferMap.WinForms/
│  └─ yentsaidev.WaferMap.WPF/
├─ tests/
│  └─ yentsaidev.WaferMap.Core.Tests/        (xUnit v3，可以在 Mac 上跑)
├─ samples/
│  ├─ WinFormsSample/
│  └─ WpfSample/                             (包含 MVVM 範例)
├─ docs/
│  ├─ SPEC.md
│  └─ json-format.md
├─ Directory.Build.props                     (共用版本、授權、套件中繼資料)
└─ .github/workflows/                        (windows-latest：build、test、pack；打 tag 時發佈)
```

- 版本號採用 SemVer，從 `0.1.0` 開始。在 `1.0.0` 之前，公開 API 都可能變動。
- 開啟 SourceLink、產生 XML 文件註解，並附上 snupkg 符號套件。
- 開發分工：Mac 上做 Core 和單元測試；Windows 上做 UI 和範例程式的驗證。

---

## 13. 開發階段

| 階段 | 內容 |
|---|---|
| **M1 Core** | 資料模型、幾何產生、座標轉換、命中判定、Undo/Redo、JSON、統計，加上單元測試 |
| **M2 Rendering** | Skia 繪圖引擎：die、notch/flat、修改標示、hover、縮放、平移、旋轉 |
| **M3 WinForms** | 控制項、操作設定、事件、調色盤、BinSummaryControl、範例程式 |
| **M4 WPF** | 控制項、DependencyProperty、ICommand、BinSummaryControl、MVVM 範例程式 |
| **M5 發佈** | README、CI、保留前綴、發佈 0.1.0 到 nuget.org |

---

## 14. 待定問題

1. **die 數量上限**：實際最大的產品大約幾顆 die？會影響第 11 節的效能目標。
2. **內建 UI 的語言**：tooltip、調色盤上的文字要支援 zh-TW 和 en 嗎？要讓開發者自己覆寫嗎？
3. **稽核紀錄**：除了 Original 和 Current，需不需要記錄「誰、在什麼時間改了哪顆 die」？（Core 可以在 `DieChanged` 事件裡帶出時間戳記，由開發者寫入自己的系統。）
4. **列印或匯出圖片**：要不要提供 `ExportPng()`？
5. **選取與標記是否分開**：目前點一下就直接標記。需不需要「只選取、不標記」的模式，讓 OP 先查看 die 資訊？
