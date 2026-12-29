using System;
using System.Collections.Generic;
using System.Linq;
using GameCore.HotUpdate.Battle;
using GameCore.HotUpdate.Battle.Show;
using GameCore.Scripts;
using ExiledToolkit.Game;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.AI;
using HomeDecor.Core;
using Object = UnityEngine.Object;

namespace HomeDecor.Adapters;

/// <summary>
/// Gives each piece its model. Its furniture row names a prefab the game does not have. When the game asks for it, it
/// gets a copy of the stock wardrobe's prefab with the wardrobe's meshes taken off and the hanging cabinet's meshes put
/// on. So every part the game looks for on a storage piece is there: the collider, the bar over the piece, the dye
/// palette. The cabinet's meshes and materials are shared with the stock ones, never changed. Only the dyed copies of
/// its materials are new: their grey pictures are made from the stock picture while the game runs. If a model cannot
/// be built, the game gets the stock cabinet prefab, so the piece still works.
/// </summary>
internal static class PieceModel
{
    private const string Folder = "Assets/RuntimeAssets/Prefabs/Furniture/";
    private const string ModelName = "HomeDecorModel";
    private const string OurPrefix = "HomeDecor_";

    /// <summary>How far the bar over the piece floats above its top, in meters.</summary>
    private const float HeadBarAboveTop = 0.15f;

    /// <summary>The largest grey picture made, a side. A bigger stock picture is scaled down to this.</summary>
    private const int LargestPicture = 1024;

    private static readonly string[] BaseMaps = { "_BaseMap", "_MainTex" };

    private static readonly Look[] Looks = PieceRows.Models.Select(model => new Look(model.ResName, model.Model, model.PivotLift)).ToArray();

    private static Action<string> _log = _ => { };
    private static GameObject? _holder;

    /// <param name="log">For the model's own lines. A hook that cannot be placed is logged by <paramref name="hooks"/>.</param>
    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string ifMissed = "a piece may look like a stock wardrobe";

        _log = log;

        foreach (var look in Looks) look.Build = ModelBuilds.Add("Home Decor", look.ResName, () => Template(look));

