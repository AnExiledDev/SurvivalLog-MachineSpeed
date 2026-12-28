using MachineSpeed.Core;
using Xunit;

namespace MachineSpeed.Tests;

// ===== UI size (Exiled's Toolkit) =====

public class OverviewUiSizeTests
{
    // Stands in for Exiled's Toolkit's window.ExiledUi and keeps what each call handed it.
    private const string FakeUi = "var handed = []; window.ExiledUi = { size: function (el, options) { handed.push({ el: el, options: options }); } }";

    [Fact]
    public void The_window_is_handed_to_the_toolkit_once_with_the_plate_to_fit()
    {
        var page = new WebScript();
        page.Run(FakeUi);

        page.Open();
        page.Close();
        page.Open();

        // Opening again reuses the window it built, so the Toolkit is not handed it twice.
        Assert.Equal("1", page.Text("handed.length"));
        Assert.Equal("MachineSpeed", page.Text("handed[0].options.mod"));
        Assert.Equal("mso-root", page.Text("handed[0].el.id"));
        // The mask always fills the screen; the window on it is what must fit.
        Assert.True(page.Is("handed[0].options.fit === document.querySelector('.mso-win')"));
    }

    [Fact]
    public void A_press_result_while_the_window_is_shut_draws_nothing_of_its_own()
    {
        var page = new WebScript();
        page.Run(FakeUi);
        page.Open();
        page.Close();

        page.Run("window.__slmachineoverview.status('Zq9 no game')");

        Assert.False(page.Is("!!document.getElementById('mso-toast')"));
        Assert.Equal("1", page.Text("handed.length"));
        Assert.Equal("", page.Text("document.querySelector('.ex-say').textContent"));
    }

    [Fact]
    public void A_window_the_page_lost_is_handed_again_when_it_is_built_anew()
    {
        var page = new WebScript();
        page.Run(FakeUi);
        page.Open();

        page.Run("document.getElementById('mso-root').remove()");
        page.Open();

        Assert.Equal("2", page.Text("handed.length"));
        Assert.True(page.Is("handed[1].el === document.getElementById('mso-root')"));
        Assert.True(page.Is("handed[1].options.fit === document.querySelector('.mso-win')"));
    }

    [Fact]
    public void Before_the_toolkits_ui_size_has_loaded_the_window_waits_in_the_list_it_reads()
    {
        var page = new WebScript();

        page.Open();

        Assert.Equal("1", page.Text("window.__exiledUiWait.length"));
        Assert.Equal("mso-root", page.Text("window.__exiledUiWait[0][0].id"));
        Assert.Equal("MachineSpeed", page.Text("window.__exiledUiWait[0][1].mod"));
        Assert.True(page.Is("window.__exiledUiWait[0][1].fit === document.querySelector('.mso-win')"));
    }
}

// ===== HUD button =====

public class OverviewHudTests
{
    private const string Button = "hudButton()";
    private const string Needs = "hudButton().querySelector('.mso-hud-needs')";
    private const string Working = "hudButton().querySelector('.mso-hud-working')";

    private static WebScript HudShown()
    {
        var page = new WebScript();
        page.Run("openHud()");
        page.Live(true);

        return page;
    }

    [Fact]
    public void With_a_game_loaded_the_button_is_first_in_the_tool_column_with_its_title_and_tip()
    {
        var page = HudShown();

        Assert.True(page.Is("hudButton().parentNode.firstChild === hudButton()"));
        Assert.Equal("Machines", page.Text("hudButton().querySelector('.entry-tip-title').textContent"));
        Assert.Equal("Every machine at home", page.Text("hudButton().querySelector('.entry-tip-body').textContent"));
        Assert.True(page.Is("hudPage().getElementById('mso-hud-style')"));
        Assert.True(page.HasPosted("diag|HUD button placed in the tool column"));
    }

    [Fact]
    public void Without_a_game_there_is_no_button()
    {
        var page = HudShown();

        page.Live(false);

        Assert.False(page.Is(Button));
    }

    [Fact]
    public void The_button_shows_how_many_machines_need_you_and_how_many_are_working()
    {
        var page = HudShown();

        page.Badge(working: 3, needs: 2);

        Assert.Equal("2", page.Text(Needs + ".textContent"));
        Assert.Equal("3", page.Text(Working + ".textContent"));
        // Both counts sit on the button itself, before its tip, as the game's bag button has its badge.
        Assert.True(page.Is(Working + ".nextElementSibling === hudButton().querySelector('.entry-tip')"));
    }

    [Fact]
    public void A_count_of_zero_has_no_badge_and_a_big_count_is_99_plus()
    {
        var page = HudShown();
        page.Badge(working: 3, needs: 2);

        page.Badge(working: 0, needs: 0);

        Assert.False(page.Is(Needs));
        Assert.False(page.Is(Working));

        page.Badge(working: 150, needs: 120);

        Assert.Equal("99+", page.Text(Needs + ".textContent"));
        Assert.Equal("99+", page.Text(Working + ".textContent"));
    }

