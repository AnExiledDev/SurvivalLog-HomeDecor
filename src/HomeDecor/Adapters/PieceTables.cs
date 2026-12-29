using System;
using System.Collections.Generic;
using System.Linq;
using GameCore.HotUpdate;
using Il2CppInterop.Runtime.InteropTypes;
using HomeDecor.Core;
using Il2CppDictionary = Il2CppSystem.Collections.Generic;
using Il2CppInts = Il2CppSystem.Collections.Generic.List<int>;
using ExiledToolkit;
using ExiledToolkit.Game;

namespace HomeDecor.Adapters;

/// <summary>
/// Writes the pieces' rows and text into the game's tables once they are loaded, then rebuilds the game's lookups that
/// were made from them, and lists the crafted pieces in the shops that sell home furniture before the disaster. It
/// writes again when the game loads a table afresh or a setting changes (see <see cref="TableWakes"/>), over its own
/// rows where they already are, and right before a run starts or a save loads, so the storage grids fit what the save
/// holds. The guidance rows that set the built-in pieces down are written only when a run starts (see
/// <see cref="BuiltInSwap"/>). Each table write is reported to Exiled's Toolkit, so Mod Manager can tell which mod
/// changed what.
/// </summary>
internal sealed class PieceTables
{
    private const double RetrySeconds = 1;

    // The six row tables, the shop lists, the two languages and the language pack.
    private const int Watched = 10;

    /// <summary>The one table writer, once the mod has loaded.</summary>
    public static PieceTables? Current { get; private set; }

    /// <summary>The pieces the last write could not add to the game's tables.</summary>
    public static IReadOnlyCollection<PieceKind> Skipped { get; private set; } = Array.Empty<PieceKind>();

    /// <summary>The pieces the last write added. Empty before the first write.</summary>
    public static IReadOnlyCollection<PieceKind> Written { get; private set; } = Array.Empty<PieceKind>();

    private readonly Action<string> _log;
    private readonly IntPtr[] _seen = new IntPtr[Watched];
    private readonly IntPtr[] _applied = new IntPtr[Watched];
    private HashSet<IntPtr> _ours = new();
    private readonly HashSet<IntPtr> _ourGuidance = new();
    private int _appliedVersion = -1;
    private bool? _appliedOwned;
    private readonly WakeGate _gate = new(RetrySeconds);
    private readonly HashSet<string> _loggedSizes = new();
    private readonly HashSet<int> _loggedDlc = new();

    public PieceTables(Action<string> log)
    {
        _log = log;
        Current = this;
    }

    public void Tick(double now)
    {
        // With a hook missing, every second counts as a wake.
        if (!_gate.IsDue(now, TableWakes.IsPolling ? (int)now : TableWakes.Count)) return;

        if (Run(isForced: false)) _gate.Done();
    }

    /// <summary>Writes the rows now, whatever the last write found. Used right before a run starts and when a save loads.</summary>
    public void WriteNow() => Run(isForced: true);

    /// <returns>Whether the rows are as they should be, so the check can sleep until the next wake.</returns>
    private bool Run(bool isForced)
    {
        var config = GameSingleton.Existing<ConfigManager>();
        var text = GameText.Of(config);

        if (config == null || text == null) return false;

        var isDyeableStale = KeepDyeable(config);
        var tables = new Tables(config);

        if (!tables.HasRows) return false;

        tables.Pointers(_seen, text);

        var version = CurrentSettings.Version;

        var ownsChristmas = OwnsDlc(PieceRows.ChristmasDlc);

        if (!isForced && version == _appliedVersion && ownsChristmas == _appliedOwned && _seen.AsSpan().SequenceEqual(_applied)) return !isDyeableStale;

        _seen.CopyTo(_applied, 0);
        _appliedVersion = version;
        _appliedOwned = ownsChristmas;
        Write(config, tables, text, CurrentSettings.Current);

        return false;
    }

