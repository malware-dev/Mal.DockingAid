using System.Collections.Generic;
using Mal.SeScenario.GameTests;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Interfaces;

namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     Every screen the LCD shows, on the front mount: no pilot reference, tracking, no docking connector, no antenna, each
    ///     no-target hint, a target reached through Trading, out of range and the range slider, ready and locked.
    /// </summary>
    /// <remarks>
    ///     The harness covers the report ladder and the geometry; this checks that the game's antennas, power, terminal settings
    ///     and connector status reach the reports, and shows what the LCD draws for each.
    /// </remarks>
    public sealed class StatesGameTest
    {
        readonly GameTestRun _run;
        readonly DockingRig _rig;

        /// <summary>Creates the test for <paramref name="run" />, on <paramref name="rig" />.</summary>
        public StatesGameTest(GameTestRun run, DockingRig rig)
        {
            _run = run;
            _rig = rig;
        }

        /// <summary>Plays the states in order, each with its picture.</summary>
        public IEnumerator<int> Run()
        {
            if (!_rig.PlaceShip(Mount.Front))
                yield break;
            _rig.PlaceStation(new Pose("aligned", 8));

            foreach (var step in Play(_rig.Show("states-01-no-pilot", "Tracking")))
                yield return step;
            if (!_rig.SeatPilot())
                yield break;
            foreach (var step in Play(_rig.Show("states-02-tracking", "Tracking")))
                yield return step;

            // Far and a metre off to the side: the thrust symbol shows, with a small ring.
            _rig.PlaceStation(new Pose("far, off to the right", 15, right: 1));
            foreach (var step in Play(_rig.Show("states-02b-thrust-over-ring", "Tracking")))
                yield return step;
            _rig.PlaceStation(new Pose("aligned", 8));

            DockingAidMod.SetUsedForDocking(_rig.ShipConnector, false);
            foreach (var step in Play(_rig.Show("states-03-no-docking-connector", "no report")))
                yield return step;
            DockingAidMod.SetUsedForDocking(_rig.ShipConnector, true);

            _rig.ShipAntenna.EnableBroadcasting = false;
            foreach (var step in Play(_rig.Show("states-04-no-antenna", "NoSourceAntenna")))
                yield return step;
            _rig.ShipAntenna.EnableBroadcasting = true;

            _rig.StationAntenna.EnableBroadcasting = false;
            foreach (var step in Play(_rig.Show("states-05-no-antenna-link", "NoTargetInRange", "NoAntennaLink")))
                yield return step;
            _rig.StationAntenna.EnableBroadcasting = true;

            DockingAidMod.SetUsedForDocking(_rig.StationConnector, false);
            foreach (var step in Play(_rig.Show("states-06-no-usable-connectors", "NoTargetInRange", "NotConfigured")))
                yield return step;

            var trading = _rig.StationConnector.GetProperty("Trading")?.As<bool>();
            if (trading == null)
                _run.Report.Fail("states-07-trading-target", "the connector has no Trading property");
            else
            {
                trading.SetValue(_rig.StationConnector, true);
                foreach (var step in Play(_rig.Show("states-07-trading-target", "Tracking")))
                    yield return step;
            }

            _rig.PlaceStation(new Pose("wrong orientation", 6, noseLeft: 60));
            foreach (var step in Play(_rig.Show("states-08-wrong-orientation", "NoTargetInRange", "WrongOrientation")))
                yield return step;

            _rig.PlaceStation(new Pose("out of range", 30));
            foreach (var step in Play(_rig.Show("states-09-out-of-range", "NoTargetInRange")))
                yield return step;
            DockingAidMod.SetDetectionRange(_rig.ShipConnector, 40);
            foreach (var step in Play(_rig.Show("states-10-range-40", "Tracking")))
                yield return step;
            DockingAidMod.SetDetectionRange(_rig.ShipConnector, 20);

            _rig.PlaceStation(new Pose("touching", 0.05));
            foreach (var step in Play(_rig.Show("states-11-ready", "Tracking")))
                yield return step;
            _run.Report.Check("states-11 connectable", _rig.ShipConnector.Status == Sandbox.ModAPI.Ingame.MyShipConnectorStatus.Connectable,
                $"the ship connector is {_rig.ShipConnector.Status}");

            _rig.ShipConnector.Connect();
            foreach (var step in Play(_rig.Show("states-12-locked", "Locked")))
                yield return step;
            _rig.ShipConnector.Disconnect();

            // Four stations were placed and closed above; only the ship's and the last station's connectors stand.
            var reports = DockingReports.Count();
            _run.Report.Check("closed connectors dropped", reports == 2,
                reports < 0
                    ? "the mod's reports could not be read: DockingAidSession.Targeting or its _byConnector was renamed"
                    : $"the mod holds {reports} reports, for the 2 connectors that stand");
        }

        static IEnumerable<int> Play(IEnumerator<int> steps)
        {
            while (steps.MoveNext())
                yield return steps.Current;
        }
    }
}
