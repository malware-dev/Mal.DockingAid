using System.Collections.Generic;
using Mal.SeScenario.GameTests;

namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     The plugin that runs Docking Aid's game tests, in the order they are listed: states, mounts and subgrids, each a part -Only
    ///     can name.
    /// </summary>
    public sealed class DockingAidGameTests : GameTestPlugin
    {
        /// <inheritdoc />
        protected override IEnumerator<int> Run(GameTestRun run)
        {
            // The mod does nothing on a dedicated server: the LCD and the scans are the client's alone.
            if (!run.IsClient)
            {
                run.Report.Note("Docking Aid runs only in a client; nothing to test on a dedicated server");
                yield break;
            }

            using (var rig = new DockingRig(run))
            {
                if (run.Wants("states"))
                {
                    var states = new StatesGameTest(run, rig).Run();
                    while (states.MoveNext())
                        yield return states.Current;
                }

                if (run.Wants("mounts"))
                {
                    var mounts = new MountsGameTest(rig).Run();
                    while (mounts.MoveNext())
                        yield return mounts.Current;
                }

                if (run.Wants("subgrids"))
                {
                    var subgrids = new SubgridsGameTest(rig).Run();
                    while (subgrids.MoveNext())
                        yield return subgrids.Current;
                }
            }
        }
    }
}
