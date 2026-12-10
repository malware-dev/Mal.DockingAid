using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace Mal.DockingAid.Tests.Tests
{
    /// <summary>The sprites the docking LCD draws for a view, without the game.</summary>
    [TestFixture]
    public class DockingScreenTests
    {
        static readonly Vector2 Lcd = new Vector2(512, 512);

        // A stand-in for the White font: a fixed advance per character, about the game's average.
        static float Measure(string text, float scale) => text.Length * 18f * scale;

        static List<MySprite> Draw(DockingScreenView view, Vector2 surface, Vector2 texture)
        {
            var sprites = new List<MySprite>();
            new DockingScreen(Measure).Draw(view, surface, texture, DockingAidPalette.Default, sprites);
            return sprites;
        }

        static DockingScreenView Tracking(double pitch, double yaw, double ringRight = 0, double ringUp = 0, Vector3D thrust = default(Vector3D)) => new DockingScreenView
        {
            Kind = DockingScreenKind.Tracking,
            ConnectorName = "Connector",
            Alignment = new AlignmentData { Range = 8, InputPitch = pitch, InputYaw = yaw, Thrust = thrust, LateralLength = thrust.Length() },
            Ring = new RingGeometry { Depth = 8, Right = ringRight, Up = ringUp, RadiusMetres = 0.5, CosTilt = 1 }
        };

        // The pitch chevrons are the pair drawn unturned and turned half a circle; the yaw pair a quarter either way.
        static IEnumerable<MySprite> Chevrons(List<MySprite> sprites, params float[] rotations) =>
            sprites.Where(s => s.Data == "AH_BoreSight" && rotations.Any(r => Math.Abs(s.RotationOrScale - r) < 1e-4f))
                .Take(2);

        [Test]
        public void Every_screen_starts_with_its_background()
        {
            foreach (DockingScreenKind kind in Enum.GetValues(typeof(DockingScreenKind)))
            {
                var sprites = Draw(new DockingScreenView { Kind = kind }, Lcd, Lcd);
                Assert.That(sprites[0].Data, Is.EqualTo("SquareSimple"), kind.ToString());
                Assert.That(sprites.Count, Is.GreaterThan(1), kind.ToString());
            }
        }

        [Test]
        public void Pitch_down_input_puts_the_pitch_chevrons_below_centre()
        {
            var chevrons = Chevrons(Draw(Tracking(-0.2, 0), Lcd, Lcd), 0f, (float)Math.PI).ToList();
            Assert.That(chevrons, Has.Count.EqualTo(2));
            Assert.That(chevrons.All(c => c.Position.Value.Y > 256), Is.True);
        }

        [Test]
        public void Yaw_right_input_puts_the_yaw_chevrons_right_of_centre()
        {
            var chevrons = Chevrons(Draw(Tracking(0, 0.2), Lcd, Lcd), (float)Math.PI / 2, -(float)Math.PI / 2).ToList();
            Assert.That(chevrons, Has.Count.EqualTo(2));
            Assert.That(chevrons.All(c => c.Position.Value.X > 256), Is.True);
        }

        [Test]
        public void Ring_follows_the_target_across_the_screen()
        {
            var right = Draw(Tracking(0, 0, ringRight: 1), Lcd, Lcd);
            var up = Draw(Tracking(0, 0, ringUp: 1), Lcd, Lcd);
            // The ring is the last pair of circles before the cross; the reticle's pair comes first.
            Assert.That(right.Where(s => s.Data == "Circle").ElementAt(2).Position.Value.X, Is.GreaterThan(256));
            Assert.That(up.Where(s => s.Data == "Circle").ElementAt(2).Position.Value.Y, Is.LessThan(256));
        }

        [Test]
        public void A_wide_surface_draws_inside_its_texture()
        {
            var surface = new Vector2(512, 256);
            foreach (var sprite in Draw(Tracking(0, 0), surface, Lcd))
            {
                var position = sprite.Position.Value;
                Assert.That(position.Y, Is.InRange(128f, 384f), sprite.Data);
                Assert.That(position.X, Is.InRange(0f, 512f), sprite.Data);
            }
        }

        [Test]
        public void An_alert_too_wide_for_a_small_screen_is_shrunk_to_fit()
        {
            var small = new Vector2(128, 85);
            var alert = Draw(new DockingScreenView { Kind = DockingScreenKind.NoDockingConnector }, small, new Vector2(128, 128))
                .Last(s => s.Type == SpriteType.TEXT);
            Assert.That(Measure(alert.Data, alert.RotationOrScale), Is.LessThanOrEqualTo(128f));
        }

        static IEnumerable<TestCaseData> Thrusts()
        {
            yield return new TestCaseData(new Vector3D(1, 0.5, 0), "Triangle", (float)Math.PI / 2).SetName("thrust right draws a right arrow");
            yield return new TestCaseData(new Vector3D(-1, 0.5, 0), "Triangle", -(float)Math.PI / 2).SetName("thrust left draws a left arrow");
            yield return new TestCaseData(new Vector3D(0.5, 1, 0), "Triangle", 0f).SetName("thrust up draws an up arrow");
            yield return new TestCaseData(new Vector3D(0.5, -1, 0), "Triangle", (float)Math.PI).SetName("thrust down draws a down arrow");
            yield return new TestCaseData(new Vector3D(0, 0.5, 1), "SquareSimple", (float)Math.PI / 4).SetName("thrust forward draws the cross");
        }

        [TestCaseSource(nameof(Thrusts))]
        public void The_largest_thrust_is_drawn_as_its_symbol(Vector3D thrust, string sprite, float rotation)
        {
            var sprites = Draw(Tracking(0, 0, thrust: thrust), Lcd, Lcd);
            Assert.That(sprites.Count(s => s.Data == "Triangle"), Is.EqualTo(sprite == "Triangle" ? 1 : 0));
            Assert.That(sprites.Any(s => s.Data == sprite && Math.Abs(s.RotationOrScale - rotation) < 1e-4f), Is.True);
        }

        [Test]
        public void Thrust_back_draws_the_dot_and_no_cross()
        {
            var sprites = Draw(Tracking(0, 0, thrust: new Vector3D(0, 0, -1)), Lcd, Lcd);
            Assert.That(sprites.Any(s => s.Data == "Triangle"), Is.False);
            Assert.That(sprites.Any(s => s.Data == "SquareSimple" && Math.Abs(s.RotationOrScale - (float)Math.PI / 4) < 1e-4f), Is.False);
        }

        [Test]
        public void No_symbol_inside_the_good_lateral_limit()
        {
            var plain = Draw(Tracking(0, 0), Lcd, Lcd);
            var inside = Draw(Tracking(0, 0, thrust: new Vector3D(0.2, 0, 0)), Lcd, Lcd);
            Assert.That(inside.Count, Is.EqualTo(plain.Count));
        }

        [Test]
        public void A_symbol_shows_while_the_lateral_error_is_over_the_limit_on_no_one_axis()
        {
            var sprites = Draw(Tracking(0, 0, thrust: new Vector3D(0.25, 0.25, 0)), Lcd, Lcd);
            Assert.That(sprites.Count(s => s.Data == "Triangle"), Is.EqualTo(1));
        }

        [Test]
        public void The_target_ring_draws_over_the_symbol()
        {
            // A ring 0.05 m off the bore at 8 m passes through the symbol.
            var sprites = Draw(Tracking(0, 0, ringRight: 0.05, thrust: new Vector3D(1, 0, 0)), Lcd, Lcd);
            var arrow = sprites.FindIndex(s => s.Data == "Triangle");
            var ring = sprites.FindLastIndex(s => (s.Data == "Circle" || s.Data == "CircleHollow") && s.Position.Value.X > 256.5f);
            Assert.That(arrow, Is.LessThan(ring));
        }

        [Test]
        public void A_far_ring_inside_the_symbol_is_drawn_whole_over_it()
        {
            var view = Tracking(0, 0, ringRight: 0.4, thrust: new Vector3D(1, 0, 0));
            view.Ring.Depth = 60;
            var sprites = Draw(view, Lcd, Lcd);
            var arrow = sprites.FindIndex(s => s.Data == "Triangle");
            Assert.That(sprites.Skip(arrow).Count(s => s.Data == "Circle"), Is.EqualTo(2));
        }
    }
}
