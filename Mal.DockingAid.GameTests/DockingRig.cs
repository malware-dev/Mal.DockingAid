using System;
using System.Collections.Generic;
using Mal.SeScenario.GameTests;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRageMath;

namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     The ship the player docks from and the station it docks to. The ship carries the pilot's seat, a battery with its
    ///     antenna on top, a Docking Aid LCD and the docking connector on one mount; the station an inset connector, a battery and
    ///     an antenna, placed afresh for every pose.
    /// </summary>
    public sealed class DockingRig : IDisposable
    {
        // Far from where the player stood up, so nothing of the world is in the pictures.
        static readonly Vector3D ShipPosition = new Vector3D(0, 0, 300);

        // Half a large cell: the mod takes a connector's mating face to be this far out from its centre (ConnectorGeometry).
        const double HalfCell = 1.25;

        // The blocks of a whole ship: seat, battery, antenna, LCD and connector.
        const int ShipBlocks = 5;

        readonly GameTestRun _run;

        /// <summary>Creates the rig for <paramref name="run" />, with no ship or station yet.</summary>
        public DockingRig(GameTestRun run)
        {
            _run = run;
        }

        /// <summary>The ship, or null.</summary>
        public IMyCubeGrid Ship { get; private set; }

        /// <summary>The pilot's seat on the ship.</summary>
        public IMyCockpit Seat { get; private set; }

        /// <summary>The ship's docking connector.</summary>
        public IMyShipConnector ShipConnector { get; private set; }

        /// <summary>The ship's antenna.</summary>
        public IMyRadioAntenna ShipAntenna { get; private set; }

        /// <summary>The ship's Docking Aid LCD.</summary>
        public IMyTextPanel Lcd { get; private set; }

        /// <summary>The station, or null.</summary>
        public IMyCubeGrid Station { get; private set; }

        /// <summary>The station's connector.</summary>
        public IMyShipConnector StationConnector { get; private set; }

        /// <summary>The station's antenna.</summary>
        public IMyRadioAntenna StationAntenna { get; private set; }

        /// <summary>
        ///     Places the ship with its connector on <paramref name="mount" />, closing the one before, and reports whether it stands
        ///     whole; the pilot is not seated.
        /// </summary>
        public bool PlaceShip(Mount mount)
        {
            Unseat();
            Ship?.Close();
            Ship = PlacedGrid.Place("Docking Test Ship", ShipPosition, Vector3.Forward, Vector3.Up,
                PlacedGrid.Seat(Vector3I.Zero),
                PlacedGrid.Battery(new Vector3I(1, 0, 0)),
                PlacedGrid.Antenna("Ship Antenna", new Vector3I(1, 1, 0)),
                PlacedGrid.DockingLcd(new Vector3I(2, 0, 0)),
                PlacedGrid.Connector("Ship Connector", mount.Cell, mount.Forward, mount.Up));
            Seat = PlacedGrid.Find<IMyCockpit>(Ship);
            ShipConnector = PlacedGrid.Find<IMyShipConnector>(Ship);
            ShipAntenna = PlacedGrid.Find<IMyRadioAntenna>(Ship);
            Lcd = PlacedGrid.Find<IMyTextPanel>(Ship);
            var isWhole = PlacedGrid.Count(Ship) == ShipBlocks && Seat != null && ShipConnector != null && ShipAntenna != null && Lcd != null;
            _run.Report.Check($"ship on the {mount.Name} mount", isWhole, $"the ship stands with {PlacedGrid.Count(Ship)} of its {ShipBlocks} blocks on one grid");
            if (Lcd != null)
            {
                // White on black, the app's own default, so a picture reads at a glance. Set on the placed screen: the text
                // panel's object builder colours were not taken (game test picture, 2026-12-10).
                Lcd.ScriptForegroundColor = Color.White;
                Lcd.ScriptBackgroundColor = Color.Black;
            }

            return isWhole;
        }

        /// <summary>Seats the player's character in the ship's seat, and reports whether the player now pilots it.</summary>
        public bool SeatPilot()
        {
            var character = MyAPIGateway.Session.Player?.Character;
            if (character != null && Seat != null)
                Seat.AttachPilot(character);
            var isSeated = MyAPIGateway.Session.Player?.Controller?.ControlledEntity?.Entity == Seat;
            _run.Report.Check("pilot seated", isSeated, isSeated ? "the player pilots the ship's seat" : "the player does not control the ship's seat");
            return isSeated;
        }

        /// <summary>Takes the player's character out of the seat, where it sits there.</summary>
        public void Unseat()
        {
            if (Seat?.Pilot != null)
                Seat.RemovePilot();
        }

        /// <summary>The ship connector's mating axis, outwards, from its definition's ConnectDirection.</summary>
        /// <remarks>
        ///     The game mates along ConnectDirection.X * Left + Y * Up + Z * Forward, inwards (MyShipConnector.CreateConstraint);
        ///     a definition without one mates along local -Z, its block's forward outwards. The station is placed facing
        ///     along its own forward, so the rig serves connectors that mate along their forward only.
        /// </remarks>
        public Vector3D Bore
        {
            get
            {
                var definition = ShipConnector.SlimBlock.BlockDefinition as MyShipConnectorDefinition;
                var direction = definition?.ConnectDirection ?? Vector3.Zero;
                if (direction.LengthSquared() < 1e-6f)
                    direction = new Vector3(0, 0, -1);
                var block = ShipConnector.WorldMatrix;
                return Vector3D.Normalize(-(direction.X * block.Left + direction.Y * block.Up + direction.Z * block.Forward));
            }
        }

        /// <summary>The pilot's frame: the seat's world matrix.</summary>
        public MatrixD PilotFrame => Seat.WorldMatrix;

        /// <summary>
        ///     Places the station at <paramref name="pose" /> from the ship's connector, closing the one before. The ship's turn is
        ///     made by turning the station the other way about the ship connector's mating face, which leaves the same relative
        ///     pose.
        /// </summary>
        public void PlaceStation(Pose pose)
        {
            Station?.Close();
            var connector = ShipConnector.WorldMatrix;
            var pilot = PilotFrame;
            var mate = connector.Translation + Bore * HalfCell;

            // The ship's turn about the pilot's axes: nose up about right, nose left about up, roll right about forward.
            var shipTurn = MatrixD.CreateFromAxisAngle(pilot.Right, MathHelper.ToRadians(pose.NoseUp))
                * MatrixD.CreateFromAxisAngle(pilot.Up, MathHelper.ToRadians(pose.NoseLeft))
                * MatrixD.CreateFromAxisAngle(pilot.Forward, MathHelper.ToRadians(pose.RollRight));
            var stationTurn = MatrixD.Transpose(shipTurn);

            var trueFace = mate + Bore * pose.Distance + pilot.Right * pose.Right + pilot.Up * pose.Up + pilot.Forward * pose.Forward;
            var face = mate + Vector3D.TransformNormal(trueFace - mate, stationTurn);
            var forward = Vector3D.TransformNormal(-Bore, stationTurn);
            // Any up across the bore: the connector's own, or its backward where it mates along its up.
            var across = Math.Abs(Vector3D.Dot(connector.Up, Bore)) < 0.5 ? connector.Up : connector.Backward;
            var up = Vector3D.TransformNormal(across, stationTurn);
            Station = PlacedGrid.Place("Docking Test Station", face - forward * HalfCell, forward, up,
                PlacedGrid.Connector("Station Connector", Vector3I.Zero, Base6Directions.Direction.Forward, Base6Directions.Direction.Up),
                PlacedGrid.Battery(new Vector3I(0, 0, 1)),
                PlacedGrid.Antenna("Station Antenna", new Vector3I(0, 1, 1)));
            StationConnector = PlacedGrid.Find<IMyShipConnector>(Station);
            StationAntenna = PlacedGrid.Find<IMyRadioAntenna>(Station);
        }

        /// <summary>
        ///     Waits for the scans and the LCD, checks the mod reports <paramref name="state" /> (and <paramref name="reason" />
        ///     where given) for the ship, or only notes the report where <paramref name="state" /> is null, and takes a picture of
        ///     the LCD called <paramref name="name" />.
        /// </summary>
        public IEnumerator<int> Show(string name, string state, string reason = null)
        {
            // An idle connector scans every 100 frames and a tracking one every 10, so three seconds cover a scan and a redraw.
            yield return 3 * GameTestTime.PerSecond;
            var report = DockingReports.For(Ship.EntityId);
            var detail = $"{report}; ship connector {ShipConnector.Status}";
            if (state == null)
                _run.Report.Note($"{name}: {detail}");
            else
                _run.Report.Check(name, report.State == state && (reason == null || report.Reason == reason), detail);

            // The full-block LCD's screen faces its block's right (game test pictures, 2026-12-10).
            var centre = Lcd.GetPosition();
            var picture = GameTestPicture.Take(_run, name, centre + Lcd.WorldMatrix.Right * 4.5, centre, isLit: false);
            while (picture.MoveNext())
                yield return picture.Current;
        }

        /// <summary>Takes the pilot out and closes the ship and the station.</summary>
        public void Dispose()
        {
            Unseat();
            Station?.Close();
            Ship?.Close();
            Station = null;
            Ship = null;
        }
    }
}
