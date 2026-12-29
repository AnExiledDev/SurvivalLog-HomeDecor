using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

/// <summary>
/// The pieces' materials are settled once for the table rows and the Mod Manager's questions alike, so what the Mods
/// screen says about a list is what the game then does with it.
/// </summary>
public class PieceChoicesTests
{
    private static bool AnyItem(int id) => true;

    private static int? NoStockRecipe(IReadOnlyList<int> materials) => null;

    /// <summary>The settings in the order of PieceRows.Crafted, each from its defaults, with one piece's changed.</summary>
    private static List<PieceSettings> Settings(PieceKind? changed = null, Func<PieceSettings, PieceSettings>? change = null) =>
        PieceRows.Crafted.Select(kind => kind == changed ? change!(kind.Defaults) : kind.Defaults).ToList();

    [Fact]
    public void WithTheDefaultsEveryListCanBeUsed()
    {
        var choices = PieceChoices.Of(Settings(), AnyItem, NoStockRecipe);

        Assert.All(PieceRows.Crafted, kind => Assert.Equal("", PieceChoices.Problem(choices, kind.Section, "Materials", false)));
        Assert.Equal(MaterialList.Standard(PieceRows.WideWallCabinet.Defaults.Materials), choices[0].Materials);
    }

    // The wide cabinet comes first, so the small one's default is kept for it.
    [Fact]
    public void APieceCannotTakeALaterOnesDefaultAndTheScreenSaysWhich()
    {
        var clash = PieceChoices.Of(Settings(PieceRows.WideWallCabinet, s => s with { Materials = PieceRows.SmallWallCabinet.Defaults.Materials }), AnyItem, NoStockRecipe);

        Assert.StartsWith("These are the Small Wall Cabinet's default materials", PieceChoices.Problem(clash, "WideWallCabinet", "Materials", false));
        Assert.StartsWith("这是小吊柜的默认材料", PieceChoices.Problem(clash, "WideWallCabinet", "Materials", true));
        Assert.Equal(MaterialList.Standard(PieceRows.WideWallCabinet.Defaults.Materials), clash[0].Materials);
    }

    [Fact]
    public void APieceThatTakesTheSameMaterialsAsAnEarlierOneIsToldWhich()
    {
        var choices = PieceChoices.Of(Settings(PieceRows.SmallWallCabinet, s => s with { Materials = PieceRows.WideWallCabinet.Defaults.Materials }), AnyItem, NoStockRecipe);

        Assert.Equal("", PieceChoices.Problem(choices, "WideWallCabinet", "Materials", false));
        Assert.StartsWith("The Wide Wall Cabinet already takes exactly these materials.", PieceChoices.Problem(choices, "SmallWallCabinet", "Materials", false));
    }

    // A built-in cabinet is made of what the crafted one it looks like is made of, so taking it down gives back the same.
    [Fact]
    public void ABuiltInPieceUsesTheMaterialsOfThePieceItIsLike()
    {
        var choices = PieceChoices.Of(Settings(PieceRows.SmallWallCabinet, s => s with { Materials = "20106:3" }), AnyItem, NoStockRecipe);

        Assert.Equal(new[] { 20106, 20106, 20106 }, PieceChoices.MaterialsOf(choices, PieceRows.GirlHome));
        Assert.Equal(PieceChoices.MaterialsOf(choices, PieceRows.WideWallCabinet), PieceChoices.MaterialsOf(choices, PieceRows.HomeGround));
    }

    [Fact]
    public void OtherSettingsGetNoAnswer()
    {
        var choices = PieceChoices.Of(Settings(PieceRows.WideWallCabinet, s => s with { Materials = "" }), AnyItem, NoStockRecipe);

        Assert.NotEqual("", PieceChoices.Problem(choices, "WideWallCabinet", "Materials", false));
        Assert.Equal("", PieceChoices.Problem(choices, "WideWallCabinet", "ShopPrice", false));
        Assert.Equal("", PieceChoices.Problem(choices, "Home", "Materials", false));
    }
}
