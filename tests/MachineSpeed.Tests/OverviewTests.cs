using MachineSpeed.Core;
using Xunit;

namespace MachineSpeed.Tests;

public class RushCostTests
{
    [Fact]
    public void Rushing_costs_the_hours_left_at_the_points_per_hour_rounded_up()
    {
        // 10 hours at 0.25 a point is 2.5, and part of a point is a whole one.
        Assert.Equal(3, RushCost.Of(10 * 3600, 0.25));
        Assert.Equal(2, RushCost.Of(8 * 3600, 0.25));
    }

    [Fact]
    public void Rushing_always_costs_at_least_one_point()
    {
        Assert.Equal(1, RushCost.Of(60, 0.25));
        Assert.Equal(1, RushCost.Of(0, 0.25));
    }

    [Fact]
    public void A_job_a_hair_over_a_whole_number_of_points_does_not_cost_one_more()
    {
        Assert.Equal(2, RushCost.Of(8 * 3600 + 0.001, 0.25));
    }

    [Fact]
    public void A_broken_points_per_hour_setting_falls_back_to_the_default_and_a_huge_one_is_capped()
    {
        Assert.Equal(RushCost.DefaultPointsPerHour, RushCost.Rate(0));
        Assert.Equal(RushCost.DefaultPointsPerHour, RushCost.Rate(-3));
        Assert.Equal(RushCost.DefaultPointsPerHour, RushCost.Rate(double.NaN));
        Assert.Equal(RushCost.MostPointsPerHour, RushCost.Rate(1e9));
        Assert.Equal(1000, RushCost.Of(3600, 1e9));
    }

    [Fact]
    public void A_very_long_job_at_a_high_rate_costs_the_most_an_int_holds_rather_than_wrapping()
    {
        Assert.Equal(int.MaxValue, RushCost.Of(1e15, 1000));
    }

    [Fact]
    public void A_running_job_the_player_can_pay_for_is_affordable()
    {
        Assert.Equal(new RushPlan.Affordable(3), RushCost.Plan(Running(10 * 3600), 3, 0.25));
    }

    [Fact]
    public void A_running_job_with_too_few_points_shows_the_cost_and_the_points()
    {
        Assert.Equal(new RushPlan.TooFew(3, 2), RushCost.Plan(Running(10 * 3600), 2, 0.25));
    }

    [Fact]
    public void Only_a_running_job_with_time_left_on_a_machine_that_can_be_finished_is_rushable()
    {
        Assert.IsType<RushPlan.NotRushable>(RushCost.Plan(Running(3600) with { State = MachineState.Paused }, 99, 0.25));
        Assert.IsType<RushPlan.NotRushable>(RushCost.Plan(Running(3600) with { CanRush = false }, 99, 0.25));
        Assert.IsType<RushPlan.NotRushable>(RushCost.Plan(Running(0), 99, 0.25));
        Assert.IsType<RushPlan.NotRushable>(RushCost.Plan(Running(3600) with { RemainSeconds = null }, 99, 0.25));
    }

    private static MachineRow Running(double remain) => new(MachineKind.Brewing, 7, "Barrel", null, MachineState.Running, remain, CanRush: true);
}

public class GameClockTests
{
    [Fact]
    public void Time_left_counts_whole_minutes_like_the_timer_over_the_machine()
    {
        Assert.Equal("1:05", GameClock.Left(3959, isChinese: false));
        Assert.Equal("0:00", GameClock.Left(59, isChinese: false));
    }

    [Fact]
    public void Time_left_of_a_day_or_more_shows_the_days()
    {
        Assert.Equal("2d 3:00", GameClock.Left(2 * 86400 + 3 * 3600, isChinese: false));
        Assert.Equal("2天 3:00", GameClock.Left(2 * 86400 + 3 * 3600, isChinese: true));
    }

    [Fact]
    public void A_job_ending_today_shows_the_game_clock_time_it_ends()
    {
        // Day 5 at 08:00, 90 minutes left.
        Assert.Equal("09:30", GameClock.Finish(5 * 86400 + 8 * 3600, 5400, isChinese: false));
    }

