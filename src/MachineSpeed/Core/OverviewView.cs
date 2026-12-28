using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ExiledToolkit.Web;

namespace MachineSpeed.Core;

/// <summary>How the window is to be drawn: the language, the Rush price and whether times are game-clock finish times.</summary>
public readonly record struct ViewSettings(bool IsChinese, double RushPointsPerHour, bool IsFinishClock, long NowSeconds);

/// <summary>
/// The Machines window as overview.js draws it: a few small parts and one piece of JSON for each machine. The window is
/// opened with all of it and then sent only what changed, so one finished machine does not send the whole home again.
/// Names, states, times and whether a Rush button is pressable are decided here; the page has the labels.
/// </summary>
public sealed class OverviewView
{
    private readonly IReadOnlyList<(string Name, string Json)> _parts;
    private readonly IReadOnlyList<(string Key, string Json)> _rows;
    private readonly Dictionary<string, string> _rowsByKey;

    private OverviewView(IReadOnlyList<(string, string)> parts, IReadOnlyList<(string Key, string Json)> rows)
    {
        _parts = parts;
        _rows = rows;
        _rowsByKey = new Dictionary<string, string>(rows.Count);

        foreach (var (key, json) in rows) _rowsByKey[key] = json;
    }

    public static OverviewView Of(MachineRead read, ViewSettings settings, SpeedSettings speeds)
    {
        var home = read as MachineRead.Home;
        var ordered = home == null ? Array.Empty<MachineRow>() : MachineList.Ordered(home.Rows);
        var rows = new (string, string)[ordered.Count];
        var order = new StringBuilder("[");

        for (var i = 0; i < rows.Length; i++)
        {
            var key = Key(ordered[i]);
            var json = new StringBuilder(320);

            Row(json, ordered[i], home!.Points, settings);
            rows[i] = (key, json.ToString());
            order.Append(i == 0 ? "\"" : ",\"").Append(key).Append('"');
        }

        return new OverviewView(
            new[]
            {
                ("home", home == null ? "false" : "true"),
                ("points", home?.Points is { } points ? points.ToString(CultureInfo.InvariantCulture) : "null"),
                ("order", order.Append(']').ToString()),
                ("speeds", Speeds(speeds)),
            },
            rows);
    }

    /// <summary>What differs from the view sent before, or everything when there was none. Null when nothing does.</summary>
    public string? Changes(OverviewView? sent)
    {
        var json = new StringBuilder(1024);

        for (var i = 0; i < _parts.Count; i++)
        {
            if (sent != null && sent._parts[i].Json == _parts[i].Json) continue;

            json.Append(json.Length == 0 ? '{' : ',').Append('"').Append(_parts[i].Name).Append("\":").Append(_parts[i].Json);
        }

        var hasRows = false;

        foreach (var (key, row) in _rows)
        {
            if (sent != null && sent._rowsByKey.TryGetValue(key, out var before) && before == row) continue;

            json.Append(hasRows ? "," : json.Length == 0 ? "{\"rows\":[" : ",\"rows\":[").Append(row);
            hasRows = true;
        }

        if (json.Length == 0) return null;
        if (hasRows) json.Append(']');

        return json.Append('}').ToString();
    }

    private static string Speeds(SpeedSettings speeds)
    {
        var json = new StringBuilder("{");

        Field(json, "preset", SpeedPlan.Known(speeds.Preset).ToString());
        json.Append(",\"machines\":[");

        for (var i = 0; i < speeds.Machines.Count; i++)
        {
            var machine = speeds.Machines[i];

            json.Append(i == 0 ? "{" : ",{");
            Field(json, "kind", MachineKinds.Key(machine.Kind));
            json.Append(',');
            Field(json, "icon", MachineIcons.KindIcon(machine.Kind));
            json.Append(",\"own\":").Append(Number(machine.Own)).Append(",\"now\":").Append(Number(machine.Now)).Append('}');
        }

        json.Append("],\"amounts\":[");

        for (var i = 0; i < speeds.Amounts.Count; i++)
        {
            var (amount, value) = speeds.Amounts[i];

            json.Append(i == 0 ? "{" : ",{");
            Field(json, "name", amount.ToString());
            json.Append(",\"value\":").Append(Number(value)).Append('}');
        }

        return json
            .Append("],\"fuel\":").Append(Number(speeds.CookingFuel))
            .Append(",\"autoStart\":").Append(Flag(speeds.IsShredderAutoStart))
            .Append(",\"follow\":").Append(Flag(speeds.IsFollowingDayLength))
            .Append(",\"toasts\":").Append(Flag(speeds.IsToasting))
            .Append(",\"clock\":").Append(Flag(speeds.IsFinishClock))
            .Append(",\"price\":").Append(Number(speeds.RushPointsPerHour))
            .Append('}')
            .ToString();
    }

