using Mal.SeScenario.Worlds;

namespace Mal.DockingAid.TestWorld;

/// <summary>Writes the empty world Docking Aid's game tests run in (Mal.DockingAid.GameTests), from an untouched empty world the game saved.</summary>
public static class Program
{
    // The world's name, under the generated prefix so a later run may replace it; the runner is pointed at its folder.
    static readonly string Name = World.ScenarioName("Docking Aid", "Game Test");

    // The world names the mod by this placeholder, which Run-GameTests.ps1 -WorkshopId 1 points at the packed build as a local
    // mod before the client starts, so it is never looked up.
    const ulong PlaceholderWorkshopId = 1;

    /// <summary>Reads the template world in the first argument and writes the game test world into the folder in the second; --replace writes over the one written before.</summary>
    public static int Main(string[] args)
    {
        var replace = args.Contains("--replace");
        var paths = args.Where(a => a != "--replace").ToArray();
        if (paths.Length != 2)
        {
            Console.Error.WriteLine("Usage: Mal.DockingAid.TestWorld <template world folder> <worlds folder> [--replace]");
            return 1;
        }

        var world = World.Load(paths[0]);
        world.Name = Name;
        world.UseMods(Mod.Workshop(PlaceholderWorkshopId, "Mal's Docking Aid"));
        world.Set("GameMode", "Creative");
        // Nothing spawns but what the tests place.
        world.StopSpawning();
        world.Set("EnvironmentHostility", "SAFE");
        // A test world is started afresh for every run, never saved over by the game.
        world.Set("AutoSaveInMinutes", 0);
        world.RemoveGrids();
        var folder = Path.Combine(paths[1], world.Name);
        world.Save(folder, replace);
        Console.WriteLine("Wrote " + folder);
        return 0;
    }
}
