using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

// The real cabinet and its scenery must never both show, and the player must never lose both.
public class SceneryHideTests
{
    public static IEnumerable<object[]> EveryCase =>
        from rows in new[] { true, false }
        from swap in new[] { true, false }
        select new object[] { rows, swap };

    // A standing cabinet, at its spot or moved, is on screen, so the scenery must go whatever else is true.
    [Theory]
    [MemberData(nameof(EveryCase))]
    public void AStandingCabinetAlwaysHidesTheScenery(bool areRowsIn, bool isSwapOn)
    {
        Assert.True(SceneryHide.Hides(PieceState.Standing, areRowsIn, isSwapOn));
    }

    // The player carries it and can hang it again, so the old one must not come back on the wall.
    [Theory]
    [MemberData(nameof(EveryCase))]
    public void APackedCabinetAlwaysHidesTheScenery(bool areRowsIn, bool isSwapOn)
    {
        Assert.True(SceneryHide.Hides(PieceState.Packed, areRowsIn, isSwapOn));
    }

    [Fact]
    public void ACabinetTakenDownKeepsTheWallBareWhileTheSwapWorks()
    {
        Assert.True(SceneryHide.Hides(PieceState.TakenDown, areRowsIn: true, isSwapOn: true));
    }

    // With the swap off the player asked for the old cabinets back.
    [Fact]
    public void ACabinetTakenDownBringsTheSceneryBackWhenTheSwapIsOff()
    {
        Assert.False(SceneryHide.Hides(PieceState.TakenDown, areRowsIn: true, isSwapOn: false));
    }

    // When the rows could not go in, the swap failed: the scenery stays.
    [Fact]
    public void ACabinetTakenDownBringsTheSceneryBackWhenTheSwapFailed()
    {
        Assert.False(SceneryHide.Hides(PieceState.TakenDown, areRowsIn: false, isSwapOn: true));
        Assert.False(SceneryHide.Hides(PieceState.TakenDown, areRowsIn: false, isSwapOn: false));
    }

    // No proof the real one exists means the scenery stays, so the player never loses both.
    [Theory]
    [MemberData(nameof(EveryCase))]
    public void ACabinetThatIsNowhereLeavesTheSceneryAlone(bool areRowsIn, bool isSwapOn)
    {
        Assert.False(SceneryHide.Hides(PieceState.Absent, areRowsIn, isSwapOn));
    }

    [Theory]
    [InlineData(true, false, false, PieceState.Standing)]
    [InlineData(true, true, true, PieceState.Standing)]
    [InlineData(false, true, true, PieceState.Packed)]
    [InlineData(false, false, true, PieceState.TakenDown)]
    [InlineData(false, false, false, PieceState.Absent)]
    public void StandingCountsBeforePackedAndPackedBeforeTakenDown(bool isStanding, bool isPacked, bool isTakenDown, PieceState state)
    {
        Assert.Equal(state, SceneryHide.StateOf(isStanding, isPacked, isTakenDown));
    }

    [Fact]
    public void TheSceneryCabinetIsFoundByItsModelAndItsSpot()
    {
        var spot = PieceRows.HomeGround.Scenery!;

        Assert.True(SceneryHide.IsTheCabinet("P_Cupboard_003_S1_M03", spot.Pivot, spot));
        Assert.True(SceneryHide.IsTheCabinet("P_Cupboard_003_S1_M03 (2)", spot.Pivot + new Point(0.06f, 0f, -0.06f), spot));
    }

    // Another cabinet of the same model further along the wall stays.
    [Fact]
    public void ACabinetMoreThanTenCentimetersAwayIsAnotherOne()
    {
        var spot = PieceRows.HomeGround.Scenery!;

        Assert.False(SceneryHide.IsTheCabinet("P_Cupboard_003_S1_M03", spot.Pivot + new Point(0.11f, 0f, 0f), spot));
        Assert.False(SceneryHide.IsTheCabinet("P_Cupboard_003_S1_M03", spot.Pivot + new Point(0f, -0.2f, 0f), spot));
    }

    [Fact]
    public void AnotherModelAtTheSameSpotIsLeftAlone()
    {
        var spot = PieceRows.HomeGround.Scenery!;

        Assert.False(SceneryHide.IsTheCabinet("P_Cabinet_014_S1_M01", spot.Pivot, spot));
        Assert.False(SceneryHide.IsTheCabinet("HomeDecor_P_Cupboard_003_S1_M03", spot.Pivot, spot));
    }

    // Two built-in cabinets near each other must each find only their own scenery.
    [Fact]
    public void NoTwoBuiltInCabinetsShareASceneryObject()
    {
        foreach (var a in PieceRows.BuiltIns)
        foreach (var b in PieceRows.BuiltIns)
        {
            if (a == b) continue;

            Assert.False(SceneryHide.IsTheCabinet(a.Scenery!.Model, a.Scenery.Pivot, b.Scenery!), $"{a.Part} matches {b.Part}");
        }
    }
}