    private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Flag(bool value) => value ? "true" : "false";

    /// <summary>The key names one machine across refreshes, so the page can keep its row.</summary>
    public static string Key(MachineRow row) => MachineKinds.Key(row.Kind) + "|" + row.Id.ToString(CultureInfo.InvariantCulture);

    private static void Row(StringBuilder json, MachineRow row, int? points, ViewSettings settings)
    {
        var isChinese = settings.IsChinese;

        json.Append('{');
        Field(json, "key", Key(row));
        json.Append(',');
        Field(json, "kind", MachineKinds.Key(row.Kind));
        json.Append(',');
        Field(json, "name", OverviewTexts.Name(row, isChinese));
        json.Append(',');
        Field(json, "room", row.Room);
        json.Append(',');
        Field(json, "product", OverviewTexts.Product(row.Contents, isChinese));
        json.Append(',');
        Field(json, "productIcon", row.ProductIcon);
        json.Append(',');
        Field(json, "state", row.State.ToString().ToLowerInvariant());
        json.Append(',');
        Field(json, "stateText", OverviewTexts.State(row, isChinese));
        json.Append(',');
        Field(json, "group", MachineList.Group(row).ToString().ToLowerInvariant());
        json.Append(',');
        Field(json, "icon", row.Icon);
        json.Append(',');
        Field(json, "hint", OverviewTexts.Hint(row, isChinese));
        json.Append(",\"progress\":");
        json.Append(row.Progress is { } progress ? progress.ToString("0.###", CultureInfo.InvariantCulture) : "null");
        json.Append(",\"time\":");
        Clock(json, OverviewTexts.Clock(row, settings.NowSeconds, settings.IsFinishClock, isChinese));
        json.Append(",\"rush\":");
        Rush(json, row, points, settings);
        json.Append(",\"collect\":").Append(Flag(Collecting.Can(row))).Append('}');
    }

    // Unread points hide the button rather than show a price the player cannot weigh.
    private static void Rush(StringBuilder json, MachineRow row, int? points, ViewSettings settings)
    {
        var isChinese = settings.IsChinese;
        var plan = points is { } have ? RushCost.Plan(row, have, settings.RushPointsPerHour) : new RushPlan.NotRushable();

        switch (plan)
        {
            case RushPlan.Affordable affordable:
                RushButton(json, affordable.Cost, isPressable: true, "");
                break;
            case RushPlan.TooFew tooFew:
                RushButton(json, tooFew.Cost, isPressable: false, OverviewTexts.RushTooFewShort.Say(isChinese, tooFew.Cost, tooFew.Points));
                break;
            default:
                json.Append("null");
                break;
        }
    }

    // "why" is the short line under a Rush the player cannot afford; the game's web view draws no hover tips.
    private static void RushButton(StringBuilder json, int cost, bool isPressable, string why)
    {
        json.Append('{');
        json.Append("\"cost\":").Append(cost).Append(",\"ok\":").Append(isPressable ? "true" : "false").Append(',');
        Field(json, "why", why);
        json.Append('}');
    }

    private static void Clock(StringBuilder json, RowClock? clock)
    {
        if (clock is not { } shown)
        {
            json.Append("null");

            return;
        }

        json.Append("{\"main\":");
        Time(json, shown.Main);
        json.Append(",\"other\":");

        if (shown.Other is { } other) Time(json, other);
        else json.Append("null");

        json.Append('}');
    }

    private static void Time(StringBuilder json, TimeText time)
    {
        json.Append('{');
        Field(json, "value", time.Value);
        json.Append(',');
        Field(json, "word", time.Word);
        json.Append('}');
    }

    private static void Field(StringBuilder json, string name, string value) => json.Append('"').Append(name).Append("\":").Append(JsText.Literal(value));
}