    /// <summary>
    /// Whether the player has this DLC. The game asks Steam once and keeps the answer, and asks again when a run starts
    /// or a DLC is installed. If the game cannot be asked, the answer is no.
    /// </summary>
    private bool OwnsDlc(int dlc)
    {
        try
        {
            return DlcEntitlement.IsOwned(dlc);
        }
        catch (Exception ex)
        {
            if (_loggedDlc.Add(dlc)) _log($"could not tell whether DLC {dlc} is owned, so its pieces are not offered: {ex.Message}");

            return false;
        }
    }

    private void Write(ConfigManager config, Tables tables, GameText text, IReadOnlyList<PieceSettings> settings)
    {
        var views = Views(tables);

        // Our rows from the last write, where they still are: a table loaded afresh has none of them.
        var before = _ours;

        _ours = new HashSet<IntPtr>();

        foreach (var kind in PieceRows.All)
        {
            foreach (var ids in IdsOf(kind))
            foreach (var (table, id) in RowsOf(ids))
                views[table].Keep(id, before, _ours);

            if (kind.HasBag) views[Table.Bag].Keep(kind.Ids.Furniture, before, _ours);
        }

        var skipped = new List<PieceKind>();
        var written = new List<PieceKind>();
        var recipes = tables.Recipes!;
        var choices = PieceChoices.Of(settings, tables.Items!.ContainsKey, list => RecipeUsing(recipes, list));
        var agents = GameHome.Agents;

        foreach (var choice in choices.Where(choice => choice.MaterialsProblem != null))
            _log($"{choice.Kind.Name}: {choice.MaterialsProblem!.Log}, so it takes its default materials");

        foreach (var kind in PieceRows.All)
        {
            var materials = PieceChoices.MaterialsOf(choices, kind);
            var wanted = CurrentSettings.Of(kind);
            var bag = BagSize(agents, kind, wanted);
            var isOffered = PieceRows.IsOffered(kind, OwnsDlc);
            var plan = PieceRows.Plan(kind, materials, wanted, bag, isOffered);
            var problems = PieceRows.Problems(plan.Rows, (table, id) => views[table].SlotAt(id, _ours), list => RecipeUsing(recipes, list));

            if (problems.Count > 0)
            {
                foreach (var reason in problems) _log($"cannot add the {kind.Name}: {reason}");

                _log($"any {kind.Name} in a save loads as the stock piece it is saved as (furniture {kind.SavedAs.Ids.Furniture}), and stays one once you save");
                skipped.Add(kind);

                continue;
            }

            WriteLines(text, plan.Lines);

            foreach (var row in plan.Rows)
            foreach (var reason in views[row.Table].Write(row, _ours))
                _log($"{kind.Name} field not set: {reason}");

            // Without the DLC its model comes from, the piece cannot be crafted. Ones already placed still load.
            if (kind.IsCrafted && !isOffered) views[Table.Recipe].Remove(kind.Ids.Recipe, _ours);

            if (kind.HasDyedPackages) WriteDyed(kind, materials, views, recipes, text);

            LogSize(kind, bag);
            written.Add(kind);
        }

        Skipped = skipped;
        Written = written;

        if (written.Count == 0) return;

        // The recipe lookup is built once from the recipe table, and the "where to get it" lookups rebuild themselves
        // when this one is empty.
        config.InitProductionListMap();
        config._furnitureToPackageItems = null;
        // The coloured recipe lookups rebuild themselves when this is empty.
        config._dyedRecipeToBase = null;

        // A piece that cannot be crafted without its DLC is not sold either.
        var crafted = written.Where(kind => kind.IsCrafted).Select(kind => (Kind: kind, Stock: PieceRows.IsOffered(kind, OwnsDlc) ? CurrentSettings.Of(kind).ShopStock : 0)).ToList();

        Step("shop lists", () => AddToShops(tables.Shops, crafted));
        ShopStock.Restock(crafted.Select(pair => (pair.Kind.Ids.Furniture, pair.Stock)).ToList());

        foreach (var (kind, stock) in crafted)
        {
            var wanted = CurrentSettings.Of(kind);
            var power = kind.IsLamp ? $", power use {wanted.PowerUse}" : "";
            var recipe = PieceRows.IsOffered(kind, OwnsDlc) ? $"recipe {kind.Ids.Recipe}" : $"no recipe and no shop stock without DLC {kind.Dlc}";

            _log($"{kind.Name} added: item {kind.Ids.Item}, furniture {kind.Ids.Furniture}, {recipe}, Production level {wanted.CraftLevel}, materials {MaterialText(PieceChoices.MaterialsOf(choices, kind))}, price {wanted.ShopPrice}, stock {stock}{power}");
        }
    }

