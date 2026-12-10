using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Lumel.Drawing;
using Lumel.Sim;
using Mal.DockingAid.Tests.TestUtilities;
using VRage.Game.GUI.TextPanel;
using VRage.Utils;
using VRageMath;

namespace Mal.DockingAid.Shots
{
    /// <summary>
    ///     Writes contact sheets of the docking LCD into the folder given, or the current one: every screen on every screen
    ///     size the game's blocks have, and every mount through the same ship turns.
    /// </summary>
    public static class Program
    {
        // The pixel height of a line of the White font at text scale 1 on an LCD: the font's 37 units at 28.8 / 37
        // (Lumel.Sim's SeFontMetrics.FontScale).
        const float LinePixels = 28.8f;

        // Every sheet draws its screens this many pixels wide, so a small screen is enlarged to be judged.
        const float TileWidth = 480f;
        const float LabelHeight = 26f;
        const int Columns = 4;

        static readonly Vector3D PilotRight = new Vector3D(1, 0, 0);
        static readonly Vector3D PilotUp = new Vector3D(0, 1, 0);
        static readonly Vector3D PilotForward = new Vector3D(0, 0, -1);

        /// <summary>Writes the sheets.</summary>
        [STAThread]
        public static void Main(string[] arguments)
        {
            var folder = arguments.Length > 0 ? arguments[0] : Environment.CurrentDirectory;
            Directory.CreateDirectory(folder);
            if (MyLog.Default == null)
                MyLog.Default = new MyLog();
            var content = new SimContent();

            var screens = Screens();
            foreach (var size in Sizes())
                Sheet(Path.Combine(folder, "screens-" + size.Name + ".png"), content, size, screens);
            Sheet(Path.Combine(folder, "mounts-lcd.png"), content, Sizes()[0], Mounts(), 7);
        }

        /// <summary>A screen size as the game makes it: a square texture, and the surface of its aspect centred in it.</summary>
        sealed class ScreenSize
        {
            public string Name;
            public Vector2 Texture;
            public Vector2 Surface;

            public ScreenSize(string name, int resolution, int width, int height)
            {
                Name = name;
                Texture = new Vector2(resolution, resolution);
                var longest = Math.Max(width, height);
                Surface = new Vector2((float)Math.Floor(resolution * (float)width / longest),
                    (float)Math.Floor(resolution * (float)height / longest));
            }
        }

        /// <summary>One labelled screen on a sheet.</summary>
        sealed class Shot
        {
            public string Name;
            public DockingScreenView View;

            public Shot(string name, DockingScreenView view)
            {
                Name = name;
                View = view;
            }
        }

        // The screens the game's blocks have (Content/Data/CubeBlocks ScreenArea), by resolution and aspect.
        static ScreenSize[] Sizes() => new[]
        {
            new ScreenSize("lcd-512", 512, 1, 1),
            new ScreenSize("wide-lcd-512x256", 512, 2, 1),
            new ScreenSize("cockpit-512-5x3", 512, 5, 3),
            new ScreenSize("cockpit-256-1x1", 256, 1, 1),
            new ScreenSize("cockpit-256-5x3", 256, 5, 3),
            new ScreenSize("cockpit-256-4x3", 256, 4, 3),
            new ScreenSize("cockpit-128-3x2", 128, 3, 2),
            new ScreenSize("open-cockpit-128-9x2", 128, 9, 2),
            new ScreenSize("corner-128-7x1", 128, 7, 1),
        };

