using Sandbox.ModAPI;

namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     Docking Aid's own connector settings, set through the mod's ConnectorState as its terminal controls set them. The mod
    ///     adds those controls only to the terminal's list, so a block's SetValue cannot reach them.
    /// </summary>
    public static class DockingAidMod
    {
        /// <summary>Sets whether <paramref name="connector" /> is used for docking.</summary>
        public static void SetUsedForDocking(IMyShipConnector connector, bool isUsed) => Invoke("SetUsedForDocking", connector, isUsed);

        /// <summary>Sets how far <paramref name="connector" /> looks for a target, in metres.</summary>
        public static void SetDetectionRange(IMyShipConnector connector, float range) => Invoke("SetDetectionRange", connector, range);

        static void Invoke(string method, IMyShipConnector connector, object value)
        {
            var setter = SeScenario.GameTests.ModTypes.Find("Mal.DockingAid.ConnectorState")?.GetMethod(method);
            if (setter == null)
                throw new System.InvalidOperationException($"Mal.DockingAid.ConnectorState.{method} is not loaded; the mod did not compile, or it was renamed");
            setter.Invoke(null, new[] { connector, value });
        }
    }
}
