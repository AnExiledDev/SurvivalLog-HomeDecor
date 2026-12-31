using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HomeDecor.Core;
using UnityEngine;

namespace HomeDecor.Adapters;

/// <summary>
/// Puts the decorations' pictures where the game's web UI looks for them, next to the game's furniture icons. A picture
/// is written only when the file there is missing or differs, so an update of the mod brings its new pictures.
/// </summary>
internal static class PieceIcons
{
    private static volatile string? _message;

    /// <summary>Call on the main thread, since Unity gives the folder's path only there. The files are written in the background.</summary>
    public static void Place()
    {
        var folder = Path.Combine(Application.streamingAssetsPath, "WebUI", PieceRows.WebIconFolder);

        Task.Run(() => _message = Write(folder));
    }

    /// <summary>Call on the main thread: logs what the background writer did, once it is done.</summary>
    public static void Report(Action<string> log)
    {
        if (_message is not { } message) return;

        _message = null;
        log(message);
    }

    private static string Write(string folder)
    {
        var written = 0;

        try
        {
            Directory.CreateDirectory(folder);

            foreach (var kind in PieceRows.Decorations)
                if (Write(folder, kind.Model + ".webp")) written++;

            return $"the decorations' {PieceRows.Decorations.Count} pictures are in place, {written} of them new";
        }
        catch (Exception ex)
        {
            return $"the decorations' pictures could not all be written, so some show without one: {ex.Message}";
        }
    }

    private static bool Write(string folder, string name)
    {
        using var stream = typeof(PieceIcons).Assembly.GetManifestResourceStream("HomeDecor.icons." + name) ?? throw new FileNotFoundException("the mod has no picture " + name);
        using var memory = new MemoryStream();

        stream.CopyTo(memory);

        var bytes = memory.ToArray();
        var file = Path.Combine(folder, name);

        if (File.Exists(file) && File.ReadAllBytes(file).SequenceEqual(bytes)) return false;

        File.WriteAllBytes(file, bytes);

        return true;
    }
}