        static List<Shot> Screens()
        {
            var front = PilotForward;
            var shots = new List<Shot>
            {
                new Shot("no docking connector", new DockingScreenView { Kind = DockingScreenKind.NoDockingConnector }),
                new Shot("no antenna", new DockingScreenView { Kind = DockingScreenKind.NoAntenna }),
                new Shot("no antenna link", new DockingScreenView { Kind = DockingScreenKind.NoTarget, NoTargetReason = NoTargetReason.NoAntennaLink }),
                new Shot("no usable connectors", new DockingScreenView { Kind = DockingScreenKind.NoTarget, NoTargetReason = NoTargetReason.NotConfigured }),
                new Shot("wrong orientation", new DockingScreenView { Kind = DockingScreenKind.NoTarget, NoTargetReason = NoTargetReason.WrongOrientation }),
                new Shot("nothing in range", new DockingScreenView { Kind = DockingScreenKind.NoTarget, NoTargetReason = NoTargetReason.Unknown }),
                new Shot("no pilot reference", new DockingScreenView { Kind = DockingScreenKind.NoPilotReference, ConnectorName = "Connector Front", Range = 8, Closure = 0.5f }),
                new Shot("aligned 8 m", Tracking(front, 8)),
                new Shot("aligned 1 m", Tracking(front, 1)),
                new Shot("target right 1.5 m", Tracking(front, 6, PilotRight * 1.5)),
                new Shot("target right 1 m at 20 m", Tracking(front, 20, PilotRight * 1)),
                new Shot("target up 3 m at 4 m", Tracking(front, 4, PilotUp * 3)),
                new Shot("top mount, target 1 m ahead", Tracking(PilotUp, 8, PilotForward * 1)),
                new Shot("top mount, target 1 m behind", Tracking(PilotUp, 8, -PilotForward * 1)),
                new Shot("ship nose up 10", Tracking(front, 8, turnAxis: PilotRight, turnDegrees: 10)),
                new Shot("ship nose left 10", Tracking(front, 8, turnAxis: PilotUp, turnDegrees: 10)),
                new Shot("ship roll right 20", Tracking(front, 8, turnAxis: PilotForward, turnDegrees: 20)),
                new Shot("off screen right", Tracking(front, 3, PilotRight * 6)),
                new Shot("ready", Tracking(front, 0.05, ready: true)),
                new Shot("locked", new DockingScreenView { Kind = DockingScreenKind.Locked, ConnectorName = "Connector Front" }),
            };
            return shots;
        }

        static List<Shot> Mounts()
        {
            var shots = new List<Shot>();
            var mounts = new[]
            {
                Tuple.Create("front", PilotForward), Tuple.Create("aft", -PilotForward), Tuple.Create("top", PilotUp),
                Tuple.Create("bottom", -PilotUp), Tuple.Create("left", -PilotRight), Tuple.Create("right", PilotRight)
            };
            foreach (var mount in mounts)
            {
                var bore = mount.Item2;
                shots.Add(new Shot(mount.Item1 + " aligned", Tracking(bore, 8)));
                shots.Add(new Shot(mount.Item1 + " nose up 10", Tracking(bore, 8, turnAxis: PilotRight, turnDegrees: 10)));
                shots.Add(new Shot(mount.Item1 + " nose left 10", Tracking(bore, 8, turnAxis: PilotUp, turnDegrees: 10)));
                shots.Add(new Shot(mount.Item1 + " roll right 20", Tracking(bore, 8, turnAxis: PilotForward, turnDegrees: 20)));
                // The station offset 1.5 m along each pilot axis across the bore, and along two at once.
                var offsets = new List<Tuple<string, Vector3D>>();
                if (Math.Abs(Vector3D.Dot(bore, PilotRight)) < 0.5)
                    offsets.Add(Tuple.Create("right", PilotRight));
                if (Math.Abs(Vector3D.Dot(bore, PilotUp)) < 0.5)
                    offsets.Add(Tuple.Create("up", PilotUp));
                if (Math.Abs(Vector3D.Dot(bore, PilotForward)) < 0.5)
                    offsets.Add(Tuple.Create("ahead", PilotForward));
                foreach (var offset in offsets)
                    shots.Add(new Shot(mount.Item1 + " target " + offset.Item1, Tracking(bore, 6, offset.Item2 * 1.5)));
                shots.Add(new Shot(mount.Item1 + " target " + offsets[0].Item1 + " and " + offsets[1].Item1,
                    Tracking(bore, 6, offsets[0].Item2 * 1.2 + offsets[1].Item2 * 0.8)));
            }

            return shots;
        }