    /// <summary>
    /// The storage grid to write: the setting, but never smaller than what the pieces of this kind hold now or held in
    /// the save being loaded, and never bigger than the wardrobe a save writes them as.
    /// </summary>
    private static (int Width, int Height) BagSize(GameCore.HotUpdate.Battle.Logic.AgentManager? agents, PieceKind kind, PieceSettings wanted)
    {
        var setting = (wanted.BagWidth, wanted.BagHeight);
        var held = HeldSizes.Of(kind.Ids.Furniture);
        (int Width, int Height) live = agents == null ? (0, 0) : GameHome.Needed(agents, kind);
        var needed = (Math.Max(held.Width, live.Width), Math.Max(held.Height, live.Height));

        return BagLimits.Size(setting, needed, kind.LargestBag);
    }

    private void LogSize(PieceKind kind, (int Width, int Height) bag)
    {
        var wanted = CurrentSettings.Of(kind);

        if (!kind.HasBag || (bag.Width == wanted.BagWidth && bag.Height == wanted.BagHeight)) return;

        if (_loggedSizes.Add($"{kind.Part} {bag.Width}x{bag.Height}"))
            _log($"the {kind.Name} holds things that need {bag.Width} x {bag.Height} slots, so its storage stays that size instead of {wanted.BagWidth} x {wanted.BagHeight} until you take them out");
    }

    /// <summary>
    /// Writes the guidance rows of the built-in pieces that can stand this run and takes away the others' rows, so the
    /// game sets down only a piece whose map point is there. A piece whose rows were not written gets no guidance row.
    /// </summary>
    public void WriteGuidance(ConfigManager config, IReadOnlyCollection<PieceKind> canStand)
    {
        var table = config._Config_GuidanceFurniture_Dict;

        if (table == null || table.Count == 0)
        {
            _log("the game has no guidance rows yet, so the built-in cabinets are not set down this time");

            return;
        }

        var view = new TableView<Config_GuidanceFurniture>(table, () => new Config_GuidanceFurniture());

        foreach (var kind in PieceRows.BuiltIns)
        {
            var id = kind.Ids.Furniture;

            if (!canStand.Contains(kind))
            {
                view.Remove(id, _ourGuidance);

                continue;
            }

            var plan = PieceRows.GuidancePlan(kind);
            var problems = PieceRows.Problems(new[] { plan }, (_, at) => view.SlotAt(at, _ourGuidance), _ => null);

            if (problems.Count > 0)
            {
                foreach (var reason in problems) _log($"the {kind.Name} is not set down: {reason}");

                continue;
            }

            foreach (var reason in view.Write(plan, _ourGuidance)) _log($"{kind.Name} guidance field not set: {reason}");
        }
    }

    /// <summary>Whether the guidance row of this built-in piece is in the table now.</summary>
    public bool HasGuidance(ConfigManager config, PieceKind kind)
    {
        var table = config._Config_GuidanceFurniture_Dict;

        return table != null && table.ContainsKey(kind.Ids.Furniture) && _ourGuidance.Contains(table[kind.Ids.Furniture].Pointer);
    }

