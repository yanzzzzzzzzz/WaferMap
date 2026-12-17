using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YentsaiDev.WaferMap;

/// <summary>Reads and writes the wafer JSON format. See docs/SPEC.md, section 8.</summary>
internal static partial class WaferJson
{
    public const int FormatVersion = 1;

    // Source-generated, so it works where reflection-based serialization is disabled (trimming, Native AOT).
    private static readonly JsonContext Compact = JsonContext.Default;
    private static readonly JsonContext Indented = new(new JsonSerializerOptions(JsonContext.Default.Options) { WriteIndented = true });

    public static string Write(Wafer wafer, bool indented)
    {
        WaferGeometry g = wafer.Geometry;
        WaferCoordinateSystem cs = wafer.CoordinateSystem;
        var dto = new WaferDto
        {
            FormatVersion = FormatVersion,
            Geometry = new GeometryDto
            {
                DiameterMm = g.DiameterMm,
                DieWidthMm = g.DieWidthMm,
                DieHeightMm = g.DieHeightMm,
                StreetWidthMm = g.StreetWidthMm,
                EdgeExclusionMm = g.EdgeExclusionMm,
                OrientationMark = g.OrientationMark,
                OrientationMarkPosition = g.OrientationMarkPosition,
            },
            CoordinateSystem = new CoordinateSystemDto
            {
                ReferenceDie = new CoordinateDto { X = cs.ReferenceDie.X, Y = cs.ReferenceDie.Y },
                ReferenceCenterMm = new PointDto { X = cs.ReferenceCenterMm.X, Y = cs.ReferenceCenterMm.Y },
                XAxis = cs.XAxis,
                YAxis = cs.YAxis,
            },
            Bins = new List<BinDto>(wafer.Bins.Count),
            Dies = new List<DieDto>(wafer.Dies.Count),
        };

        foreach (Bin bin in wafer.Bins)
        {
            dto.Bins.Add(new BinDto { Code = bin.Code, Name = bin.Name, Color = bin.Color.ToHex(), IsPass = bin.IsPass });
        }

        foreach (Die die in wafer.Dies)
        {
            dto.Dies.Add(new DieDto
            {
                X = die.X,
                Y = die.Y,
                Orig = die.OriginalBin,
                Cur = die.CurrentBin,
                Edge = die.IsEdge,
                Locked = die.IsLocked,
            });
        }

        return JsonSerializer.Serialize(dto, (indented ? Indented : Compact).WaferDto);
    }