    [Fact]
    public void A_hud_the_game_built_again_gets_the_button_back_with_both_counts_at_the_next_check()
    {
        var page = HudShown();
        page.Badge(working: 4, needs: 1);

        page.Run("document.querySelector('iframe').remove(); openHud()");

        Assert.False(page.Is(Button));

        page.Poll();

        Assert.Equal("1", page.Text(Needs + ".textContent"));
        Assert.Equal("4", page.Text(Working + ".textContent"));
    }

    [Fact]
    public void Clicking_the_button_asks_the_plugin_to_open_or_shut_the_window()
    {
        var page = HudShown();

        page.Run("click(hudButton())");

        Assert.True(page.HasPosted("toggle"));
    }
}

// ===== Load order (Exiled's Toolkit's page API) =====

public class OverviewLoadOrderTests
{
    /// <summary>The plugin sends everything again when the page says it is ready, so the page must say it once it can work.</summary>
    [Fact]
    public void With_the_toolkit_loaded_first_the_page_says_ready_at_once()
    {
        var page = new WebScript(isToolkitFirst: true);

        Assert.True(page.HasPosted("ready"));
    }

    /// <summary>
    /// The game can run Machine Speed's script before the Toolkit's. Until the Toolkit's arrives the page says nothing and
    /// has no button; then it says it is ready and puts up the button with what the plugin already sent.
    /// </summary>
    [Fact]
    public void With_the_page_loaded_first_it_waits_for_the_toolkit_then_says_ready_and_shows_the_button()
    {
        var page = new WebScript(isToolkitFirst: false);
        page.Run("openHud()");
        page.Live(true);
        page.Badge(working: 2, needs: 1);

        Assert.Equal("0", page.Text("posted.length"));
        Assert.False(page.Is("hudButton()"));

        page.LoadToolkit();

        Assert.True(page.HasPosted("ready"));
        Assert.True(page.Is("hudButton().parentNode.firstChild === hudButton()"));
        Assert.Equal("1", page.Text("hudButton().querySelector('.mso-hud-needs').textContent"));
        Assert.Equal("2", page.Text("hudButton().querySelector('.mso-hud-working').textContent"));
    }

    /// <summary>A window opened before the Toolkit's script ran is drawn at once and gets its style and UI size when the Toolkit arrives.</summary>
    [Fact]
    public void A_window_opened_before_the_toolkit_loaded_gets_its_style_and_size_when_it_arrives()
    {
        var page = new WebScript(isToolkitFirst: false);
        page.Run("var handed = []; window.ExiledUi = { size: function (el, options) { handed.push({ el: el, options: options }); } }");
        page.Open();

        Assert.True(page.Is("document.getElementById('mso-root')"));
        Assert.False(page.Is("document.getElementById('mso-style')"));
        Assert.Equal("0", page.Text("handed.length"));

        page.LoadToolkit();

        Assert.True(page.Is("document.getElementById('mso-style').textContent.indexOf('#mso-root') >= 0"));
        Assert.Equal("1", page.Text("handed.length"));
        Assert.Equal("mso-root", page.Text("handed[0].el.id"));
    }
}

// ===== The window =====

public class OverviewWindowTests
{
    private static readonly ViewSettings English = new(IsChinese: false, RushPointsPerHour: 1, IsFinishClock: false, NowSeconds: 8 * 3600);

    private static readonly SpeedSettings Speeds = new(
        Preset.Custom,
        new[] { new MachinePace(MachineKind.Cooking, 2, 2), new MachinePace(MachineKind.Brewing, 1, 3) },
        new[] { (Amount.BrewingOutput, 1f), (Amount.FridgeStrength, 0.5f) },
        CookingFuel: 1,
        IsShredderAutoStart: true,
        IsFollowingDayLength: false,
        IsToasting: true,
        IsFinishClock: false,
        RushPointsPerHour: 1);

    private static readonly MachineRow DoneStove = new(MachineKind.Cooking, 5, "Zq Stove", new Contents.Named("Stew"), MachineState.Finished, null, CanRush: false);
    private static readonly MachineRow DoneBarrel = new(MachineKind.Brewing, 6, "Zq Barrel", new Contents.Named("Beer"), MachineState.Finished, null, CanRush: false);
    private static readonly MachineRow RunningBarrel = new(MachineKind.Brewing, 7, "Zq Vat", new Contents.Named("Mead"), MachineState.Running, 3600, CanRush: true);
    private static readonly MachineRow IdleStove = new(MachineKind.Cooking, 8, "Zq Hob", null, MachineState.Idle, null, CanRush: false);

