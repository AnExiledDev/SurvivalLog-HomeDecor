using System;
using ExiledToolkit.Kit;

namespace HomeDecor.Core;

/// <summary>How a decoration sits: on a wall, on the ceiling, on the floor, on the floor or on top of furniture, or flat on the floor so people walk over it.</summary>
public enum DecorSpot
{
    Wall,
    Ceiling,
    Floor,
    Top,
    Flat,
}

/// <summary>One piece that is only decoration: a model of the game's that no furniture of the game uses.</summary>
/// <param name="Furniture">Its furniture id. It is in saves, so it never changes.</param>
/// <param name="Model">The game's prefab it shows. Its icon has the same name.</param>
/// <param name="Name">Its name. Versions of one piece share it.</param>
/// <param name="Version">What tells it apart from the other versions, or null when there is only one.</param>
/// <param name="Tab">Its tab on the decoration screen.</param>
/// <param name="Spot">How it sits.</param>
/// <param name="Materials">What it costs at 100%, as "id:count" pairs.</param>
/// <param name="CatHeight">How far above its bottom the cat sits, or 0 when the cat does not use it.</param>
/// <param name="IsChristmas">Needs the Christmas DLC.</param>
public sealed record Decoration(int Furniture, string Model, Phrase Name, Phrase? Version, DecorTab Tab, DecorSpot Spot, string Materials, float CatHeight, bool IsChristmas)
{
    /// <summary>The game's Christmas cat tree. It works like the game's Cat Tree.</summary>
    public const string CatTree = "P_CatTower_001_S1_Xmas";

    /// <summary>Flat and small pieces do not block the way, so clutter on the floor never shuts people in.</summary>
    private bool IsSmall => Spot is DecorSpot.Top or DecorSpot.Flat;

    public PieceKind ToKind() => new()
    {
        Title = Name,
        Description = CatHeight > 0 ? Texts.ForCats : Texts.JustForLooks,
        Part = "Decor_" + Model,
        Tab = Tab,
        Ids = new RowIds(Item: 0, Furniture: Furniture, Recipe: 0, Action: 0, Effect: 0),
        SavedAs = Spot is DecorSpot.Wall or DecorSpot.Ceiling ? PieceRows.PhotoFrame : PieceRows.YogaMat,
        SlotType = Spot is DecorSpot.Wall or DecorSpot.Ceiling ? PieceRows.WallSlot : PieceRows.FloorSlot,
        Surface = Spot switch
        {
            DecorSpot.Wall => Surface.Wall,
            DecorSpot.Ceiling => Surface.Ceiling,
            _ => Surface.Floor,
        },
        IsWalkedOver = IsSmall,
        GoesOnTop = Spot == DecorSpot.Top,
        CatHeight = CatHeight,
        ResName = "Mod_HomeDecor_" + Model,
        Model = Model,
        CanDye = false,
        Functions = Array.Empty<int>(),
        Dlc = IsChristmas ? PieceRows.ChristmasDlc : 0,
        WebIcon = "../../" + PieceRows.WebIconFolder + "/" + Model + ".webp",
        Defaults = new PieceSettings(Materials, ShopPrice: 0, ShopStock: 0),
        Decoration = this,
    };
}