    public static Wafer Read(string json)
    {
        if (json is null)
        {
            throw new ArgumentNullException(nameof(json));
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("formatVersion", out JsonElement versionElement)
                || !versionElement.TryGetInt32(out int version))
            {
                throw new FormatException("Not a wafer document: missing formatVersion.");
            }

            if (version > FormatVersion)
            {
                throw new NotSupportedException(
                    $"The document uses format version {version}; this library reads up to {FormatVersion}. Update yentsaidev.WaferMap.");
            }

            if (version < 1)
            {
                throw new FormatException($"Invalid formatVersion {version}.");
            }

            WaferDto dto = root.Deserialize(Compact.WaferDto) ?? throw new FormatException("Empty wafer document.");
            return ToWafer(dto);
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Invalid wafer JSON: {ex.Message}", ex);
        }
        catch (ArgumentException ex)
        {
            throw new FormatException($"Invalid wafer data: {ex.Message}", ex);
        }
    }

    private static Wafer ToWafer(WaferDto dto)
    {
        GeometryDto g = Require(dto.Geometry, "geometry");
        var geometry = new WaferGeometry(
            g.DiameterMm,
            g.DieWidthMm,
            g.DieHeightMm,
            g.StreetWidthMm,
            g.EdgeExclusionMm,
            g.OrientationMark,
            g.OrientationMarkPosition);

        CoordinateSystemDto c = Require(dto.CoordinateSystem, "coordinateSystem");
        CoordinateDto referenceDie = Require(c.ReferenceDie, "coordinateSystem.referenceDie");
        PointDto referenceCenter = Require(c.ReferenceCenterMm, "coordinateSystem.referenceCenterMm");
        var coordinateSystem = new WaferCoordinateSystem(
            new DieCoordinate(referenceDie.X, referenceDie.Y),
            new PointMm(referenceCenter.X, referenceCenter.Y),
            c.XAxis,
            c.YAxis);

        List<BinDto> binDtos = Require(dto.Bins, "bins");
        var bins = new List<Bin>(binDtos.Count);
        foreach (BinDto b in binDtos)
        {
            if (b is null)
            {
                throw new FormatException("Bin entry must not be null.");
            }

            if (!WaferColor.TryFromHex(b.Color, out WaferColor color))
            {
                throw new FormatException($"Bin {b.Code} has an invalid color '{b.Color}'.");
            }

            bins.Add(new Bin(b.Code, b.Name!, color, b.IsPass));
        }

        List<DieDto> dieDtos = Require(dto.Dies, "dies");
        var dies = new List<Die>(dieDtos.Count);
        foreach (DieDto d in dieDtos)
        {
            if (d is null)
            {
                throw new FormatException("Die entry must not be null.");
            }

            dies.Add(new Die(new DieCoordinate(d.X, d.Y), d.Orig, d.Cur, d.Edge, d.Locked));
        }

        return new Wafer(geometry, coordinateSystem, new BinTable(bins), dies);
    }

    private static T Require<T>(T? value, string name)
        where T : class => value ?? throw new FormatException($"'{name}' must not be null.");

    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
    [JsonSerializable(typeof(WaferDto))]
    private sealed partial class JsonContext : JsonSerializerContext
    {
    }

#pragma warning disable CA1812 // Instantiated by System.Text.Json.
    private sealed class WaferDto
    {
        [JsonRequired]
        public int FormatVersion { get; set; }

        [JsonRequired]
        public GeometryDto? Geometry { get; set; }

        [JsonRequired]
        public CoordinateSystemDto? CoordinateSystem { get; set; }

        [JsonRequired]
        public List<BinDto>? Bins { get; set; }

        [JsonRequired]
        public List<DieDto>? Dies { get; set; }
    }

    private sealed class GeometryDto
    {
        [JsonRequired]
        public double DiameterMm { get; set; }

        [JsonRequired]
        public double DieWidthMm { get; set; }

        [JsonRequired]
        public double DieHeightMm { get; set; }

        public double StreetWidthMm { get; set; }

        public double EdgeExclusionMm { get; set; }

        public OrientationMark OrientationMark { get; set; }

        public OrientationMarkPosition OrientationMarkPosition { get; set; }
    }

    private sealed class CoordinateSystemDto
    {
        [JsonRequired]
        public CoordinateDto? ReferenceDie { get; set; }

        [JsonRequired]
        public PointDto? ReferenceCenterMm { get; set; }

        public XAxisDirection XAxis { get; set; }

        public YAxisDirection YAxis { get; set; }
    }

    private sealed class CoordinateDto
    {
        [JsonRequired]
        public int X { get; set; }

        [JsonRequired]
        public int Y { get; set; }
    }

    private sealed class PointDto
    {
        [JsonRequired]
        public double X { get; set; }

        [JsonRequired]
        public double Y { get; set; }
    }

    private sealed class BinDto
    {
        [JsonRequired]
        public int Code { get; set; }

        [JsonRequired]
        public string? Name { get; set; }

        [JsonRequired]
        public string? Color { get; set; }

        public bool IsPass { get; set; }
    }

    private sealed class DieDto
    {
        [JsonRequired]
        public int X { get; set; }

        [JsonRequired]
        public int Y { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Orig { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Cur { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Edge { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Locked { get; set; }
    }
#pragma warning restore CA1812
}