    private static OverviewView View(params MachineRow[] rows) => OverviewView.Of(new MachineRead.Home(rows, 9), English, Speeds);

    private static WebScript Opened(OverviewView view)
    {
        var page = new WebScript();
        page.Open(view.Changes(null)!);

        return page;
    }

    private static string Shown(WebScript page) => page.Text("shownText(panel())");

    [Fact]
    public void A_done_machine_has_a_collect_button_that_asks_the_plugin_to_collect_from_it()
    {
        var page = Opened(View(DoneStove));

        page.Click("panelButton('collect', 'cook|5')");

        Assert.Equal("slmod|machinespeed|collect|cook|5", page.LastPosted);
    }

    [Fact]
    public void A_collected_machine_loses_its_button_when_only_that_machine_is_sent_again()
    {
        var before = View(DoneStove, RunningBarrel);
        var page = Opened(before);

        page.Show(View(DoneStove with { State = MachineState.Idle, Contents = null }, RunningBarrel).Changes(before)!);

        Assert.False(page.Is("panelButton('collect')"));
        Assert.True(page.Is("panelButton('rush', 'brew|7')"));
    }

    [Fact]
    public void Collect_all_is_there_only_with_more_than_one_machine_to_collect_from()
    {
        Assert.False(Opened(View(DoneStove, RunningBarrel)).Is("panelButton('collectall')"));

        var page = Opened(View(DoneStove, DoneBarrel));
        page.Click("panelButton('collectall')");

        Assert.Equal("slmod|machinespeed|collectall", page.LastPosted);
    }

    [Fact]
    public void Rush_asks_for_that_machine_and_a_price_the_player_cannot_pay_is_not_pressable()
    {
        var page = Opened(View(RunningBarrel, RunningBarrel with { Id = 9, RemainSeconds = 20 * 3600 }));

        Assert.True(page.Is("panelButton('rush', 'brew|9').disabled"));
        Assert.Contains("Need 20, have 9", Shown(page));

        page.Click("panelButton('rush', 'brew|7')");

        Assert.Equal("slmod|machinespeed|rush|brew|7", page.LastPosted);
    }

    [Fact]
    public void Picking_a_kind_lists_only_its_machines_and_all_brings_the_rest_back()
    {
        var page = Opened(View(DoneStove, RunningBarrel, IdleStove));

        page.Click("panelButton('kind', 'brew')");

        Assert.Contains("Zq Vat", Shown(page));
        Assert.DoesNotContain("Zq Stove", Shown(page));

        page.Click("panelButtons('kind')[0]");

        Assert.Contains("Zq Stove", Shown(page));
    }

    [Theory]
    [InlineData("needs", "Zq Stove")]
    [InlineData("working", "Zq Vat")]
    [InlineData("idle", "Zq Hob")]
    public void A_filter_lists_only_the_machines_in_that_state(string filter, string expected)
    {
        var page = Opened(View(DoneStove, RunningBarrel, IdleStove));

        page.Click($"panelButton('show', '{filter}')");

        var cards = page.Text("Array.prototype.map.call(document.querySelectorAll('.mso-cards'), shownText).join('')");

        foreach (var name in new[] { "Zq Stove", "Zq Vat", "Zq Hob" }) Assert.Equal(name == expected, cards.Contains(name));
    }

    [Fact]
    public void Typing_in_the_search_box_asks_for_the_keyboard_and_closing_gives_it_back()
    {
        var page = Opened(View(DoneStove));

        page.Run("type(field('find'), 'stove')");

        Assert.True(page.HasPosted("focus|1"));
        Assert.False(page.HasPosted("focus|0"));

        page.Close();

        Assert.True(page.HasPosted("focus|0"));
    }

    [Fact]
    public void Search_finds_a_machine_by_what_it_is_making()
    {
        var page = Opened(View(DoneStove, RunningBarrel));

        page.Run("type(field('find'), 'mead')");

        Assert.Contains("Zq Vat", Shown(page));
        Assert.DoesNotContain("Zq Stove", Shown(page));

        page.Run("type(field('find'), 'nothing like it')");

        Assert.Contains("No machine", Shown(page));
    }

    [Fact]
    public void Away_from_home_the_window_says_so()
    {
        var page = Opened(OverviewView.Of(new MachineRead.Away(), English, Speeds));

        Assert.Contains(OverviewTexts.Page.Single(entry => entry.Key == "away").Phrase.En, Shown(page));
    }

