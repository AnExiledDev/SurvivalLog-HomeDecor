using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace HomeDecor.Core;

/// <summary>The ids of one piece's rows: its package item, whose unpack action and effect place the furniture. Recipe is the id 0.2.1 and older crafted it with, which a save can still list as unlocked.</summary>
public sealed record RowIds(int Item, int Furniture, int Recipe, int Action, int Effect);

/// <summary>
/// A furniture piece the game already has: its rows, and the package and recipe of its first colour (Sage Green). The
/// other seven colours follow those two, one id each.
/// </summary>
public sealed record StockPiece(RowIds Ids, int DyedItem, int DyedRecipe, string Prefab);

/// <summary>Where a piece goes. A wall and ceiling piece can go on either one.</summary>
public enum Surface
{
    Wall,
    Floor,
    Ceiling,
    WallAndCeiling,
}

/// <summary>A point in the world, in meters.</summary>
public readonly record struct Point(float X, float Y, float Z)
{
    public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public float DistanceTo(Point other)
    {
        var x = X - other.X;
        var y = Y - other.Y;
        var z = Z - other.Z;

        return MathF.Sqrt(x * x + y * y + z * z);
    }
}

/// <summary>
/// A cabinet that is part of a home's scenery: the model the map shows, where its pivot is, its turn around y in
/// degrees, the map point the game files the home's furniture under (1 ground floor, 102 upstairs), and which home it
/// is in (Config_GuidanceFurniture PlayerSelectId: 1 the first home, 2 the neighbor girl's).
/// </summary>
public sealed record ScenerySpot(string Model, Point Pivot, float Turn, int MapPoint, int Home);

/// <summary>
/// What the player sets for one crafted piece. Materials is what it costs, written as id:count pairs, "20005:8, 20004:2". PowerUse
/// counts only for a lamp.
/// </summary>
public sealed record PieceSettings(
    string Materials,
    int ShopPrice,
    int ShopStock,
    int BagWidth = 0,
    int BagHeight = 0,
    int PowerUse = 0);

/// <summary>
/// One piece the mod adds: its own ids, model and text. A crafted piece is one the player places from the
/// decoration screen, with a package for the shops and settings of its own. A built-in piece takes the place of a scenery cabinet in a home; it has no package, and takes its
/// numbers from the crafted piece it is like.
/// </summary>
public sealed record PieceKind
{
    public Phrase Title { get; init; } = new("", "");

    public Phrase Description { get; init; } = new("", "");

    /// <summary>The English name, for the log.</summary>
    public string Name => Title.En;

    /// <summary>"WideWallCabinet": the middle of each text key (HomeDecor_WideWallCabinet_Name).</summary>
    public string Part { get; init; } = "";

    /// <summary>1 for the first crafted piece, 2 for the next. It numbers the coloured packages. 0 for a built-in piece.</summary>
    public int Number { get; init; }

    public RowIds Ids { get; init; } = new(0, 0, 0, 0, 0);

    /// <summary>The stock piece its package and unpack rows are copied from.</summary>
    public StockPiece Copied { get; init; } = PieceRows.Wardrobe;

    private readonly StockPiece? _savedAs;

    /// <summary>
    /// The stock piece a save writes in its place, and Uninstall prep turns its package and purchases into. Its
    /// furniture row is the one the piece's own is copied from. The same as <see cref="Copied"/> unless set.
    /// </summary>
    public StockPiece SavedAs
    {
        get => _savedAs ?? Copied;
        init => _savedAs = value;
    }

    /// <summary>The kind of spot it goes in, from Config_SlotType: 4 is on a wall.</summary>
    public int SlotType { get; init; } = PieceRows.WallSlot;

    public Surface Surface { get; init; } = Surface.Wall;

    /// <summary>Its tab on the decoration screen.</summary>
    public DecorTab Tab { get; init; }

    /// <summary>The prefab name the furniture row gives. The game has no such prefab: the mod builds it.</summary>
    public string ResName { get; init; } = "";

    /// <summary>The stock prefab whose meshes the piece shows.</summary>
    public string Model { get; init; } = "";

    /// <summary>
    /// How far the model's pivot sits above the stock model's. A model with its pivot at the bottom gets one in the
    /// middle, so it sits right on a wall spot made for a centered pivot.
    /// </summary>
    public float PivotLift { get; init; }

