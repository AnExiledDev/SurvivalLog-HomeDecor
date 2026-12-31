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
/// gets a copy of a stock prefab, the base, with the base's meshes taken off and the piece's stock meshes put on. So
/// every part the game looks for is there. For a cabinet the base is the wardrobe: the collider, the bar over the
/// piece, the dye palette. For a lamp it is a stock wall light, with its light and the switch that turns it on and
/// off. The meshes and materials are shared with the stock ones, never changed. Only the dyed copies of a cabinet's
/// materials are new: their grey pictures are made from the stock picture while the game runs. If a model cannot be
/// built, the game gets the stock prefab the piece shows, so the piece still works.
/// </summary>
internal static class PieceModel
{
    private const string Folder = "Assets/RuntimeAssets/Prefabs/Furniture/";
    private const string ModelName = "HomeDecorModel";
    private const string OurPrefix = "HomeDecor_";
    private const string CatPoint = "PetPoint";

    /// <summary>How far the bar over the piece floats above its top, in meters.</summary>
    private const float HeadBarAboveTop = 0.15f;

    /// <summary>The largest grey picture made, a side. A bigger stock picture is scaled down to this.</summary>
    private const int LargestPicture = 1024;

    private static readonly string[] BaseMaps = { "_BaseMap", "_MainTex" };

    /// <summary>
    /// The thinnest a collider gets, in meters. A rug is flat, and a box with no height is hard to pick with the
    /// mouse.
    /// </summary>
    private const float ThinnestCollider = 0.05f;

    /// <summary>How a ceiling lamp lights the room: a bulb just under the lamp that shines all around.</summary>
    private const float CeilingBulbBelow = 0.05f;
    private const float CeilingBulbRange = 7f;
    private const float CeilingBulbIntensity = 2f;

    private static readonly Look[] Looks = PieceRows.Models.Select(model => new Look(model)).ToArray();

    private static readonly Dictionary<string, Look> ByPath = Looks.ToDictionary(look => look.Path);

    private static Action<string> _log = _ => { };
    private static GameObject? _holder;

    /// <param name="log">For the model's own lines. A hook that cannot be placed is logged by <paramref name="hooks"/>.</param>
    public static void Apply(PatchKit hooks, Action<string> log)
    {
        const string ifMissed = "a piece may look like the stock piece it is built on";

        _log = log;

        // The decorations are built when one is first needed. Building hundreds of them on every load would be slow.
        foreach (var look in Looks.Where(look => !look.Data.IsCentred)) look.Build = ModelBuilds.Add("Home Decor", look.ResName, () => Template(look));

        hooks.Patch(typeof(PieceModel), typeof(BattleResource), "LoadOfficialPrefab", new[] { typeof(string) }, prefix: nameof(GiveOurModel), consequence: ifMissed);
        hooks.Patch(typeof(PieceModel), typeof(PreLoaderDataExtension), "AddChild", prefix: nameof(SkipPreloadingOurModel), consequence: ifMissed);
    }

    /// <summary>The model whose prefab is at <paramref name="path"/>, or null.</summary>
    private static Look? LookAt(string? path)
    {
        return path != null && ByPath.TryGetValue(path, out var look) ? look : null;
    }

    private static bool GiveOurModel(string __0, ref GameObject __result)
    {
        if (LookAt(__0) is not { } look) return true;

        __result = (look.Data.IsCentred ? BuildNow(look) : look.Build?.Get()) ?? StockPrefab(look);

        return false;
    }

    /// <summary>The stock prefab a piece shows, or its fallback when that one is missing.</summary>
    private static GameObject StockPrefab(Look look) =>
        look.Data.FallbackModel is { } fallback
            ? BattleResource.LoadPrefabWithFallback(look.ScenerySource) ?? BattleResource.LoadPrefabWithFallback(Folder + fallback)
            : BattleResource.LoadPrefabWithFallback(look.ScenerySource);

    /// <summary>The game preloads every furniture prefab a level uses from its asset bundles, and ours are in none.</summary>
    private static bool SkipPreloadingOurModel(string __1) => LookAt(__1) == null;

    private static GameObject? Template(Look look)
    {
        if (look.Template != null && !look.Template.WasCollected) return look.Template;

        var basePrefab = BattleResource.LoadPrefabWithFallback(Folder + look.Data.ModelBase);
        var (shown, meshName) = Shown(look);

        if (basePrefab == null || shown == null)
        {
            _log($"the prefab {(basePrefab == null ? look.Data.ModelBase : look.Data.Model)} is missing, so {look.ResName} has no model");

            return null;
        }

        if (_holder == null || _holder.WasCollected)
        {
            _holder = new GameObject("HomeDecor models");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
        }

        var copy = Object.Instantiate(basePrefab, _holder.transform);

        copy.name = look.ResName;
        Build(copy, shown, meshName, look);
        look.Template = copy;

        return copy;
    }

