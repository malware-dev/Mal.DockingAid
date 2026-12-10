namespace Mal.DockingAid
{
    /// <summary>Which of its screens the docking LCD shows.</summary>
    public enum DockingScreenKind
    {
        /// <summary>The mod's session has not started yet.</summary>
        SessionNotReady,

        /// <summary>No connector on the LCD's construct is used for docking.</summary>
        NoDockingConnector,

        /// <summary>The docking connector's construct has no working antenna.</summary>
        NoAntenna,

        /// <summary>No target is in range, for the reason in <see cref="DockingScreenView.NoTargetReason" />.</summary>
        NoTarget,

        /// <summary>The docking connector is locked to its target.</summary>
        Locked,

        /// <summary>A target is tracked, but nobody on this client pilots the construct, so up is undefined.</summary>
        NoPilotReference,

        /// <summary>A target is tracked from the pilot's frame: the full indicator.</summary>
        Tracking
    }
}
