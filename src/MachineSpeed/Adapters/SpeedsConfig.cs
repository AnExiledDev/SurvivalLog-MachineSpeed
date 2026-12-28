using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using MachineSpeed.Core;

namespace MachineSpeed.Adapters;

/// <summary>The speed and amount settings the window shows, in the order the Settings tab lists them.</summary>
internal sealed record SpeedEntries(
    ConfigEntry<Preset> Preset, ConfigEntry<float> CookingFuel, ConfigEntry<bool> ShredderAutoStart, ConfigEntry<bool> FollowDayLength,
    IReadOnlyList<(Amount Amount, ConfigEntry<float> Entry)> Amounts,
    params (MachineKind Kind, ConfigEntry<float> Entry)[] Machines);

/// <summary>
/// The settings behind the window's Settings tab. Read gives what they are now, and Apply writes one the player changed;
/// the mod watches every one of them, so it takes effect at once. In a world with settings of its own, the world's value
/// is the one that changes, the same as in the Mod Manager.
/// </summary>
internal sealed class SpeedsConfig
{
    private readonly PlannedSpeeds _speeds;
    private readonly SpeedEntries _entries;
    private readonly ConfigEntry<bool> _toasts;
    private readonly ConfigEntry<bool> _finishClock;
    private readonly ConfigEntry<float> _rushPointsPerHour;

    public SpeedsConfig(PlannedSpeeds speeds, SpeedEntries entries, ConfigEntry<bool> toasts, ConfigEntry<bool> finishClock, ConfigEntry<float> rushPointsPerHour)
    {
        _speeds = speeds;
        _entries = entries;
        _toasts = toasts;
        _finishClock = finishClock;
        _rushPointsPerHour = rushPointsPerHour;
    }

    public IEnumerable<ConfigEntryBase> Entries =>
        _entries.Machines.Select(machine => (ConfigEntryBase)machine.Entry).Concat(_entries.Amounts.Select(amount => amount.Entry)).Concat(new ConfigEntryBase[] { _entries.Preset, _entries.CookingFuel, _entries.ShredderAutoStart, _entries.FollowDayLength, _toasts, _finishClock, _rushPointsPerHour });

    public SpeedSettings Read()
    {
        var machines = new MachinePace[_entries.Machines.Length];

        for (var i = 0; i < machines.Length; i++)
        {
            var (kind, entry) = _entries.Machines[i];

            machines[i] = new MachinePace(kind, Speed.From(entry.Value).Value, _speeds.Now(entry).Value);
        }

        return new SpeedSettings(
            _entries.Preset.Value, machines, _entries.Amounts.Select(known => (known.Amount, AmountRules.Read(known.Amount, known.Entry.Value).Value)).ToArray(), FuelUse.From(_entries.CookingFuel.Value).Value, _entries.ShredderAutoStart.Value, _entries.FollowDayLength.Value,
            _toasts.Value, _finishClock.Value, RushCost.Rate(_rushPointsPerHour.Value));
    }

    public void Apply(SettingChange change)
    {
        switch (change)
        {
            case SettingChange.PresetTo preset:
                _entries.Preset.Value = preset.Preset;
                break;
            case SettingChange.MachineSpeedTo machine:
                _entries.Machines.First(known => known.Kind == machine.Kind).Entry.Value = machine.Speed;
                break;
            case SettingChange.AmountTo amount:
                _entries.Amounts.First(known => known.Amount == amount.Amount).Entry.Value = amount.Value;
                break;
            case SettingChange.CookingFuelTo fuel:
                _entries.CookingFuel.Value = fuel.Amount;
                break;
            case SettingChange.RushPriceTo price:
                _rushPointsPerHour.Value = price.PointsPerHour;
                break;
            case SettingChange.SwitchTo to:
                Entry(to.Switch).Value = to.IsOn;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(change), change, "unhandled setting change");
        }
    }

    private ConfigEntry<bool> Entry(SpeedSwitch name) => name switch
    {
        SpeedSwitch.ShredderAutoStart => _entries.ShredderAutoStart,
        SpeedSwitch.FollowDayLength => _entries.FollowDayLength,
        SpeedSwitch.Toasts => _toasts,
        SpeedSwitch.FinishClock => _finishClock,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };
}
