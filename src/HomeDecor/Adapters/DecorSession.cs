using System;
using System.Collections.Generic;
using System.Linq;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using ExiledToolkit.Web;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using HomeDecor.Core;
using UnityEngine;

namespace HomeDecor.Adapters;

/// <summary>
/// The decoration screen in Planning Mode: the button, the screen, the piece in the player's hand, and paying for it.
/// With Floor Plan the piece goes anywhere; without it, on the furniture spots the game has. The view is made again only
/// when something it shows changed.
/// </summary>
internal sealed class DecorSession
{
    private const int LeftMouse = 0;
    private const int RightMouse = 1;

    /// <summary>A right click this short and still stops placing. A longer one turns the camera.</summary>
    private const float ClickSeconds = 0.35f;
    private const float ClickPixels = 8f;

    private readonly PieceTables _tables;
    private readonly Action<string> _log;
    private readonly Action<string> _warn;
    private readonly PageMailbox _inbox;
    private readonly DecorPage _page;
    private readonly WebKeyboard _keyboard = new();

    private bool _wasInLayout;
    private bool _isOpen;
    private bool _isDirty;
    private int _iconSize = IconSizes.Normal;
    private Hand? _hand;
    private bool _isOutOfMaterials;

    private int _escReleaseFrame = -1;
    private bool _isEscHeld;
    private float _rightDownAt;
    private Vector3 _rightDownPosition;

    private int _settingsSeen = -1;
    private object? _writtenSeen;

    /// <summary>The tiles as last made. Null when something they show changed.</summary>
    private IReadOnlyList<DecorItem>? _items;
    private (bool, int) _languageSeen;

    public DecorSession(PieceTables tables, Action<string> log, Action<string> warn)
    {
        _tables = tables;
        _log = log;
        _warn = warn;
        _inbox = PageInbox.Listen(PageCommand.Prefix);
        _page = new DecorPage(warn);
        SpotClicks.Takes = TakesClick;
        WebIcons.StartScan();
    }

    /// <summary>The piece being placed, in the dye of this slot, and whether Floor Plan has it.</summary>
    private sealed record Hand(PieceKind Kind, int Dye, bool IsFloorPlans);

    /// <summary>Saves the size picked with the slider.</summary>
    public Action<int>? SaveIconSize { get; init; }

    private static bool IsInLayout => !UninstallPrep.IsOn && GameSingleton.Existing<BattleLogicWorld>()?._IsPlanMode_k__BackingField == true;

    public void UseIconSize(int percent)
    {
        _iconSize = percent;
        _isDirty = true;
    }

    public void Tick()
    {
        while (_inbox.TryTake(out var message)) Handle(PageCommand.Parse(message));

        LetGoOfEsc();

        var isInLayout = IsInLayout;

        if (isInLayout != _wasInLayout) SwitchLayout(isInLayout);

        if (isInLayout)
        {
            StopWhenOut();
            ReadKeys();
            NoticeChanges();

            if (_isDirty) Show();
        }

        _page.KeepInstalled(Time.unscaledTime);
    }

    private void SwitchLayout(bool isInLayout)
    {
        _wasInLayout = isInLayout;
        _isDirty = isInLayout;

        if (isInLayout) return;

        Close();
        _escReleaseFrame = Time.frameCount;
        LetGoOfEsc();
        _page.Show(null);
    }

    private void Handle(PageCommand command)
    {
        switch (command)
        {
            case PageCommand.NoScript:
                _page.Install();
                _isDirty = true;
                break;
            case PageCommand.Ready:
                _keyboard.Release();
                _page.Forget();
                _isDirty = true;
                break;
            case PageCommand.Focus focus:
                if (focus.IsTyping && _isOpen) _keyboard.Claim();
                else _keyboard.Release();
                break;
            case PageCommand.Open when _wasInLayout:
                Open();
                break;
            case PageCommand.Close:
                Close();
                break;
            case PageCommand.Place place when _isOpen:
                StartPlacing(place.Furniture, place.Slot);
                break;
            case PageCommand.Stop:
                StopPlacing();
                break;
            case PageCommand.IconSize size:
                _iconSize = size.Percent;
                SaveIconSize?.Invoke(size.Percent);
                break;
            case PageCommand.Unknown unknown:
                _log("the decoration screen sent something unknown: " + unknown.Message);
                break;
        }
    }

    private void Open()
    {
        if (_isOpen) return;

        _isOpen = true;
        _isDirty = true;
        _escReleaseFrame = -1;
        HoldEsc();
    }