    [Fact]
    public void A_job_ending_on_a_later_day_says_how_many_days_ahead()
    {
        Assert.Equal("+1d 02:00", GameClock.Finish(5 * 86400 + 22 * 3600, 4 * 3600, isChinese: false));
        Assert.Equal("+1天 02:00", GameClock.Finish(5 * 86400 + 22 * 3600, 4 * 3600, isChinese: true));
    }

    [Fact]
    public void Part_of_a_second_left_is_never_shown_as_already_done()
    {
        // 08:59:59.5 plus half a second ends at 09:00, not 08:59.
        Assert.Equal("09:00", GameClock.Finish(8 * 3600 + 3599, 0.5, isChinese: false));
    }

    [Fact]
    public void A_broken_time_left_reads_as_none()
    {
        Assert.Equal("0:00", GameClock.Left(double.NaN, isChinese: false));
        Assert.Equal("08:00", GameClock.Finish(8 * 3600, double.PositiveInfinity, isChinese: false));
    }
}

public class DoneWatchTests
{
    [Fact]
    public void A_machine_already_done_when_first_seen_is_not_news()
    {
        var watch = new DoneWatch();

        Assert.Empty(watch.See(new[] { Row(MachineKind.Brewing, MachineState.Finished) }));
    }

    [Fact]
    public void A_job_that_finishes_between_reads_is_noted_once()
    {
        var watch = new DoneWatch();

        watch.See(new[] { Row(MachineKind.Brewing, MachineState.Running) });
        var notes = watch.See(new[] { Row(MachineKind.Brewing, MachineState.Finished) });

        Assert.Equal(DoneWhat.Finished, Assert.Single(notes).What);
        Assert.Empty(watch.See(new[] { Row(MachineKind.Brewing, MachineState.Finished) }));
    }

    [Fact]
    public void A_generator_that_runs_dry_is_noted_but_one_found_dry_is_not()
    {
        var watch = new DoneWatch();

        watch.See(new[] { Row(MachineKind.Generator, MachineState.Running, 1), Row(MachineKind.Generator, MachineState.Idle, 2) });
        var notes = watch.See(new[] { Row(MachineKind.Generator, MachineState.OutOfFuel, 1), Row(MachineKind.Generator, MachineState.OutOfFuel, 2) });

        var note = Assert.Single(notes);
        Assert.Equal(DoneWhat.OutOfFuel, note.What);
        Assert.Equal(1, note.Row.Id);
    }

    [Fact]
    public void Compost_bins_and_plants_never_toast()
    {
        var watch = new DoneWatch();

        watch.See(new[] { Row(MachineKind.Compost, MachineState.Running), Row(MachineKind.Plants, MachineState.Running) });

        Assert.Empty(watch.See(new[] { Row(MachineKind.Compost, MachineState.Finished), Row(MachineKind.Plants, MachineState.Finished) }));
    }

    [Fact]
    public void A_machine_missing_from_a_read_starts_afresh_when_seen_again()
    {
        var watch = new DoneWatch();

        watch.See(new[] { Row(MachineKind.Shredder, MachineState.Running) });
        watch.See(System.Array.Empty<MachineRow>());

        Assert.Empty(watch.See(new[] { Row(MachineKind.Shredder, MachineState.Finished) }));
    }

    [Fact]
    public void A_new_world_forgets_every_machine_seen_before()
    {
        var watch = new DoneWatch();

        watch.See(new[] { Row(MachineKind.Drone, MachineState.Running) });
        watch.Forget();

        Assert.Empty(watch.See(new[] { Row(MachineKind.Drone, MachineState.Finished) }));
    }

    private static MachineRow Row(MachineKind kind, MachineState state, long id = 1) => new(kind, id, "", null, state, null, CanRush: false);
}

