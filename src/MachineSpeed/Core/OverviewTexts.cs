using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace MachineSpeed.Core;

/// <summary>A time as the window writes it: the number, then the small word after it ("left", "done").</summary>
public readonly record struct TimeText(string Value, string Word);

/// <summary>A row's times: the big one, and the small one under it when there is one.</summary>
public readonly record struct RowClock(TimeText Main, TimeText? Other);

/// <summary>The words of the Machines window, its HUD button, the Rush button and the done toasts.</summary>
public static class OverviewTexts
{
    public static readonly Phrase Title = new("Machines", "机器总览");
    public static readonly Phrase ButtonTip = new("Every machine at home: what it is making and when it is done.", "基地里的所有机器：正在制作什么、何时完成。");
    public static readonly Phrase Away = new("Machines are listed at home only.", "只在基地时列出机器。");
    public static readonly Phrase NoGame = new("Load a game first.", "请先载入游戏。");
    public static readonly Phrase Empty = new("No machines at home yet.", "基地里还没有机器。");
    public static readonly Phrase PointsLabel = new("Survival Points", "生存点");

    public static readonly Phrase Running = new("Running now", "运行中");
    public static readonly Phrase Paused = new("Paused", "已暂停");
    public static readonly Phrase Idle = new("Idle", "闲置");
    public static readonly Phrase Done = new("Done", "完成");
    public static readonly Phrase OutOfFuel = new("Out of fuel", "燃料耗尽");
    public static readonly Phrase DroneBack = new("Returned", "已返回");
    public static readonly Phrase GeneratorOff = new("Off", "已关闭");
    public static readonly Phrase PlantsReady = new("Ready", "可收获");

    public static readonly Phrase LeftWord = new("left", "剩余");
    public static readonly Phrase DoneWord = new("done", "完成");
    public static readonly Phrase FuelLeftWord = new("fuel left", "燃料剩余");
    public static readonly Phrase FuelUntilWord = new("fuel until", "燃料可用到");

    public static readonly Phrase HintTakeOut = new("Ready to take out", "可以取出");
    public static readonly Phrase HintDroneBack = new("Back with its haul", "已带回物资");
    public static readonly Phrase HintHarvest = new("Ready to harvest", "可以收获");
    public static readonly Phrase HintAddFuel = new("Add fuel to restart", "加燃料后继续");
    public static readonly Phrase HintNothingLoaded = new("Nothing loaded", "没有放入材料");
    public static readonly Phrase HintDroneHome = new("Ready to send out", "可以派出");
    public static readonly Phrase HintPaused = new("Paused at the machine", "在机器上暂停");
    public static readonly Phrase HintSwitchedOff = new("Switched off", "已关闭");
    public static readonly Phrase HeadBarAt = new("at {0}", "{0}完成");

    public static readonly Counted Items = new(new("1 item", "1 件物品"), new("{0} items", "{0} 件物品"));
    public static readonly Phrase PlantCounts = new("{0} growing, {1} ready", "{0} 株生长中，{1} 株可收获");


    /// <summary>{0} is the price, {1} the points the player has.</summary>
    public static readonly Phrase RushTooFewShort = new("Need {0}, have {1}", "需要 {0}，拥有 {1}");
    /// <summary>{0} is the price, {1} the machine.</summary>
    public static readonly Counted Rushed = new(new("Finished {1} for {0} survival point", "已花费 {0} 生存点完成「{1}」"), new("Finished {1} for {0} survival points", "已花费 {0} 生存点完成「{1}」"));
    public static readonly Phrase TooFewPoints = new("Not enough survival points", "生存点不足");
    public static readonly Phrase NotRushable = new("This machine cannot be rushed now", "此机器现在无法加速完成");
    public static readonly Phrase RushFailed = new("Rush failed, nothing was spent", "加速完成失败，未花费生存点");