    private void Close()
    {
        StopPlacing();
        _keyboard.Release();

        if (!_isOpen) return;

        _isOpen = false;
        _isDirty = true;

        // The game reads the same Esc press this frame, so it gets the key back on a later one.
        _escReleaseFrame = Time.frameCount + 2;
    }

    // While the screen is open, Esc closes it instead of leaving Planning Mode.
    private void HoldEsc()
    {
        if (_isEscHeld) return;

        _isEscHeld = true;
        EventDispatcherTools.NotifyGlobal<int>(EnumNotify_HotKey.HotKey_SetEscBlock, 1);
    }

    private void LetGoOfEsc()
    {
        if (!_isEscHeld || _escReleaseFrame < 0 || Time.frameCount < _escReleaseFrame) return;

        _isEscHeld = false;
        _escReleaseFrame = -1;
        EventDispatcherTools.NotifyGlobal<int>(EnumNotify_HotKey.HotKey_SetEscBlock, 0);
    }

    private void ReadKeys()
    {
        if (!_isOpen) return;

        // Clicking the home takes the keyboard out of the search box.
        if (_keyboard.IsClaimed && Input.GetMouseButtonDown(LeftMouse) && !ClickRouting.IsCapturing && !IsOverPanel()) _page.StopTyping();

        // In the search box, Esc belongs to the box.
        if (Input.GetKeyDown(KeyCode.Escape) && !_keyboard.IsClaimed)
        {
            if (_hand != null) StopPlacing();
            else Close();
        }

        if (_hand is not { IsFloorPlans: false }) return;

        if (Input.GetMouseButtonDown(RightMouse))
        {
            _rightDownAt = Time.unscaledTime;
            _rightDownPosition = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(RightMouse) && Time.unscaledTime - _rightDownAt < ClickSeconds && (Input.mousePosition - _rightDownPosition).magnitude < ClickPixels) StopPlacing();
    }

    // The screen covers the right 620 of the page's 1920 units.
    private static bool IsOverPanel() => Input.mousePosition.x > Screen.width * (1f - 620f / 1920f);

    private void NoticeChanges()
    {
        var language = (GameLanguage.IsChinese(), Translation.Version);

        if (_settingsSeen == CurrentSettings.Version && ReferenceEquals(_writtenSeen, PieceTables.Written) && _languageSeen == language) return;

        _settingsSeen = CurrentSettings.Version;
        _writtenSeen = PieceTables.Written;
        _languageSeen = language;
        _isDirty = true;
        _items = null;
    }

    private void Show()
    {
        _isDirty = false;
        _page.Show(_isOpen ? MakeView() : DecorView.Closed(_iconSize));
    }

    private DecorView MakeView()
    {
        var isChinese = GameLanguage.IsChinese();
        var config = GameSingleton.Existing<ConfigManager>();

        if (config == null) return DecorView.Closed(_iconSize);

        if (_items == null)
        {
            var choices = Choices(config);

            _items = DecorItem.Of(PieceRows.Crafted.Concat(PieceRows.Decorations).Concat(PieceRows.Guests).Where(CanOffer), kind => MaterialsOf(choices, kind), isChinese);
        }

        _page.List(_items);

        var materials = Scraps.Shown(_items.SelectMany(item => item.Looks).Select(look => look.Costs)).Select(id => Material(config, id)).ToList();

        return new DecorView(true, _hand?.Kind.Ids.Furniture ?? 0, _iconSize, materials);
    }

    private static DecorMaterial Material(ConfigManager config, int id)
    {
        var row = config.Get_Config_Item(id);

        return new DecorMaterial(id, GameNames.ItemName(config, row) ?? id.ToString(), WebIcons.Icons.Resolve(row?.Icon) ?? "", HomeStock.Owned(id));
    }

    private static IReadOnlyList<PieceChoice> Choices(ConfigManager config) => PieceChoices.Of(CurrentSettings.Current, id => config.Get_Config_Item(id) != null);

    private bool CanOffer(PieceKind kind) => PieceTables.Written.Contains(kind) && PieceRows.IsOffered(kind, _tables.OwnsDlc);

    private static IReadOnlyList<Cost> CostsOf(PieceKind kind) =>
        GameSingleton.Existing<ConfigManager>() is { } config ? Scraps.Costs(MaterialsOf(Choices(config), kind)) : Array.Empty<Cost>();

