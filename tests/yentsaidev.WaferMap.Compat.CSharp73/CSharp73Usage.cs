using System;
using System.Collections.Generic;

namespace YentsaiDev.WaferMap.Compat
{
    /// <summary>Uses the public API the way a C# 7.3 caller would. Compiled, never run.</summary>
    public static class CSharp73Usage
    {
        public static string UseEverything()
        {
            var bins = new BinTable(new List<Bin>
            {
                new Bin(1, "OK", WaferColor.FromHex("#2ECC71"), true),
                new Bin(2, "NG", new WaferColor(231, 76, 60), false),
            });

            var geometry = new WaferGeometry(300, 5, 5, streetWidthMm: 0.1, edgeExclusionMm: 3);
            var options = new WaferGenerationOptions
            {
                Origin = OriginLocation.Center,
                XAxis = XAxisDirection.Right,
                YAxis = YAxisDirection.Up,
                GridOffsetXMm = 2.55,
            };
            Wafer wafer = WaferBuilder.FromGeometry(geometry, bins, options);

            var imported = new DieDefinition(3, 4) { OriginalBin = 1, CurrentBin = 2, IsEdge = false, IsLocked = true };
            Wafer fromDies = WaferBuilder.FromDies(geometry, bins, new[] { imported }, new WaferCoordinateSystem(new DieCoordinate(0, 0), new PointMm(0, 0)));

            wafer.DiesChanged += (sender, e) => Console.WriteLine(e.Reason + " " + e.Changes.Count);
            wafer.History.Changed += (sender, e) => Console.WriteLine(wafer.History.CanUndo);
            wafer.History.MaxDepth = 100;

            Die die;
            if (wafer.TryGetDieAt(new PointMm(1, 1), out die))
            {
                wafer.SetBin(die.X, die.Y, 2);
            }

            wafer.SetBins(new[] { new DieCoordinate(0, 0), new DieCoordinate(1, 0) }, null);
            wafer.SetLocked(0, 0, true);
            wafer.History.Undo();
            wafer.History.Redo();

            BinSummary summary = wafer.GetBinSummary(includeEdgeDies: false);
            double? yield = summary.Yield;
            foreach (BinSummaryItem item in summary.Items)
            {
                Console.WriteLine(item.Bin.Name + item.Count + item.Ratio);
            }

            PointMm center = wafer.GetDieCenterMm(0, 0);
            var copy = Wafer.FromJson(fromDies.ToJson(indented: true));
            return center.ToString() + yield + copy.Dies.Count + wafer.GetDie(0, 0).IsModified;
        }
    }
}
