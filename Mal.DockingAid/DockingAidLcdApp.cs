using System;
using System.Collections.Generic;
using System.Text;
using Sandbox.Game.GameSystems.TextSurfaceScripts;
using Sandbox.ModAPI;
using VRage.Game.GUI.TextPanel;
using VRage.Utils;
using VRageMath;
using IMyTextSurface = Sandbox.ModAPI.Ingame.IMyTextSurface;
using IMyCubeBlock = VRage.Game.ModAPI.Ingame.IMyCubeBlock;
using IMyShipConnector = Sandbox.ModAPI.IMyShipConnector;
using MyShipConnectorStatus = Sandbox.ModAPI.Ingame.MyShipConnectorStatus;

namespace Mal.DockingAid
{
    /// <summary>The Docking Aid LCD app: gathers what the docking connectors report and draws it with a <see cref="DockingScreen" />.</summary>
    [MyTextSurfaceScript("Mal_DockingAid", "Docking Aid")]
    public class DockingAidLcdApp : MyTextSurfaceScriptBase
    {
        /// <inheritdoc />
        public override ScriptUpdate NeedsUpdate
        {
            get { return ScriptUpdate.Update10; }
        }

        readonly ClosureTracker _closure = new ClosureTracker();

        // Reused every frame: MeasureStringInPixels takes a StringBuilder, and the sprites are rebuilt each Update10.
        readonly StringBuilder _measureSb = new StringBuilder(32);
        readonly List<MySprite> _sprites = new List<MySprite>(32);

        readonly DockingScreen _screen;

        DockingAidPalette _palette = DockingAidPalette.Default;
        Color _lastForeground;
        Color _lastBackground;

        /// <inheritdoc />
        public DockingAidLcdApp(IMyTextSurface surface, IMyCubeBlock block, Vector2 size)
            : base(surface, block, size)
        {
            _screen = new DockingScreen(MeasureWidth);
        }

        /// <inheritdoc />
        public override void Run()
        {
            try
            {
                base.Run();
                RunCore();
            }
            catch (Exception e)
            {
                MyLog.Default.WriteLineAndConsole("[Mal.DockingAid] LCD app error: " + e.Message + "\n" + e.StackTrace);
            }
        }

        void RunCore()
        {
            RefreshPaletteIfNeeded();

            // The closure smoother only means anything while a target is in range.
            var view = Gather();
            if (view.Kind == DockingScreenKind.NoDockingConnector || view.Kind == DockingScreenKind.NoAntenna
                || view.Kind == DockingScreenKind.NoTarget)
                _closure.Reset();

            _sprites.Clear();
            _screen.Draw(view, Surface.SurfaceSize, Surface.TextureSize, _palette, _sprites);
            using (var frame = Surface.DrawFrame())
            {
                for (var i = 0; i < _sprites.Count; i++)
                    frame.Add(_sprites[i]);
            }
        }

        // What the screen shows, read from the targeting reports, the source connector and the local pilot.
        DockingScreenView Gather()
        {
            DockingAidSession session;
            if (!DockingAidSession.TryGet(out session))
                return new DockingScreenView { Kind = DockingScreenKind.SessionNotReady };

            var comp = session.Targeting;
            DockingDisplayState state;
            IMyShipConnector src, tgt;
            NoTargetReason noTargetReason;
            if (comp == null || !comp.TryGetCurrent(Block.CubeGrid.EntityId, out state, out src, out tgt, out noTargetReason))
                return new DockingScreenView { Kind = DockingScreenKind.NoDockingConnector };

            if (state == DockingDisplayState.NoSourceAntenna)
                return new DockingScreenView { Kind = DockingScreenKind.NoAntenna };

            if (state == DockingDisplayState.NoTargetInRange || tgt == null)
                return new DockingScreenView { Kind = DockingScreenKind.NoTarget, NoTargetReason = noTargetReason };

            var name = src.CustomName ?? src.DisplayNameText;
            if (state == DockingDisplayState.Locked)
                return new DockingScreenView { Kind = DockingScreenKind.Locked, ConnectorName = name };

            // Camera = source connector's mating axis. The image's "up" is the
            // SHIP's up, taken from the controller the local player is actively
            // piloting on this construct (per-client, no config). ScreenBasis
            // projects that into the plane across the mating axis, so the
            // picture is independent of the connector's build-roll and of where
            // the screen is mounted. Nobody piloting this construct on this
            // client means orientation is undefined: an explicit no-reference
            // screen instead of a silently wrong frame.
            var pilot = ResolvePilotController(src);
            if (pilot == null)
            {
                var range = (ConnectorGeometry.MatingPosition(tgt) - ConnectorGeometry.MatingPosition(src)).Length();
                return new DockingScreenView
                {
                    Kind = DockingScreenKind.NoPilotReference,
                    ConnectorName = name,
                    Range = range,
                    Closure = _closure.Update(tgt.EntityId, range, MyAPIGateway.Session.GameplayFrameCounter)
                };
            }

            var pilotMtx = pilot.WorldMatrix;
            Vector3D screenRight, screenUp;
            DockingProjection.ScreenBasis(ConnectorGeometry.MateAxis(src),
                pilotMtx.Right, pilotMtx.Up, pilotMtx.Forward,
                out screenRight, out screenUp);
            var alignment = DockingAlignment.Compute(src, tgt, pilotMtx.Right, pilotMtx.Up, pilotMtx.Forward);

            return new DockingScreenView
            {
                Kind = DockingScreenKind.Tracking,
                ConnectorName = name,
                Range = alignment.Range,
                Closure = _closure.Update(tgt.EntityId, alignment.Range, MyAPIGateway.Session.GameplayFrameCounter),
                Alignment = alignment,
                Ring = DockingProjection.Measure(src, tgt, screenRight, screenUp),
                IsReady = src.Status == MyShipConnectorStatus.Connectable
            };
        }

        float MeasureWidth(string text, float scale)
        {
            _measureSb.Clear();
            _measureSb.Append(text);
            return Surface.MeasureStringInPixels(_measureSb, DockingScreen.FontId, scale).X;
        }

        void RefreshPaletteIfNeeded()
        {
            var fg = Surface.ScriptForegroundColor;
            var bg = Surface.ScriptBackgroundColor;
            if (fg != _lastForeground || bg != _lastBackground)
            {
                _palette = DockingAidPalette.From(fg, bg);
                _lastForeground = fg;
                _lastBackground = bg;
            }
        }

        // The controller the LOCAL player is actively piloting, but only if
        // it's a real pilot seat (CanControlShip: no passenger seats) AND on
        // the same mechanical construct as the source connector (sitting in a
        // different ship's cockpit must not hijack this aid's orientation).
        static Sandbox.ModAPI.IMyShipController ResolvePilotController(IMyShipConnector src)
        {
            if (src == null) return null;
            var session = MyAPIGateway.Session;
            if (session == null || session.Player == null) return null;
            var ctrl = session.Player.Controller;
            if (ctrl == null) return null;
            var controlled = ctrl.ControlledEntity;
            if (controlled == null) return null;
            var cockpit = controlled.Entity as Sandbox.ModAPI.IMyShipController;
            if (cockpit == null || !cockpit.CanControlShip) return null;
            var cg = cockpit.CubeGrid;
            var sg = src.CubeGrid;
            if (cg == null || sg == null || !cg.IsSameConstructAs(sg)) return null;
            return cockpit;
        }
    }
}
