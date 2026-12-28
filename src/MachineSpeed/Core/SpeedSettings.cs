using System;
using System.Collections.Generic;
using System.Globalization;

namespace MachineSpeed.Core;

/// <summary>One machine on the Settings tab: the speed the player set for it, and the speed it runs at now.</summary>
public readonly record struct MachinePace(MachineKind Kind, float Own, float Now);

/// <summary>The "Amounts" settings, named as in the config.</summary>
public enum Amount
{
    ShredderOutput,
    RationPressOutput,
    BrewingOutput,
    CompostOutput,
    HarvestOutput,
    BarrelCapacity,
    RobotCharging,
    FridgeStrength,
    EquipmentWear,
}

/// <summary>How low and how high each amount goes.</summary>
public static class AmountRules
{
    public static (float Least, float Most) Range(Amount amount) => amount switch
    {
        Amount.RobotCharging or Amount.FridgeStrength => (0.1f, 100f),
        Amount.EquipmentWear => (0f, 100f),
        _ => (1f, 100f),
    };

    /// <summary>What a value in the config counts as.</summary>
    public static Multiplier Read(Amount amount, float value)
    {
        var (least, most) = Range(amount);

        return Multiplier.From(value, least, most);
    }
}

/// <summary>The settings the window shows and can change.</summary>
public sealed record SpeedSettings(
    Preset Preset,
    IReadOnlyList<MachinePace> Machines,
    IReadOnlyList<(Amount Amount, float Value)> Amounts,
    float CookingFuel,
    bool IsShredderAutoStart,
    bool IsFollowingDayLength,
    bool IsToasting,
    bool IsFinishClock,
    double RushPointsPerHour);

/// <summary>The settings that are a plain on or off.</summary>
public enum SpeedSwitch
{
    ShredderAutoStart,
    FollowDayLength,
    Toasts,
    FinishClock,
}

/// <summary>
/// A setting the player changed in the window. Parse takes only values the setting accepts as they are, so nothing the
/// page sends is ever saved as something else.
/// </summary>
public abstract record SettingChange
{
    public const double LeastRushPrice = 0.01;
    public const double MostRushPrice = 1000;

    private SettingChange()
    {
    }

    public sealed record PresetTo(Preset Preset) : SettingChange;

    public sealed record MachineSpeedTo(MachineKind Kind, float Speed) : SettingChange;

    public sealed record AmountTo(Amount Amount, float Value) : SettingChange;

    public sealed record CookingFuelTo(float Amount) : SettingChange;

    public sealed record RushPriceTo(float PointsPerHour) : SettingChange;

    public sealed record SwitchTo(SpeedSwitch Switch, bool IsOn) : SettingChange;

    /// <summary>The parts of "set|name|value" after "set"; a machine's speed is "set|speed|kind|value".</summary>
    public static SettingChange? Parse(ReadOnlySpan<string> parts) => parts.Length switch
    {
        2 when parts[0] == "preset" => Named<Preset>(parts[1]) is { } preset ? new PresetTo(preset) : null,
        2 when parts[0] == "fuel" => Number(parts[1], 0, FuelUse.Most) is { } fuel ? new CookingFuelTo(fuel) : null,
        2 when parts[0] == "rushprice" => Number(parts[1], LeastRushPrice, MostRushPrice) is { } price ? new RushPriceTo(price) : null,
        2 when parts[1] is "on" or "off" => Named<SpeedSwitch>(parts[0]) is { } name ? new SwitchTo(name, parts[1] == "on") : null,
        2 when Named<Amount>(parts[0]) is { } amount => Number(parts[1], AmountRules.Range(amount).Least, AmountRules.Range(amount).Most) is { } value ? new AmountTo(amount, value) : null,
        3 when parts[0] == "speed" && MachineKinds.TryParse(parts[1], out var kind) && kind != MachineKind.Generator =>
            Number(parts[2], Speed.Slowest, Speed.Fastest) is { } speed ? new MachineSpeedTo(kind, speed) : null,
        _ => null,
    };

    // The exact name only: TryParse alone would take a number too.
    private static T? Named<T>(string text) where T : struct, Enum => Enum.TryParse<T>(text, out var value) && value.ToString() == text ? value : null;

    private static float? Number(string text, double least, double most) =>
        float.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) && value >= (float)least && value <= most ? value : null;
}
