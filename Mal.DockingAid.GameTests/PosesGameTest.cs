using System.Collections.Generic;
using Mal.SeScenario.GameTests;

namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     The tracking screen on every approach this test can name, on the front mount with the pilot seated: ranges, lateral
    ///     offsets, pitch, yaw, roll, a steep tilt, a mix, and the target off the screen.
    /// </summary>
    /// <remarks>
    ///     The harness computes the alignment numbers; this shows what the LCD draws from them in the game, for a person to judge
    ///     the chevrons, the ring and its colour.
    /// </remarks>
    public sealed class PosesGameTest
    {
        /// <summary>Every pose played on the front mount, in order.</summary>
        public static readonly Pose[] Poses =
        {
            new Pose("aligned-15m", 15),
            new Pose("aligned-8m", 8),
            new Pose("aligned-3m", 3),
            new Pose("aligned-1m", 1),
            new Pose("target-right-1.5m", 6, right: 1.5),
            new Pose("target-left-1.5m", 6, right: -1.5),
            new Pose("target-up-1.5m", 6, up: 1.5),
            new Pose("target-down-1.5m", 6, up: -1.5),
            new Pose("ship-nose-up-10", 6, noseUp: 10),
            new Pose("ship-nose-down-10", 6, noseUp: -10),
            new Pose("ship-nose-left-10", 6, noseLeft: 10),
            new Pose("ship-nose-right-10", 6, noseLeft: -10),
            new Pose("ship-roll-right-20", 6, rollRight: 20),
            new Pose("ship-roll-left-20", 6, rollRight: -20),
            new Pose("ship-roll-right-45", 6, rollRight: 45),
            new Pose("ship-roll-right-90", 6, rollRight: 90),
            new Pose("ship-roll-180", 6, rollRight: 180),
            new Pose("ship-nose-up-30", 6, noseUp: 30),
            new Pose("mixed", 6, right: 1, up: -0.8, noseUp: 8, noseLeft: -12, rollRight: 25),
            new Pose("close-mixed", 1.5, right: 0.5, noseUp: 4, rollRight: 10),
            new Pose("offscreen-right", 3, right: 6),
            new Pose("offscreen-up", 3, up: 6)
        };

        readonly DockingRig _rig;

        /// <summary>Creates the test on <paramref name="rig" />.</summary>
        public PosesGameTest(DockingRig rig)
        {
            _rig = rig;
        }

        /// <summary>Plays every pose, each with its picture.</summary>
        public IEnumerator<int> Run()
        {
            if (!_rig.PlaceShip(Mount.Front) || !_rig.SeatPilot())
                yield break;
            for (var i = 0; i < Poses.Length; i++)
            {
                _rig.PlaceStation(Poses[i]);
                var show = _rig.Show($"poses-{i + 1:00}-{Poses[i].Name}", "Tracking");
                while (show.MoveNext())
                    yield return show.Current;
            }
        }
    }
}
