using ExiledToolkit.Kit;
using HomeDecor.Core;
using Xunit;

namespace HomeDecor.Tests;

public class TranslationTests
{
    [Fact]
    public void Every_line_is_translated_in_every_language_the_mod_comes_in()
    {
        var problems = TranslationCheck.Problems(typeof(TranslationTests).Assembly, "HomeDecor", typeof(Texts));

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // The check above covers the piece names. A setting's description is read from these files too, so every setting
    // of every piece needs a line in each of the four languages, and a lamp its power setting as well.
    [Fact]
    public void EverySettingOfEveryPieceIsTranslated()
    {
        var files = TranslationFile.In(typeof(TranslationTests).Assembly, "HomeDecor", TranslationSource.Mod);

        Assert.Equal(new[] { "es-ES", "fr-FR", "ja-JP", "ko-KR", "ru-RU" }, files.Select(file => file.Language).OrderBy(language => language, StringComparer.Ordinal));

        foreach (var file in files)
        foreach (var key in new[] { "Home.BuiltInCabinets", "Home.MaterialsReturned", "Interface.IconSize", "Uninstall.UninstallPrep" })
            Assert.True(file.Entries.SingleOrDefault(entry => entry.Key == "HomeDecor.config." + key) is { Text.Length: > 0 }, $"{file.Language}: no line for {key}");

        foreach (var file in files)
        foreach (var kind in PieceRows.Crafted)
        {
            var keys = new List<string> { "Materials", "ShopPrice", "ShopStock" };

            if (kind.IsLamp) keys.Add("PowerUse");

            if (kind.HasBag) keys.AddRange(new[] { "StorageWidth", "StorageHeight" });

            foreach (var key in keys)
            {
                var entry = file.Entries.SingleOrDefault(entry => entry.Key == $"HomeDecor.config.{kind.Section}.{key}");

                Assert.True(entry is { En.Length: > 0, Zh.Length: > 0, Text.Length: > 0 }, $"{file.Language}: no line for {kind.Section}.{key}");
            }
        }
    }
}
