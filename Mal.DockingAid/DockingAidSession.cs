using VRage.Game.Components;

namespace Mal.DockingAid
{
    /// <summary>
    ///     The mod's session component, which holds the docking reports for as long as the world is loaded.
    /// </summary>
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class DockingAidSession : MySessionComponentBase
    {
        // The game constructs block logic and LCD apps with nothing of the mod's, so those reach the session
        // through this.
        static DockingAidSession _instance;

        /// <summary>
        ///     The docking reports from every connector in the world.
        /// </summary>
        public DockingTargetingComponent Targeting { get; private set; }

        /// <summary>
        ///     Returns true and the loaded session if a world with the mod is loaded.
        /// </summary>
        public static bool TryGet(out DockingAidSession instance)
        {
            instance = _instance;
            return instance != null;
        }

        /// <inheritdoc />
        public override void LoadData()
        {
            Targeting = new DockingTargetingComponent();
            _instance = this;
        }

        /// <inheritdoc />
        protected override void UnloadData()
        {
            _instance = null;
            Targeting = null;
        }
    }
}
