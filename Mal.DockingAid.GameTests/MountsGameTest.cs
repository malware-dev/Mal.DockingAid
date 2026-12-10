using System;
using System.Collections.Generic;
using VRageMath;

namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     The tracking screen with the docking connector on every mount, front first as the reference, each through the same
    ///     turns of the ship and offsets of the station in the pilot's frame.
    /// </summary>
    /// <remarks>
    ///     The ship's turns ask for the same stick input on every mount, so their pictures should match the front mount's: that is
    ///     the stick rule the Workshop page promises. The offsets follow each mount's screen basis instead (aft reads like a
    ///     backup camera, the sides like turning one's head), along the two pilot axes that cross the mount's bore.
    /// </remarks>
    public sealed class MountsGameTest
    {
        static readonly Mount[] Mounts = { Mount.Front, Mount.Aft, Mount.Top, Mount.Bottom, Mount.Left, Mount.Right };

        static readonly Pose[] Turns =
        {
            new Pose("aligned", 8),
            new Pose("ship-nose-up-10", 6, noseUp: 10),
            new Pose("ship-nose-left-10", 6, noseLeft: 10),
            new Pose("ship-roll-right-20", 6, rollRight: 20)
        };

        readonly DockingRig _rig;

        /// <summary>Creates the test on <paramref name="rig" />.</summary>
        public MountsGameTest(DockingRig rig)
        {
            _rig = rig;
        }

        /// <summary>Plays the turns and offsets on each mount, each with its picture.</summary>
        public IEnumerator<int> Run()
        {
            foreach (var mount in Mounts)
            {
                if (!_rig.PlaceShip(mount) || !_rig.SeatPilot())
                    continue;
                var poses = new List<Pose>(Turns);
                poses.AddRange(Offsets());
                for (var i = 0; i < poses.Count; i++)
                {
                    _rig.PlaceStation(poses[i]);
                    var show = _rig.Show($"mounts-{mount.Name}-{i + 1:00}-{poses[i].Name}", "Tracking");
                    while (show.MoveNext())
                        yield return show.Current;
                }
            }
        }

        // An offset of 1.5 m along each pilot axis that crosses the bore; the one along it would only change the range.
        IEnumerable<Pose> Offsets()
        {
            var pilot = _rig.PilotFrame;
            var bore = _rig.Bore;
            if (Math.Abs(Vector3D.Dot(pilot.Right, bore)) < 0.5)
                yield return new Pose("target-right-1.5m", 6, right: 1.5);
            if (Math.Abs(Vector3D.Dot(pilot.Up, bore)) < 0.5)
                yield return new Pose("target-up-1.5m", 6, up: 1.5);
            if (Math.Abs(Vector3D.Dot(pilot.Forward, bore)) < 0.5)
                yield return new Pose("target-forward-1.5m", 6, forward: 1.5);
        }
    }
}
