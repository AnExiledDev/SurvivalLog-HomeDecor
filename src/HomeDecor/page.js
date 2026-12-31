// Home Decor's web half. Runs in Root.html, the document every game page iframe sits in. While Planning Mode is up it
// puts a Decorate button on that screen, and the decoration screen the button opens. The pieces, with
// their names and costs, come from the plugin through window.__homedecor.list(items), and what changes while decorating
// (material counts, the piece being placed) through window.__homedecor.show(view). Labels are in window.__homedecorWords.
// Talks to the plugin through Exiled's Toolkit's page API ("slmod|homedecor|<verb>").
//
// A tile is one piece in all its looks. A look is a dye, or a version of a decoration with its own picture and cost.
(function () {
  if (window.__homedecor) return;

  var PREFIX = 'slmod|homedecor|';
  var STYLE_ID = 'hd-style';
  var ROOT_ID = 'hd-root';
  var PLANNING_PAGE = /BuildTips\.html/;
  var TILE = 130;
  var FIRST_TILES = 40;
  var MORE_TILES = 40;
  var TABS = ['Storage', 'Lights', 'Furniture', 'Wall', 'Floor', 'Plants', 'Food', 'Shelf', 'Books', 'Tools', 'Fences', 'Street', 'Christmas', 'NewYear'];

  var CSS = [
    '#hd-root{position:fixed;inset:0;z-index:60;pointer-events:none;color:#efe7d8;font:15px/1.4 "Segoe UI","Microsoft YaHei",system-ui,sans-serif;user-select:none}',
    '#hd-root *{box-sizing:border-box}',
    '#hd-root button,#hd-root input{font:inherit;color:inherit;margin:0;cursor:pointer}',
    '#hd-root [hidden]{display:none!important}',
    '.hd-open{pointer-events:auto;position:absolute;right:24px;bottom:40px;background:#ffc93c;border:0;border-radius:7px;padding:10px 26px;color:#231a05!important;font-size:17px!important;font-weight:700!important}',
    '.hd-open:hover,.hd-go:hover:not(:disabled){background:#ffd768}',
    '.hd-panel{pointer-events:auto;position:absolute;right:0;top:0;bottom:0;width:620px;max-width:100%;background:#221a13f7;border-left:2px solid #4a3b28;display:flex;flex-direction:column;transition:opacity .15s}',
    '.hd-placing .hd-panel{opacity:.35}.hd-placing .hd-panel:hover{opacity:1}',
    '.hd-head{display:flex;align-items:center;padding:16px 20px 10px;font-size:25px;font-weight:700}',
    '.hd-x{margin-left:auto!important;background:none;border:0;color:#b8ab95!important;font-size:24px!important;padding:0 6px}.hd-x:hover{color:#ffc93c!important}',
    '.hd-tabs{display:flex;flex-wrap:wrap;border-bottom:2px solid #4a3b28;padding:0 12px}',
    '.hd-tabs button{flex:0 0 auto;background:none;border:0;border-bottom:4px solid transparent;padding:6px 9px 5px;font-size:16px;color:#b8ab95;white-space:nowrap}',
    '.hd-tabs button:hover{color:#efe7d8}.hd-tabs button.hd-on{color:#ffc93c;border-color:#ffc93c}',
    '.hd-row{display:flex;gap:10px;align-items:center;padding:12px 20px 4px;white-space:nowrap}',
    '.hd-search{flex:1;min-width:0;background:#120d08;border:1px solid #4a3b28;border-radius:7px;padding:8px 12px;font-size:16px!important;cursor:text!important;outline:0;user-select:text}.hd-search:focus{border-color:#ffc93c}',
    '.hd-pill{background:#17110b;border:1px solid #4a3b28;border-radius:99px;padding:7px 15px}.hd-pill:hover{border-color:#ffc93c}.hd-pill.hd-on{background:#ffc93c;color:#231a05}',
    '.hd-size{display:flex;align-items:center;gap:7px}.hd-size input{accent-color:#ffc93c;width:105px}',
    '.hd-bag{display:flex;flex-wrap:wrap;gap:7px;padding:10px 20px}',
    '.hd-m{display:flex;align-items:center;gap:3px;background:#17110b;border:1px solid #3a2e1f;border-radius:6px;padding:3px 8px 3px 4px;font-size:16px}.hd-m img{width:29px;height:29px;object-fit:contain}',
    '.hd-grid{flex:1;min-height:0;overflow-y:auto;padding:4px 20px 14px;display:grid;gap:10px;align-content:start;grid-auto-rows:max-content;scrollbar-color:#5b4a33 #17110b}',
    '.hd-t{position:relative;background:#17110b;border:2px solid #8f3b32;border-radius:8px;cursor:pointer;overflow:hidden;text-align:center;min-width:0}',
    '.hd-t:hover{background:#2b2117}.hd-t.hd-ok{border-color:#5f9a3c}.hd-t.hd-sel{outline:3px solid #ffc93c}',
    // Pictures off the screen are not drawn until they scroll in.
    '.hd-t{content-visibility:auto;contain-intrinsic-size:auto 200px}',
    '.hd-t .hd-pic{display:block;width:100%;aspect-ratio:1;object-fit:contain;padding:7%;background:radial-gradient(#554a3c,#2b231a)}.hd-t:not(.hd-ok) .hd-pic{filter:saturate(.45) brightness(.7)}',
    '.hd-t b{font-size:14px;font-weight:600;line-height:1.25;margin:5px 4px 2px;display:-webkit-box;-webkit-box-orient:vertical;-webkit-line-clamp:3;overflow:hidden;overflow-wrap:anywhere}',
    '.hd-c{display:flex;flex-wrap:wrap;justify-content:center;gap:0 5px;padding:1px 2px 6px;font-size:14px}.hd-c span{display:flex;align-items:center}.hd-c img{width:20px;height:20px;object-fit:contain}',
    '.hd-no{color:#ff8a7a}',
    '.hd-n{position:absolute;top:5px;right:5px;background:#120d08d9;border-radius:99px;padding:1px 8px;font-size:12px}',
    '.hd-empty{grid-column:1/-1;margin:20px 0;text-align:center;color:#b8ab95}',
    '.hd-back{padding:7px 20px;color:#b8ab95;border-top:1px solid #3a2e1f}',
    '.hd-info{border-top:2px solid #4a3b28;background:#1b140e;padding:14px 20px 18px;display:flex;gap:16px;min-height:232px}',
    '.hd-info>img{flex:none;width:170px;height:170px;object-fit:contain;background:radial-gradient(#6a5d4b,#322a20);border-radius:8px;padding:8px}.hd-info>div{flex:1;min-width:0}',
    '.hd-info h3{margin:0;font-size:21px}.hd-info p{margin:2px 0 7px;color:#b8ab95}',
    '.hd-sw{display:flex;align-items:center;gap:6px;margin-bottom:8px}.hd-sw button{width:30px;height:30px;padding:0;border:2px solid #4a3b28;border-radius:6px;background:linear-gradient(135deg,#7a6a55 50%,#40362a 50%)}.hd-sw button:hover{border-color:#efe7d8}.hd-sw button.hd-on{border-color:#ffc93c;box-shadow:0 0 0 1px #ffc93c}',
    '.hd-names{flex-wrap:wrap;max-height:112px;overflow-y:auto;scrollbar-color:#5b4a33 #17110b}.hd-names button{width:auto;height:auto;padding:4px 11px;background:#17110b;font-size:14px}',
    '.hd-need{display:flex;flex-wrap:wrap;gap:7px;margin-bottom:9px}.hd-need .hd-m{font-size:15px}',
    '.hd-go{background:#ffc93c;color:#231a05!important;font-weight:700!important;border:0;border-radius:7px;padding:10px 26px;font-size:17px!important}.hd-go:disabled{background:#4a3f30;color:#94866f!important;cursor:default}',
    '.hd-hint{position:absolute;left:calc((100% - 620px)/2);bottom:130px;transform:translateX(-50%);background:#17110bf0;border:1px solid #ffc93c;border-radius:9px;padding:12px 22px;font-size:19px;text-align:center;width:max-content;max-width:calc(100% - 660px)}',
  ].join('\n');

  var etk = null;
  var pageWatch = null;
  var view = null;
  var items = [];
  var placed = null;
  var isTyping = false;

  // What the player picked on the screen. It outlives a rebuilt page.
  var tab = 'All';
  var query = '';
  var isOnlyMakeable = false;
  var selected = 0;
  var picked = {};
  var drawnLimit = FIRST_TILES;
  var size = 100;
  var sizeSent = null;

  function send(message) {
    if (etk) etk.send(PREFIX, message);
  }

  // say('placeHint', name) fills {0} with the name.
  function say(key, fill) {
    var line = (window.__homedecorWords || {})[key];

    if (line === undefined) return '';

    return fill === undefined ? line : line.split('{0}').join(fill);
  }

  function sayCount(key, count) {
    return window.ExiledText ? window.ExiledText.countNamed(window.__homedecorWords || {}, key, count) : '';
  }

  // The game sends no keys to its pages while playing, so the plugin turns them on while the search box is in use.
  function typing(isOn) {
    if (isTyping === isOn) return;

    isTyping = isOn;
    send('focus|' + (isOn ? '1' : '0'));
  }

  function stopTyping() {
    if (placed) placed.search.blur();

    typing(false);
  }

  function owned(id) {
    var material = view.mats.find(function (each) { return each.id === id; });

    return material ? material.n : 0;
  }

  function canMake(item) {
    return lookOf(item).cost.every(function (cost) { return owned(cost[0]) >= cost[1]; });
  }

  function itemOf(id) {
    return items.find(function (item) { return item.looks.some(function (look) { return look.id === id; }); });
  }

  // A tile goes by the furniture id of its first look.
  function keyOf(item) {
    return item.looks[0].id;
  }

  function lookOf(item) {
    return item.looks[picked[keyOf(item)] || 0] || item.looks[0];
  }

  // Versions of a decoration have names of their own. Dyes go by their colour.
  function hasVersions(item) {
    return item.looks.length > 1 && !item.looks.some(function (look) { return look.color; });
  }

  function isCalled(item, wanted) {
    return item.name.toLowerCase().indexOf(wanted) >= 0 || hasVersions(item) && item.looks.some(function (look) { return look.name.toLowerCase().indexOf(wanted) >= 0; });
  }

  function matches(item) {
    var wanted = query.trim().toLowerCase();

    return (tab === 'All' || item.tab === tab) && (!wanted || isCalled(item, wanted)) && (!isOnlyMakeable || canMake(item));
  }

  function place(item) {
    if (!item || !canMake(item)) return;

    var look = lookOf(item);

    stopTyping();
    send('place|' + look.id + '|' + look.slot);
  }

  // One set of nodes per Planning Mode page, filled in again on each draw.
  function build(doc) {
    function el(tag, className, parent) {
      var node = doc.createElement(tag);

      if (className) node.className = className;
      if (parent) parent.appendChild(node);

      return node;
    }

    var root = el('div');
    var panel = el('div', 'hd-panel unity-interactive', root);
    var head = el('div', 'hd-head', panel);
    var title = el('span', '', head);
    var close = el('button', 'hd-x', head);
    var tabs = el('div', 'hd-tabs', panel);
    var row = el('div', 'hd-row', panel);
    var search = el('input', 'hd-search', row);
    var can = el('button', 'hd-pill', row);
    var sizeBox = el('label', 'hd-size', row);
    var sizeName = el('span', '', sizeBox);
    var slider = el('input', '', sizeBox);
    var bag = el('div', 'hd-bag', panel);
    var grid = el('div', 'hd-grid', panel);
    var back = el('div', 'hd-back', panel);
    var info = el('div', 'hd-info', panel);
    var hint = el('div', 'hd-hint', root);
    var open = el('button', 'hd-open unity-interactive', root);

    root.id = ROOT_ID;
    close.textContent = '\u2715';
    search.type = 'text';
    search.spellcheck = false;
    search.value = query;
    slider.type = 'range';
    slider.min = 75;
    slider.max = 200;
    slider.step = 5;

    // The page behind reads presses of its own, so a press on the screen stays on it.
    [panel, open].forEach(function (node) {
      node.addEventListener('mousedown', function (event) { event.stopPropagation(); });
      node.addEventListener('contextmenu', function (event) { event.preventDefault(); });
    });
    open.addEventListener('click', function () { send('open'); });
    close.addEventListener('click', function () { stopTyping(); send('close'); });
    search.addEventListener('focus', function () { typing(true); });
    search.addEventListener('blur', function () { typing(false); });
    search.addEventListener('keydown', function (event) { if (event.key === 'Escape') search.blur(); });
    search.addEventListener('input', function () { query = search.value; startList(); });
    can.addEventListener('click', function () { isOnlyMakeable = !isOnlyMakeable; startList(); });
    slider.addEventListener('input', function () { size = Number(slider.value); sizeTiles(); });
    slider.addEventListener('change', function () { sizeSent = size; send('icons|' + size); slider.blur(); });
    tabs.addEventListener('click', function (event) {
      var button = event.target.closest('button');

      if (button) { tab = button.dataset.tab; startList(); }
    });
    grid.addEventListener('click', function (event) {
      var tile = event.target.closest('.hd-t');

      if (!tile || selected === Number(tile.dataset.id)) return;

      selected = Number(tile.dataset.id);
      draw();
    });
    grid.addEventListener('dblclick', function (event) {
      var tile = event.target.closest('.hd-t');

      if (tile) place(itemOf(Number(tile.dataset.id)));
    });
    grid.addEventListener('scroll', function () {
      if (grid.childElementCount < drawnLimit || grid.scrollTop + grid.clientHeight < grid.scrollHeight - 400) return;

      drawnLimit += MORE_TILES;
      draw();
    });
    info.addEventListener('click', function (event) {
      var button = event.target.closest('button');
      var item = itemOf(selected);

      if (!button || !item) return;

      if (button.dataset.look === undefined) { place(item); return; }

      picked[selected] = Number(button.dataset.look);

      // A new look while placing goes on with the piece in that look.
      if (view.placing && itemOf(view.placing) === item) place(item);
      draw();
    });

    return { doc: doc, el: el, node: root, panel: panel, title: title, close: close, tabs: tabs, search: search, can: can, sizeName: sizeName, slider: slider, bag: bag, grid: grid, back: back, info: info, hint: hint, open: open };
  }

  function startList() {
    drawnLimit = FIRST_TILES;
    placed.grid.scrollTop = 0;
    draw();
  }

  function sizeTiles() {
    placed.grid.style.gridTemplateColumns = 'repeat(auto-fill,minmax(' + Math.round(TILE * size / 100) + 'px,1fr))';
  }

  function picture(parent, source, className) {
    var img = placed.el('img', className, parent);

    img.draggable = false;
    img.alt = '';
    if (source) img.src = source;

    return img;
  }

  function materialOf(id) {
    return view.mats.find(function (each) { return each.id === id; }) || { id: id, name: '', icon: '', n: 0 };
  }

  function draw() {
    if (!placed || !view) return;

    var ui = placed;
    var isOpen = view.open;

    ui.panel.hidden = !isOpen;
    ui.open.hidden = isOpen;
    ui.open.textContent = say('open');
    ui.node.className = isOpen && view.placing ? 'hd-placing' : '';
    ui.hint.hidden = !isOpen || !view.placing;

    if (!isOpen) return;

    var held = view.placing ? itemOf(view.placing) : null;

    ui.hint.textContent = held ? say('placeHint', held.name) : '';
    ui.title.textContent = say('title');
    ui.close.title = say('close');
    ui.search.placeholder = say('search');
    ui.can.textContent = say('canMake');
    ui.can.classList.toggle('hd-on', isOnlyMakeable);
    ui.sizeName.textContent = say('size');
    ui.back.textContent = say('backHint');
    if (ui.doc.activeElement !== ui.slider) ui.slider.value = size;
    sizeTiles();
    drawTabs(ui);
    drawBag(ui);
    drawGrid(ui);
    drawInfo(ui);
  }

  function drawTabs(ui) {
    var tabs = ['All'];

    TABS.forEach(function (name) {
      if (items.some(function (item) { return item.tab === name; })) tabs.push(name);
    });

    if (tabs.indexOf(tab) < 0) tab = 'All';

    ui.tabs.replaceChildren();
    tabs.forEach(function (name) {
      var button = ui.el('button', name === tab ? 'hd-on' : '', ui.tabs);

      button.dataset.tab = name;
      button.textContent = say('tab' + name);
    });
  }

  function drawBag(ui) {
    ui.bag.replaceChildren();
    view.mats.forEach(function (material) {
      var chip = ui.el('span', 'hd-m', ui.bag);

      chip.title = material.name;
      picture(chip, material.icon);
      chip.append(String(material.n));
    });
  }

  function drawGrid(ui) {
    var found = items.filter(matches);
    var scrolled = ui.grid.scrollTop;

    if (!found.some(function (item) { return keyOf(item) === selected; })) selected = found.length ? keyOf(found[0]) : 0;

    ui.grid.replaceChildren();
    found.slice(0, drawnLimit).forEach(function (item) {
      var look = lookOf(item);
      var tile = ui.el('div', 'hd-t' + (canMake(item) ? ' hd-ok' : '') + (keyOf(item) === selected ? ' hd-sel' : ''), ui.grid);

      tile.dataset.id = keyOf(item);
      tile.title = item.name + '\n' + item.about;
      picture(tile, look.icon, 'hd-pic');
      ui.el('b', '', tile).textContent = item.name;

      var costs = ui.el('div', 'hd-c', tile);

      look.cost.forEach(function (cost) {
        var chip = ui.el('span', owned(cost[0]) < cost[1] ? 'hd-no' : '', costs);

        picture(chip, materialOf(cost[0]).icon);
        chip.append(String(cost[1]));
      });

      if (item.looks.length > 1) ui.el('span', 'hd-n', tile).textContent = sayCount('looks', item.looks.length);
    });

    if (!found.length) ui.el('p', 'hd-empty', ui.grid).textContent = say('nothing');

    ui.grid.scrollTop = scrolled;
  }

  function drawInfo(ui) {
    var item = itemOf(selected);

    ui.info.replaceChildren();

    if (!item) return;

    var shown = lookOf(item);

    picture(ui.info, shown.icon);

    var side = ui.el('div', '', ui.info);

    ui.el('h3', '', side).textContent = item.name;
    ui.el('p', '', side).textContent = say('on' + item.on) + (item.power ? ' \u00b7 ' + say('power') : '');
    ui.el('p', '', side).textContent = item.about;

    if (item.looks.length > 1) {
      var isNamed = hasVersions(item);
      var swatches = ui.el('div', 'hd-sw' + (isNamed ? ' hd-names' : ''), side);

      item.looks.forEach(function (look, index) {
        var button = ui.el('button', look === shown ? 'hd-on' : '', swatches);

        button.dataset.look = index;
        button.title = look.name;
        if (isNamed) button.textContent = look.name;
        if (look.color) button.style.background = look.color;
      });
    }

    var need = ui.el('div', 'hd-need', side);

    shown.cost.forEach(function (cost) {
      var material = materialOf(cost[0]);
      var chip = ui.el('span', 'hd-m' + (material.n < cost[1] ? ' hd-no' : ''), need);

      picture(chip, material.icon);
      chip.append(material.name + ' ' + material.n + '/' + cost[1]);
    });

    var go = ui.el('button', 'hd-go', side);

    go.disabled = !canMake(item);
    go.textContent = say(go.disabled ? 'short' : 'place');
  }

  function isPlaced() {
    return !!placed && placed.frame.isConnected && placed.frame.contentDocument === placed.doc && placed.node.isConnected;
  }

  function onPlanningPage(doc, frame) {
    if (!view || isPlaced() || !doc.body) return;

    var old = doc.getElementById(ROOT_ID);

    if (old) old.remove();

    // The page the search box was in is gone, and it sent no blur.
    typing(false);
    etk.addStyle(doc, STYLE_ID, CSS);
    placed = build(doc);
    placed.frame = frame;
    doc.body.appendChild(placed.node);
    draw();
  }

  function show(next) {
    var wasOpen = !!view && view.open;

    view = next;

    if (!view) {
      stopTyping();
      if (placed) placed.node.remove();
      placed = null;

      return;
    }

    // A size just picked with the slider stands until the plugin's own value changes.
    if (view.size !== sizeSent) {
      sizeSent = view.size;
      size = view.size;
    }

    if (wasOpen && !view.open) stopTyping();

    if (isPlaced()) draw();
    else if (pageWatch) pageWatch.refresh();
  }

  // The plugin sends the list just before the view that needs it, so nothing is drawn here.
  function list(next) {
    items = next;
  }

  window.__homedecor = { list: list, show: show, stopTyping: stopTyping };

  (window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(function (toolkit) {
    etk = toolkit;
    pageWatch = etk.watchPages(PLANNING_PAGE, onPlanningPage, { everyCheck: true });
    send('ready');
  });
})();