        hooks.Patch(typeof(PieceModel), typeof(BattleResource), "LoadOfficialPrefab", new[] { typeof(string) }, prefix: nameof(GiveOurModel), consequence: ifMissed);
        hooks.Patch(typeof(PieceModel), typeof(PreLoaderDataExtension), "AddChild", prefix: nameof(SkipPreloadingOurModel), consequence: ifMissed);
    }

    /// <summary>The model whose prefab is at <paramref name="path"/>, or null.</summary>
    private static Look? LookAt(string? path)
    {
        for (var i = 0; i < Looks.Length; i++)
            if (Looks[i].Path == path) return Looks[i];

        return null;
    }

    private static bool GiveOurModel(string __0, ref GameObject __result)
    {
        if (LookAt(__0) is not { } look) return true;

        __result = look.Build?.Get() ?? BattleResource.LoadPrefabWithFallback(look.ScenerySource);

        return false;
    }

    /// <summary>The game preloads every furniture prefab a level uses from its asset bundles, and ours are in none.</summary>
    private static bool SkipPreloadingOurModel(string __1) => LookAt(__1) == null;

    private static GameObject? Template(Look look)
    {
        if (look.Template != null && !look.Template.WasCollected) return look.Template;

        var wardrobe = BattleResource.LoadPrefabWithFallback(Folder + PieceRows.Wardrobe.Prefab);
        var cabinet = BattleResource.LoadPrefabWithFallback(look.ScenerySource);

        if (wardrobe == null || cabinet == null)
        {
            _log($"the prefab {(wardrobe == null ? PieceRows.Wardrobe.Prefab : look.Model)} is missing, so {look.ResName} has no model");

            return null;
        }

        if (_holder == null || _holder.WasCollected)
        {
            _holder = new GameObject("HomeDecor models");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
        }

        var copy = Object.Instantiate(wardrobe, _holder.transform);

        copy.name = look.ResName;
        Build(copy, cabinet, look);
        look.Template = copy;

        return copy;
    }

    private static void Build(GameObject copy, GameObject cabinet, Look look)
    {
        var root = copy.transform;
        var layer = copy.GetComponentsInChildren<MeshRenderer>(true).Select(renderer => renderer.gameObject.layer).DefaultIfEmpty(copy.layer).First();

        // Only the wardrobe's meshes go. Everything else on the prefab stays, so the game finds what it looks for.
        foreach (var renderer in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(renderer);

        foreach (var renderer in copy.GetComponentsInChildren<MeshRenderer>(true)) Object.DestroyImmediate(renderer);

        foreach (var filter in copy.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(filter);

        var ours = new GameObject(ModelName);
        var scale = root.lossyScale;

        ours.layer = layer;
        ours.transform.SetParent(root, false);
        ours.transform.localRotation = Quaternion.identity;
        ours.transform.localScale = new UnityEngine.Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        // The stock cabinet hangs from its pivot. One with its pivot at the bottom is moved down, so its middle is on the spot.
        ours.transform.localPosition = new UnityEngine.Vector3(0f, Placement.MeshOffset(look.PivotLift) / scale.y, 0f);

        var made = CopyMeshes(cabinet.transform, ours.transform, layer);

        if (made.Count == 0) throw new InvalidOperationException(look.Model + " has no meshes to copy");

        var (worldMin, worldMax) = WorldBounds(made);

        foreach (var collider in copy.GetComponentsInChildren<BoxCollider>(true)) (collider.center, collider.size) = Fit(collider.transform, worldMin, worldMax);

        // A hanging cabinet must not stop people walking under it, and the wardrobe's box would sit on the floor below it.
        foreach (var obstacle in copy.GetComponentsInChildren<NavMeshObstacle>(true))
            if (!Placement.KeepsObstacle(Surface.Wall)) Object.DestroyImmediate(obstacle);

        if (root.Find("HeadBar") is { } bar && bar != null) bar.position = new UnityEngine.Vector3(bar.position.x, worldMax.y + HeadBarAboveTop, bar.position.z);

        if (root.Find("CenterPoint") is { } middle && middle != null) middle.position = (worldMin + worldMax) / 2f;

        var animator = copy.GetComponent<ModelAnimator>();

        if (animator != null)
        {
            var list = new Il2CppSystem.Collections.Generic.List<MeshRenderer>();

            foreach (var renderer in made) list.Add(renderer);

            animator.Renderers = list;
            animator.Skinneds = new Il2CppSystem.Collections.Generic.List<SkinnedMeshRenderer>();
        }
        else
        {
            _log($"the wardrobe prefab has no model animator, so {look.ResName} may not light up when picked");
        }

        SetDyes(copy, look, made);

        _log($"{look.ResName} model built from {look.Model}: {made.Count} meshes, {worldMax.x - worldMin.x:0.00} x {worldMax.y - worldMin.y:0.00} x {worldMax.z - worldMin.z:0.00} m");
    }

    /// <summary>
    /// Hangs a mesh on <paramref name="into"/> for each mesh of the stock cabinet, where it sits in the cabinet. The
    /// meshes and materials are the stock ones, shared.
    /// </summary>
    private static List<MeshRenderer> CopyMeshes(Transform cabinet, Transform into, int layer)
    {
        var made = new List<MeshRenderer>();
        var inverse = Quaternion.Inverse(cabinet.rotation);
        var cabinetScale = cabinet.lossyScale;

        foreach (var source in cabinet.GetComponentsInChildren<MeshRenderer>(true))
        {
            var filter = source.GetComponent<MeshFilter>();

            if (filter == null || filter.sharedMesh == null) continue;

            var at = source.transform;
            // Never the stock name: a part with it, at the spot, would look like the scenery cabinet and get hidden.
            var part = new GameObject(OurPrefix + at.name);

            part.layer = layer;
            part.transform.SetParent(into, false);
            part.transform.localPosition = cabinet.InverseTransformPoint(at.position);
            part.transform.localRotation = inverse * at.rotation;
            part.transform.localScale = Divide(at.lossyScale, cabinetScale);
            part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;

            var renderer = part.AddComponent<MeshRenderer>();

            renderer.sharedMaterials = source.sharedMaterials;
            made.Add(renderer);
        }

        return made;
    }

    /// <summary>The world box around every mesh, from the meshes' own bounds, which can be read even when the mesh cannot.</summary>
    private static (UnityEngine.Vector3 Min, UnityEngine.Vector3 Max) WorldBounds(IEnumerable<MeshRenderer> renderers)
    {
        var min = new UnityEngine.Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var max = new UnityEngine.Vector3(float.MinValue, float.MinValue, float.MinValue);

        foreach (var renderer in renderers)
        {
            var bounds = renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
            var at = renderer.transform;

            for (var i = 0; i < 8; i++)
            {
                var corner = new UnityEngine.Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x, (i & 2) == 0 ? bounds.min.y : bounds.max.y, (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                var point = at.TransformPoint(corner);

                min = UnityEngine.Vector3.Min(min, point);
                max = UnityEngine.Vector3.Max(max, point);
            }
        }

        return (min, max);
    }

    /// <summary>The middle and size of a box between two world corners, as <paramref name="at"/> measures them.</summary>
    private static (UnityEngine.Vector3 Center, UnityEngine.Vector3 Size) Fit(Transform at, UnityEngine.Vector3 worldMin, UnityEngine.Vector3 worldMax)
    {
        var min = new UnityEngine.Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var max = new UnityEngine.Vector3(float.MinValue, float.MinValue, float.MinValue);

        for (var i = 0; i < 8; i++)
        {
            var corner = new UnityEngine.Vector3((i & 1) == 0 ? worldMin.x : worldMax.x, (i & 2) == 0 ? worldMin.y : worldMax.y, (i & 4) == 0 ? worldMin.z : worldMax.z);
            var point = at.InverseTransformPoint(corner);

            min = UnityEngine.Vector3.Min(min, point);
            max = UnityEngine.Vector3.Max(max, point);
        }

        return ((min + max) / 2f, max - min);
    }

    /// <summary>
    /// Fills the wardrobe's dye palette with the cabinet's materials. Each stock material gets a copy with a name of our
    /// own as its base, and eight copies on the game's dye shader (SL/LitDye, taken from the wardrobe's dyed materials)
    /// with a grey picture and the wardrobe's dye colours. The whole cabinet takes the dye. A material whose picture
    /// cannot be made grey keeps its look and is left out.
    /// </summary>
    private static void SetDyes(GameObject copy, Look look, List<MeshRenderer> made)
    {
        var palette = copy.GetComponent<FurnitureDyePalette>();
        var stock = palette?.Entries != null && palette.Entries.Length > 0 ? palette.Entries[0]?.Variants : null;
        var shader = stock != null && stock.Length > 0 ? stock[0]?.shader : null;

        if (palette == null || stock == null || shader == null)
        {
            _log($"the wardrobe prefab has no dyed materials, so {look.ResName} cannot be dyed");

            return;
        }

        var colours = DyeColours(stock);
        var entries = new List<FurnitureDyePalette.DyeEntry>();
        var targets = new List<Renderer>();
        var bases = new Dictionary<IntPtr, Material?>();

        foreach (var renderer in made)
        {
            var materials = renderer.sharedMaterials;
            var isDyed = false;

            for (var i = 0; i < materials.Length; i++)
            {
                var material = materials[i];

                if (material == null) continue;

                if (!bases.TryGetValue(material.Pointer, out var painted))
                {
                    painted = DyeEntry(material, shader, colours, entries);
                    bases[material.Pointer] = painted;
                }

                if (painted == null) continue;

                materials[i] = painted;
                isDyed = true;
            }

            renderer.sharedMaterials = materials;

            if (isDyed) targets.Add(renderer);
        }

        if (entries.Count == 0)
        {
            _log($"no material of {look.Model} could be made grey, so {look.ResName} cannot be dyed");
            palette.Entries = new Il2CppReferenceArray<FurnitureDyePalette.DyeEntry>(0);
            palette.Targets = new Il2CppReferenceArray<Renderer>(0);

            return;
        }

        palette.Entries = new Il2CppReferenceArray<FurnitureDyePalette.DyeEntry>(entries.ToArray());
        palette.Targets = new Il2CppReferenceArray<Renderer>(targets.ToArray());

        _log($"{look.ResName} dyes: {colours.Count} colours on {shader.name}, {entries.Count} materials");
    }

    /// <summary>The wardrobe's eight dye colours, or the ones the game used when the mod was made if one is missing.</summary>
    private static List<Color> DyeColours(Il2CppReferenceArray<Material> stock)
    {
        var colours = new List<Color>();

        for (var i = 0; i < stock.Length; i++)
        {
            if (stock[i] == null || !stock[i].HasProperty("_DyeColor")) return Paint.GameDyes.Select(dye => new Color(dye.R, dye.G, dye.B, 1f)).ToList();

            colours.Add(stock[i].GetColor("_DyeColor"));
        }

        return colours;
    }

    /// <summary>
    /// Adds a palette entry for one stock material and returns the base material the piece wears, or null when no grey
    /// picture could be made from it.
    /// </summary>
    private static Material? DyeEntry(Material stock, Shader shader, IReadOnlyList<Color> colours, List<FurnitureDyePalette.DyeEntry> entries)
    {
        var picture = BaseMap(stock);

        if (picture == null) return null;

        var grey = Grey(picture, stock.name);

        if (grey == null) return null;

        var painted = new Material(stock) { name = OurPrefix + stock.name };
        var dyed = new Material(stock) { name = OurPrefix + stock.name + "_Grey", shader = shader };

        foreach (var map in BaseMaps)
            if (dyed.HasProperty(map)) dyed.SetTexture(map, grey);

        dyed.SetTexture("_DyeMask", Texture2D.whiteTexture);

        var variants = new Il2CppReferenceArray<Material>(colours.Count);

        for (var slot = 0; slot < colours.Count; slot++)
        {
            var variant = new Material(dyed) { name = $"{dyed.name}_Dye{slot + 1:00}" };

            variant.SetColor("_DyeColor", colours[slot]);
            variants[slot] = variant;
        }

        Object.DestroyImmediate(dyed);
        entries.Add(new FurnitureDyePalette.DyeEntry { BaseMaterial = painted, Variants = variants });

        return painted;
    }

    private static Texture? BaseMap(Material material)
    {
        foreach (var map in BaseMaps)
            if (material.HasProperty(map) && material.GetTexture(map) is { } texture && texture != null) return texture;

        _log($"the material {material.name} has no picture, so it is not dyed");

        return null;
    }

    /// <summary>
    /// The grey copy of a stock picture. A stock picture is usually locked for reading from code, so it is drawn onto a
    /// render texture first and read back from there.
    /// </summary>
    private static Texture2D? Grey(Texture source, string name)
    {
        var width = Math.Min(source.width, LargestPicture);
        var height = Math.Min(source.height, LargestPicture);
        var isReadable = source.isReadable;
        var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var before = RenderTexture.active;
        var read = new Texture2D(width, height, TextureFormat.RGBA32, false);

        try
        {
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            read.Apply(false, false);
        }
        finally
        {
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
        }

        var pixels = read.GetPixels32();
        var rgba = new byte[width * height * 4];

        for (var p = 0; p < pixels.Length; p++)
        {
            var pixel = pixels[p];

            rgba[p * 4] = pixel.r;
            rgba[p * 4 + 1] = pixel.g;
            rgba[p * 4 + 2] = pixel.b;
            rgba[p * 4 + 3] = pixel.a;
        }

        Object.DestroyImmediate(read);

        var picture = new Picture(width, height, rgba);
        var greyPicture = Paint.DyeBase(picture, Paint.FullMask(width, height));
        var grey = new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            name = OurPrefix + name + "_Grey",
            wrapMode = source.wrapMode,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4,
        };
        var colours = new Il2CppStructArray<Color32>(width * height);

        for (var p = 0; p < colours.Length; p++)
            colours[p] = new Color32(greyPicture.Rgba[p * 4], greyPicture.Rgba[p * 4 + 1], greyPicture.Rgba[p * 4 + 2], greyPicture.Rgba[p * 4 + 3]);

        grey.SetPixels32(colours);
        grey.Apply(true, true);

        _log($"made a grey picture of {name}: {source.width} x {source.height}, readable {isReadable}, made at {width} x {height}");

        return grey;
    }

    private static UnityEngine.Vector3 Divide(UnityEngine.Vector3 v, UnityEngine.Vector3 by) => new(v.x / by.x, v.y / by.y, v.z / by.z);

    /// <summary>One model: where the game asks for it, the stock cabinet it shows, and the copy once built.</summary>
    private sealed class Look
    {
        public Look(string resName, string model, float pivotLift)
        {
            ResName = resName;
            Model = model;
            PivotLift = pivotLift;
            Path = Folder + resName;
            ScenerySource = Folder + model;
        }

        public string ResName { get; }

        public string Model { get; }

        public float PivotLift { get; }

        public string Path { get; }

        public string ScenerySource { get; }

        public GameObject? Template { get; set; }

        public ModelBuild? Build { get; set; }
    }
}
