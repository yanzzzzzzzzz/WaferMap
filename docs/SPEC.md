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

> M1 已實作，以程式碼與 XML 文件註解為準。以下是重點摘要。

```csharp
public sealed class Bin            { int Code; string Name; WaferColor Color; bool IsPass; }
public sealed class BinTable : IReadOnlyList<Bin>   // 不可變、代碼不重複，順序就是調色盤／圖例的順序
public readonly struct WaferColor  // Core 內自訂的 RGBA，不依賴 System.Drawing；FromHex("#RRGGBB" / "#AARRGGBB")

public sealed class Die            // 呼叫端唯讀，只能透過 Wafer 的方法修改
{
    DieCoordinate Coordinate; int X; int Y;   // 資料座標，可以是負數，原點任意
    int? OriginalBin;                         // 設備給的結果；空白 map 時為 null
    int? CurrentBin;                          // 目前的結果
    bool IsEdge; bool IsLocked;
    bool IsModified => CurrentBin != OriginalBin;
}

public sealed class Wafer          // 不叫 WaferMap，避免和命名空間 YentsaiDev.WaferMap 同名；不保證執行緒安全
{
    WaferGeometry Geometry; WaferCoordinateSystem CoordinateSystem; BinTable Bins;
    IReadOnlyList<Die> Dies; WaferHistory History;

    Die GetDie(int x, int y);                              // 找不到拋 KeyNotFoundException
    bool TryGetDie(int x, int y, out Die? die);
    PointMm GetDieCenterMm(int x, int y);                  // 資料座標 → 實體位置
    bool TryGetDieAt(PointMm point, out Die? die);         // 實體位置 → die（命中判定，O(1)；點在切割道上不算命中）
    bool SetBin(int x, int y, int? binCode);               // 一步 Undo；鎖住或值相同時回傳 false
    int  SetBins(IEnumerable<DieCoordinate> c, int? bin);  // 多顆 die 合成一步 Undo、一個事件
    void SetLocked(int x, int y, bool locked);             // 不進 Undo 歷史
    BinSummary GetBinSummary(bool includeEdgeDies = true);
    string ToJson(bool indented = false); static Wafer FromJson(string json);
    event EventHandler<DiesChangedEventArgs> DiesChanged;  // 一次編輯／Undo／Redo／鎖定 = 一個事件
}
```

**【決定】** 每顆 die 同時保留 `OriginalBin` 和 `CurrentBin`，修改過的 die 在畫面上要有標示，並支援 `IsLocked`。

**【預設】** 只有存在的 die 才放進集合。wafer 範圍外的位置就是「沒有 die」，不另外設一個 `None` 狀態。

**【預設】** 公開 API 不使用 `init`、`required`，因為 VS2019（C# 7.3）無法呼叫。設定物件改用建構式的具名參數或一般 setter。`tests/yentsaidev.WaferMap.Compat.CSharp73` 會以 C# 7.3 + net48 編譯來把關。

---

## 4. 座標系與顯示

**【決定】** 資料座標和顯示方式要分開處理。

### 4.1 資料座標
- 照資料來源給的值保留，允許負數，原點任意。
- 匯出時會原封不動寫回去，確保跟設備對得上。

### 4.2 實體座標（`PointMm`）
- 以 mm 為單位、以 wafer 中心為原點，在**未旋轉的畫面**上 X 向右、Y 向下。
- `WaferCoordinateSystem` 把資料座標對到實體位置：一顆參考 die（`ReferenceDie`）的中心位置（`ReferenceCenterMm`），加上 X、Y 軸方向（`XAxis`：Right／Left，`YAxis`：Down／Up）。這是資料的一部分，會存進 JSON。

### 4.3 顯示設定（屬於控制項，M2 以後實作）
| 屬性 | 選項 | 預設 |
|---|---|---|
| `OrientationMark`（在 `WaferGeometry`） | Notch、Flat、None | **Notch** |
| `OrientationMarkPosition`（在 `WaferGeometry`） | Top、Bottom、Left、Right | **Bottom** |
| `Rotation` | 0、90、180、270 | **0** |