public class OverviewCommandTests
{
    [Fact]
    public void The_windows_messages_are_read()
    {
        Assert.IsType<OverviewCommand.Toggle>(OverviewCommand.Parse("slmod|machinespeed|toggle"));
        Assert.IsType<OverviewCommand.NoScript>(OverviewCommand.Parse("slmod|machinespeed|noscript"));
        Assert.Equal(new OverviewCommand.Rush(MachineKind.RationPress, 42), OverviewCommand.Parse("slmod|machinespeed|rush|press|42"));
        Assert.Equal(new OverviewCommand.Rush(MachineKind.FeedGrinder, 42), OverviewCommand.Parse("slmod|machinespeed|rush|feed|42"));
        Assert.Equal(new OverviewCommand.Note("a|b"), OverviewCommand.Parse("slmod|machinespeed|diag|a|b"));
        Assert.Equal(new OverviewCommand.Collect(MachineKind.Cooking, 42), OverviewCommand.Parse("slmod|machinespeed|collect|cook|42"));
    }

    [Fact]
    public void Other_mods_messages_are_not_ours_and_broken_ones_do_nothing()
    {
        Assert.False(OverviewCommand.IsOurs("slmod|farmhub|toggle"));
        Assert.Null(OverviewCommand.Parse("slmod|farmhub|toggle"));
        Assert.Null(OverviewCommand.Parse("slmod|machinespeed|rush|oven|42"));
        Assert.Null(OverviewCommand.Parse("slmod|machinespeed|rush|press|x"));
        Assert.Null(OverviewCommand.Parse("slmod|machinespeed|toggle|extra"));
        Assert.Null(OverviewCommand.Parse("slmod|machinespeed|collect|cook"));
        Assert.Null(OverviewCommand.Parse("slmod|machinespeed|collect|oven|42"));
    }
}

public class MachineListTests
{
    [Fact]
    public void The_badges_count_machines_working_and_machines_that_need_the_player_but_not_idle_ones()
    {
        var rows = new[]
        {
            Row(MachineState.Running, 1, 60),
            Row(MachineState.Idle, 2),
            Row(MachineState.Finished, 3),
            Row(MachineState.OutOfFuel, 4),
            Row(MachineState.Paused, 5),
            Row(MachineState.Idle, 6),
            Row(MachineState.Running, 7, 30),
        };

        Assert.Equal(3, MachineList.Count(rows, MachineGroup.Working));
        Assert.Equal(2, MachineList.Count(rows, MachineGroup.Needs));
        Assert.Equal(2, MachineList.Count(rows, MachineGroup.Idle));
    }

    [Fact]
    public void Machines_that_need_the_player_come_first_then_running_ones_soonest_done_first_and_idle_ones_last()
    {
        var rows = new[]
        {
            Row(MachineState.Idle, 4),
            Row(MachineState.Paused, 1),
            Row(MachineState.Running, 2, 900),
            Row(MachineState.Running, 3, 60),
            Row(MachineState.Finished, 5),
        };

        Assert.Equal(new long[] { 5, 3, 2, 1, 4 }, MachineList.Ordered(rows).Select(row => row.Id));
    }

    private static MachineRow Row(MachineState state, long id, double? remain = null) => new(MachineKind.Shredder, id, "", null, state, remain, CanRush: false);
}

public class MachineIconsTests
{
    [Fact]
    public void The_furniture_tables_icon_is_used_from_the_folder_the_window_is_in()
    {
        Assert.Equal("Res/Furniture/UI_Item_Icon_x.png", MachineIcons.Of(MachineKind.Brewing, "../../Res/Furniture/UI_Item_Icon_x.png"));
    }

    [Fact]
    public void Furniture_with_no_icon_of_its_own_gets_its_kinds_icon()
    {
        Assert.Equal(MachineIcons.KindIcon(MachineKind.Shredder), MachineIcons.Of(MachineKind.Shredder, ""));
        Assert.Equal(MachineIcons.KindIcon(MachineKind.Shredder), MachineIcons.Of(MachineKind.Shredder, null));
    }

    [Fact]
    public void Every_machine_the_window_lists_has_a_name_an_icon_and_a_key_the_page_sends_back()
    {
        foreach (var kind in Enum.GetValues<MachineKind>())
        {
            Assert.False(string.IsNullOrWhiteSpace(OverviewTexts.KindName(kind, isChinese: false)));
            Assert.False(string.IsNullOrWhiteSpace(OverviewTexts.KindName(kind, isChinese: true)));
            Assert.StartsWith("Res/Furniture/", MachineIcons.KindIcon(kind));
            Assert.True(MachineKinds.TryParse(MachineKinds.Key(kind), out var parsed));
            Assert.Equal(kind, parsed);
        }
    }

