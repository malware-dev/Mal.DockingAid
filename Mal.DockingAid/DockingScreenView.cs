namespace Mal.DockingAid
{
    /// <summary>Everything the docking LCD draws from, gathered from the game before drawing.</summary>
    public struct DockingScreenView
    {
        /// <summary>Which screen to show.</summary>
        public DockingScreenKind Kind;

        /// <summary>Why no target is in range, on <see cref="DockingScreenKind.NoTarget" />.</summary>
        public NoTargetReason NoTargetReason;

        /// <summary>The docking connector's name, on the locked, no-pilot and tracking screens.</summary>
        public string ConnectorName;

        /// <summary>The distance between the mating faces in metres, on the no-pilot and tracking screens.</summary>
        public double Range;

        /// <summary>The closure rate in metres per second, positive approaching, on the no-pilot and tracking screens.</summary>
        public float Closure;

        /// <summary>The alignment the pilot has to fly out, on the tracking screen.</summary>
        public AlignmentData Alignment;

        /// <summary>The target's mating ring in the screen frame, on the tracking screen.</summary>
        public RingGeometry Ring;

        /// <summary>Whether the connectors are close and aligned enough to lock, on the tracking screen.</summary>
        public bool IsReady;
    }
}