- **【決定】** 旋轉只改畫面，不改資料：轉過之後，die (3,5) 還是 (3,5)。
- **【預設】** v1 的旋轉只支援以 90 度為單位。任意角度會讓 die 變成斜的方塊，命中判定和可讀性都會變差，等有實際需求再做。
- 原本放在這裡的 `OriginLocation` 只影響「哪顆 die 編號為 (0,0)」，所以移到空白 map 產生的選項（第 5 節）。

---

## 5. 空白 map 產生

**【決定】** 兩種來源都要支援：
1. **開發者自己給 die 清單**：用於設備吐出的 map
2. **依幾何參數自動產生**：用於空白 map

```csharp
var geometry = new WaferGeometry(
    diameterMm: 300, dieWidthMm: 5, dieHeightMm: 5,
    streetWidthMm: 0.1,          // 切割道寬度
    edgeExclusionMm: 3,
    orientationMark: OrientationMark.Notch,
    orientationMarkPosition: OrientationMarkPosition.Bottom);

var options = new WaferGenerationOptions   // 全部選用
{
    Origin = OriginLocation.TopLeft,       // 哪顆 die 編號為 (0,0)：四個角或 Center
    XAxis = XAxisDirection.Right,
    YAxis = YAxisDirection.Down,
    GridOffsetXMm = 0, GridOffsetYMm = 0,  // 某顆 die 中心相對 wafer 中心的位置；設半個 pitch 就是切割道在正中央
};
Wafer wafer = WaferBuilder.FromGeometry(geometry, bins, options);

// 設備吐出的 map
Wafer imported = WaferBuilder.FromDies(geometry, bins, dies /* IEnumerable<DieDefinition> */, coordinateSystem: null);
// coordinateSystem 為 null 時，把 die 的外框置中到 wafer 中心
```

- 有效區域 = 半徑 `DiameterMm / 2 - EdgeExclusionMm` 的圓。整顆落在圓內的 die 是一般 die；只有一部分在圓內的 die 標記 `IsEdge = true`；完全在圓外的不產生。
- **【預設】** v1 的 Notch／Flat 只畫出來，不會切掉 die。
- **【預設】** 產生的 die 數超過 `WaferBuilder.MaxDieCount`（100 萬）時拋出例外，避免參數打錯導致記憶體爆掉。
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
| `DiesChanged` | 變更後觸發（在 Core 的 `Wafer` 上），包含 Undo、Redo 和鎖定；用 `e.Reason` 區分。一次批次變更只觸發一次 |
| `DieHovered` | 游標移到某顆 die 上時觸發 |
| `ViewChanged` | 縮放、平移、旋轉後觸發 |

---

## 7. Undo / Redo

**【決定】** 第一版就要做。

- 在 Core 裡實作（`WaferHistory`）。`SetBins` 一次改多顆 die 只算一步，之後做框選時可以一次 Undo 一整批。
- `History.MaxDepth` 可以設定，**【預設】** 1000 步；設成 0 就是關閉歷史。
- `FromJson` 產生的是新的 `Wafer`，歷史為空。
- Undo 回到原值時，`IsModified` 會跟著變回 false。
- **【預設】** 鎖定（`SetLocked`）不進歷史。Undo、Redo 時會**跳過已鎖住的 die**。
- `History.Changed` 事件讓 UI 更新 Undo／Redo 按鈕的可用狀態。

---

## 8. JSON 存讀檔

**【決定】** Core 提供 `wafer.ToJson()` 和 `Wafer.FromJson(json)`。格式要寫成文件並帶版本號。

```json
{
  "formatVersion": 1,
  "geometry": {
    "diameterMm": 300, "dieWidthMm": 5, "dieHeightMm": 5,
    "streetWidthMm": 0.1, "edgeExclusionMm": 3,
    "orientationMark": "Notch", "orientationMarkPosition": "Bottom"
  },
  "coordinateSystem": {
    "referenceDie": { "x": 0, "y": 0 },
    "referenceCenterMm": { "x": -147.9, "y": -147.9 },
    "xAxis": "Right", "yAxis": "Down"
  },
  "bins": [
    { "code": 1, "name": "OK", "color": "#2ECC71", "isPass": true },
    { "code": 2, "name": "NG", "color": "#E74C3C", "isPass": false }
  ],
  "dies": [
    { "x": -3, "y": 5, "orig": 1, "cur": 2 },
    { "x": 0, "y": 0, "edge": true, "locked": true }
  ]
}
```

