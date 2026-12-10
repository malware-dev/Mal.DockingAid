using System.Collections.Generic;

namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     Connectors on subgrids: the ship's on a piston's head and the station's on a rotor's head, each with its antenna on
    ///     its main grid only, tracking each other.
    /// </summary>
    public sealed class SubgridsGameTest
    {
        readonly DockingRig _rig;

        /// <summary>Creates the test on <paramref name="rig" />.</summary>
        public SubgridsGameTest(DockingRig rig)
        {
            _rig = rig;
        }

        /// <summary>Plays the piston ship against a plain station, then against a station on a rotor.</summary>
        public IEnumerator<int> Run()
        {
            foreach (var step in Play(_rig.PlaceShipOnPiston()))
                yield return step;
            if (_rig.ShipConnector == null)
                yield break;

            _rig.PlaceStation(new Pose("aligned", 8));
            foreach (var step in Play(_rig.Show("subgrids-01-ship-on-piston", "Tracking")))
                yield return step;

            foreach (var step in Play(_rig.PlaceStationOnRotor(8)))
                yield return step;
            if (_rig.StationConnector == null)
                yield break;
            foreach (var step in Play(_rig.Show("subgrids-02-station-on-rotor", "Tracking")))
                yield return step;
        }

        static IEnumerable<int> Play(IEnumerator<int> steps)
        {
            while (steps.MoveNext())
                yield return steps.Current;
        }
    }
}
