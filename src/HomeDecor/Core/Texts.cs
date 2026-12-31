using System.Collections.Generic;
using ExiledToolkit.Kit;
using ExiledToolkit.Web;

namespace HomeDecor.Core;

/// <summary>Every line the mod shows a player, in English and Chinese.</summary>
public static partial class Texts
{
    /// <summary>A piece's package. {0} is the piece's name.</summary>
    public static readonly Phrase Package = new("{0} Package", "{0}包裹");

    /// <summary>A coloured package. {0} is the dye's colour, {1} the piece's name.</summary>
    public static readonly Phrase DyedPackage = new("{0} {1} Package", "{0}{1}包裹");

    // The unpack lines of every package, plain or coloured. {0} is the package's name.
    public static readonly Phrase Unpack = new("Unpack {0}", "拆封 {0}");
    public static readonly Phrase Unpacking = new("Unpacking {0}...", "拆封 {0}中…");

    public static class WideWallCabinet
    {
        public static readonly Phrase Name = new("Wide Wall Cabinet", "宽吊柜");

        public static readonly Phrase Description = new(
            "A wide kitchen cabinet that hangs on the wall, with a range hood in the middle. There is lots of room inside.",
            "挂在墙上的宽橱柜，中间带抽油烟机，里面空间很大。");
    }

    public static class SmallWallCabinet
    {
        public static readonly Phrase Name = new("Small Wall Cabinet", "小吊柜");

        public static readonly Phrase Description = new(
            "A small bathroom cabinet that hangs on the wall, with open shelves. There is room inside for a few things.",
            "挂在墙上的小浴室柜，带开放式搁板，里面能放一些东西。");
    }

    public static class WallLight
    {
        public static readonly Phrase Name = new("Wall Light", "壁灯");

        public static readonly Phrase Description = new(
            "A small lamp that hangs on the wall. It lights up the room while the home has power.",
            "挂在墙上的小灯。家里有电时，它会照亮房间。");
    }

    public static class CeilingLamp
    {
        public static readonly Phrase Name = new("Ceiling Lamp", "吊灯");

        public static readonly Phrase Description = new(
            "A lamp that hangs from the ceiling. It lights up the room while the home has power.",
            "挂在天花板上的灯。家里有电时，它会照亮房间。");
    }

    public static class Rug
    {
        public static readonly Phrase Name = new("Rug", "地毯");

        public static readonly Phrase Description = new(
            "A soft rug for the floor. People walk right over it.",
            "铺在地上的软地毯，人可以直接从上面走过。");
    }

    public static class FramedPicture
    {
        public static readonly Phrase Name = new("Framed Picture", "装饰画");

        public static readonly Phrase Description = new(
            "A picture in a frame, to hang on the wall.",
            "装在相框里的画，可以挂在墙上。");
    }

    public static class StringLights
    {
        public static readonly Phrase Name = new("String Lights", "串灯");

        public static readonly Phrase Description = new(
            "A string of small glowing bulbs, from the Christmas DLC. Nice on a wall.",
            "一串会发光的小灯泡，来自圣诞 DLC。挂在墙上很好看。");
    }

    /// <summary>The cabinets that hang in the homes from the start.</summary>
    public static class BuiltIn
    {
        public static readonly Phrase Description = new(
            "This cabinet came with the house. You can move it, take it down, dye it and keep things in it.",
            "房子里原有的吊柜。可以移动、拆下、染色，也能在里面放东西。");
    }

    /// <summary>The game's eight dye colours, as its coloured packages name them.</summary>
    public static class DyeColours
    {
        public static readonly Phrase SageGreen = new("Sage Green", "鼠尾草绿");
        public static readonly Phrase Terracotta = new("Terracotta", "陶土橙");
        public static readonly Phrase CreamYellow = new("Cream Yellow", "奶油黄");
        public static readonly Phrase DuskBlue = new("Dusk Blue", "暮蓝");
        public static readonly Phrase CherryBlossom = new("Cherry Blossom", "樱花粉");
        public static readonly Phrase OatWhite = new("Oat White", "燕麦白");
        public static readonly Phrase MistPurple = new("Mist Purple", "雾紫");
        public static readonly Phrase OchreRed = new("Ochre Red", "赭红");
    }

    /// <summary>What every decoration says about itself.</summary>
    public static readonly Phrase JustForLooks = new("Just for looks. It holds nothing and does nothing.", "只是装饰，不能放东西，也没有别的作用。");

    /// <summary>The same, for one the cat can sit on.</summary>
    public static readonly Phrase ForCats = new("Your cat can sit on it. Apart from that, it is just for looks.", "猫可以坐在上面，除此之外只是装饰。");

    /// <summary>Why a list of item id:count pairs cannot be read. Each fills a slot in a line below.</summary>
    public static class ListProblems
    {
        public static readonly Phrase Empty = new("it lists no materials", "清单里没有材料");

