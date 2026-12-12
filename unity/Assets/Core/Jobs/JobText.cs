using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Forklift.Core
{
    /// Panel and hint strings. Findings for hose, starter, and battery come from job_loop.gd.
    /// Every other fault is office.gd finding(), which only special-cases the PM.
    public static class JobText
    {
        public static readonly string[] CheckIds = { "fluid", "voltage", "starter", "leaks" };
        public static readonly string[] CheckLabels =
        {
            "Check fluid",
            "Check battery voltage",
            "Check starter",
            "Look for leaks",
        };

        public static string Finding(string fault, string check)
        {
            if (fault == "hose")
            {
                if (check == "fluid")
                    return "Hydraulic fluid is low.";
                if (check == "voltage")
                    return "Voltage is normal.";
                if (check == "starter")
                    return "The starter spins.";
                if (check == "leaks")
                    return "Oil is dripping at the mast hose.";
            }
            else if (fault == "starter")
            {
                if (check == "fluid")
                    return "Fluid level is fine.";
                if (check == "voltage")
                    return "Battery voltage is good.";
                if (check == "starter")
                    return "No crank. The solenoid only clicks.";
                if (check == "leaks")
                    return "No leaks.";
            }
            else if (fault == "battery")
            {
                if (check == "fluid")
                    return "Fluid level is fine.";
                if (check == "voltage")
                    return "Voltage falls away under load. The battery is dead.";
                if (check == "starter")
                    return "The starter is fine. It dies after running.";
                if (check == "leaks")
                    return "No leaks.";
            }
            else if (fault == "pm")
            {
                if (check == "fluid")
                    return "Fluid is at the mark.";
                if (check == "voltage")
                    return "Voltage is fine.";
                if (check == "starter")
                    return "The starter sounds normal.";
                if (check == "leaks")
                    return "No new leaks. This is a scheduled PM.";
                return "Looks serviceable.";
            }
            return "Nothing stands out.";
        }

        public static string DiagnoseBody(JobOffer active, IDictionary<string, string> findings, IReadOnlyList<JobDef> choices)
        {
            var body = new StringBuilder();
            body.Append(active.Customer);
            body.Append('\n');
            body.Append(active.Symptom);
            body.Append('\n');
            for (int i = 0; i < CheckIds.Length; i++)
            {
                string finding = "not checked";
                string stored;
                if (findings != null && findings.TryGetValue(CheckIds[i], out stored))
                    finding = stored;
                body.Append("\n");
                body.Append((i + 1).ToString(CultureInfo.InvariantCulture));
                body.Append("  ");
                body.Append(CheckLabels[i]);
                body.Append(" \u2014 ");
                body.Append(finding);
            }
            body.Append("\n\nPick the fault");
            if (choices != null)
            {
                for (int i = 0; i < choices.Count; i++)
                {
                    body.Append("\n");
                    body.Append((i + 5).ToString(CultureInfo.InvariantCulture));
                    body.Append("  ");
                    body.Append(choices[i].Title);
                }
            }
            return body.ToString();
        }

        public static string HudJob(JobOffer active, string phase)
        {
            if (active == null || phase == "none")
                return "";
            return "Job: " + active.Customer + " \u2014 " + active.Symptom;
        }

        public static string Hint(bool panelOpen, bool nearForklift, bool nearTerminal, JobOffer active, string phase, bool removed, bool installed, string carrying)
        {
            if (panelOpen)
                return "Esc closes";
            bool idle = active == null || phase == "none";
            if (nearTerminal && idle)
                return "E: Job board";
            if (phase == "repair")
            {
                if (!removed)
                    return "E: Swap the part (stub)";
                if (installed)
                    return "E: Test run";
                if (carrying == null || carrying.Length == 0)
                    return "E: Take the part from the truck";
                return "E: Install the part";
            }
            if (phase == "travel" || phase == "diagnose")
            {
                if (nearForklift)
                    return "E: Diagnose the forklift";
                return "Drive to the SITE marker";
            }
            return "";
        }
    }
}
