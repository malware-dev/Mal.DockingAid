# Docking Aid

Mal's Docking Aid, a Space Engineers mod: an in-cockpit LCD app that turns a text panel into a live docking
indicator. Each enabled connector looks for the nearest valid target on a different mechanical construct, and the LCD
shows whichever pair is tracking from the pilot's frame, with pitch, yaw and roll cues that follow one rule on every
mount. `README.md` is the developer entry point and `WORKSHOP.md` the player-facing description; read both before
changing behaviour.

The mod has a GitHub repository (`malware-dev/Mal.DockingAid`, branch `main`). It is licensed MIT
(`LICENSE`), not MAL-SEMods.

## Layout

- `Mal.DockingAid/` is the mod, an MDK2 mod project (`Mal.DockingAid.csproj`, C# 6, .NET Framework 4.8). Code goes in
  that folder, game content under `Mal.DockingAid/Content/`.
- `Mal.DockingAid.Tests/` holds NUnit tests that run outside the game:
  `dotnet test Mal.DockingAid.Tests/Mal.DockingAid.Tests.csproj -p:Platform=x64`.
- `Mal.DockingAid.slnx` is the solution. `docs/` and `scripts/` hold supporting material.
- `_backup_2026-05-04_pre_stage4/` is an old backup copy; leave it alone unless Mal says otherwise.

## Building

The mod stands alone: it no longer compiles in the shared `Mal.Mods.Utilities` project (dropped 2026-12-10).
Build with `dotnet build Mal.DockingAid/Mal.DockingAid.csproj -p:Platform=x64`. Any build of the mod deploys it to the
game's Mods folder; `-p:MdkBuildConfiguration=none` compiles without deploying.

## Testing

Three layers, cheapest first; a change is tested in the cheapest layer that can show it.

1. **Math, in the unit tests** (`Mal.DockingAid.Tests`, under a second): alignment, projection, roll sense, and
   `MountTableTests`, every mount through the same ship turns and station offsets in the pilot's frame: the stick rule,
   and where each mount's screen puts an offset target.
2. **Drawing, outside the game** (seconds). `DockingScreen` draws a `DockingScreenView` into sprites with no call into
   the game; `DockingAidLcdApp` only gathers the view. `DockingScreenTests` check the sprites. `Mal.DockingAid.Shots`
   draws every screen on every screen size the game's blocks have, and every mount, with the game's own fonts and
   sprites (Lumel.Sim), into contact sheets: `dotnet build Mal.DockingAid.Shots/Mal.DockingAid.Shots.csproj
   -p:Platform=x64 -p:MdkBuildConfiguration=none`, then run `Mal.DockingAid.Shots/bin/x64/Debug/net48/Mal.DockingAid.Shots.exe
   <folder>`. New sizes, layouts and labels are tried here.
3. **Wiring, in the game** (below): only what needs the game, and pictures that should match the Shots sheets.

## Testing in the game

Use the `se-workbench` and `game-tests` skills: the game is shared with other agents under one lease.

- The mod does nothing on a dedicated server, so its game tests run in the client only, which takes the screen: only
  while Mal is away from the computer, or on his word.
- `Mal.DockingAid.GameTests` is the test plugin. `DockingRig` places the ship the player docks from (control seat,
  battery with the antenna on top, full-block inset LCD running Docking Aid, inset connector on one `Mount`), seats the
  player as its pilot, and places the station (inset connector, battery, antenna) afresh for each `Pose`. Every step
  checks what the mod reports (`DockingReports`, through reflection) and takes an unlit picture of the LCD. Three parts,
  each playable alone with `-Only`:
  - `states`: every screen the LCD shows from real blocks: no pilot reference, tracking, no docking connector, no
    antenna, each no-target hint, a Trading target, out of range and the range slider, READY and LOCKED, and that a
    closed connector's report is dropped.
  - `mounts`: front, aft, top, bottom, left and right, aligned and with the ship pitched nose up: that the real cockpit
    and connector feed the math.
  - `subgrids`: the ship's connector on a piston's head and the station's on a rotor's head, each antenna on its main
    grid only: that antennas count across the whole mechanical construct. The rig builds a head with the joint's own
    terminal action (Add Top Part, AddRotorTopPart); the mod API has no other way.
- Poses are in the pilot's frame: the station offset along the pilot's axes, and the ship turned off true about them.
- A full run takes about 5 minutes, game start included (66 checks before `subgrids`, 2026-12-10; `subgrids` alone takes about 30 s). `scripts/game-test-sheet.py <shots> <prefix> <out.png> [columns]` crops every picture
  to the LCD and tiles them into one labelled sheet for review.
- The test LCD is set to white on black on the placed screen (its object builder colours are not taken), and screen
  close-ups are taken with `GameTestPicture.Take(..., isLit: false)`: the spectator's light washes the screen out.
- `Mal.DockingAid.TestWorld` writes the empty world from Mal's `Template - Empty` save into
  `E:\Data\dockingaid-gametest-worlds`. The mod has no Workshop item, so the world names it by a placeholder,
  `-WorkshopId 1`, which the runner points at the build.
- The client's own user data is `E:\Data\dockingaid-client-test`, seeded from Sprocket Connector's.
- Run, from the repo root:
  `Mal.SeWorkbench.exe lease --project Mal.DockingAid --mode client --session <session> --wait 30 -- pwsh -NoProfile -File
  "D:\Space Engineers\Tools\SeScenario\Mal.SeScenario.GameTests\Run-GameTests.ps1" -Mode Client -Mod
  Mal.DockingAid\Mal.DockingAid.csproj -Tests Mal.DockingAid.GameTests\Mal.DockingAid.GameTests.csproj -World
  "E:\Data\dockingaid-gametest-worlds\Scenario - Docking Aid - Game Test" -WorkshopId 1 -AppData
  E:\Data\dockingaid-client-test`. Add `-Only states` (or `mounts`, comma-separated) to play only those parts.
