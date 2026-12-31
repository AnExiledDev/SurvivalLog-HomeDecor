using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

// A built-in cabinet must show exactly where the scenery cabinet was, or the swap shows on the wall.
public class PlacementTests
{
    private static void Near(Point expected, Point actual) => Assert.True(expected.DistanceTo(actual) < 0.0001f, $"{actual} is not {expected}");

    // Their model keeps the stock pivot, so the game sets them down right on the scenery's pivot.
    [Fact]
    public void ACabinetWithACenteredPivotIsSetDownOnTheScenerysPivot()
    {
        Near(PieceRows.HomeGround.Scenery!.Pivot, Placement.NodePoint(PieceRows.HomeGround));
        Near(PieceRows.GirlHome.Scenery!.Pivot, Placement.NodePoint(PieceRows.GirlHome));
    }

    // P_Cupboard_006 has its pivot at the bottom. The copy's pivot is half a meter up, so the spot is too.
    [Fact]
    public void AnUpstairsCabinetIsSetDownHalfAMeterAboveTheScenerysPivot()
    {
        var kind = PieceRows.HomeUpstairsLeft;

        Near(kind.Scenery!.Pivot + new Point(0f, 0.5f, 0f), Placement.NodePoint(kind));
    }

    // The model moves its meshes down by what the spot moved up, so the cabinet itself does not move at all.
    [Fact]
    public void TheMeshesEndUpWhereTheSceneryWas()
    {
        Assert.All(PieceRows.BuiltIns, kind =>
        {
            var meshes = Placement.NodePoint(kind) + new Point(0f, Placement.MeshOffset(kind.PivotLift), 0f);

            Near(kind.Scenery!.Pivot, meshes);
        });
    }

    [Fact]
    public void OnlyTheUpstairsCabinetsGetANewPivot()
    {
        Assert.Equal(new[] { 0.5f, 0.5f, 0.5f }, PieceRows.BuiltIns.Where(kind => kind.PivotLift != 0f).Select(kind => kind.PivotLift));
        Assert.All(PieceRows.BuiltIns.Where(kind => kind.PivotLift != 0f), kind => Assert.Equal("P_Cupboard_006_S1_M03", kind.Model));
    }

    // Each model is built once. Two pieces that share a name must share the model and its pivot too.
    [Fact]
    public void PiecesThatShareAModelNameShareItsMeshesAndPivot()
    {
        Assert.Equal(PieceRows.Models.Count, PieceRows.Models.Select(model => model.ResName).Distinct().Count());
        Assert.Equal(8 + PieceRows.Decorations.Count, PieceRows.Models.Count);
    }

    [Fact]
    public void ACabinetStillAtItsSpotIsFoundAndAMovedOneIsNot()
    {
        var kind = PieceRows.GirlHome;
        var spot = Placement.NodePoint(kind);

        Assert.True(Placement.IsAtItsSpot(kind, spot));
        Assert.True(Placement.IsAtItsSpot(kind, spot + new Point(0f, 0f, 0.09f)));
        Assert.False(Placement.IsAtItsSpot(kind, spot + new Point(0f, 0f, 0.2f)));
    }

    // The string of lights sits off to the side of its mesh's own pivot. Its top and back must end up at the piece's
    // pivot, or it hangs inside the wall or the ceiling.
    [Fact]
    public void AMeshTakenOutOfABiggerModelHangsFromThePivot()
    {
        var min = new Point(0.1f, 0.2f, -0.3f);
        var max = new Point(1.4f, 0.4f, 0.5f);
        var by = Placement.HangOffset(min, max);

        Near(new Point(-0.65f, -0.2f, -0.8f), min + by);
        Near(new Point(0.65f, 0f, 0f), max + by);
    }

    // A piece hung on a wall or ceiling must not cut a hole in the floor people walk on, and neither may a rug they
    // walk over. Something else standing on the floor does block the way.
    [Fact]
    public void OnlyAFloorPieceThatIsNotWalkedOverKeepsItsObstacle()
    {
        Assert.False(Placement.KeepsObstacle(new PieceKind { Surface = Surface.Wall }));
        Assert.False(Placement.KeepsObstacle(new PieceKind { Surface = Surface.Ceiling }));
        Assert.False(Placement.KeepsObstacle(new PieceKind { Surface = Surface.WallAndCeiling }));
        Assert.False(Placement.KeepsObstacle(new PieceKind { Surface = Surface.Floor, IsWalkedOver = true }));
        Assert.True(Placement.KeepsObstacle(new PieceKind { Surface = Surface.Floor }));
        Assert.All(PieceRows.Crafted.Concat(PieceRows.BuiltIns), kind => Assert.False(Placement.KeepsObstacle(kind)));
        Assert.Equal(PieceRows.Decorations.Where(kind => kind.Decoration!.Spot == DecorSpot.Floor).Select(kind => kind.ResName), PieceRows.Models.Where(model => model.KeepsObstacle).Select(model => model.ResName));
    }

    // Each built-in cabinet stands on its own map point in its own home.
    [Fact]
    public void EachBuiltInCabinetIsInTheRightHomeAndFloor()
    {
        Assert.Equal(new[] { (1, 1), (102, 1), (102, 1), (102, 1), (1, 2) }, PieceRows.BuiltIns.Select(kind => (kind.Scenery!.MapPoint, kind.Scenery.Home)));
        Assert.Equal(PieceRows.BuiltIns.Count, PieceRows.BuiltIns.Select(PieceRows.NodeName).Distinct().Count());
    }

    [Fact]
    public void EachBuiltInCabinetHasOneGuidanceRowAfterTheDisaster()
    {
        Assert.All(PieceRows.BuiltIns, kind =>
        {
            var row = PieceRows.GuidancePlan(kind);
            var fields = row.Fields.ToDictionary(field => field.Name, field => field.Value);

            Assert.Equal(kind.Ids.Furniture, row.Id);
            Assert.Equal(kind.Ids.Furniture, fields["FurnitureId"]);
            Assert.Equal(2, fields["ChapterType"]);
            Assert.Equal(1, fields["PosType"]);
            Assert.Equal(PieceRows.NodeName(kind), fields["PosPoint"]);
            Assert.Equal(kind.Scenery!.MapPoint, fields["MapPointID"]);
            Assert.Equal(kind.Scenery.Home, fields["PlayerSelectId"]);
            Assert.Equal(true, fields["CanRemove"]);
            Assert.Equal(0, fields["ShopID"]);
            Assert.Equal(0, fields["PackageID"]);
        });
        Assert.Throws<ArgumentException>(() => PieceRows.GuidancePlan(PieceRows.WideWallCabinet));
    }

    // Models have their pivot anywhere, so this is what makes a piece touch the surface it is put on.
    [Theory]
    [InlineData(Surface.Floor, -2f, -1f, -4f)]
    [InlineData(Surface.Wall, -2f, -3f, -5f)]
    [InlineData(Surface.Ceiling, -2f, -5f, -4f)]
    public void ADecorationTouchesItsSurfaceByTheMiddle(Surface surface, float x, float y, float z)
    {
        Near(new Point(x, y, z), Placement.CentreOffset(surface, new Point(1f, 1f, 3f), new Point(3f, 5f, 5f)));
    }
}