    private static Dictionary<Table, ITableView> Views(Tables tables) => new()
    {
        [Table.Item] = new TableView<Config_Item>(tables.Items!, () => new Config_Item()),
        [Table.Furniture] = new TableView<Config_Furniture>(tables.Furniture!, () => new Config_Furniture()),
        [Table.Recipe] = new TableView<Config_ProductionList>(tables.Recipes!, () => new Config_ProductionList()),
        [Table.Action] = new TableView<Config_Action>(tables.Actions!, () => new Config_Action()),
        [Table.Effect] = new TableView<Config_Effect>(tables.Effects!, () => new Config_Effect()),
        [Table.Bag] = new TableView<Config_Bag>(tables.Bags!, () => new Config_Bag()),
    };

    /// <summary>A piece's own row ids, and those of its coloured packages when it has them.</summary>
    private static IEnumerable<RowIds> IdsOf(PieceKind kind) =>
        kind.HasDyedPackages ? Dyes.All.Select(dye => Dyes.Ids(kind, dye)).Prepend(kind.Ids) : new[] { kind.Ids };

    /// <summary>
    /// Writes a piece's coloured packages, one for each dye whose stock rows are there to copy. A dye that cannot
    /// be written is left out and the others still are: the plain piece works without them.
    /// </summary>
    private void WriteDyed(PieceKind kind, int[] materials, Dictionary<Table, ITableView> views, Il2CppDictionary.Dictionary<int, Config_ProductionList> recipes, GameText text)
    {
        var skipped = new List<string>();

        foreach (var dye in Dyes.All)
        {
            var rows = Dyes.Rows(kind, dye, materials);
            var problems = PieceRows.Problems(rows, (table, id) => views[table].SlotAt(id, _ours), list => RecipeUsing(recipes, list));

            if (problems.Count > 0)
            {
                skipped.Add($"{dye.Name.En} ({string.Join("; ", problems)})");

                continue;
            }

            WriteLines(text, Dyes.Lines(kind, dye));

            foreach (var row in rows)
            foreach (var reason in views[row.Table].Write(row, _ours))
                _log($"{dye.Name.En} {kind.Name} field not set: {reason}");
        }

        if (skipped.Count > 0) _log($"the {kind.Name} cannot be crafted in these colours: {string.Join(", ", skipped)}");
    }

    /// <summary>
    /// Puts the pieces' prefab names on the game's list of furniture that can be dyed, which it loads once a run starts,
    /// and makes the game rebuild its lookup from it. Returns whether it had to fix the lists, so the next pass checks
    /// them again.
    /// </summary>
    private bool KeepDyeable(ConfigManager config)
    {
        var names = config._dyeableResNames;

        if (names == null) return false;

        var stale = false;

        foreach (var kind in PieceRows.All)
            if (kind.CanDye && !names.Contains(kind.ResName)) stale |= names.Add(kind.ResName);

        // A lookup built before our rows were written lacks them too.
        var ids = config._dyeableFurnitureIds;
        var furniture = config._Config_Furniture_Dict;

        if (ids != null && furniture != null && config._dyeableSourceDict?.Pointer == furniture.Pointer)
            foreach (var kind in PieceRows.All)
                if (kind.CanDye && furniture.ContainsKey(kind.Ids.Furniture) && !ids.Contains(kind.Ids.Furniture)) stale = true;

        if (!stale) return false;

        // The game rebuilds its list of dyeable ids when this no longer points at the furniture table.
        config._dyeableSourceDict = null;
        _log("the pieces can be dyed like the game's furniture");

        return true;
    }