    public static readonly Phrase CollectQueued = new("Going to collect from {0}", "前往「{0}」收取");
    public static readonly Counted CollectingAll = new(new("Going to collect from {0} machine", "前往 {0} 台机器收取"), new("Going to collect from {0} machines", "前往 {0} 台机器收取"));
    public static readonly Phrase NothingToCollect = new("Nothing to collect here now", "这台机器现在没有可收取的东西");
    public static readonly Phrase CollectFailed = new("Could not send your survivor to collect", "无法前往收取");

    public static readonly Phrase Saved = new("Setting saved.", "设置已保存。");
    public static readonly Phrase NotSaved = new("That setting could not be saved.", "无法保存这项设置。");

    public static readonly Phrase ToastSource = new("Machine Speed", "机器加速");

    /// <summary>What to call a machine whose own name could not be read.</summary>
    public static readonly IReadOnlyDictionary<MachineKind, Phrase> KindNames = new Dictionary<MachineKind, Phrase>
    {
        [MachineKind.Shredder] = new("Shredder", "粉碎机"),
        [MachineKind.RationPress] = new("Ration Press", "口粮压制机"),
        [MachineKind.FeedGrinder] = new("Feed grinder", "饲料研磨机"),
        [MachineKind.DyeVat] = new("Dye vat", "染料桶"),
        [MachineKind.Brewing] = new("Brewing barrel", "酿酒桶"),
        [MachineKind.Cooking] = new("Stove", "燃气灶/火锅"),
        [MachineKind.Drone] = new("Drone", "无人机"),
        [MachineKind.Generator] = new("Fuel generator", "燃油发电机"),
        [MachineKind.Compost] = new("Compost bin", "堆肥箱"),
        [MachineKind.Plants] = new("Plants", "植物"),
    };

    /// <summary>The done toast's title for each kind of machine; the ones not listed use MachineFinished.</summary>
    public static readonly IReadOnlyDictionary<MachineKind, Phrase> DoneTitles = new Dictionary<MachineKind, Phrase>
    {
        [MachineKind.Brewing] = new("Brew ready", "酒已酿好"),
        [MachineKind.Shredder] = new("Shredder finished", "粉碎机已完成"),
        [MachineKind.RationPress] = new("Ration Press finished", "口粮压制机已完成"),
        [MachineKind.FeedGrinder] = new("Feed ready", "饲料已做好"),
        [MachineKind.DyeVat] = new("Dye ready", "染料已做好"),
        [MachineKind.Cooking] = new("Dish ready", "菜已做好"),
        [MachineKind.Drone] = new("Drone back", "无人机已返回"),
    };

    public static readonly Phrase MachineFinished = new("Machine finished", "机器已完成");
    public static readonly Phrase GeneratorEmpty = new("Generator out of fuel", "发电机燃料耗尽");

