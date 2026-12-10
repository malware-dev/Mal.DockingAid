using System;
using System.Collections.Generic;
using Mal.DockingAid.Tests.TestUtilities;
using NUnit.Framework;
using VRageMath;

namespace Mal.DockingAid.Tests.Tests
{
    /// <summary>
    ///     Every mount through the same ship turns and station offsets, in the pilot's frame: the stick rule (the same
    ///     turn asks for the same stick input on every mount) and where each mount's screen puts an offset target.
    /// </summary>
    [TestFixture]
    public class MountTableTests
    {
        static readonly Vector3D PilotRight = new Vector3D(1, 0, 0);
        static readonly Vector3D PilotUp = new Vector3D(0, 1, 0);
        static readonly Vector3D PilotForward = new Vector3D(0, 0, -1);

        const double Turn = 10 * Math.PI / 180;
        const double Distance = 8;
        const float ReticleRadius = 100;

        /// <summary>The six mounts: each connector's bore in the pilot's frame.</summary>
        static IEnumerable<TestCaseData> Mounts()
        {
            yield return new TestCaseData(PilotForward).SetName("front");
            yield return new TestCaseData(-PilotForward).SetName("aft");
            yield return new TestCaseData(PilotUp).SetName("top");
            yield return new TestCaseData(-PilotUp).SetName("bottom");
            yield return new TestCaseData(-PilotRight).SetName("left");
            yield return new TestCaseData(PilotRight).SetName("right");
        }

        // Rodrigues rotation of v about a unit axis by angle (right-handed).
        static Vector3D Rotate(Vector3D v, Vector3D axis, double angle)
        {
            var k = Vector3D.Normalize(axis);
            double c = Math.Cos(angle), s = Math.Sin(angle);
            return v * c + Vector3D.Cross(k, v) * s + k * (Vector3D.Dot(k, v) * (1.0 - c));
        }

        static Vector3D AnyAcross(Vector3D bore) =>
            Math.Abs(Vector3D.Dot(bore, PilotUp)) < 0.5 ? PilotUp : PilotForward;

        // The ship turned off true by `angle` about the pilot axis `axis`: the pilot frame stays put and the station
        // turns the other way about the ship connector's mating point.
        static AlignmentData Turned(Vector3D bore, Vector3D axis, double angle)
        {
            var source = FakeConnector.At(Vector3D.Zero, bore, AnyAcross(bore));
            var mate = ConnectorGeometry.MatingPosition(source);
            var centre = mate + bore * (Distance + FakeConnector.LargeGridSize / 2);
            var target = FakeConnector.At(mate + Rotate(centre - mate, axis, -angle), Rotate(-bore, axis, -angle),
                Rotate(AnyAcross(bore), axis, -angle));
            return DockingAlignment.Compute(source, target, PilotRight, PilotUp, PilotForward);
        }

        // The ring's centre on the screen (pixels from the reticle, Y down) for a station offset 1.5 m along the pilot
        // axis `along` at 6 m.
        static Vector2 RingFor(Vector3D bore, Vector3D along)
        {
            var source = FakeConnector.At(Vector3D.Zero, bore, AnyAcross(bore));
            var mate = ConnectorGeometry.MatingPosition(source);
            var target = FakeConnector.At(mate + bore * (6 + FakeConnector.LargeGridSize / 2) + along * 1.5, -bore, AnyAcross(bore));
            Vector3D screenRight, screenUp;
            DockingProjection.ScreenBasis(bore, PilotRight, PilotUp, PilotForward, out screenRight, out screenUp);
            return DockingProjection.Project(source, target, screenRight, screenUp, Vector2.Zero, ReticleRadius, 10000).ScreenCenter;
        }

        [TestCaseSource(nameof(Mounts))]
        public void Nose_up_asks_for_nose_down_on_every_mount(Vector3D bore)
        {
            var a = Turned(bore, PilotRight, Turn);
            Assert.That(a.InputPitch, Is.EqualTo(-Turn).Within(Turn * 0.1), "pitch");
            Assert.That(a.InputYaw, Is.EqualTo(0).Within(Turn * 0.1), "yaw");
            Assert.That(a.InputRoll, Is.EqualTo(0).Within(Turn * 0.1), "roll");
        }

