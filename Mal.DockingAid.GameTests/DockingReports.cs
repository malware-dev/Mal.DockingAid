using System.Collections;
using System.Reflection;
using Mal.SeScenario.GameTests;
using Sandbox.ModAPI;

namespace Mal.DockingAid.GameTests
{
    /// <summary>
    ///     What Docking Aid's own session reports for a grid, the same answer its LCD app draws from, read through reflection as
    ///     the mod's types live in an assembly the game compiled.
    /// </summary>
    public sealed class DockingReports
    {
        /// <summary>Whether the mod had a report for the grid at all.</summary>
        public bool HasReport { get; private set; }

        /// <summary>The report's kind, by its name in DockingDisplayState, or why there is none.</summary>
        public string State { get; private set; }

        /// <summary>The connector the report is for, or null.</summary>
        public IMyShipConnector Source { get; private set; }

        /// <summary>The connector being tracked or locked to, or null.</summary>
        public IMyShipConnector Target { get; private set; }

        /// <summary>Why no target was found, by its name in NoTargetReason.</summary>
        public string Reason { get; private set; }

        /// <summary>Reads what the mod reports for the construct of the grid <paramref name="gridId" />.</summary>
        public static DockingReports For(long gridId)
        {
            var sessionType = ModTypes.Find("Mal.DockingAid.DockingAidSession");
            if (sessionType == null)
                return new DockingReports { State = "the mod's session type is not loaded" };
            var sessionArguments = new object[1];
            if (!(bool)sessionType.GetMethod("TryGet").Invoke(null, sessionArguments))
                return new DockingReports { State = "the mod's session is not loaded" };
            var targeting = sessionType.GetProperty("Targeting").GetValue(sessionArguments[0]);
            if (targeting == null)
                return new DockingReports { State = "the mod's session has no Targeting" };

            var arguments = new object[] { gridId, null, null, null, null };
            var hasReport = (bool)targeting.GetType().GetMethod("TryGetCurrent").Invoke(targeting, arguments);
            if (!hasReport)
                return new DockingReports { State = "no report" };
            return new DockingReports
            {
                HasReport = true,
                State = arguments[1].ToString(),
                Source = arguments[2] as IMyShipConnector,
                Target = arguments[3] as IMyShipConnector,
                Reason = arguments[4].ToString()
            };
        }

        /// <summary>
        ///     How many connectors the mod holds a report for, or -1 where that cannot be read. Read from the private
        ///     dictionary of reports, as the mod offers no count.
        /// </summary>
        public static int Count()
        {
            var sessionType = ModTypes.Find("Mal.DockingAid.DockingAidSession");
            var sessionArguments = new object[1];
            if (sessionType == null || !(bool)sessionType.GetMethod("TryGet").Invoke(null, sessionArguments))
                return -1;
            var targeting = sessionType.GetProperty("Targeting")?.GetValue(sessionArguments[0]);
            var field = targeting?.GetType().GetField("_byConnector", BindingFlags.Instance | BindingFlags.NonPublic);
            var reports = field?.GetValue(targeting) as ICollection;
            return reports?.Count ?? -1;
        }

        /// <summary>The report in words, for a check's detail.</summary>
        public override string ToString() => HasReport
            ? $"{State} from {Source?.CustomName ?? "no connector"} to {Target?.CustomName ?? "no connector"}, reason {Reason}"
            : State;
    }
}
