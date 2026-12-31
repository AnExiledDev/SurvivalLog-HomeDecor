using System.Text.Json;
using System.Text.RegularExpressions;
using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

/// <summary>The decoration screen: what it costs to place a piece, what the page is sent, and what it can ask for.</summary>
public class DecorScreenTests
{
    private static readonly IReadOnlyList<Cost> Shelf = new[] { new Cost(20005, 8), new Cost(20004, 2) };

    [Fact]
    public void AMaterialListBecomesOneCostPerItem()
    {
        Assert.Equal(Shelf, Scraps.Costs(MaterialList.Standard("20005:8, 20004:2")));
    }

    [Theory]
    [InlineData(8, 2, true)]
    [InlineData(20, 1, false)]
    [InlineData(7, 2, false)]
    public void APieceCanBePaidForOnlyWithEnoughOfEveryMaterial(int wood, int metal, bool canPay)
    {
        Assert.Equal(canPay, Scraps.CanPay(Shelf, id => id == 20005 ? wood : id == 20004 ? metal : 0));
    }

    [Fact]
    public void TheScreenCountsTheScrapsThenWhateverElseAPieceCosts()
    {
        Assert.Equal(new[] { 20001, 20002, 20003, 20004, 20005, 20373 }, Scraps.Shown(new[] { Shelf, new[] { new Cost(20373, 1), new Cost(20001, 1) } }));
    }

    [Fact]
    public void AClosedScreenSendsNoCounts()
    {
        var view = JsonDocument.Parse(DecorView.Closed(125).ToScript()).RootElement;

        Assert.False(view.GetProperty("open").GetBoolean());
        Assert.Equal(125, view.GetProperty("size").GetInt32());
        Assert.Equal(0, view.GetProperty("mats").GetArrayLength());
    }

    [Fact]
    public void APieceIsSentWithItsCostsAndColours()
    {
        var view = JsonDocument.Parse(new DecorView(true, 995002, 100, new[] { new DecorMaterial(20005, "Wood \"Chips\"", "a.png", 12) }).ToScript()).RootElement;
        var small = Tile(PieceRows.SmallWallCabinet.Ids.Furniture);
        var light = Tile(PieceRows.WallLight.Ids.Furniture);

        Assert.Equal(995002, view.GetProperty("placing").GetInt32());
        Assert.Equal("Wood \"Chips\"", view.GetProperty("mats")[0].GetProperty("name").GetString());
        Assert.Equal("Small Wall Cabinet", small.GetProperty("name").GetString());
        Assert.All(Looks(small), look => Assert.Equal("[[20005,8],[20004,2]]", look.GetProperty("cost").GetRawText()));
        Assert.All(Looks(small), look => Assert.Equal(995002, look.GetProperty("id").GetInt32()));
        Assert.Equal(Enumerable.Range(0, 9), Looks(small).Select(look => look.GetProperty("slot").GetInt32()));
        Assert.Matches(@"^rgb\(\d+,\d+,\d+\)$", Looks(small)[1].GetProperty("color").GetString());
        Assert.False(small.GetProperty("power").GetBoolean());
        Assert.Single(Looks(light));
        Assert.True(light.GetProperty("power").GetBoolean());
    }

    [Fact]
    public void VersionsOfADecorationShareATileAndEachPlacesItsOwnPiece()
    {
        var versions = PieceRows.Decorations.GroupBy(kind => kind.Title.En).First(group => group.Count() > 2).ToList();
        var tile = Tile(versions[1].Ids.Furniture);

        Assert.Equal(versions.Select(kind => kind.Ids.Furniture), Looks(tile).Select(look => look.GetProperty("id").GetInt32()));
        Assert.Equal(versions.Select(kind => kind.WebIcon), Looks(tile).Select(look => look.GetProperty("icon").GetString()));
        Assert.Equal(versions.Select(kind => kind.Decoration!.Version!.Value.En), Looks(tile).Select(look => look.GetProperty("name").GetString()));
        Assert.All(Looks(tile), look => Assert.Equal((0, ""), (look.GetProperty("slot").GetInt32(), look.GetProperty("color").GetString())));
    }

    [Fact]
    public void EveryPieceIsOnTheScreenOnce()
    {
        var ids = Tiles().SelectMany(Looks).Where(look => look.GetProperty("slot").GetInt32() == 0).Select(look => look.GetProperty("id").GetInt32()).ToList();

        Assert.Equal(PieceRows.All.Where(kind => kind.IsPlaceable).Select(kind => kind.Ids.Furniture).OrderBy(id => id), ids.OrderBy(id => id));
    }