    /// <summary>The words overview.js reads by name.</summary>
    public static readonly IReadOnlyList<(string Key, Phrase Phrase)> Page = new (string, Phrase)[]
    {
        ("title", Title),
        ("tabSettings", new("Settings", "设置")),
        ("points", PointsLabel),
        ("needs", new("Needs you", "待处理")),
        ("working", new("Working", "进行中")),
        ("idle", Idle),
        ("all", new("All", "全部")),
        ("allMachines", new("All machines", "所有机器")),
        ("nextDone", new("Next to finish", "下一个完成")),
        ("nothingRunning", new("Nothing is running.", "没有正在运行的机器。")),
        ("kinds", new("Machines at home", "基地里的机器")),
        ("find", new("Search by machine, product or room", "按机器、产物或房间搜索")),
        ("noMatch", new("No machines match.", "没有符合的机器。")),
        ("noMachines", Empty),
        ("away", Away),
        ("rush", new("Rush", "加速完成")),
        ("collect", new("Collect", "收取")),
        ("collectAll", new("Collect all", "全部收取")),
        ("toClose", new("to close", "关闭")),
        ("preset", new("Preset", "预设")),
        ("presetNote", new("Sets every machine's speed at once. Pick Custom to set them one by one.", "一次设置所有机器的速度。选择「自定义」可以逐台设置。")),
        ("Custom", new("Custom", "自定义")),
        ("Default", new("Default", "默认")),
        ("Relaxed", new("Relaxed", "轻松")),
        ("Fast", new("Fast", "快速")),
        ("Instant", new("Instant", "立即完成")),
        ("speeds", new("Machine speeds", "机器速度")),
        ("speedsNote", new("1x is the game's normal speed.", "1x 是游戏的正常速度。")),
        ("runsAt", new("Runs at {0}", "当前速度 {0}")),
        ("amounts", new("Amounts", "数量")),
        ("amountsNote", new("1x is the game's normal amount.", "1x 是游戏的正常数量。")),
        ("ShredderOutput", new("Shredder output", "粉碎机产出")),
        ("ShredderOutputNote", new("Items from each item it shreds.", "每粉碎一件物品得到的物品。")),
        ("RationPressOutput", new("Ration Press output", "口粮压制机产出")),
        ("RationPressOutputNote", new("Ration blocks and crumbs from each batch.", "每批做出的口粮块和碎屑。")),
        ("BrewingOutput", new("Bottles per brew", "每次酿造的瓶数")),
        ("BrewingOutputNote", new("Bottles you get from the same ingredients.", "同样的原料得到的瓶数。")),
        ("CompostOutput", new("Compost made", "堆肥产出")),
        ("CompostOutputNote", new("Extra compost is lost when the bin is full.", "堆肥箱装满后，多出的堆肥会丢失。")),
        ("HarvestOutput", new("Crops per harvest", "每次收获的作物")),
        ("HarvestOutputNote", new("Seeds are not changed.", "种子数量不变。")),
        ("BarrelCapacity", new("Largest brew", "单次酿造上限")),
        ("BarrelCapacityNote", new("The most bottles one brew can make. They still need enough ingredients.", "一次酿造最多能出的瓶数，仍需足够的原料。")),
        ("RobotCharging", new("Robot charging", "机器人充电")),
        ("RobotChargingNote", new("How fast robots charge.", "机器人充电的速度。")),
        ("FridgeStrength", new("Fridges and freezers", "冰箱和冰柜")),
        ("FridgeStrengthNote", new("At 2x, food in them spoils half as fast.", "2x 时，其中的食物腐烂速度减半。")),
        ("EquipmentWear", new("Defense wear", "防御装置损耗")),
        ("EquipmentWearNote", new("Durability defense devices lose to wear and attacks.", "防御装置因损耗和攻击失去的耐久。")),
        ("options", new("Options", "选项")),
        ("fuel", new("Cooking fuel", "烹饪燃料")),
        ("fuelNote", new("How much fuel each dish uses. Presets do not change it.", "每道菜消耗的燃料。预设不会改动它。")),
        ("none", new("None", "不消耗")),
        ("autoStart", new("Start the shredder by itself", "自动启动粉碎机")),
        ("autoStartNote", new("An idle shredder starts when you put items into it.", "向闲置的粉碎机放入物品时，它会自动开始。")),
        ("follow", new("Follow day length", "跟随昼夜时长")),
        ("followNote", new("Machines keep the same pace in real time when the Day Length mod changes how long a day is.", "「昼夜时长」模组改变一天的长度时，机器在现实时间里的节奏保持不变。")),
        ("toasts", new("Show a notice when a machine finishes", "机器完成时显示通知")),
        ("toastsNote", new("Also when a drone comes back or a generator runs out of fuel.", "无人机返回或发电机燃料耗尽时也会显示。")),
        ("clock", new("Show when jobs will be done", "显示完成时间")),
        ("clockNote", new("Shows the finish time first instead of the time left, here and above plants, brewing barrels and dye vats.", "优先显示完成时间而不是剩余时间，在此窗口以及植物、酿酒桶和染料桶上方都生效。")),
        ("rushPrice", new("Rush price", "加速完成的花费")),
        ("rushPriceNote", new("Survival Points for each game hour a job has left, at least 1 in all.", "任务每剩余一个游戏小时花费的生存点，每次至少 1 点。")),
        ("kind.shredder", KindNames[MachineKind.Shredder]),
        ("kind.press", KindNames[MachineKind.RationPress]),
        ("kind.feed", KindNames[MachineKind.FeedGrinder]),
        ("kind.dye", KindNames[MachineKind.DyeVat]),
        ("kind.brew", KindNames[MachineKind.Brewing]),
        ("kind.cook", KindNames[MachineKind.Cooking]),
        ("kind.drone", KindNames[MachineKind.Drone]),
        ("kind.generator", KindNames[MachineKind.Generator]),
        ("kind.compost", KindNames[MachineKind.Compost]),
        ("kind.plants", KindNames[MachineKind.Plants]),
    };