    [Fact]
    public void A_table_value_that_points_outside_the_games_pictures_is_not_used()
    {
        var usual = MachineIcons.KindIcon(MachineKind.Drone);

        Assert.Equal(usual, MachineIcons.Of(MachineKind.Drone, "https://example.com/x.png"));
        Assert.Equal(usual, MachineIcons.Of(MachineKind.Drone, "../../Res/../../secret.png"));
        Assert.Equal(usual, MachineIcons.Of(MachineKind.Drone, "../../Res/Furniture/x.js"));
    }
}

public class MachineProgressTests
{
    [Fact]
    public void Progress_is_the_share_of_the_job_already_done()
    {
        Assert.Equal(0.75, Row(MachineState.Running, remain: 900, total: 3600).Progress);
    }

    [Fact]
    public void Progress_stays_between_empty_and_full_when_the_numbers_disagree()
    {
        Assert.Equal(0, Row(MachineState.Running, remain: 5000, total: 3600).Progress);
        Assert.Equal(1, Row(MachineState.Running, remain: -10, total: 3600).Progress);
    }

    [Fact]
    public void Only_a_running_or_paused_job_of_known_length_has_progress()
    {
        Assert.Null(Row(MachineState.Finished, remain: 0, total: 3600).Progress);
        Assert.Null(Row(MachineState.Running, remain: 900, total: null).Progress);
        Assert.Null(Row(MachineState.Running, remain: 900, total: 0).Progress);
        Assert.NotNull(Row(MachineState.Paused, remain: 900, total: 3600).Progress);
    }

    private static MachineRow Row(MachineState state, double remain, double? total) => new(MachineKind.Shredder, 1, "", null, state, remain, CanRush: false, TotalSeconds: total);
}

public class OverviewHintTests
{
    [Fact]
    public void Each_kind_of_wait_says_what_the_player_should_do()
    {
        Assert.Equal("Back with its haul", Hint(MachineKind.Drone, MachineState.Finished));
        Assert.Equal("Ready to harvest", Hint(MachineKind.Plants, MachineState.Finished));
        Assert.Equal("Ready to send out", Hint(MachineKind.Drone, MachineState.Idle));
        Assert.Equal("Switched off", Hint(MachineKind.Generator, MachineState.Paused));
        Assert.Equal("Ready to take out", Hint(MachineKind.Brewing, MachineState.Finished));
        Assert.Equal("Add fuel to restart", Hint(MachineKind.Generator, MachineState.OutOfFuel));
        Assert.Equal("", Hint(MachineKind.Brewing, MachineState.Running));
    }

    private static string Hint(MachineKind kind, MachineState state) => OverviewTexts.Hint(new MachineRow(kind, 1, "", null, state, null, CanRush: false), isChinese: false);
}

public class OverviewViewTests
{
    private static readonly ViewSettings English = new(IsChinese: false, RushPointsPerHour: 0.25, IsFinishClock: false, NowSeconds: 8 * 3600);

    private static readonly SpeedSettings Speeds = new(Preset.Fast, new[] { new MachinePace(MachineKind.Brewing, 1, 5) }, new[] { (Amount.BrewingOutput, 1.25f) }, 1, true, false, true, false, 0.25);

    // ===== Only what changed =====

    [Fact]
    public void The_same_view_again_sends_nothing()
    {
        Assert.Null(Whole(5, Brew(60)).Changes(Whole(5, Brew(60))));
    }

    [Fact]
    public void One_changed_machine_is_sent_alone()
    {
        var other = Brew(60) with { Id = 8, Name = "Other" };
        var json = Whole(5, Brew(60) with { State = MachineState.Paused }, other with { State = MachineState.Paused, RemainSeconds = 7200 })
            .Changes(Whole(5, Brew(60) with { State = MachineState.Paused }, other with { State = MachineState.Paused }))!;

        Assert.StartsWith("{\"rows\":[{\"key\":\"brew|8\"", json);
        Assert.DoesNotContain("brew|7", json);
    }