        // The tracking screen for a connector mating along `bore` (in the pilot's frame), the station `distance` ahead of
        // it and `offset` across, with the ship turned off true by `turnDegrees` about the pilot axis `turnAxis`.
        static DockingScreenView Tracking(Vector3D bore, double distance, Vector3D offset = default(Vector3D),
            Vector3D turnAxis = default(Vector3D), double turnDegrees = 0, bool ready = false)
        {
            var up = Math.Abs(Vector3D.Dot(bore, PilotUp)) < 0.5 ? PilotUp : PilotForward;
            var source = FakeConnector.At(Vector3D.Zero, bore, up, entityId: 1);
            var mate = ConnectorGeometry.MatingPosition(source);
            var centre = mate + bore * (distance + FakeConnector.LargeGridSize / 2) + offset;
            var angle = -turnDegrees * Math.PI / 180;
            var turn = turnAxis.LengthSquared() > 0 ? MatrixD.CreateFromAxisAngle(turnAxis, angle) : MatrixD.Identity;
            var target = FakeConnector.At(mate + Vector3D.TransformNormal(centre - mate, turn),
                Vector3D.TransformNormal(-bore, turn), Vector3D.TransformNormal(up, turn), entityId: 2);

            Vector3D screenRight, screenUp;
            DockingProjection.ScreenBasis(ConnectorGeometry.MateAxis(source), PilotRight, PilotUp, PilotForward, out screenRight, out screenUp);
            var alignment = DockingAlignment.Compute(source, target, PilotRight, PilotUp, PilotForward);
            return new DockingScreenView
            {
                Kind = DockingScreenKind.Tracking,
                ConnectorName = "Connector",
                Range = alignment.Range,
                Alignment = alignment,
                Ring = DockingProjection.Measure(source, target, screenRight, screenUp),
                IsReady = ready
            };
        }

        static void Sheet(string png, SimContent content, ScreenSize size, List<Shot> shots, int columns = Columns)
        {
            var zoom = TileWidth / size.Surface.X;
            var tile = new Vector2(TileWidth, size.Surface.Y * zoom + LabelHeight);
            var rows = (shots.Count + columns - 1) / columns;
            var width = (int)(columns * (tile.X + 8));
            var height = (int)(rows * (tile.Y + 8));
            var palette = DockingAidPalette.From(Color.White, Color.Black);

            SimShot.Save(png, width, height, content, graphics =>
            {
                var measure = new StringBuilder();
                var pixel = graphics.FromPixelSize(Vector2.One);
                Func<string, float, float> measureWidth = (text, scale) =>
                {
                    measure.Clear().Append(text);
                    return graphics.MeasureText(DockingScreen.FontId, measure, LinePixels * scale * pixel.Y).X / pixel.X;
                };
                var screen = new DockingScreen(measureWidth);
                var sprites = new List<MySprite>();

                for (var i = 0; i < shots.Count; i++)
                {
                    var corner = new Vector2(i % columns * (tile.X + 8), i / columns * (tile.Y + 8));
                    graphics.DrawText(DockingScreen.FontId, shots[i].Name, graphics.FromPixels(corner + new Vector2(4, 2)),
                        18 * pixel.Y, Color.Yellow);

                    sprites.Clear();
                    screen.Draw(shots[i].View, size.Surface, size.Texture, palette, sprites);
                    // The sprites are in texture pixels with the surface centred: moved so the surface's corner sits at the
                    // tile's, and enlarged by the zoom.
                    var origin = corner + new Vector2(0, LabelHeight) - (size.Texture - size.Surface) * 0.5f * zoom;
                    graphics.PushClip(new RectangleF(graphics.FromPixels(corner + new Vector2(0, LabelHeight)),
                        graphics.FromPixelSize(size.Surface * zoom)));
                    foreach (var sprite in sprites)
                        Draw(graphics, sprite, origin, zoom, pixel, measureWidth);
                    graphics.PopClip();
                }
            }, SimShot.Plain(new Color(40, 40, 40)));
            Console.WriteLine(png);
        }

        static void Draw(ScreenSpaceGraphics graphics, MySprite sprite, Vector2 origin, float zoom, Vector2 pixel,
            Func<string, float, float> measureWidth)
        {
            var position = origin + (sprite.Position ?? Vector2.Zero) * zoom;
            var color = sprite.Color ?? Color.White;
            if (sprite.Type == SpriteType.TEXT)
            {
                var scale = sprite.RotationOrScale * zoom;
                var width = measureWidth(sprite.Data, scale);
                if (sprite.Alignment == TextAlignment.CENTER)
                    position.X -= width / 2;
                else if (sprite.Alignment == TextAlignment.RIGHT)
                    position.X -= width;
                graphics.DrawText(sprite.FontId, sprite.Data, graphics.FromPixels(position), LinePixels * scale * pixel.Y, color);
                return;
            }

            var size = (sprite.Size ?? Vector2.Zero) * zoom;
            var corner = graphics.FromPixels(position - size / 2);
            graphics.DrawSprite(MyStringId.GetOrCompute(sprite.Data), new RectangleF(corner, graphics.FromPixelSize(size)), color,
                sprite.RotationOrScale);
        }
    }
}