    private static int[] MaterialsOf(IReadOnlyList<PieceChoice> choices, PieceKind kind) => PieceChoices.MaterialsOf(choices, kind, CurrentSettings.CostPercentOf(kind));

    private void StartPlacing(int furniture, int dye)
    {
        StopPlacing();

        if (PieceRows.OfFurniture(furniture) is not { IsPlaceable: true } kind || !CanOffer(kind) || (dye > 0 && !kind.CanDye)) return;

        _isDirty = true;

        if (!Scraps.CanPay(CostsOf(kind), HomeStock.Owned))
        {
            Say(Texts.Screen.NotEnough.With());

            return;
        }

        if (OptionalFloorPlan.Begin(furniture, PutHeld, OnFloorPlanEnded, _log))
        {
            _hand = new Hand(kind, dye, true);

            return;
        }

        _hand = new Hand(kind, dye, false);
        SpotPlacer.MarkSpots(kind);
    }

    private void StopPlacing()
    {
        if (_hand is not { } hand) return;

        // Cleared first, since Floor Plan says it ended while it is being told to.
        _hand = null;
        _isDirty = true;

        if (hand.IsFloorPlans) OptionalFloorPlan.Cancel(_log);
        else SpotPlacer.MarkSpots(null);
    }

    private void OnFloorPlanEnded()
    {
        if (_hand is not { IsFloorPlans: true }) return;

        _hand = null;
        _isDirty = true;
    }

    private bool TakesClick(string spot)
    {
        if (!_isOpen || !_wasInLayout || SpotPlacer.IsGamePlacing()) return false;

        if (_hand is { } hand)
        {
            // Floor Plan reads the click itself.
            if (hand.IsFloorPlans) return true;
            if (SpotPlacer.IsForSale(spot)) return false;

            PutHeld(spot);

            return true;
        }

        if (SpotPlacer.On(spot) is not { } placed) return false;

        TakeBack(placed.Kind, placed.Furniture);

        return true;
    }

    /// <summary>Puts the piece in the hand on the spot and pays for it. It stays in the hand while there are materials for another.</summary>
    private bool PutHeld(string spot)
    {
        if (_hand is not { } hand) return false;

        try
        {
            var kind = hand.Kind;
            var costs = CostsOf(kind);

            if (!Scraps.CanPay(costs, HomeStock.Owned))
            {
                Say(Texts.Screen.NotEnough.With());

                return false;
            }

            if (SpotPlacer.Refusal(kind, spot) is { } refusal)
            {
                SpotPlacer.Say(refusal);

                return false;
            }

            if (!SpotPlacer.Put(kind, hand.Dye, spot))
            {
                Say(Texts.Screen.CannotPlace.With(kind.Title));
                _warn($"the game could not make the {kind.Name} on spot {spot}");

                return false;
            }

            HomeStock.Pay(costs);
            _isDirty = true;
            _log($"placed the {kind.Name} on spot {spot}");

            // Stopped on the next tick, since Floor Plan is still in the middle of placing this one.
            if (!Scraps.CanPay(costs, HomeStock.Owned)) _isOutOfMaterials = true;

            return true;
        }
        catch (Exception ex)
        {
            _warn($"placing the {hand.Kind.Name} failed: {ex}");

            return false;
        }
    }

    private void StopWhenOut()
    {
        if (!_isOutOfMaterials) return;

        _isOutOfMaterials = false;

        if (_hand is not { } hand) return;

        Say(Texts.Screen.OutOfMaterials.With(hand.Kind.Title));
        StopPlacing();
    }

    private void TakeBack(PieceKind kind, Furniture furniture)
    {
        if (kind.HasBag && !GameHome.IsEmpty(furniture))
        {
            Say(Texts.Screen.EmptyFirst.With(kind.Title));

            return;
        }

        if (!SpotPlacer.TakeDown(kind, furniture))
        {
            _warn($"the game did not take down the {kind.Name}, so no materials were given back");

            return;
        }

        var materials = GameSingleton.Existing<ConfigManager>() is { } config ? MaterialsOf(Choices(config), kind) : Array.Empty<int>();

        HomeStock.Give(Scraps.Costs(MaterialList.GivenBack(materials, CurrentSettings.ReturnPercent)));
        _isDirty = true;
        _log($"took back the {kind.Name}");
    }

    private static void Say(FilledPhrase line) => SpotPlacer.Say(line.Pick(GameLanguage.IsChinese()));
}
