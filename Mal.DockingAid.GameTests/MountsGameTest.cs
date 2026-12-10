using System.Collections.Generic;

namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     The tracking screen with the docking connector on every mount, aligned and with the ship pitched nose up: that the
    ///     game's cockpit and connector feed the mod's math as the unit tests and the pictures from Mal.DockingAid.Shots assume.
    /// </summary>
    /// <remarks>
    ///     The stick rule and each mount's screen basis are tested in the unit tests (MountTableTests) and drawn by
    ///     Mal.DockingAid.Shots; these pictures should match its mounts sheet.
    /// </remarks>
    public sealed class MountsGameTest
    {
        static readonly Mount[] Mounts = { Mount.Front, Mount.Aft, Mount.Top, Mount.Bottom, Mount.Left, Mount.Right };

        static readonly Pose[] Poses =
        {
            new Pose("aligned", 8),
            new Pose("ship-nose-up-10", 8, noseUp: 10)
        };

        readonly DockingRig _rig;

        /// <summary>Creates the test on <paramref name="rig" />.</summary>
        public MountsGameTest(DockingRig rig)
        {
            _rig = rig;
        }

        /// <summary>Plays the poses on each mount, each with its picture.</summary>
        public IEnumerator<int> Run()
        {
            foreach (var mount in Mounts)
            {
                if (!_rig.PlaceShip(mount) || !_rig.SeatPilot())
                    continue;
                for (var i = 0; i < Poses.Length; i++)
                {
                    _rig.PlaceStation(Poses[i]);
                    var show = _rig.Show($"mounts-{mount.Name}-{i + 1:00}-{Poses[i].Name}", "Tracking");
                    while (show.MoveNext())
                        yield return show.Current;
                }
            }
        }
    }
}