        [TestCaseSource(nameof(Mounts))]
        public void Nose_left_asks_for_nose_right_on_every_mount(Vector3D bore)
        {
            var a = Turned(bore, PilotUp, Turn);
            Assert.That(a.InputYaw, Is.EqualTo(Turn).Within(Turn * 0.1), "yaw");
            Assert.That(a.InputPitch, Is.EqualTo(0).Within(Turn * 0.1), "pitch");
            Assert.That(a.InputRoll, Is.EqualTo(0).Within(Turn * 0.1), "roll");
        }

        [TestCaseSource(nameof(Mounts))]
        public void Roll_right_asks_for_roll_left_on_every_mount(Vector3D bore)
        {
            var a = Turned(bore, PilotForward, Turn);
            Assert.That(a.InputRoll, Is.EqualTo(-Turn).Within(Turn * 0.1), "roll");
            Assert.That(a.InputPitch, Is.EqualTo(0).Within(Turn * 0.1), "pitch");
            Assert.That(a.InputYaw, Is.EqualTo(0).Within(Turn * 0.1), "yaw");
        }

        // Where each mount's screen shows a station offset along each pilot axis across its bore: (right, down) signs.
        // Front and aft read like a windscreen and a backup camera; a side mount reads like turning the head, so ahead
        // is right on the left mount and left on the right mount; on top ahead is down, on the bottom up.
        static IEnumerable<TestCaseData> Offsets()
        {
            yield return new TestCaseData(PilotForward, PilotRight, 1, 0).SetName("front, target right reads right");
            yield return new TestCaseData(PilotForward, PilotUp, 0, -1).SetName("front, target up reads up");
            yield return new TestCaseData(-PilotForward, PilotRight, 1, 0).SetName("aft, target right reads right");
            yield return new TestCaseData(-PilotForward, PilotUp, 0, -1).SetName("aft, target up reads up");
            yield return new TestCaseData(PilotUp, PilotRight, 1, 0).SetName("top, target right reads right");
            yield return new TestCaseData(PilotUp, PilotForward, 0, 1).SetName("top, target ahead reads down");
            yield return new TestCaseData(-PilotUp, PilotRight, 1, 0).SetName("bottom, target right reads right");
            yield return new TestCaseData(-PilotUp, PilotForward, 0, -1).SetName("bottom, target ahead reads up");
            yield return new TestCaseData(-PilotRight, PilotForward, 1, 0).SetName("left, target ahead reads right");
            yield return new TestCaseData(-PilotRight, PilotUp, 0, -1).SetName("left, target up reads up");
            yield return new TestCaseData(PilotRight, PilotForward, -1, 0).SetName("right, target ahead reads left");
            yield return new TestCaseData(PilotRight, PilotUp, 0, -1).SetName("right, target up reads up");
        }

        [TestCaseSource(nameof(Offsets))]
        public void Offset_target_reads_on_the_mounts_side(Vector3D bore, Vector3D along, int right, int down)
        {
            var ring = RingFor(bore, along);
            Assert.That(Math.Sign(Math.Round(ring.X)), Is.EqualTo(right), $"ring at {ring}");
            Assert.That(Math.Sign(Math.Round(ring.Y)), Is.EqualTo(down), $"ring at {ring}");
        }

        // Thrust names the way to the target in the pilot's axes on every mount: for a station 1.5 m along `along`, the
        // component on that axis is +1.5 and the others are nil, whichever way the connector faces.
        [TestCaseSource(nameof(Offsets))]
        public void Thrust_points_at_the_target_in_the_pilots_axes(Vector3D bore, Vector3D along, int right, int down)
        {
            var source = FakeConnector.At(Vector3D.Zero, bore, AnyAcross(bore));
            var mate = ConnectorGeometry.MatingPosition(source);
            var target = FakeConnector.At(mate + bore * (6 + FakeConnector.LargeGridSize / 2) + along * 1.5, -bore, AnyAcross(bore));
            var thrust = DockingAlignment.Compute(source, target, PilotRight, PilotUp, PilotForward).Thrust;
            var expected = new Vector3D(Vector3D.Dot(along, PilotRight), Vector3D.Dot(along, PilotUp), Vector3D.Dot(along, PilotForward)) * 1.5;
            Assert.That((thrust - expected).Length(), Is.LessThan(1e-6), $"thrust {thrust}");
        }
    }
}