    /// <summary>Lists each crafted piece in the pre-disaster furniture shops, with its stock, or takes it off when its stock is 0.</summary>
    private void AddToShops(Il2CppDictionary.Dictionary<int, Config_ShopFurniture>? shops, IReadOnlyList<(PieceKind Kind, int Stock)> wanted)
    {
        if (shops == null || shops.Count == 0) return;

        foreach (var id in PieceRows.Shops)
        {
            if (!shops.ContainsKey(id))
            {
                _log($"shop {id} is missing, so it does not sell the pieces");

                continue;
            }

            var shop = shops[id];
            var here = wanted.Select(pair => (pair.Kind.Ids.Furniture, pair.Stock)).ToList();
            var ours = here.Select(pair => pair.Furniture).ToArray();

            if (Unlocks.Shop(ToArray(shop.ItemIdList), ToArray(shop.ItemCountList), ours, here) is { } lists)
            {
                shop.ItemIdList = RowFields.ToList(lists.Ids);
                shop.ItemCountList = RowFields.ToList(lists.Counts);
            }

            // A piece with no stock is not listed. An empty list here takes back what was reported before.
            var stocked = Unlocks.Stocked(here);

            Claims.AddedTo(Plugin.Guid, nameof(Config_ShopFurniture), id, nameof(Config_ShopFurniture.ItemIdList), stocked.Select(piece => piece.Id));
            Claims.AddedTo(Plugin.Guid, nameof(Config_ShopFurniture), id, nameof(Config_ShopFurniture.ItemCountList), stocked.Select(piece => piece.Count));
        }
    }

    private void Step(string what, Action step)
    {
        try
        {
            step();
        }
        catch (Exception ex)
        {
            _log($"the pieces' {what} could not be changed: {ex}");
        }
    }

    private int? RecipeUsing(Il2CppDictionary.Dictionary<int, Config_ProductionList> recipes, IReadOnlyList<int> materials) => RecipeUsing(recipes, materials, recipe => _ours.Contains(recipe.Pointer));

    /// <summary>The id of a recipe other than ours made of these materials in any order, or null.</summary>
    internal static int? RecipeUsing(Il2CppDictionary.Dictionary<int, Config_ProductionList> recipes, IReadOnlyList<int> materials, Func<Config_ProductionList, bool> isOurs)
    {
        var key = PieceRows.MaterialKey(materials);

        foreach (var pair in recipes)
        {
            var recipe = pair.Value;

            if (recipe == null || isOurs(recipe) || recipe.MaterialList == null || recipe.MaterialList.Count != materials.Count) continue;

            if (PieceRows.MaterialKey(ToArray(recipe.MaterialList)) == key) return pair.Key;
        }

        return null;
    }

    /// <summary>Writes each line into the English, Chinese and pack tables, and the one the game shows.</summary>
    private static void WriteLines(GameText text, IEnumerable<Text> lines)
    {
        foreach (var line in lines) text.Write(line.Key, line.Line);
    }

    private static string MaterialText(IEnumerable<int> materials) => string.Join(", ", materials.GroupBy(id => id).Select(group => $"{group.Key}:{group.Count()}"));

    /// <summary>The rows behind a set of ids. A built-in piece has only its furniture row.</summary>
    private static IEnumerable<(Table Table, int Id)> RowsOf(RowIds ids)
    {
        if (ids.Item > 0) yield return (Table.Item, ids.Item);

        yield return (Table.Furniture, ids.Furniture);

        if (ids.Recipe > 0) yield return (Table.Recipe, ids.Recipe);

        if (ids.Action > 0) yield return (Table.Action, ids.Action);

        if (ids.Effect > 0) yield return (Table.Effect, ids.Effect);
    }

    private static int[] ToArray(Il2CppInts? list)
    {
        if (list == null) return Array.Empty<int>();

        var values = new int[list.Count];

        for (var i = 0; i < values.Length; i++) values[i] = list[i];

        return values;
    }

    /// <summary>The tables the mod writes, read from the game once a check.</summary>
    private sealed class Tables
    {
        public Tables(ConfigManager config)
        {
            Items = config._Config_Item_Dict;
            Furniture = config._Config_Furniture_Dict;
            Recipes = config._Config_ProductionList_Dict;
            Actions = config._Config_Action_Dict;
            Effects = config._Config_Effect_Dict;
            Bags = config._Config_Bag_Dict;
            Shops = config._Config_ShopFurniture_Dict;
        }