    [Fact]
    public void A_machine_that_is_gone_is_left_out_of_the_order_without_sending_the_others_again()
    {
        var json = Whole(5, Brew(60)).Changes(Whole(5, Brew(60), Brew(90) with { Id = 8 }));

        Assert.Equal("{\"order\":[\"brew|7\"]}", json);
    }

    [Fact]
    public void Points_that_change_are_sent_alone_when_no_price_goes_in_or_out_of_reach()
    {
        Assert.Equal("{\"points\":6}", Whole(6, Brew(60)).Changes(Whole(5, Brew(60))));
    }

    [Fact]
    public void A_changed_setting_sends_the_settings_and_no_machine()
    {
        var read = new MachineRead.Home(new[] { Brew(60) }, 5);
        var json = OverviewView.Of(read, English, Speeds with { CookingFuel = 0.5f }).Changes(OverviewView.Of(read, English, Speeds))!;

        Assert.StartsWith("{\"speeds\":{\"preset\":\"Fast\"", json);
        Assert.Contains("\"fuel\":0.5", json);
        Assert.Contains("{\"kind\":\"brew\",", json);
        Assert.Contains("\"own\":1,\"now\":5}", json);
        Assert.Contains("{\"name\":\"BrewingOutput\",\"value\":1.25}", json);
        Assert.DoesNotContain("\"rows\"", json);
    }

    private static OverviewView Whole(int points, params MachineRow[] rows) => OverviewView.Of(new MachineRead.Home(rows, points), English, Speeds);

    // ===== What a row says =====

    [Fact]
    public void A_row_with_no_name_of_its_own_is_called_by_its_kind()
    {
        Assert.Contains("\"name\":\"Brewing barrel\"", View(Brew(remain: 3600) with { Name = "" }, points: 5));
    }

    [Fact]
    public void Names_from_the_game_are_escaped_so_they_cannot_break_the_page()
    {
        var json = View(Brew(remain: 3600) with { Name = "a\"b</script>" }, points: 5);

        Assert.Contains("\"name\":\"a\\\"b\\u003c/script>\"", json);
    }

    [Fact]
    public void A_job_the_player_can_pay_for_has_a_pressable_rush_button_with_its_price()
    {
        var json = View(Brew(remain: 10 * 3600), points: 3);

        Assert.Contains("\"rush\":{\"cost\":3,\"ok\":true", json);
    }

    [Fact]
    public void A_job_the_player_cannot_pay_for_has_a_disabled_rush_button_that_says_why()
    {
        var json = View(Brew(remain: 10 * 3600), points: 2);

        Assert.Contains("\"ok\":false,\"why\":\"Need 3, have 2\"", json);
    }

    [Fact]
    public void A_rushed_job_says_what_it_cost_in_either_language()
    {
        Assert.Equal("Finished Barrel for 1 survival point", OverviewTexts.Describe(new RushOutcome.Rushed("Barrel", 1), isChinese: false));
        Assert.Equal("Finished Barrel for 4 survival points", OverviewTexts.Describe(new RushOutcome.Rushed("Barrel", 4), isChinese: false));
        Assert.Equal("已花费 4 生存点完成「Barrel」", OverviewTexts.Describe(new RushOutcome.Rushed("Barrel", 4), isChinese: true));
    }

    [Fact]
    public void A_machine_holding_items_counts_them()
    {
        Assert.Equal("1 item", OverviewTexts.Product(new Contents.Items(1), isChinese: false));
        Assert.Equal("5 items", OverviewTexts.Product(new Contents.Items(5), isChinese: false));
        Assert.Equal("5 件物品", OverviewTexts.Product(new Contents.Items(5), isChinese: true));
    }

    [Fact]
    public void Unread_survival_points_hide_the_rush_button()
    {
        Assert.Contains("\"rush\":null", View(Brew(remain: 3600), points: null));
    }