    /// <summary>
    /// The stock prefab whose meshes the piece shows, and the one mesh of it to take, or null for all. When the prefab
    /// or its mesh is missing, the fallback model, all of it.
    /// </summary>
    private static (GameObject? Prefab, string? MeshName) Shown(Look look)
    {
        var model = BattleResource.LoadPrefabWithFallback(look.ScenerySource);
        var meshName = look.Data.MeshName;

        if (model != null && (meshName == null || model.GetComponentsInChildren<MeshRenderer>(true).Any(renderer => IsMesh(renderer, meshName)))) return (model, meshName);

        if (look.Data.FallbackModel is not { } fallback) return (model, meshName);

        _log($"{look.Data.Model} {(model == null ? "is missing" : "has no mesh " + meshName)}, so {look.ResName} shows {fallback}");

        return (BattleResource.LoadPrefabWithFallback(Folder + fallback), null);
    }

    /// <summary>The renderer draws the mesh called <paramref name="meshName"/>, by its object's name or the mesh's.</summary>
    private static bool IsMesh(MeshRenderer renderer, string meshName)
    {
        var filter = renderer.GetComponent<MeshFilter>();

        return renderer.gameObject.name == meshName || (filter != null && filter.sharedMesh != null && filter.sharedMesh.name == meshName);
    }

    private static void Build(GameObject copy, GameObject shown, string? meshName, Look look)
    {
        var root = copy.transform;
        var layer = copy.GetComponentsInChildren<MeshRenderer>(true).Select(renderer => renderer.gameObject.layer).DefaultIfEmpty(copy.layer).First();

        // Only the base's meshes go. Everything else on the prefab stays, so the game finds what it looks for.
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

        var made = CopyMeshes(shown.transform, ours.transform, layer, meshName, look.Data.IsCentred);

        if (made.Count == 0) throw new InvalidOperationException(shown.name + " has no meshes to copy");

        if (meshName != null) Move(ours.transform, made, isStraight: true, Placement.HangOffset);
        else if (look.Data.IsCentred) Move(ours.transform, made, isStraight: false, (min, max) => Placement.CentreOffset(look.Data.Surface, min, max));

        var (worldMin, worldMax) = WorldBounds(made);

        foreach (var collider in copy.GetComponentsInChildren<BoxCollider>(true)) (collider.center, collider.size) = Fit(collider.transform, worldMin, worldMax);

        // A hanging piece must not stop people walking under it, and the base's box would sit on the floor below it.
        if (!look.Data.KeepsObstacle)
            foreach (var obstacle in copy.GetComponentsInChildren<NavMeshObstacle>(true)) Object.DestroyImmediate(obstacle);
        else if (look.Data.IsCentred)
            foreach (var obstacle in copy.GetComponentsInChildren<NavMeshObstacle>(true)) (obstacle.center, obstacle.size) = Fit(obstacle.transform, worldMin, worldMax);

        if (look.Data.CatHeight > 0) AddCatPoint(root, look.Data.CatHeight, worldMin, worldMax);

        if (look.Data.IsLamp && look.Data.Surface == Surface.Ceiling) HangBulb(copy, look, worldMin, worldMax);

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
            _log($"the prefab {look.Data.ModelBase} has no model animator, so {look.ResName} may not light up when picked");
        }

        if (look.Data.CanDye) SetDyes(copy, look, made);
        else ClearDyes(copy);