        public Il2CppDictionary.Dictionary<int, Config_Item>? Items { get; }
        public Il2CppDictionary.Dictionary<int, Config_Furniture>? Furniture { get; }
        public Il2CppDictionary.Dictionary<int, Config_ProductionList>? Recipes { get; }
        public Il2CppDictionary.Dictionary<int, Config_Action>? Actions { get; }
        public Il2CppDictionary.Dictionary<int, Config_Effect>? Effects { get; }
        public Il2CppDictionary.Dictionary<int, Config_Bag>? Bags { get; }
        public Il2CppDictionary.Dictionary<int, Config_ShopFurniture>? Shops { get; }

        /// <summary>Whether all six row tables are loaded. The shops are optional: without them, that step is skipped.</summary>
        public bool HasRows => IsLoaded(Items) && IsLoaded(Furniture) && IsLoaded(Recipes) && IsLoaded(Actions) && IsLoaded(Effects) && IsLoaded(Bags);

        public void Pointers(IntPtr[] into, GameText text)
        {
            var (english, chinese, pack) = text.Pointers;

            into[0] = Pointer(Items);
            into[1] = Pointer(Furniture);
            into[2] = Pointer(Recipes);
            into[3] = Pointer(Actions);
            into[4] = Pointer(Effects);
            into[5] = Pointer(Shops);
            into[6] = english;
            into[7] = chinese;
            into[8] = pack;
            into[9] = Pointer(Bags);
        }

        private static bool IsLoaded<T>(Il2CppDictionary.Dictionary<int, T>? table) => table != null && table.Count > 0;

        private static IntPtr Pointer(Il2CppObjectBase? table) => table?.Pointer ?? IntPtr.Zero;
    }

    private interface ITableView
    {
        Slot SlotAt(int id, HashSet<IntPtr> ours);

        /// <summary>Carries the row at <paramref name="id"/> into <paramref name="next"/> when it was one of ours.</summary>
        void Keep(int id, HashSet<IntPtr> before, HashSet<IntPtr> next);

        /// <summary>Writes the row, over our own row at its id when there is one, and returns the fields that could not be set.</summary>
        List<string> Write(RowPlan plan, HashSet<IntPtr> ours);

        /// <summary>Takes our row at this id out of the table. A stock row there is left alone.</summary>
        void Remove(int id, HashSet<IntPtr> ours);
    }

    private sealed class TableView<T> : ITableView where T : Il2CppObjectBase
    {
        private readonly Il2CppDictionary.Dictionary<int, T> _table;
        private readonly Func<T> _make;

        public TableView(Il2CppDictionary.Dictionary<int, T> table, Func<T> make)
        {
            _table = table;
            _make = make;
        }

        public Slot SlotAt(int id, HashSet<IntPtr> ours)
        {
            if (!_table.ContainsKey(id)) return Slot.Empty;

            return ours.Contains(_table[id].Pointer) ? Slot.Ours : Slot.Stock;
        }

        public void Keep(int id, HashSet<IntPtr> before, HashSet<IntPtr> next)
        {
            if (_table.ContainsKey(id) && _table[id] is { } row && before.Contains(row.Pointer)) next.Add(row.Pointer);
        }

        public List<string> Write(RowPlan plan, HashSet<IntPtr> ours)
        {
            // Writing over our own row keeps every reference the game already holds to it up to date.
            var row = SlotAt(plan.Id, ours) == Slot.Ours ? _table[plan.Id] : _make();

            RowFields.CopyAll(_table[plan.CopyFrom], row);

            var refused = plan.Fields.Select(field => RowFields.Set(row, field.Name, field.Value)).OfType<string>().ToList();

            _table[plan.Id] = row;
            ours.Add(row.Pointer);
            Claims.AddedRows(Plugin.Guid, typeof(T).Name, new[] { plan.Id });

            return refused;
        }

        /// <summary>Takes our row at this id out of the table. A stock row there is left alone.</summary>
        public void Remove(int id, HashSet<IntPtr> ours)
        {
            if (SlotAt(id, ours) != Slot.Ours) return;

            ours.Remove(_table[id].Pointer);
            _table.Remove(id);
        }
    }
}