    /// <summary>The words that change with a count; the page fills the count in as {0}.</summary>
    public static readonly IReadOnlyList<(string Key, Counted Counted)> PageCounts = new (string, Counted)[]
    {
        ("atHome", new(new("{0} machine at home", "基地里 {0} 台机器"), new("{0} machines at home", "基地里 {0} 台机器"))),
        ("cost", new(new("{0} point", "{0} 点"), new("{0} points", "{0} 点"))),
        ("needYou", new(new("{0} needs you", "{0} 台待处理"), new("{0} need you", "{0} 台待处理"))),
    };

    /// <summary>Sent to the page in the game's language, and again when the language or the translation changes.</summary>
    public static readonly ExiledToolkit.Web.PageWords Words = new("window.__slmachineoverviewWords", Page, PageCounts);

    /// <summary>Time left with days in front, and a finish time on a later day than now.</summary>
    public static readonly Phrase DaysAndClock = new("{0}d {1}", "{0}天 {1}");
    public static readonly Phrase LaterDayClock = new("+{0}d {1}", "+{0}天 {1}");

    public static string KindName(MachineKind kind, bool isChinese) =>
        KindNames.TryGetValue(kind, out var name) ? name.Pick(isChinese) : throw new ArgumentOutOfRangeException(nameof(kind), kind, null);

    public static string Name(MachineRow row, bool isChinese) => string.IsNullOrWhiteSpace(row.Name) ? KindName(row.Kind, isChinese) : row.Name;

    /// <summary>The second line of a row: the product's name, a bin's item count, or the plants' counts.</summary>
    public static string Product(Contents? contents, bool isChinese) => contents switch
    {
        null => "",
        Contents.Named named => named.Name,
        Contents.Items items => Items.Say(isChinese, items.Count),
        Contents.Plants plants => PlantCounts.Say(isChinese, plants.Growing, plants.Ready),
        _ => throw new ArgumentOutOfRangeException(nameof(contents), contents, null),
    };

    public static string State(MachineRow row, bool isChinese) => (row.Kind, row.State) switch
    {
        (MachineKind.Drone, MachineState.Finished) => DroneBack.Pick(isChinese),
        (MachineKind.Generator, MachineState.Paused) => GeneratorOff.Pick(isChinese),
        (MachineKind.Plants, MachineState.Finished) => PlantsReady.Pick(isChinese),
        (_, MachineState.Running) => Running.Pick(isChinese),
        (_, MachineState.Paused) => Paused.Pick(isChinese),
        (_, MachineState.Idle) => Idle.Pick(isChinese),
        (_, MachineState.Finished) => Done.Pick(isChinese),
        (_, MachineState.OutOfFuel) => OutOfFuel.Pick(isChinese),
        _ => throw new ArgumentOutOfRangeException(nameof(row), row.State, null),
    };

