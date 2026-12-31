using System;
using System.Collections.Generic;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using HomeDecor.Core;

namespace HomeDecor.Adapters;

/// <summary>
/// page.js, run in the root document the game's pages sit in. The web view can reload at any time and lose the script,
/// so Exiled's Toolkit checks for it and the session puts it back when the page says it is missing.
/// </summary>
internal sealed class DecorPage
{
    private readonly WebPage _page;
    private string? _sent;
    private string? _sentList;

    public DecorPage(Action<string> log)
    {
        _page = new WebPage(typeof(DecorPage).Assembly, "HomeDecor.page.js", "window.__homedecor", PageCommand.Prefix + "noscript", log)
        {
            Words = Texts.Words.Script,
            ToolkitScripts = new[] { WebPage.Text },
        };
    }

    public void KeepInstalled(double now) => _page.KeepInstalled(now);

    public void Install()
    {
        Forget();

        if (_page.Install()) _page.Run(Texts.Words.Script(GameLanguage.IsChinese()));
    }

    /// <summary>The page started over, so its words and its view go again.</summary>
    public void Forget()
    {
        _sent = null;
        _sentList = null;
        _page.ForgetWords();
    }

    /// <summary>Sends every piece the screen can show, unless the page has this list already.</summary>
    public void List(IReadOnlyList<DecorItem> items)
    {
        var script = DecorList.ToScript(items);

        if (script == _sentList) return;

        _sentList = script;
        _page.Call($"list({script})");
    }

    /// <summary>Draws the view, or takes everything off the page with null. The same view is sent once.</summary>
    public void Show(DecorView? view)
    {
        var script = view?.ToScript() ?? "null";
        var words = Texts.Words.Script(GameLanguage.IsChinese());
        var key = words + script;

        if (key == _sent) return;

        _sent = key;
        _page.Call($"show({script})");
    }

    /// <summary>The player clicked the home, which the page never hears about.</summary>
    public void StopTyping() => _page.Call("stopTyping()");
}