    [Fact]
    public void ASmallPieceSaysItAlsoGoesOnFurniture()
    {
        var small = PieceRows.Decorations.First(kind => kind.GoesOnTop);
        var large = PieceRows.Decorations.First(kind => !kind.GoesOnTop && kind.Surface == Surface.Floor);

        Assert.Equal("Top", Tile(small.Ids.Furniture).GetProperty("on").GetString());
        Assert.Equal("Floor", Tile(large.Ids.Furniture).GetProperty("on").GetString());
    }

    private static List<JsonElement> Tiles() => JsonDocument.Parse(DecorList.ToScript(DecorItem.Of(PieceRows.All.Where(kind => kind.IsPlaceable),
        kind => kind.Decoration is { } decoration ? DecorationCost.Of(decoration, 100) : MaterialList.Standard(kind.Defaults.Materials), false))).RootElement.EnumerateArray().ToList();

    private static JsonElement Tile(int furniture) => Tiles().Single(tile => Looks(tile).Any(look => look.GetProperty("id").GetInt32() == furniture));

    private static List<JsonElement> Looks(JsonElement tile) => tile.GetProperty("looks").EnumerateArray().ToList();

    // The page reads its labels by name, so a tab or a place to hang things without one would show an empty label.
    [Fact]
    public void EveryTabAndEveryPlaceHasALabel()
    {
        var names = Texts.Page.Select(word => word.Name).ToList();

        Assert.All(Enum.GetNames<DecorTab>(), tab => Assert.Contains("tab" + tab, names));
        Assert.All(Enum.GetNames<Surface>(), surface => Assert.Contains("on" + surface, names));
    }

    [Fact]
    public void ThePageAsksOnlyForLabelsThatExistAndDrawsEveryTab()
    {
        var page = File.ReadAllText(Path.Combine(Repo.Above("src", "HomeDecor"), "page.js"));
        var names = Texts.Page.Select(word => word.Name).ToList();
        var asked = Regex.Matches(page, @"\bsay\('(\w+)'(?! \+)").Select(match => match.Groups[1].Value).Distinct().ToList();

        Assert.Contains("placeHint", asked);
        Assert.All(asked, name => Assert.Contains(name, names));
        Assert.All(Enum.GetNames<DecorTab>(), tab => Assert.Contains($"'{tab}'", page));
    }

    [Fact]
    public void ThePagesRequestsAreRead()
    {
        Assert.Equal(new PageCommand.Ready(), PageCommand.Parse("slmod|homedecor|ready"));
        Assert.Equal(new PageCommand.NoScript(), PageCommand.Parse("slmod|homedecor|noscript"));
        Assert.Equal(new PageCommand.Open(), PageCommand.Parse("slmod|homedecor|open"));
        Assert.Equal(new PageCommand.Close(), PageCommand.Parse("slmod|homedecor|close"));
        Assert.Equal(new PageCommand.Stop(), PageCommand.Parse("slmod|homedecor|stop"));
        Assert.Equal(new PageCommand.Focus(true), PageCommand.Parse("slmod|homedecor|focus|1"));
        Assert.Equal(new PageCommand.Focus(false), PageCommand.Parse("slmod|homedecor|focus|0"));
        Assert.Equal(new PageCommand.Place(995001, 8), PageCommand.Parse("slmod|homedecor|place|995001|8"));
        Assert.Equal(new PageCommand.IconSize(200), PageCommand.Parse("slmod|homedecor|icons|200"));
    }

    [Fact]
    public void ThePageAndTheModUseTheSamePrefix()
    {
        var page = File.ReadAllText(Path.Combine(Repo.Above("src", "HomeDecor"), "page.js"));

        Assert.Contains($"var PREFIX = '{PageCommand.Prefix}';", page);
    }

    [Theory]
    [InlineData("")]
    [InlineData("open")]
    [InlineData("slmod|homedecor|")]
    [InlineData("slmod|floorplan|open")]
    [InlineData("slmod|homedecor|place|995001")]
    [InlineData("slmod|homedecor|place|995001|9")]
    [InlineData("slmod|homedecor|place|-1|0")]
    [InlineData("slmod|homedecor|icons|74")]
    [InlineData("slmod|homedecor|icons|201")]
    [InlineData("slmod|homedecor|focus|2")]
    [InlineData("slmod|homedecor|open|now")]
    public void AnythingElseIsUnknown(string message)
    {
        Assert.Equal(new PageCommand.Unknown(message), PageCommand.Parse(message));
    }
}