    [Fact]
    public void Every_button_on_the_settings_tab_sends_a_change_the_plugin_takes()
    {
        var page = Opened(View(DoneStove));
        page.Click("panelButton('tab', 'settings')");

        var count = int.Parse(page.Text("panelButtons('set').length"));

        // Five presets, a minus and a plus for two machines, two amounts, the fuel and the price, and four switches.
        Assert.Equal(5 + 2 * 6 + 4, count);

        for (var i = 0; i < count; i++)
        {
            if (page.Is($"panelButtons('set')[{i}].disabled")) continue;

            var message = "slmod|machinespeed|set|" + page.Text($"panelButtons('set')[{i}].getAttribute('data-args')");

            Assert.True(OverviewCommand.Parse(message) is OverviewCommand.Set, message);
        }
    }

    [Fact]
    public void A_switch_asks_for_the_other_way_and_follows_what_the_plugin_sends_back()
    {
        var before = View(DoneStove);
        var page = Opened(before);
        page.Click("panelButton('tab', 'settings')");

        page.Click("panelButton('set', 'Toasts|off')");

        Assert.Equal("slmod|machinespeed|set|Toasts|off", page.LastPosted);

        page.Show(OverviewView.Of(new MachineRead.Home(new[] { DoneStove }, 9), English, Speeds with { IsToasting = false }).Changes(before)!);

        Assert.True(page.Is("panelButton('set', 'Toasts|on')"));
    }

    [Fact]
    public void An_update_that_changes_nothing_shown_leaves_the_drawing_as_it_was()
    {
        var view = View(DoneStove, RunningBarrel, IdleStove);
        var page = Opened(view);
        page.Run("var before = drawingOf(panel())");

        page.Show(view.Changes(null)!);

        Assert.True(page.Is("drawingOf(panel()) === before"));
    }
}

// ===== Machine panels' times (page.js) =====

public class PanelTimesTests
{
    // 5400 game seconds left on the brew: 1 hour 30 minutes, where the game's panel reads whole hours.
    private const string Brewing = "{\"shredder\":null,\"brew\":{\"preview\":null,\"remain\":5400},\"dye\":null}";
    private const string GamePace = "{\"shredder\":null,\"brew\":null,\"dye\":null}";
    private const string BrewTime = "brew.document.getElementById('timeNum').textContent";

    [Fact]
    public void An_open_brew_panel_shows_the_exact_time_left_and_keeps_it_when_the_game_draws_again()
    {
        var page = new WebScript(WebScript.Panels);
        page.Run("var brew = openBrewPanel()");

        page.SetTimes(Brewing);

        Assert.Equal("Left 1:30", page.Text(BrewTime));

        page.Run("brew.renderFerment()");

        Assert.Equal("Left 1:30", page.Text(BrewTime));
    }

    [Fact]
    public void With_every_machine_at_the_games_pace_a_panel_is_left_as_the_game_draws_it()
    {
        var page = new WebScript(WebScript.Panels);
        page.Run("var brew = openBrewPanel(); var gameDraw = brew.renderFerment");

        page.SetTimes(GamePace);
        page.Poll();

        Assert.True(page.Is("brew.renderFerment === gameDraw"));
        Assert.Equal("Left 3h", page.Text(BrewTime));
    }

    [Fact]
    public void A_panel_opened_later_gets_the_exact_time_at_the_next_check()
    {
        var page = new WebScript(WebScript.Panels);
        page.SetTimes(Brewing);

        page.Run("var brew = openBrewPanel()");
        page.Poll();

        Assert.Equal("Left 1:30", page.Text(BrewTime));
    }

    /// <summary>The game opens a panel's page before its own script has set up the draw function; it is asked again until it has.</summary>
    [Fact]
    public void A_panel_whose_draw_function_is_not_there_yet_is_patched_once_it_is()
    {
        var page = new WebScript(WebScript.Panels);
        page.SetTimes(Brewing);
        page.Run("var brew = openPanel('BrewPanel')");
        page.Poll();

        Assert.False(page.Is("brew.__slmachinespeedPatched"));

        // The game's script for the panel has run: its time line, its state and its draw function are there.
        page.Run("var time = brew.document.body.appendChild(brew.document.createElement('span')); time.id = 'timeNum';"
            + " brew.State = { brewState: 1 }; brew.i18nText = { remainTemplate: 'Left {0}' };"
            + " brew.renderFerment = function () { time.textContent = 'Left 3h'; }; brew.renderFerment()");
        page.Poll();

        Assert.True(page.Is("brew.__slmachinespeedPatched"));
        Assert.Equal("Left 1:30", page.Text(BrewTime));
    }

    [Fact]
    public void With_the_panel_script_loaded_before_the_toolkit_a_panel_gets_its_time_when_the_toolkit_arrives()
    {
        var page = new WebScript(WebScript.Panels, isToolkitFirst: false);
        page.Run("var brew = openBrewPanel()");
        page.SetTimes(Brewing);

        Assert.Equal("Left 3h", page.Text(BrewTime));

        page.LoadToolkit();

        Assert.Equal("Left 1:30", page.Text(BrewTime));
    }
}
