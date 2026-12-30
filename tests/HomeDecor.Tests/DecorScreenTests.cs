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
    public void AClosedScreenSendsNoPieces()
    {
        var view = JsonDocument.Parse(DecorView.Closed(125).ToScript()).RootElement;

        Assert.False(view.GetProperty("open").GetBoolean());
        Assert.Equal(125, view.GetProperty("size").GetInt32());
        Assert.Equal(0, view.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public void AnOpenScreenSendsEveryPieceWithItsCostsAndColours()
    {
        var items = PieceRows.Crafted.Select(kind => DecorItem.Of(kind, MaterialList.Standard(kind.Defaults.Materials), false)).ToList();
        var view = JsonDocument.Parse(new DecorView(true, 995002, 100, new[] { new DecorMaterial(20005, "Wood \"Chips\"", "a.png", 12) }, items).ToScript()).RootElement;
        var small = view.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("id").GetInt32() == 995002);
        var light = view.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("id").GetInt32() == PieceRows.WallLight.Ids.Furniture);

        Assert.Equal(995002, view.GetProperty("placing").GetInt32());
        Assert.Equal("Wood \"Chips\"", view.GetProperty("mats")[0].GetProperty("name").GetString());
        Assert.Equal("Small Wall Cabinet", small.GetProperty("name").GetString());
        Assert.Equal("[[20005,8],[20004,2]]", small.GetProperty("cost").GetRawText());
        Assert.Equal(Enumerable.Range(0, 9), small.GetProperty("looks").EnumerateArray().Select(look => look.GetProperty("slot").GetInt32()));
        Assert.Matches(@"^rgb\(\d+,\d+,\d+\)$", small.GetProperty("looks")[1].GetProperty("color").GetString());
        Assert.False(small.GetProperty("power").GetBoolean());
        Assert.Equal(1, light.GetProperty("looks").GetArrayLength());
        Assert.True(light.GetProperty("power").GetBoolean());
    }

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
        Assert.Equal(new PageCommand.Ready(), PageCommand.Parse("ready"));
        Assert.Equal(new PageCommand.NoScript(), PageCommand.Parse("noscript"));
        Assert.Equal(new PageCommand.Open(), PageCommand.Parse("open"));
        Assert.Equal(new PageCommand.Close(), PageCommand.Parse("close"));
        Assert.Equal(new PageCommand.Stop(), PageCommand.Parse("stop"));
        Assert.Equal(new PageCommand.Focus(true), PageCommand.Parse("focus|1"));
        Assert.Equal(new PageCommand.Focus(false), PageCommand.Parse("focus|0"));
        Assert.Equal(new PageCommand.Place(995001, 8), PageCommand.Parse("place|995001|8"));
        Assert.Equal(new PageCommand.IconSize(200), PageCommand.Parse("icons|200"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("place|995001")]
    [InlineData("place|995001|9")]
    [InlineData("place|-1|0")]
    [InlineData("icons|74")]
    [InlineData("icons|201")]
    [InlineData("focus|2")]
    [InlineData("open|now")]
    public void AnythingElseIsUnknown(string message)
    {
        Assert.Equal(new PageCommand.Unknown(message), PageCommand.Parse(message));
    }
}