    [Fact]
    public void Times_lead_with_time_left_and_swap_to_the_finish_time_with_the_finish_clock()
    {
        Assert.Contains("\"time\":{\"main\":{\"value\":\"1:30\",\"word\":\"left\"},\"other\":{\"value\":\"09:30\",\"word\":\"done\"}}", View(Brew(remain: 5400), points: 0));
        Assert.Contains("\"time\":{\"main\":{\"value\":\"09:30\",\"word\":\"done\"},\"other\":{\"value\":\"1:30\",\"word\":\"left\"}}", View(Brew(remain: 5400), points: 0, English with { IsFinishClock = true }));
    }

    [Fact]
    public void A_paused_job_shows_only_time_left_even_with_the_finish_clock()
    {
        var paused = Brew(remain: 5400) with { State = MachineState.Paused };

        Assert.Contains("\"time\":{\"main\":{\"value\":\"1:30\",\"word\":\"left\"},\"other\":null}", View(paused, points: 0, English with { IsFinishClock = true }));
    }

    [Fact]
    public void A_generators_time_is_its_fuel()
    {
        var generator = new MachineRow(MachineKind.Generator, 3, "", null, MachineState.Running, 5400, CanRush: false);

        Assert.Contains("\"main\":{\"value\":\"1:30\",\"word\":\"fuel left\"},\"other\":{\"value\":\"09:30\",\"word\":\"fuel until\"}", View(generator, points: 0));
    }

    [Fact]
    public void A_machine_waiting_on_the_player_has_no_clock_and_says_what_to_do()
    {
        var json = View(Brew(remain: 0) with { State = MachineState.Finished }, points: 0);

        Assert.Contains("\"group\":\"needs\"", json);
        Assert.Contains("\"hint\":\"Ready to take out\"", json);
        Assert.Contains("\"time\":null", json);
    }

    [Fact]
    public void An_idle_machine_is_listed_as_idle_not_as_needing_the_player()
    {
        var json = View(Brew(remain: 0) with { State = MachineState.Idle }, points: 0);

        Assert.Contains("\"group\":\"idle\"", json);
    }

    [Fact]
    public void A_running_job_is_listed_as_working_with_how_far_along_it_is()
    {
        var json = View(Brew(remain: 2700) with { TotalSeconds = 3600 }, points: 0);

        Assert.Contains("\"group\":\"working\"", json);
        Assert.Contains("\"progress\":0.25", json);
    }

    [Fact]
    public void A_job_with_no_known_length_has_no_progress_bar()
    {
        Assert.Contains("\"progress\":null", View(Brew(remain: 2700), points: 0));
    }

    [Fact]
    public void Away_from_home_the_view_lists_nothing()
    {
        var json = OverviewView.Of(new MachineRead.Away(), English, Speeds).Changes(null)!;

        Assert.Contains("\"home\":false", json);
        Assert.Contains("\"order\":[]", json);
        Assert.DoesNotContain("\"rows\"", json);
    }

    [Fact]
    public void The_head_bar_finish_clock_reads_in_the_games_language()
    {
        Assert.Equal("at 09:30", OverviewTexts.HeadBarFinish(8 * 3600, 5400, isChinese: false));
        Assert.Equal("09:30完成", OverviewTexts.HeadBarFinish(8 * 3600, 5400, isChinese: true));
    }

    [Fact]
    public void A_done_toast_names_the_machine_and_what_it_made()
    {
        var note = new DoneNote(Brew(remain: 0) with { Name = "Barrel", Contents = new Contents.Named("Beer") }, DoneWhat.Finished);

        Assert.Equal("Brew ready", OverviewTexts.ToastTitle(note, isChinese: false));
        Assert.Equal("Barrel: Beer", OverviewTexts.ToastBody(note, isChinese: false));
    }

    private static MachineRow Brew(double remain) => new(MachineKind.Brewing, 7, "Barrel", null, MachineState.Running, remain, CanRush: true);

