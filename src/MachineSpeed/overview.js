// Machine Speed's Machines window. Runs in Root.html, the document every game page iframe sits in. Draws the window over
// all of them: the machines at home with their times on one tab, the speeds and amounts on the other. It also puts a button
// in the HUD's tool column with two counts, machines working and machines that need the player. Talks to the plugin
// through Exiled's Toolkit ("slmod|machinespeed|<verb>") and is driven by window.__slmachineoverview. The plugin sends
// only what changed (OverviewView.cs), and only the cards that changed are drawn again.
(function () {
  if (window.__slmachineoverview) return;

  var PREFIX = 'slmod|machinespeed|';
  var HUD_CLASS = 'mso-hud-btn';
  var HUD_STYLE_ID = 'mso-hud-style';
  // The Machines button's place in the HUD's tool column when Exiled's Toolkit lays it out in columns of four.
  var DOCK_ORDER = '50';
  // The name the window is handed to the Toolkit's UI size with, so Machine Speed's own UiScale setting sizes it.
  var UI_SIZE_NAME = 'MachineSpeed';
  var BUSY_TIMEOUT_MS = 5000;
  // How many cards are drawn at first, and how many more each time the list is scrolled near its end.
  var CARD_STEP = 48;
  var SVG_NS = 'http://www.w3.org/2000/svg';
  // A gear, drawn on the 24-unit grid the game's HUD icons use.
  var GEAR_PATH = 'M19.14 12.94c.04-.3.06-.61.06-.94 0-.32-.02-.64-.07-.94l2.03-1.58c.18-.14.23-.41.12-.61l-1.92-3.32c-.12-.22-.37-.29-.59-.22l-2.39.96c-.5-.38-1.03-.7-1.62-.94l-.36-2.54c-.04-.24-.24-.41-.48-.41h-3.84c-.24 0-.43.17-.47.41l-.36 2.54c-.59.24-1.13.57-1.62.94l-2.39-.96c-.22-.08-.47 0-.59.22L2.74 8.87c-.12.21-.08.47.12.61l2.03 1.58c-.05.3-.09.63-.09.94s.02.64.07.94l-2.03 1.58c-.18.14-.23.41-.12.61l1.92 3.32c.12.22.37.29.59.22l2.39-.96c.5.38 1.03.7 1.62.94l.36 2.54c.05.24.24.41.48.41h3.84c.24 0 .44-.17.47-.41l.36-2.54c.59-.24 1.13-.56 1.62-.94l2.39.96c.22.08.47 0 .59-.22l1.92-3.32c.12-.22.07-.47-.12-.61l-2.01-1.58zM12 15.6c-1.98 0-3.6-1.62-3.6-3.6s1.62-3.6 3.6-3.6 3.6 1.62 3.6 3.6-1.62 3.6-3.6 3.6z';
  var TABS = [['machines', 'title'], ['settings', 'tabSettings']];
  var GROUPS = ['needs', 'working', 'idle'];
  var SHOWS = ['all'].concat(GROUPS);
  var KINDS = ['cook', 'brew', 'plants', 'shredder', 'press', 'feed', 'dye', 'compost', 'drone', 'generator'];
  // Generators have no speed setting, so the plugin sends no picture for them with the speeds.
  var GENERATOR_ICON = 'Res/Furniture/UI_Item_Icon_Furnit_M_900200101.png';
  var PRESETS = ['Custom', 'Default', 'Relaxed', 'Fast', 'Instant'];
  var TOP_SPEED = 100000;
  var PRESET_SPEED = { Default: 1, Relaxed: 2, Fast: 5, Instant: TOP_SPEED };
  // What minus and plus step through. A value typed into the config in between goes to its nearest neighbour.
  var SPEED_STEPS = [0.25, 0.5, 0.75, 1, 1.5, 2, 3, 5, 10, 20, 50, 100, 1000, TOP_SPEED];
  var FUEL_STEPS = [0, 0.25, 0.5, 0.75, 1, 1.5, 2, 3, 5, 10, 20];
  var AMOUNT_STEPS = [0, 0.1, 0.25, 0.5, 0.75, 1, 1.25, 1.5, 2, 3, 5, 10, 20, 50, 100];
  // How low an amount goes. The ones not listed stop at 1.
  var AMOUNT_LEAST = { RobotCharging: 0.1, FridgeStrength: 0.1, EquipmentWear: 0 };
  var PRICE_STEPS = [0.01, 0.05, 0.1, 0.25, 0.5, 0.75, 1, 1.5, 2, 3, 5, 10, 20, 50, 100, 1000];
  var STATE_TONE = { finished: 'good', outoffuel: 'bad', paused: 'warn' };

  var LOCAL = {
    tab: function (tab) { state.tab = tab; render(); },
    show: function (show) { state.show = show; restartMachines(); },
    kind: function (kind) { state.kind = kind; restartMachines(); },
    clearfind: function () { state.find = ''; ui.find.value = ''; restartMachines(); }
  };

  var state = {
    data: emptyData(), rows: Object.create(null), isOpen: false, isLive: false, title: 'Machines', tip: '', working: 0, needs: 0,
    tab: 'machines', show: 'all', kind: '', find: '', shown: CARD_STEP, typing: null
  };
  var ui = null;
  var isBusy = false;
  var busyTimer = 0;
  var hasReportedHudPlaced = false;

  // The Toolkit's page API (window.ExiledToolkit). The game can run its script after this one, so this stays null
  // until it has; the HUD button and the messages to the plugin start then.
  var etk = null;
  // The Machines button in the HUD's tool column. The Toolkit keeps it there and writes changes into it in place.
  var hud = null;
  // Every button the Toolkit has put in a HUD page, each carrying this script's working count badge.
  var hudNodes = [];

  function emptyData() {
    return { home: false, points: null, order: [], speeds: null };
  }

  // The plugin sends the words in the game's language before every call, so a missing one is a bug; its key shows.
  function say(key) {
    var words = window.__slmachineoverviewWords || {};
    var text = words[key] || key;

    for (var i = 1; i < arguments.length; i++) text = text.split('{' + (i - 1) + '}').join(String(arguments[i]));

    return text;
  }

  function count(key, n) {
    return window.ExiledText.countNamed(window.__slmachineoverviewWords || {}, key, n);
  }

  // Through the Toolkit's bridge. Nothing goes before its page API is there; the page says it is ready once it is.
  function send(message) {
    if (etk) etk.send(PREFIX, message);
  }

  // The game keeps the web view's keyboard off, so the plugin turns it on while a text box has focus.
  function typing(box) {
    if (state.typing === box) return;

    state.typing = box;
    send('focus|' + (box ? '1' : '0'));
  }

  // One press at a time: a double click would otherwise ask twice. Every press is answered by a status line, which
  // frees the buttons; the timer frees them anyway if that answer never comes.
  function sendAction(message) {
    if (isBusy) return;

    isBusy = true;
    clearTimeout(busyTimer);
    busyTimer = setTimeout(clearBusy, BUSY_TIMEOUT_MS);
    send(message);
  }

  function clearBusy() {
    isBusy = false;
    clearTimeout(busyTimer);
  }

  // ---------- pieces ----------

  // The shared look, which the plugin sends ahead of this script.
  function look() {
    return window.ExiledLook;
  }

  function el(tag, className, content) {
    return look().el(document, tag, className, content);
  }

  function put(parent) {
    for (var i = 1; i < arguments.length; i++) {
      if (arguments[i]) parent.appendChild(arguments[i]);
    }

    return parent;
  }

  function write(node, content) {
    look().text(node, content);

    return node;
  }

  // Words that stay the same until the game's language changes. drawWords writes them.
  function word(node, key) {
    ui.words.push([node, key]);

    return node;
  }

  function drawWords() {
    ui.words.forEach(function (pair) {
      if (pair[0].tagName === 'INPUT') look().attr(pair[0], 'placeholder', say(pair[1]));
      else write(pair[0], say(pair[1]));
    });
  }

  function act(node, action, args) {
    look().attr(node, 'data-act', action);
    look().attr(node, 'data-args', args);

    return node;
  }

  function textBox(field, key) {
    var input = el('input');

    input.setAttribute('data-field', field);

    return word(input, key);
  }

  // An icon in a box of a fixed size. Without a picture, or with a broken one, the box shows the name's first letter.
  function pic(size) {
    var node = el('span', 'mso-pic ' + size);

    node.msSize = size;
    node.msImg = node.appendChild(el('img'));

    return node;
  }

  function drawPic(node, item) {
    var src = item && item.icon || '';
    var letter = item ? String(item.name || '?').charAt(0).toUpperCase() : '';

    if (node.msSrc === src && node.msLetter === letter) return node;

    node.msSrc = src;
    node.msLetter = letter;
    look().cls(node, 'mso-pic ' + node.msSize + (src ? '' : ' none'));
    look().attr(node, 'data-letter', letter);
    look().img(node.msImg, src);

    return node;
  }

  function onBrokenPicture(e) {
    var box = e.target && e.target.tagName === 'IMG' && e.target.parentNode;

    if (box && box.msSize) look().cls(box, 'mso-pic ' + box.msSize + ' none');
  }

  function drawPill(node, content, tone) {
    look().show(node, !!content);
    look().cls(node, 'ex-pill' + (tone ? ' ' + tone : ''));
    write(node, content);
  }

  function drawSwitch(node, isOn) {
    look().cls(node, 'ex-sw' + (isOn ? ' on' : ''));
  }

  // One line of the Settings tab.
  function settingRow(key, note, control) {
    return put(el('div', 'mso-setrow'), put(el('div', 'mso-lbl'), word(el('b'), key), note ? word(el('small'), note) : null), control);
  }

  function svg(path) {
    var node = document.createElementNS(SVG_NS, 'svg');
    var shape = document.createElementNS(SVG_NS, 'path');

    node.setAttribute('viewBox', '0 0 24 24');
    shape.setAttribute('d', path);
    shape.setAttribute('fill', 'currentColor');
    node.appendChild(shape);

    return node;
  }

  var CSS = [
    '#mso-root{z-index:2147483000}',
    '.mso-win{width:min(1400px,96vw);height:min(800px,92vh)}',
    '.mso-sub{display:flex;gap:12px}.mso-sub span:empty{display:none}',
    '.mso-tabs{gap:4px;margin:0 6px 0 4px;border-radius:9px;overflow:hidden}',
    '.mso-tabs .ex-tab{flex:none;min-width:104px;padding:0 14px}',
    '.mso-pic{position:relative;display:inline-flex;align-items:center;justify-content:center;flex:none;color:#a9a196;font-weight:700}',
    '.mso-pic img{width:100%;height:100%;object-fit:contain}',
    '.mso-pic.none img{display:none}',
    '.mso-pic.none::after{content:attr(data-letter)}',
    '.p26{width:26px;height:26px}.p34{width:34px;height:34px}.p52{width:52px;height:52px;font-size:20px}',
    '.mso-clear{min-width:22px;height:22px;padding:0;border-radius:6px;font-size:12px}',
    // The left column
    '.mso-left{width:270px}',
    '.mso-left .ex-scroll{display:flex;flex-direction:column;gap:10px}.mso-left .ex-scroll>*{flex:none}',
    '.mso-box{display:flex;flex-direction:column;gap:4px;padding:12px;border-radius:10px;background:#14181b}',
    '.mso-box>b{font-size:26px;line-height:32px}',
    '.mso-next{display:flex;align-items:center;gap:10px}',
    '.mso-kinds{display:flex;flex-direction:column;gap:4px}',
    '.mso-kind{width:100%;border:0;color:inherit;font:inherit;text-align:left}',
    '.mso-kind.on,.mso-kind.act.on:hover{background:#ffc933;color:#17110a}.mso-kind.on small,.mso-kind.on .mso-n{color:#4b3a10}',
    '.mso-kind .ex-two>*{white-space:normal}',
    '.mso-n{font-weight:700;color:#a9a196}',
    '.mso-kind .ex-pill{min-width:20px;justify-content:center;text-align:center}',
    // The machines
    '.mso-bar{display:flex;align-items:center;gap:10px;flex:none;flex-wrap:wrap;padding-right:8px}',
    '.mso-bar .ex-chips{padding:0}',
    '.mso-bar .ex-find{flex:1;min-width:200px}',
    '.mso-list{padding-bottom:12px}',
    '.mso-sect{margin-bottom:14px}.mso-sect .ex-h{min-height:28px;margin-bottom:6px}',
    '.mso-cards{display:grid;grid-template-columns:repeat(auto-fill,minmax(330px,1fr));gap:8px}',
    '.mso-card{display:flex;flex-direction:column;gap:8px;min-width:0}',
    '.mso-card.needs{background:#2a2119}',
    '.mso-line{display:flex;align-items:center;gap:10px;min-width:0}',
    '.mso-line .ex-pill{flex:none;align-self:flex-start}',
    '.mso-name>*{white-space:normal}.mso-name b{font-size:14px}',
    '.mso-made{gap:8px;min-height:26px}.mso-made span:last-child{min-width:0}',
    '.mso-card .ex-bar{height:6px;border-radius:3px}',
    '.mso-end{margin-top:auto;justify-content:space-between}',
    '.mso-time{min-width:0}.mso-time b{font-size:16px}.mso-time b,.mso-time small{display:block}.mso-time small{color:#a9a196;font-size:12px}',
    '.mso-do{display:flex;flex-direction:column;align-items:flex-end;gap:3px;flex:none;max-width:60%}',
    '.mso-do small{color:#ff8a78;font-size:12px;text-align:right}',
    '.mso-do button{height:32px;padding:0 12px;font-size:13px}.mso-do button em{margin-left:8px;font-style:normal;font-weight:400}.mso-do button em:empty{display:none}',
    // The speeds
    '.mso-speeds{flex-direction:row;gap:0;padding:0}',
    '.mso-half{display:flex;flex-direction:column;flex:1;min-width:0;min-height:0;padding:10px 4px 0 12px;gap:8px}',
    '.mso-half+.mso-half{border-left:1px solid #ffffff1c}',
    '.mso-set{display:flex;flex-direction:column;gap:6px;padding-bottom:12px}.mso-set>*{flex:none}',
    '.mso-set .mso-note{color:#a9a196;font-size:12px;margin-bottom:4px}.mso-set .ex-chips{padding:0}',
    '.mso-gap{margin-top:12px}',
    '.mso-setrow{display:flex;align-items:center;gap:12px;min-height:44px;padding:6px 12px;border-radius:8px;background:#211b16}',
    '.mso-lbl{flex:1;min-width:0}.mso-lbl b,.mso-lbl small{display:block}.mso-lbl small{color:#a9a196;font-size:12px}',
    '.mso-setrow .ex-step b{min-width:64px}.mso-setrow .ex-sw{flex:none}'
  ].join('\n');

  function build() {
    if (ui && document.body.contains(ui.root)) return;

    var root = el('div', 'ex-ui ex-mask');

    root.id = 'mso-root';
    root.style.display = 'none';
    ui = {
      root: root, win: el('div', 'ex-win mso-win unity-interactive'), atHome: el('span'), needYou: el('span', 'ex-warn'), tabs: el('div', 'ex-tabs mso-tabs'),
      status: el('div', 'ex-say'), words: [], seenWords: null
    };

    put(ui.win,
      put(el('div', 'ex-head'), put(el('div', 'ex-logo'), svg(GEAR_PATH)),
        put(el('div'), word(el('div', 'ex-title'), 'title'), put(el('div', 'ex-sub mso-sub'), ui.atHome, ui.needYou)), el('div', 'ex-gap'),
        ui.tabs, act(el('button', 'ex-x', 'X'), 'close')),
      put(el('div', 'ex-cols'), ui.away = word(el('div', 'ex-note'), 'away'), buildLeft(), buildMachines(), buildSettings()),
      put(el('div', 'ex-foot'), ui.status, put(el('span'), document.createTextNode('Esc '), word(el('span'), 'toClose'))));
    root.appendChild(ui.win);
    document.body.appendChild(root);

    root.addEventListener('click', onClick);
    root.addEventListener('input', onInput);
    root.addEventListener('focusin', function (e) { typing(e.target.tagName === 'INPUT' ? e.target : null); });
    root.addEventListener('focusout', function () { typing(null); });
    // Clicks inside the window must not reach the game pages underneath; the mask itself closes nothing on purpose.
    root.addEventListener('mousedown', function (e) { e.stopPropagation(); });
    // Error events do not bubble, so they are caught on the way down.
    root.addEventListener('error', onBrokenPicture, true);

    if (etk) dressWindow();
  }

  // The window's style, and the player's UI size from the Toolkit. The full-screen mask always fills the screen, so the
  // window on it is what must fit. A window drawn before the Toolkit arrived gets both when it does.
  function dressWindow() {
    look().dress(document);
    etk.addStyle(document, 'mso-style', CSS);
    etk.size(ui.root, { mod: UI_SIZE_NAME, fit: ui.win });
  }

  function onClick(e) {
    var target = e.target.closest('[data-act]');

    if (!target) return;

    e.stopPropagation();

    if (target.disabled) return;

    var action = target.getAttribute('data-act');
    var args = target.getAttribute('data-args');

    if (LOCAL[action]) LOCAL[action](args);
    // Shutting the window gets no status line back, so it must not hold the buttons busy.
    else if (action === 'close') send(action);
    else sendAction(args ? action + '|' + args : action);
  }

  function onInput(e) {
    if (e.target !== ui.find) return;

    state.find = e.target.value;
    restartMachines();
  }

  // ---------- drawing ----------

  // Everything the open tab shows.
  function render() {
    var words = window.__slmachineoverviewWords;
    var isMachines = state.tab === 'machines';

    if (ui.seenWords !== words) {
      ui.seenWords = words;
      drawWords();
    }

    look().list(ui.tabs, TABS, String, function (tab) { return act(el('button'), 'tab', tab[0]); }, function (node, tab) {
      look().cls(node, 'ex-tab' + (state.tab === tab[0] ? ' on' : ''));
      write(node, say(tab[1]));
    });
    look().show(ui.away, isMachines && !state.data.home);
    look().show(ui.left, isMachines && state.data.home);
    look().show(ui.machines, isMachines && state.data.home);
    look().show(ui.settings, !isMachines);
    drawParts(null);
  }

  // Draws what shows the parts of the view named in `changed`, or everything for null. Only the open tab is drawn.
  function drawParts(changed) {
    function has(part) {
      return !changed || changed[part] !== undefined;
    }

    var areRowsNew = has('rows') || has('order');

    if (areRowsNew) sortOut();
    if (areRowsNew) drawTitle();
    if (state.tab === 'settings') {
      if (has('speeds')) drawSettings();

      return;
    }

    if (!state.data.home) return;
    if (has('points')) drawPoints();
    if (areRowsNew) drawNext();
    if (areRowsNew || has('speeds')) drawKinds();
    if (areRowsNew) drawMachines();
  }

  // Counts the machines once for everything that shows a count.
  function sortOut() {
    var sorted = { list: [], groups: { all: 0, needs: 0, working: 0, idle: 0 }, kinds: {}, collect: 0, next: null };

    state.data.order.forEach(function (key) {
      var row = state.rows[key];

      if (!row) return;

      var kind = sorted.kinds[row.kind] = sorted.kinds[row.kind] || { all: 0, needs: 0 };

      sorted.list.push(row);
      sorted.groups.all++;
      sorted.groups[row.group]++;
      kind.all++;

      if (row.group === 'needs') kind.needs++;
      if (row.collect) sorted.collect++;
      // The plugin puts the working machines in the order they finish.
      if (!sorted.next && row.state === 'running' && row.time) sorted.next = row;
    });
    state.sorted = sorted;
  }

  function drawTitle() {
    var groups = state.sorted.groups;

    write(ui.atHome, state.data.home ? count('atHome', groups.all) : '');
    write(ui.needYou, groups.needs > 0 ? count('needYou', groups.needs) : '');
  }

  // ===== The left column: survival points, what finishes next, the kinds of machine =====

  function buildLeft() {
    ui.points = el('b');
    ui.pointsBox = put(el('div', 'mso-box'), word(el('span', 'ex-soft'), 'points'), ui.points);
    ui.nextPic = pic('p34');
    ui.nextName = el('b');
    ui.nextTime = el('small');
    ui.nextLine = put(el('div', 'mso-next'), ui.nextPic, put(el('div', 'ex-two mso-name'), ui.nextName, ui.nextTime));
    ui.nextNone = word(el('div', 'ex-soft'), 'nothingRunning');
    ui.kinds = el('div', 'mso-kinds');

    return ui.left = put(el('div', 'ex-side mso-left'), put(el('div', 'ex-scroll'),
      ui.pointsBox,
      put(el('div', 'mso-box'), word(el('span', 'ex-soft'), 'nextDone'), ui.nextLine, ui.nextNone),
      put(el('div', 'ex-h'), word(el('span'), 'kinds')), ui.kinds));
  }

  function drawPoints() {
    look().show(ui.pointsBox, state.data.points !== null);
    write(ui.points, state.data.points === null ? '' : window.ExiledText.number(state.data.points));
  }

  function drawNext() {
    var row = state.sorted.next;

    look().show(ui.nextLine, !!row);
    look().show(ui.nextNone, !row);

    if (!row) return;

    drawPic(ui.nextPic, row);
    write(ui.nextName, row.name);
    write(ui.nextTime, row.time.main.value + ' ' + row.time.main.word);
  }

  function drawKinds() {
    var kinds = state.sorted.kinds;
    var paces = {};

    if (state.kind && !kinds[state.kind]) state.kind = '';
    if (state.data.speeds) state.data.speeds.machines.forEach(function (machine) { paces[machine.kind] = machine; });

    look().list(ui.kinds, [''].concat(KINDS.filter(function (kind) { return kinds[kind]; })), String, makeKind, function (node, kind) {
      var has = kind ? kinds[kind] : state.sorted.groups;
      var pace = paces[kind];

      look().cls(node, 'ex-row act mso-kind' + (state.kind === kind ? ' on' : ''));
      look().show(node.msBits.pic, !!kind);

      if (kind) drawPic(node.msBits.pic, { icon: pace ? pace.icon : GENERATOR_ICON, name: say('kind.' + kind) });

      write(node.msBits.name, say(kind ? 'kind.' + kind : 'allMachines'));
      write(node.msBits.pace, pace ? times(pace.now) : '');
      drawPill(node.msBits.needs, has.needs > 0 ? String(has.needs) : '', 'warn');
      write(node.msBits.count, String(has.all));
    });
  }

  function makeKind(kind) {
    var node = act(el('button'), 'kind', kind);
    var bits = node.msBits = { pic: pic('p26'), name: el('span'), pace: el('small'), needs: el('span', 'ex-pill'), count: el('span', 'mso-n') };

    return put(node, bits.pic, put(el('div', 'ex-two'), bits.name, bits.pace), bits.needs, bits.count);
  }

  // ===== The machines =====

  function buildMachines() {
    ui.find = textBox('find', 'find');
    ui.findClear = act(el('button', 'ex-btn mso-clear', 'X'), 'clearfind');
    ui.shows = el('div', 'ex-chips');
    ui.collectAll = act(word(el('button', 'ex-btn on'), 'collectAll'), 'collectall');
    ui.empty = el('div', 'ex-note');
    ui.sects = GROUPS.map(function (group) {
      var sect = { group: group, count: el('em'), cards: el('div', 'mso-cards') };

      sect.root = put(el('div', 'mso-sect'), put(el('div', 'ex-h'), word(el('span'), group), sect.count), sect.cards);

      return sect;
    });
    ui.list = el('div', 'ex-scroll mso-list');
    put(ui.list, ui.empty);
    ui.sects.forEach(function (sect) { put(ui.list, sect.root); });
    ui.grow = look().grow(ui.list, function () {
      if (state.shown >= state.found) return;

      state.shown += CARD_STEP;
      drawMachines();
    });

    return ui.machines = put(el('div', 'ex-main'),
      put(el('div', 'mso-bar'), ui.shows, put(el('div', 'ex-find'), ui.find, ui.findClear), ui.collectAll), ui.list);
  }

  // Another filter or another search: the list starts again from the top.
  function restartMachines() {
    state.shown = CARD_STEP;
    ui.list.scrollTop = 0;
    drawKinds();
    drawMachines();
  }

  function isFound(row, find) {
    if (state.show !== 'all' && row.group !== state.show) return false;
    if (state.kind && row.kind !== state.kind) return false;

    return !find || (row.name + '\n' + row.product + '\n' + row.room + '\n' + say('kind.' + row.kind)).toLowerCase().indexOf(find) >= 0;
  }

  function drawMachines() {
    var find = state.find.trim().toLowerCase();
    var groups = state.sorted.groups;
    var found = { needs: [], working: [], idle: [] };
    var room = state.shown;

    look().list(ui.shows, SHOWS, String, function (show) { return put(act(el('button'), 'show', show), el('span'), el('b')); }, function (node, show) {
      look().cls(node, 'ex-chip' + (show === 'needs' && groups.needs > 0 ? ' warn' : '') + (state.show === show ? ' on' : ''));
      write(node.firstChild, say(show));
      write(node.lastChild, String(groups[show]));
    });
    look().show(ui.findClear, state.find !== '');
    look().show(ui.collectAll, state.sorted.collect > 1);

    state.sorted.list.forEach(function (row) { if (isFound(row, find)) found[row.group].push(row); });
    state.found = found.needs.length + found.working.length + found.idle.length;

    look().show(ui.empty, state.found === 0);
    write(ui.empty, say(groups.all > 0 ? 'noMatch' : 'noMachines'));

    ui.sects.forEach(function (sect) {
      var rows = found[sect.group];
      var drawn = rows.slice(0, room);

      room -= drawn.length;
      look().show(sect.root, drawn.length > 0);
      write(sect.count, String(rows.length));
      look().list(sect.cards, drawn, function (row) { return row.key; }, makeCard, drawCard);
    });

    ui.grow.again();
  }

  function makeCard() {
    var node = el('div');
    var bits = node.msBits = {
      pic: pic('p52'), name: el('b'), room: el('small'), pill: el('span', 'ex-pill'), made: el('div', 'mso-line mso-made'), madePic: pic('p26'), product: el('span'),
      bar: put(el('div', 'ex-bar'), el('i')), end: el('div', 'mso-line mso-end'), time: el('b'), other: el('small'), hint: el('small'), button: el('button', 'ex-go'),
      label: el('span'), cost: el('em'), why: el('small')
    };

    return put(node,
      put(el('div', 'mso-line'), bits.pic, put(el('div', 'ex-two mso-name'), bits.name, bits.room), bits.pill),
      put(bits.made, bits.madePic, bits.product), bits.bar,
      put(bits.end, put(el('div', 'mso-time'), bits.time, bits.other, bits.hint), put(el('div', 'mso-do'), put(bits.button, bits.label, bits.cost), bits.why)));
  }

  // The plugin sends a new object for a machine only when something about it changed, so the same one needs no drawing.
  function drawCard(node, row) {
    if (node.msRow === row && node.msWords === ui.seenWords) return;

    node.msRow = row;
    node.msWords = ui.seenWords;

    var bits = node.msBits;
    var other = row.time && row.time.other;
    var rush = row.rush;

    look().cls(node, 'ex-card mso-card' + (row.group === 'needs' ? ' needs' : ''));
    drawPic(bits.pic, row);
    write(bits.name, row.name);
    write(bits.room, row.room);
    look().show(bits.room, !!row.room);
    drawPill(bits.pill, row.stateText, STATE_TONE[row.state]);
    look().show(bits.made, !!row.product);
    look().show(bits.madePic, !!row.productIcon);
    drawPic(bits.madePic, { icon: row.productIcon, name: row.product });
    write(bits.product, row.product);
    look().show(bits.bar, row.progress !== null);

    if (row.progress !== null) look().bar(bits.bar, row.progress);

    write(bits.time, row.time ? row.time.main.value + ' ' + row.time.main.word : '');
    write(bits.other, other ? other.value + ' ' + other.word : '');
    write(bits.hint, row.hint);
    look().show(bits.time, !!row.time);
    look().show(bits.other, !!other);
    look().show(bits.hint, !!row.hint);
    look().show(bits.end, !!(row.time || row.hint || rush || row.collect));

    look().show(bits.button, !!(rush || row.collect));
    look().off(bits.button, !!rush && !rush.ok);
    look().cls(bits.button, 'ex-go' + (row.collect ? '' : ' alt'));
    act(bits.button, row.collect ? 'collect' : rush ? 'rush' : null, row.collect || rush ? row.key : null);
    write(bits.label, row.collect ? say('collect') : rush ? say('rush') : '');
    write(bits.cost, rush ? count('cost', rush.cost) : '');
    write(bits.why, rush ? rush.why : '');
    look().show(bits.why, !!(rush && rush.why));
  }

  // ===== The Settings tab =====

  function buildSettings() {
    ui.presets = el('div', 'ex-chips');
    ui.paces = el('div', 'mso-kinds');
    ui.amounts = el('div', 'mso-kinds');
    ui.fuel = stepper();
    ui.price = stepper();
    ui.autoStart = el('button', 'ex-sw');
    ui.follow = el('button', 'ex-sw');
    ui.toasts = el('button', 'ex-sw');
    ui.clock = el('button', 'ex-sw');

    return ui.settings = put(el('div', 'ex-main mso-speeds'),
      put(el('div', 'mso-half'), put(el('div', 'ex-scroll mso-set'),
        put(el('div', 'ex-h'), word(el('span'), 'preset')), ui.presets, word(el('div', 'mso-note'), 'presetNote'),
        put(el('div', 'ex-h mso-gap'), word(el('span'), 'speeds')), word(el('div', 'mso-note'), 'speedsNote'), ui.paces)),
      put(el('div', 'mso-half'), put(el('div', 'ex-scroll mso-set'),
        put(el('div', 'ex-h'), word(el('span'), 'amounts')), word(el('div', 'mso-note'), 'amountsNote'), ui.amounts)),
      put(el('div', 'mso-half'), put(el('div', 'ex-scroll mso-set'),
        put(el('div', 'ex-h'), word(el('span'), 'options')),
        settingRow('fuel', 'fuelNote', ui.fuel), settingRow('rushPrice', 'rushPriceNote', ui.price),
        settingRow('autoStart', 'autoStartNote', ui.autoStart), settingRow('follow', 'followNote', ui.follow),
        settingRow('toasts', 'toastsNote', ui.toasts), settingRow('clock', 'clockNote', ui.clock))));
  }

  function stepper() {
    var node = el('div', 'ex-step');

    node.msLess = el('button', 'ex-btn', '-');
    node.msSay = el('b');
    node.msMore = el('button', 'ex-btn', '+');

    return put(node, node.msLess, node.msSay, node.msMore);
  }

  // Minus and plus send the next value down and up the steps.
  function drawStepper(node, name, steps, value, words, isOff) {
    var less = null;
    var more = null;

    steps.forEach(function (step) {
      if (step < value) less = step;
      if (more === null && step > value) more = step;
    });
    write(node.msSay, words);
    drawStep(node.msLess, name, less, isOff);
    drawStep(node.msMore, name, more, isOff);
  }

  function drawStep(node, name, value, isOff) {
    act(node, 'set', name + '|' + value);
    look().off(node, isOff || value === null);
  }

  // The top speed finishes any job at once, which says more than its number.
  function times(speed) {
    return speed >= TOP_SPEED ? say('Instant') : window.ExiledText.number(speed) + 'x';
  }

  function drawSettings() {
    var speeds = state.data.speeds;

    if (!speeds) return;

    var isCustom = speeds.preset === 'Custom';

    look().list(ui.presets, PRESETS, String, function (preset) { return put(act(el('button'), 'set', 'preset|' + preset), el('span'), el('b')); }, function (node, preset) {
      look().cls(node, 'ex-chip' + (speeds.preset === preset ? ' on' : ''));
      write(node.firstChild, say(preset));
      write(node.lastChild, PRESET_SPEED[preset] < TOP_SPEED ? times(PRESET_SPEED[preset]) : '');
    });
    look().list(ui.paces, speeds.machines, function (machine) { return machine.kind; }, makePace, function (node, machine) {
      var bits = node.msBits;
      var own = isCustom ? machine.own : PRESET_SPEED[speeds.preset] || machine.now;

      drawPic(bits.pic, { icon: machine.icon, name: say('kind.' + machine.kind) });
      write(bits.name, say('kind.' + machine.kind));
      write(bits.now, machine.now === own ? '' : say('runsAt', times(machine.now)));
      look().show(bits.now, machine.now !== own);
      drawStepper(bits.step, 'speed|' + machine.kind, SPEED_STEPS, own, times(own), !isCustom);
    });
    look().list(ui.amounts, speeds.amounts, function (amount) { return amount.name; }, makeAmount, function (node, amount) {
      write(node.msBits.name, say(amount.name));
      write(node.msBits.note, say(amount.name + 'Note'));
      drawStepper(node.msBits.step, amount.name, stepsFrom(AMOUNT_LEAST[amount.name]), amount.value, window.ExiledText.number(amount.value) + 'x');
    });

    drawStepper(ui.fuel, 'fuel', FUEL_STEPS, speeds.fuel, speeds.fuel > 0 ? times(speeds.fuel) : say('none'));
    drawStepper(ui.price, 'rushprice', PRICE_STEPS, speeds.price, window.ExiledText.number(speeds.price));
    drawOption(ui.autoStart, 'ShredderAutoStart', speeds.autoStart);
    drawOption(ui.follow, 'FollowDayLength', speeds.follow);
    drawOption(ui.toasts, 'Toasts', speeds.toasts);
    drawOption(ui.clock, 'FinishClock', speeds.clock);
  }

  function makePace() {
    var node = el('div', 'mso-setrow');
    var bits = node.msBits = { pic: pic('p34'), name: el('b'), now: el('small'), step: stepper() };

    return put(node, bits.pic, put(el('div', 'mso-lbl'), bits.name, bits.now), bits.step);
  }

  function makeAmount() {
    var node = el('div', 'mso-setrow');
    var bits = node.msBits = { name: el('b'), note: el('small'), step: stepper() };

    return put(node, put(el('div', 'mso-lbl'), bits.name, bits.note), bits.step);
  }

  function stepsFrom(least) {
    var from = least === undefined ? 1 : least;

    return AMOUNT_STEPS.filter(function (step) { return step >= from; });
  }

  function drawOption(node, name, isOn) {
    drawSwitch(node, isOn);
    act(node, 'set', name + '|' + (isOn ? 'off' : 'on'));
  }

  // ===== What the plugin calls =====

  // `rows` holds only the machines that changed; a machine no longer in `order` is gone.
  function take(changes) {
    if (!changes) return;

    ['home', 'points', 'order', 'speeds'].forEach(function (part) { if (changes[part] !== undefined) state.data[part] = changes[part]; });
    (changes.rows || []).forEach(function (row) { state.rows[row.key] = row; });

    if (!changes.order) return;

    var kept = Object.create(null);

    changes.order.forEach(function (key) { if (state.rows[key]) kept[key] = state.rows[key]; });
    state.rows = kept;
  }

  // The whole view.
  function open(data) {
    build();
    take(data);
    state.isOpen = true;
    state.shown = CARD_STEP;
    write(ui.status, '');
    render();
    ui.root.style.display = '';
  }

  // The parts of the view that changed. Leaving or reaching home, or new words, draws everything again.
  function setData(changes) {
    take(changes);

    if (!state.isOpen || !changes) return;
    if (changes.home !== undefined || ui.seenWords !== window.__slmachineoverviewWords) render();
    else drawParts(changes);
  }

  function close() {
    state.isOpen = false;
    clearBusy();

    if (!ui) return;
    if (state.typing) state.typing.blur();

    ui.root.style.display = 'none';
  }

  function status(text) {
    build();
    clearBusy();

    // While the window is shut the plugin shows the result as an Exiled's Toolkit toast.
    if (state.isOpen) write(ui.status, text);
  }

  // Whether a game is loaded (the HUD button is only shown then), and the button's tip in the game's language.
  function live(isLive, title, tip) {
    state.isLive = !!isLive;
    state.title = title || 'Machines';
    state.tip = tip || '';

    if (hud) hud.update({ shown: state.isLive, title: state.title, tip: state.tip });
  }

  // The HUD button's counts: machines working (bottom corner) and machines that need the player (top corner). A button
  // already in place has only its counts changed, so the HUD does not see a new button and look for buttons again.
  function badge(working, needs) {
    state.working = Math.max(0, working | 0);
    state.needs = Math.max(0, needs | 0);

    if (!hud) return;

    hud.update({ badge: state.needs });
    hudNodes = hudNodes.filter(function (node) { return node.isConnected; });
    hudNodes.forEach(drawWorking);
  }

  // ---------- HUD button ----------

  var HUD_CSS = [
    '.mso-hud-btn{position:relative}',
    '.mso-hud-btn .mso-hud-badge{position:absolute;right:-6px;min-width:18px;height:18px;padding:0 5px;box-sizing:border-box;border-radius:9px;font-size:11px;font-weight:700;line-height:18px;text-align:center;pointer-events:none}',
    '.mso-hud-btn .mso-hud-needs{top:-6px;background:#e8b84a;color:#2a1f08}',
    '.mso-hud-btn .mso-hud-working{bottom:-6px;background:#1c1f1a;color:#e8d9a8;border:1px solid rgba(232,184,74,.55);line-height:16px}'
  ].join('\n');

  // The Toolkit draws the needs count as the button's badge. The working count is a second badge it has no room for,
  // so it is added here each time the Toolkit puts the button into a HUD page. This style goes in after the Toolkit's
  // own, so the two badges keep their colours and corners.
  function onHudPlaced(node, doc) {
    etk.addStyle(doc, HUD_STYLE_ID, HUD_CSS);

    if (!node.__msoWorking) {
      node.__msoWorking = doc.createElement('span');
      node.__msoWorking.className = 'mso-hud-badge mso-hud-working';
    }

    if (hudNodes.indexOf(node) < 0) hudNodes.push(node);

    drawWorking(node);

    if (!hasReportedHudPlaced) send('diag|HUD button placed in the tool column');

    hasReportedHudPlaced = true;
  }

  // A count of 0 has no badge. It sits before the tip, beside the needs badge.
  function drawWorking(node) {
    var badge = node.__msoWorking;
    var text = state.working > 99 ? '99+' : String(state.working);

    if (state.working <= 0) {
      if (badge.parentNode) badge.parentNode.removeChild(badge);

      return;
    }

    if (badge.textContent !== text) badge.textContent = text;
    if (badge.parentNode !== node) node.insertBefore(badge, node.querySelector('.entry-tip'));
  }

  // Runs once the Toolkit's page API is there: at once when its script ran first, else when it runs.
  function startWithToolkit(api) {
    etk = api;

    if (ui) dressWindow();

    hud = etk.addHudButton({
      id: HUD_CLASS, order: DOCK_ORDER, icon: GEAR_PATH, title: state.title, tip: state.tip, shown: state.isLive,
      badge: state.needs, badgeClass: 'mso-hud-badge mso-hud-needs',
      onClick: function () { send('toggle'); },
      onPlace: onHudPlaced
    });
    send('ready');
  }

  window.__slmachineoverview = { open: open, setData: setData, close: close, status: status, live: live, badge: badge };
  (window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(startWithToolkit);
})();