- die 的欄位用縮寫，並省略預設值（`orig`／`cur` 為 null 時、`edge`／`locked` 為 false 時不寫），197,365 顆 die（三分之一有標記）實測約 3.9 MB，寫入 51 ms、讀取 127 ms。
- 讀到較新的 `formatVersion` 時拋出 `NotSupportedException`；其他格式錯誤（缺欄位、bin 代碼不存在、die 重複、顏色格式錯誤…）一律拋出 `FormatException`。
- `Rotation`、縮放比例這類「目前畫面狀態」不存進檔案，因為它們屬於檢視，不屬於資料。
- 使用 System.Text.Json 的 **source generator**，不依賴反射，所以在開啟 trimming 或 Native AOT 的應用程式裡也能用（測試專案關掉了反射式序列化來把關）。net48 上會帶入這個套件；.NET 10 上用框架內建的版本。

---

## 9. 統計

**【決定】** Core 提供統計 API；另外做一個可選用的元件。開發者可以直接用這個元件，也可以只拿 API 和事件自己做統計面板。

### 9.1 Core API
```csharp
BinSummary s = wafer.GetBinSummary();
s.Total;  s.Tested;  s.Untested;  s.PassCount;  s.FailCount;  s.ModifiedCount;
s.Yield;            // PassCount ÷ Tested，0～1；完全沒判定時為 null
foreach (BinSummaryItem item in s.Items) { item.Bin; item.Count; item.Ratio; }  // Ratio 為 0～1，依 BinTable 順序，包含 0 顆的 bin
wafer.GetBinSummary(includeEdgeDies: false);   // 不算 edge die
```

- 每次呼叫都重算：197,365 顆 die 實測 0.9 ms（Apple Silicon、Release），所以 Core 不另外維護累計數字。
- **【預設】** Core 不提供 `SummaryChanged` 事件。統計元件改成監聽 `DiesChanged`，再自己決定多久重算一次（節流屬於 UI 層的事，因為需要計時器）。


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

- **【決定】** 單片 wafer 的 die 數量上限以 **200,000 顆**為目標：縮放和平移仍然流暢（約 60fps）。Core 實測（197,365 顆）：產生 18 ms、命中判定每次 0.09 µs。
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
│  ├─ yentsaidev.WaferMap.Core.Tests/        (xUnit v3，可以在 Mac 上跑)
│  └─ yentsaidev.WaferMap.Compat.CSharp73/   (只編譯：以 C# 7.3 + net48 使用公開 API)
├─ samples/
│  ├─ WinFormsSample/
│  └─ WpfSample/                             (包含 MVVM 範例)
├─ docs/
│  └─ SPEC.md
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
| **M1 Core** ✅ | 資料模型、幾何產生、座標轉換、命中判定、Undo/Redo、JSON、統計，加上單元測試 |
| **M2 Rendering** | Skia 繪圖引擎：die、notch/flat、修改標示、hover、縮放、平移、旋轉 |
| **M3 WinForms** | 控制項、操作設定、事件、調色盤、BinSummaryControl、範例程式 |
| **M4 WPF** | 控制項、DependencyProperty、ICommand、BinSummaryControl、MVVM 範例程式 |
| **M5 發佈** | README、CI、保留前綴、發佈 0.1.0 到 nuget.org |

---

## 14. 待定問題

1. **內建 UI 的語言**：tooltip、調色盤上的文字要支援 zh-TW 和 en 嗎？要讓開發者自己覆寫嗎？
2. **稽核紀錄**：除了 Original 和 Current，需不需要記錄「誰、在什麼時間改了哪顆 die」？（開發者可以監聽 `DiesChanged`，自己加上時間和使用者後寫入自己的系統。）
3. **列印或匯出圖片**：要不要提供 `ExportPng()`？
4. **選取與標記是否分開**：目前點一下就直接標記。需不需要「只選取、不標記」的模式，讓 OP 先查看 die 資訊？