    // The game queues a walk-and-take-out only for a stove and a brewing barrel; the others are emptied in their panels.
    [Fact]
    public void Only_a_finished_dish_or_brew_can_be_collected()
    {
        Assert.Contains("\"collect\":true", View(Finished(MachineKind.Cooking), points: 0));
        Assert.Contains("\"collect\":true", View(Finished(MachineKind.Brewing), points: 0));
        Assert.Contains("\"collect\":false", View(Brew(remain: 3600), points: 0));
        Assert.Contains("\"collect\":false", View(Finished(MachineKind.Shredder), points: 0));
        Assert.Contains("\"collect\":false", View(Finished(MachineKind.DyeVat), points: 0));
        Assert.Contains("\"collect\":false", View(Finished(MachineKind.Drone), points: 0));
        Assert.Contains("\"collect\":false", View(Finished(MachineKind.Plants), points: 0));
    }

    [Fact]
    public void A_collect_press_says_where_the_survivor_is_going_or_why_not()
    {
        Assert.Equal("Going to collect from Stove", OverviewTexts.Describe(new CollectOutcome.Queued("Stove"), isChinese: false));
        Assert.Equal("前往「Stove」收取", OverviewTexts.Describe(new CollectOutcome.Queued("Stove"), isChinese: true));
        Assert.Equal("Nothing to collect here now", OverviewTexts.Describe(new CollectOutcome.NotReady(), isChinese: false));
    }

    private static MachineRow Finished(MachineKind kind) => new(kind, 5, "", null, MachineState.Finished, null, CanRush: false);

    private static string View(MachineRow row, int? points, ViewSettings? settings = null) => OverviewView.Of(new MachineRead.Home(new[] { row }, points), settings ?? English, Speeds).Changes(null)!;
}

// ===== Settings changed in the window =====

public class SettingChangeTests
{
    private static SettingChange? Parse(string message) => (OverviewCommand.Parse("slmod|machinespeed|set|" + message) as OverviewCommand.Set)?.Change;

    [Fact]
    public void Each_setting_is_read_with_its_value()
    {
        Assert.Equal(new SettingChange.PresetTo(Preset.Relaxed), Parse("preset|Relaxed"));
        Assert.Equal(new SettingChange.MachineSpeedTo(MachineKind.Brewing, 2.5f), Parse("speed|brew|2.5"));
        Assert.Equal(new SettingChange.AmountTo(Amount.FridgeStrength, 0.1f), Parse("FridgeStrength|0.1"));
        Assert.Equal(new SettingChange.CookingFuelTo(0), Parse("fuel|0"));
        Assert.Equal(new SettingChange.RushPriceTo(0.01f), Parse("rushprice|0.01"));
        Assert.Equal(new SettingChange.SwitchTo(SpeedSwitch.FinishClock, true), Parse("FinishClock|on"));
        Assert.Equal(new SettingChange.SwitchTo(SpeedSwitch.Toasts, false), Parse("Toasts|off"));
    }

    // Anything else would be saved as a value the player did not pick.
    [Theory]
    [InlineData("preset|Zq")]
    [InlineData("preset|1")]
    [InlineData("speed|brew|0.1")]
    [InlineData("speed|brew|100001")]
    [InlineData("speed|brew|2,5")]
    [InlineData("speed|brew|NaN")]
    [InlineData("speed|generator|2")]
    [InlineData("speed|zq|2")]
    [InlineData("BrewingOutput|0.5")]
    [InlineData("EquipmentWear|-1")]
    [InlineData("HarvestOutput|101")]
    [InlineData("fuel|21")]
    [InlineData("rushprice|0")]
    [InlineData("Toasts|maybe")]
    [InlineData("Zq|on")]
    [InlineData("fuel")]
    public void A_value_the_setting_does_not_take_changes_nothing(string message)
    {
        Assert.Null(Parse(message));
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("0", false)]
    public void A_text_box_says_when_it_takes_the_keyboard_and_gives_it_back(string argument, bool isTyping)
    {
        Assert.Equal(new OverviewCommand.Focus(isTyping), OverviewCommand.Parse("slmod|machinespeed|focus|" + argument));
    }

    [Fact]
    public void A_focus_message_with_any_other_value_is_not_read()
    {
        Assert.Null(OverviewCommand.Parse("slmod|machinespeed|focus|2"));
    }
}