        /// <summary>{0} is the pair as written.</summary>
        public static readonly Phrase NotAPair = new("'{0}' is not written as item id:count", "「{0}」没有写成「物品编号:数量」");

        /// <summary>{0} is the pair as written, {1} the most of one material.</summary>
        public static readonly Phrase OutOfRange = new("'{0}' needs an item id above 0 and a count from 1 to {1}", "「{0}」的物品编号要大于 0，数量要在 1 到 {1} 之间");

        /// <summary>{0} is the item id, {1} how many the list has in all, {2} the most of one material.</summary>
        public static readonly Phrase TooManyOfOne = new("item {0} is listed {1} times, more than {2}", "物品 {0} 一共列了 {1} 个，超过了 {2} 个");

        /// <summary>{0} is how many different materials the list has, {1} the most a piece can take.</summary>
        public static readonly Phrase TooManyKinds = new("it lists {0} different materials, more than the {1} a piece can take", "清单里有 {0} 种材料，一件家具最多用 {1} 种");
    }

    /// <summary>Mod Manager's notes on a piece's Materials setting when the piece can't use the list.</summary>
    public static class MaterialsNotes
    {
        public static readonly Phrase Empty = new("The list is empty, so this piece keeps its default materials.", "材料清单是空的，这件家具会改用默认材料。");

        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so this piece keeps its default materials.", "这份清单无法读取（{0}），这件家具会改用默认材料。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so this piece keeps its default materials.", "游戏里没有物品 {0}，这件家具会改用默认材料。");
    }

    /// <summary>The decoration screen's lines that the plugin fills in itself.</summary>
    public static class Screen
    {
        /// <summary>A piece as it comes, with no dye.</summary>
        public static readonly Phrase PlainLook = new("Default", "默认");

        /// <summary>{0} is the piece's name.</summary>
        public static readonly Phrase OutOfMaterials = new("Not enough materials for another {0}", "材料不够再放一件{0}");

        public static readonly Phrase NotEnough = new("Not enough materials", "材料不足");

        /// <summary>{0} is the piece's name.</summary>
        public static readonly Phrase EmptyFirst = new("Take everything out of the {0} first", "请先把{0}里的东西都拿出来");

        /// <summary>{0} is the piece's name.</summary>
        public static readonly Phrase CannotPlace = new("The {0} can't be placed here", "{0}不能放在这里");
    }

    /// <summary>The decoration screen's own labels, by the name page.js asks for them with.</summary>
    public static readonly IReadOnlyList<(string Name, Phrase Phrase)> Page = new (string, Phrase)[]
    {
        ("open", new("Decorate", "装饰")),
        ("title", new("Decorations", "装饰")),
        ("close", new("Close", "关闭")),
        ("search", new("Search", "搜索")),
        ("canMake", new("Can make now", "现在能做")),
        ("size", new("Size", "大小")),
        ("nothing", new("Nothing here", "这里没有东西")),
        ("place", new("Place", "摆放")),
        ("short", Screen.NotEnough),
        ("placeHint", new("Click to place the {0}. Right click or press Esc to stop.", "点击放置{0}。点右键或按 Esc 停止。")),
        ("backHint", new("Click a decoration in your home to take it back.", "点击家里的装饰可以收回。")),
        ("power", new("Uses power", "耗电")),
        ("tabAll", new("All", "全部")),
        ("tabStorage", new("Storage", "储物")),
        ("tabLights", new("Lights", "灯具")),
        ("tabWall", new("Wall", "墙面")),
        ("tabFloor", new("Floor", "地面")),
        ("tabChristmas", new("Christmas", "圣诞")),
        ("tabNewYear", new("New Year", "新年")),
        ("onWall", new("Goes on a wall", "挂在墙上")),
        ("onFloor", new("Goes on the floor", "放在地上")),
        ("onCeiling", new("Goes on the ceiling", "挂在天花板上")),
        ("onWallAndCeiling", new("Goes on a wall or ceiling", "挂在墙上或天花板上")),
        ("tabFurniture", new("Furniture", "家具")),
        ("tabPlants", new("Plants", "植物")),
        ("tabFood", new("Food", "食物")),
        ("tabShelf", new("Shelf items", "小摆件")),
        ("tabBooks", new("Books and paper", "书和纸张")),
        ("tabTools", new("Tools", "工具")),
        ("tabFences", new("Fences", "围栏")),
        ("tabStreet", new("Street", "街道")),
        ("onTop", new("Goes on the floor. Floor Plan 0.9.0 or newer also lets it stand on tables and shelves", "放在地上。装了 Floor Plan 0.9.0 或更新版本，还能放在桌子和架子上")),
    };

    /// <summary>The page's lines that change with a count.</summary>
    public static readonly IReadOnlyList<(string Name, Counted Counted)> PageCounts = new (string, Counted)[]
    {
        ("looks", new(new("{0} look", "{0} 种外观"), new("{0} looks", "{0} 种外观"))),
    };

    public static readonly PageWords Words = new("window.__homedecorWords", Page, PageCounts);
}