        if (!look.Data.IsCentred) _log($"{look.ResName} model built from {shown.name} on {look.Data.ModelBase}: {made.Count} meshes, {worldMax.x - worldMin.x:0.00} x {worldMax.y - worldMin.y:0.00} x {worldMax.z - worldMin.z:0.00} m");
    }

    /// <summary>
    /// Hangs one mesh taken out of a bigger model from the pivot of <paramref name="into"/>. Its place and turn in the
    /// bigger model are dropped: the string of lights lies flat in the fallen tree, but the mesh itself is upright.
    /// </summary>
    private static void Move(Transform into, List<MeshRenderer> made, bool isStraight, Func<Point, Point, Point> offset)
    {
        if (isStraight)
            foreach (var renderer in made) renderer.transform.localRotation = Quaternion.identity;

        var (worldMin, worldMax) = WorldBounds(made);
        var min = into.InverseTransformPoint(worldMin);
        var max = into.InverseTransformPoint(worldMax);
        // The base prefab may be turned, which swaps which corner is the lower one.
        var by = offset(
            new Point(Math.Min(min.x, max.x), Math.Min(min.y, max.y), Math.Min(min.z, max.z)),
            new Point(Math.Max(min.x, max.x), Math.Max(min.y, max.y), Math.Max(min.z, max.z)));

        foreach (var renderer in made) renderer.transform.localPosition += new UnityEngine.Vector3(by.X, by.Y, by.Z);
    }

    /// <summary>
    /// Moves the light of the stock wall light the ceiling lamp is built on to just under the lamp, and makes it shine
    /// all around. The switch that turns it on and off stays as it is.
    /// </summary>
    private static void HangBulb(GameObject copy, Look look, UnityEngine.Vector3 worldMin, UnityEngine.Vector3 worldMax)
    {
        var lights = copy.GetComponentsInChildren<Light>(true);

        if (lights.Length == 0) _log($"the prefab {look.Data.ModelBase} has no light, so {look.ResName} will not light up");

        foreach (var light in lights)
        {
            light.transform.position = new UnityEngine.Vector3((worldMin.x + worldMax.x) / 2f, worldMin.y - CeilingBulbBelow, (worldMin.z + worldMax.z) / 2f);
            light.type = LightType.Point;
            light.range = CeilingBulbRange;
            light.intensity = CeilingBulbIntensity;
        }
    }

    /// <summary>
    /// Empties the dye palette of a piece that takes no dyes, so the base's dyed materials are never put on its meshes.
    /// </summary>
    private static void ClearDyes(GameObject copy)
    {
        var palette = copy.GetComponent<FurnitureDyePalette>();

        if (palette == null) return;

        palette.Entries = new Il2CppReferenceArray<FurnitureDyePalette.DyeEntry>(0);
        palette.Targets = new Il2CppReferenceArray<Renderer>(0);
    }

    /// <summary>
    /// Hangs a mesh on <paramref name="into"/> for each mesh of the stock prefab, or only for the one called
    /// <paramref name="meshName"/>, where it sits in the prefab. The meshes and materials are the stock ones, shared.
    /// </summary>
    private static List<MeshRenderer> CopyMeshes(Transform shown, Transform into, int layer, string? meshName, bool isShownOnly)
    {
        var made = new List<MeshRenderer>();
        var inverse = Quaternion.Inverse(shown.rotation);
        var shownScale = shown.lossyScale;

        foreach (var source in shown.GetComponentsInChildren<MeshRenderer>(true))
        {
            var filter = source.GetComponent<MeshFilter>();

            if (filter == null || filter.sharedMesh == null) continue;

            if (meshName != null && !IsMesh(source, meshName)) continue;

            // Some decorations carry hidden parts, like a second set of ornaments.
            if (isShownOnly && !IsShown(source, shown)) continue;

            var at = source.transform;
            // Never the stock name: a part with it, at the spot, would look like the scenery cabinet and get hidden.
            var part = new GameObject(OurPrefix + at.name);

            part.layer = layer;
            part.transform.SetParent(into, false);
            part.transform.localPosition = shown.InverseTransformPoint(at.position);
            part.transform.localRotation = inverse * at.rotation;
            part.transform.localScale = Divide(at.lossyScale, shownScale);
            part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;

            var renderer = part.AddComponent<MeshRenderer>();

            renderer.sharedMaterials = source.sharedMaterials;
            made.Add(renderer);
        }

        return made;
    }

    /// <summary>A part shows when it and everything above it, up to the prefab, is on.</summary>
    private static bool IsShown(MeshRenderer renderer, Transform prefab)
    {
        if (!renderer.enabled) return false;

        for (var at = renderer.transform; at != null && at.Pointer != prefab.Pointer; at = at.parent)
            if (!at.gameObject.activeSelf) return false;

        return true;
    }

    /// <summary>The cat jumps to the child of the prefab with this name. Without one it stays beside the piece.</summary>
    private static void AddCatPoint(Transform root, float height, UnityEngine.Vector3 worldMin, UnityEngine.Vector3 worldMax)
    {
        var point = root.Find(CatPoint);

        if (point == null)
        {
            point = new GameObject(CatPoint).transform;
            point.SetParent(root, false);
        }

        point.position = new UnityEngine.Vector3((worldMin.x + worldMax.x) / 2f, worldMin.y + height, (worldMin.z + worldMax.z) / 2f);
    }

    /// <summary>One decoration's model, or null when it can't be built, so the game shows the piece it is saved as.</summary>
    private static GameObject? BuildNow(Look look)
    {
        if (look.HasFailed) return null;

        try
        {
            if (Template(look) is { } template) return template;
        }
        catch (Exception ex)
        {
            _log($"{look.ResName} could not be built: {ex.Message}");
        }

        look.HasFailed = true;

        return null;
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

        var thinnest = new UnityEngine.Vector3(ThinnestCollider, ThinnestCollider, ThinnestCollider);

        return ((min + max) / 2f, UnityEngine.Vector3.Max(max - min, thinnest));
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

    /// <summary>One model: what it is made of, where the game asks for it, the stock prefab it shows, and the copy once built.</summary>
    private sealed class Look
    {
        public Look(PieceLook data)
        {
            Data = data;
            Path = Folder + data.ResName;
            ScenerySource = Folder + data.Model;
        }

        public PieceLook Data { get; }

        public string ResName => Data.ResName;

        public string Model => Data.Model;

        public float PivotLift => Data.PivotLift;

        public string Path { get; }

        public string ScenerySource { get; }

        public GameObject? Template { get; set; }

        /// <summary>It could not be built once, so it is not tried again.</summary>
        public bool HasFailed { get; set; }

        public ModelBuild? Build { get; set; }
    }
}
