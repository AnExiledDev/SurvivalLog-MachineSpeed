using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using MachineSpeed.Core;
using Xunit;

namespace MachineSpeed.Tests;

/// <summary>
/// Checks the game build the mod is built against still names things the way the mod looks them up. It reads game-ref
/// (copied by tools/refresh-game-ref.sh), so a game update that renames one fails here instead of in a player's game.
/// </summary>
[Trait("Category", "GameBuild")]
public class GameBuildTests
{
    [Fact]
    public void The_fridge_talent_the_mod_reads_is_in_the_game_effect_table()
    {
        var names = File.ReadLines(GameRef("BepInEx", "data-dump", "Config_Effect.jsonl"))
            .Where(line => line.Length > 0)
            .Select(ConfigName)
            .ToList();

        Assert.Contains(Amounts.FridgeTalentKey, names);
    }

    [Fact]
    public void The_module_the_mod_counts_as_charging_is_the_game_fast_charge_module()
    {
        using var pe = new PEReader(File.OpenRead(GameRef("BepInEx", "interop", "HotUpdate.dll")));
        var metadata = pe.GetMetadataReader();
        var type = metadata.TypeDefinitions.Select(metadata.GetTypeDefinition)
            .Single(t => metadata.GetString(t.Namespace) == "GameCore.HotUpdate" && metadata.GetString(t.Name) == "RobotModuleType");
        var field = type.GetFields().Select(metadata.GetFieldDefinition).Single(f => metadata.GetString(f.Name) == "FastCharge");
        var value = metadata.GetBlobReader(metadata.GetConstant(field.GetDefaultValue()).Value).ReadInt32();

        Assert.Equal(Amounts.ChargingModule, value);
    }

    [Fact]
    public void Every_machines_usual_icon_is_a_picture_the_game_has()
    {
        foreach (var kind in Enum.GetValues<MachineKind>())
        {
            var icon = MachineIcons.KindIcon(kind).Split('/');

            Assert.True(File.Exists(GameRef(["WebUI", .. icon])), $"{kind}: no {MachineIcons.KindIcon(kind)} in game-ref/WebUI");
        }
    }

    private static string? ConfigName(string line)
    {
        using var row = JsonDocument.Parse(line);

        return row.RootElement.GetProperty("ConfigName").GetString();
    }

    private static string GameRef(params string[] parts)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var file = Path.Combine([dir.FullName, "game-ref", .. parts]);

            if (File.Exists(file)) return file;
        }

        throw new FileNotFoundException($"no game-ref/{string.Join('/', parts)} above the tests; run tools/refresh-game-ref.sh");
    }
}