    /// <summary>
    /// The row's two times, the big one first: time left, then the game time it ends; the finish clock swaps them. A
    /// paused job, or a generator that is off, is not counting down, so it shows time left alone. A generator's time is
    /// its fuel, not a job. Null when the row has no time to show.
    /// </summary>
    public static RowClock? Clock(MachineRow row, long nowSeconds, bool isFinishClock, bool isChinese)
    {
        if (row.RemainSeconds is not { } remain || row.State is not (MachineState.Running or MachineState.Paused)) return null;

        var isGenerator = row.Kind == MachineKind.Generator;
        var left = new TimeText(GameClock.Left(remain, isChinese), (isGenerator ? FuelLeftWord : LeftWord).Pick(isChinese));

        if (row.State != MachineState.Running) return new RowClock(left, null);

        var finish = new TimeText(GameClock.Finish(nowSeconds, remain, isChinese), (isGenerator ? FuelUntilWord : DoneWord).Pick(isChinese));

        return isFinishClock ? new RowClock(finish, left) : new RowClock(left, finish);
    }

    /// <summary>What the player should do about a row, or why it is stopped; empty for a job that is simply running.</summary>
    public static string Hint(MachineRow row, bool isChinese) => (row.Kind, row.State) switch
    {
        (MachineKind.Drone, MachineState.Finished) => HintDroneBack.Pick(isChinese),
        (MachineKind.Plants, MachineState.Finished) => HintHarvest.Pick(isChinese),
        (MachineKind.Drone, MachineState.Idle) => HintDroneHome.Pick(isChinese),
        (MachineKind.Generator, MachineState.Paused) => HintSwitchedOff.Pick(isChinese),
        (_, MachineState.Finished) => HintTakeOut.Pick(isChinese),
        (_, MachineState.OutOfFuel) => HintAddFuel.Pick(isChinese),
        (_, MachineState.Idle) => HintNothingLoaded.Pick(isChinese),
        (_, MachineState.Paused) => HintPaused.Pick(isChinese),
        (_, MachineState.Running) => "",
        _ => throw new ArgumentOutOfRangeException(nameof(row), row.State, null),
    };

    /// <summary>The timer over a machine with the finish clock on.</summary>
    public static string HeadBarFinish(long nowSeconds, double remainSeconds, bool isChinese) => HeadBarAt.Say(isChinese, GameClock.Finish(nowSeconds, remainSeconds, isChinese));

    public static string Describe(RushOutcome outcome, bool isChinese) => outcome switch
    {
        RushOutcome.Rushed rushed => Rushed.Say(isChinese, rushed.Cost, rushed.Name),
        RushOutcome.TooFew => TooFewPoints.Pick(isChinese),
        RushOutcome.NotRushable => NotRushable.Pick(isChinese),
        RushOutcome.Failed => RushFailed.Pick(isChinese),
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null),
    };

    public static string Describe(CollectOutcome outcome, bool isChinese) => outcome switch
    {
        CollectOutcome.Queued queued => CollectQueued.Say(isChinese, queued.Name),
        CollectOutcome.NotReady => NothingToCollect.Pick(isChinese),
        CollectOutcome.Failed => CollectFailed.Pick(isChinese),
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null),
    };

    public static string ToastTitle(DoneNote note, bool isChinese) =>
        (note.What == DoneWhat.OutOfFuel ? GeneratorEmpty : DoneTitles.TryGetValue(note.Row.Kind, out var title) ? title : MachineFinished).Pick(isChinese);

    /// <summary>The machine's name, and what it made when the game names it.</summary>
    public static string ToastBody(DoneNote note, bool isChinese)
    {
        var name = Name(note.Row, isChinese);

        return note.Row.Contents is Contents.Named { Name: var product } && !string.IsNullOrWhiteSpace(product) ? JoinTexts.Label(isChinese, name, product) : name;
    }
}