    /// <summary>
    /// The stock prefab the model is built on. It keeps everything but the meshes: the collider, the bar over the
    /// piece, and for a lamp its light and the switch that turns it on and off.
    /// </summary>
    public string ModelBase { get; init; } = PieceRows.Wardrobe.Prefab;

    /// <summary>The one mesh of <see cref="Model"/> the piece shows, or null for all of them.</summary>
    public string? MeshName { get; init; }

    /// <summary>The stock prefab the piece shows when <see cref="Model"/> cannot be loaded, or null for none.</summary>
    public string? FallbackModel { get; init; }

    /// <summary>Takes the game's eight dyes.</summary>
    public bool CanDye { get; init; } = true;

    /// <summary>Has coloured packages. Versions up to 0.2.1 crafted them, so a save can still hold one.</summary>
    public bool HasDyedPackages => IsCrafted && CanDye;

    /// <summary>Lights up while the home has power, and has the Turn On and Turn Off buttons of a stock lamp.</summary>
    public bool IsLamp { get; init; }

    /// <summary>Lies flat on the floor, so people walk over it.</summary>
    public bool IsWalkedOver { get; init; }

    /// <summary>
    /// The furniture functions it offers (Config_FurnitureFunc), or null to keep the ones of the stock row it is copied
    /// from.
    /// </summary>
    public IReadOnlyList<int>? Functions { get; init; }

    /// <summary>The DLC it needs to be placed or sold (Config_Dlc), or 0 for none.</summary>
    public int Dlc { get; init; }

    /// <summary>The crafted piece a built-in one takes its storage, price and what it gives back from. Null for a crafted piece.</summary>
    public PieceKind? Like { get; init; }

    /// <summary>The scenery cabinet a built-in piece replaces. Null for a crafted piece.</summary>
    public ScenerySpot? Scenery { get; init; }

    public bool IsBuiltIn => Scenery != null;

    /// <summary>The line of the decoration list this piece comes from. Null for the pieces with settings of their own and the built-in ones.</summary>
    public Decoration? Decoration { get; init; }

    public bool IsDecoration => Decoration != null;

    /// <summary>The other mod this piece comes from, or "" for Home Decor's own.</summary>
    public string Mod { get; init; } = "";

    public bool IsGuest => Mod.Length > 0;

    /// <summary>The player can place it from the decoration screen.</summary>
    public bool IsPlaceable => IsCrafted || IsDecoration;

    /// <summary>Can also stand on tables and shelves, when Floor Plan is there to put it on one.</summary>
    public bool GoesOnTop { get; init; }

    /// <summary>How far above its bottom the cat sits on it, or 0 when the cat does not use it.</summary>
    public float CatHeight { get; init; }

    public bool IsCrafted => Ids.Recipe > 0;

    /// <summary>The piece whose settings this one follows: itself, or the one a built-in piece is like.</summary>
    public PieceKind SettingsFrom => Like ?? this;

    /// <summary>Holds things. Its storage grid is a row of its own, under the furniture's id.</summary>
    public bool HasBag => SettingsFrom.Defaults.BagWidth > 0;

    /// <summary>The largest storage grid it can be set to: what the stock piece it is saved as holds.</summary>
    public (int Width, int Height) LargestBag { get; init; } = PieceRows.WardrobeBag;

    /// <summary>What the save's name field starts with while this piece is saved as its stock piece.</summary>
    public string SaveMarker => $"{SaveTwin.MarkerStart}.{Part}:";

    public PieceSettings Defaults { get; init; } = new("", 0, 0);

    /// <summary>Where the web UI finds the icon. The cabinets use the game's wall cupboard icon.</summary>
    public string WebIcon { get; init; } = PieceRows.StockIcon;

    public string Key(string part) => $"HomeDecor_{Part}_{part}";

    /// <summary>Its section of the settings.</summary>
    public string Section => Part;

    /// <summary>The names and descriptions its rows point at, under their text keys.</summary>
    public IReadOnlyList<Text> Lines
    {
        get
        {
            var lines = new List<Text>
            {
                new(Key("Name"), Title),
                new(Key("Des"), Description),
            };

            if (!IsCrafted) return lines;

            var package = Texts.Package.With(Title);

            lines.Add(new Text(Key("Package"), package));
            lines.Add(new Text(Key("Unpack"), Texts.Unpack.With(package)));
            lines.Add(new Text(Key("Unpacking"), Texts.Unpacking.With(package)));

            return lines;
        }
    }
}
