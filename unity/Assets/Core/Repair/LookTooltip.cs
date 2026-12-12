using System.Collections.Generic;

namespace Forklift.Core
{
    /// Tooltip for the part or fastener under the crosshair. Port of look_target.gd.
    /// Condition comes from the job already applied to the session.
    public static class LookTooltip
    {
        public static LookCard Card(RepairSession session, string partId, string fastenerId)
        {
            if (session == null || session.Tree == null || !session.Tree.Has(partId))
                return new LookCard { Ok = false, Text = "" };
            PartState state = session.Tree.State(partId);
            int condition = session.ConditionOf(partId);
            string name = state.Name;
            string toolId;
            bool owned;
            if (!string.IsNullOrEmpty(fastenerId) && state.Fastener(fastenerId) != null)
            {
                FastenerState bolt = state.Fastener(fastenerId);
                name = bolt.Name;
                OwnedTool(session.Tools, bolt.Tool, bolt.Also, out toolId, out owned);
            }
            else
            {
                List<string> tools = state.Removed ? state.InstallTools : state.RemoveTools;
                FirstTool(session.Tools, tools, out toolId, out owned);
            }
            string toolName = session.Registry.DisplayName(toolId);
            string toolLine = owned ? "Tool: " + toolName : "Requires: " + toolName;
            string text = name + "\nCondition " + condition + "%\n" + toolLine;
            return new LookCard
            {
                Ok = true,
                PartId = partId ?? "",
                FastenerId = fastenerId ?? "",
                Name = name,
                Condition = condition,
                ToolId = toolId,
                ToolName = toolName,
                Owned = owned,
                Text = text,
            };
        }

        static void OwnedTool(ToolInventory tools, string primary, IList<string> extras, out string id, out bool owned)
        {
            if (tools != null && tools.HasTool(primary))
            {
                id = primary ?? "";
                owned = true;
                return;
            }
            if (extras != null && tools != null)
            {
                for (int i = 0; i < extras.Count; i++)
                {
                    string extra = extras[i] ?? "";
                    if (extra != "" && tools.HasTool(extra))
                    {
                        id = extra;
                        owned = true;
                        return;
                    }
                }
            }
            id = primary ?? "";
            owned = false;
        }

        static void FirstTool(ToolInventory tools, IList<string> toolList, out string id, out bool owned)
        {
            if (toolList == null || toolList.Count == 0)
            {
                OwnedTool(tools, "hand_tools", null, out id, out owned);
                return;
            }
            string missing = "";
            for (int i = 0; i < toolList.Count; i++)
            {
                string toolId = toolList[i] ?? "";
                if (toolId == "")
                    continue;
                if (tools == null || !tools.HasTool(toolId))
                {
                    missing = toolId;
                    break;
                }
            }
            if (missing != "")
            {
                id = missing;
                owned = false;
                return;
            }
            id = toolList[0] ?? "";
            owned = true;
        }
    }
}
