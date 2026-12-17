namespace YentsaiDev.WaferMap.Tests;

internal static class TestData
{
    public const int Ok = 1;
    public const int Ng = 2;
    public const int Ink = 9;

    public static BinTable Bins { get; } = new(
    [
        new Bin(Ok, "OK", WaferColor.FromHex("#2ECC71"), isPass: true),
        new Bin(Ng, "NG", WaferColor.FromHex("#E74C3C"), isPass: false),
        new Bin(Ink, "Ink", WaferColor.FromHex("#80000000"), isPass: false),
    ]);

    /// <summary>
    /// Gets a 10 mm wafer with 2 mm dies, no street: a 5 × 5 grid. The inner 3 × 3 dies are whole, the other 16 are edge dies.
    /// </summary>
    public static WaferGeometry SmallGeometry { get; } = new(diameterMm: 10, dieWidthMm: 2, dieHeightMm: 2);

    public static Wafer SmallWafer(WaferGenerationOptions? options = null) =>
        WaferBuilder.FromGeometry(SmallGeometry, Bins, options);
}
