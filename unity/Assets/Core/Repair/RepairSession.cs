using System;
using System.Collections.Generic;
using System.Globalization;

namespace Forklift.Core
{
    /// Hands-on forklift repair. Covers, bolts, fluids, tools, then a test run.
    /// WaitingOnParts is the hook for the parts counter. There is no shop here. Port of repair_session.gd.
    public sealed class RepairSession
    {
        public const int Threshold = 70;
        public const int Bad = 28;
        public const int CleanCondition = 90;
        public const int MinBolt = 1;
        public const int MinClean = 6;
        public const int MinDrain = 5;
        public const int MinFill = 4;
        public const int MinBleed = 6;
        public const int MinGrease = 6;
        public const int MinDiag = 4;
        public const int MinTorque = 2;
        public const int MinGasket = 2;
        public const int MinMess = 3;

        public PartTree Tree;
        public ToolInventory Tools;
        public ToolRegistry Registry;
        public int LaborMinutes;
        public int DiagMinutes;
        public bool CraneAvailable;
        public bool Greased;
        public List<string> Failed = new List<string>();
        public List<string> Picks = new List<string>();
        public List<DiagFinding> Findings = new List<DiagFinding>();
        public List<string> Tray = new List<string>();
        public Dictionary<string, int> Stock = new Dictionary<string, int>();
        public List<string> Waiting = new List<string>();
        public List<string> Tasks = new List<string>();
        public string JobId = "";

        public event Action<IReadOnlyList<string>> WaitingOnParts;

        string _sharedJson = "";
        string _electricJson = "{\"parts\":[]}";
        string _lpgJson = "{\"parts\":[]}";
        DiagnosisBook _diag;

        public RepairSession(ToolInventory tools, ToolRegistry registry)
        {
            Tools = tools;
            Registry = registry;
        }

        public void LoadData(string sharedJson, string electricJson, string lpgJson, string diagnosisJson)
        {
            _sharedJson = sharedJson ?? "";
            _electricJson = string.IsNullOrEmpty(electricJson) ? "{\"parts\":[]}" : electricJson;
            _lpgJson = string.IsNullOrEmpty(lpgJson) ? "{\"parts\":[]}" : lpgJson;
            _diag = DiagnosisBook.Parse(diagnosisJson ?? "{\"tools\":[]}");
        }

        public void Setup(string variant)
        {
            string which = variant ?? "";
            string extra = "{\"parts\":[]}";
            if (which == "lpg")
                extra = _lpgJson;
            else if (which == "electric")
                extra = _electricJson;
            Tree = PartTree.Load(which, _sharedJson, extra);
            LaborMinutes = 0;
            DiagMinutes = 0;
            Greased = false;
            Failed = new List<string>();
            Picks = new List<string>();
            Findings = new List<DiagFinding>();
            Tray = new List<string>();
            Waiting = new List<string>();
            Tasks = new List<string>();
            JobId = "";
            Stock = new Dictionary<string, int>();
            for (int i = 0; i < Tree.Order.Count; i++)
            {
                PartState state = Tree.State(Tree.Order[i]);
                if (state.Replace)
                    Stock[state.Id] = 1;
            }
            Stock["oring"] = 4;
        }

        public void ApplyJob(JobDef job)
        {
            if (job == null)
                throw new ArgumentException("Unknown job");
            string variant = job.Variant ?? "";
            if (variant == "any" || variant == "")
                variant = "electric";
            Setup(variant);
            JobId = job.Id ?? "";
            Tasks = job.Tasks == null ? new List<string>() : new List<string>(job.Tasks);
            if (job.BadParts != null)
            {
                for (int i = 0; i < job.BadParts.Count; i++)
                    MarkBad(job.BadParts[i]);
            }
        }

        public void MarkBad(string partId)
        {
            if (Tree == null || !Tree.InjectFault(partId, Bad))
                return;
            if (!Failed.Contains(partId))
                Failed.Add(partId);
        }

        public List<string> PartIds()
        {
            return new List<string>(Tree.Order);
        }

        public bool IsRemoved(string partId)
        {
            return Tree.State(partId).Removed;
        }

        public bool FastenerOn(string partId, string fastenerId)
        {
            return Tree.State(partId).Fastener(fastenerId).On;
        }

        public List<string> FastenerIds(string partId)
        {
            PartState state = Tree.State(partId);
            var ids = new List<string>();
            for (int i = 0; i < state.Fasteners.Count; i++)
                ids.Add(state.Fasteners[i].Id);
            return ids;
        }

        /// Next fastener after afterId whose On flag matches wantOn. Empty when none remain.
        public string NextFastener(string partId, string afterId, bool wantOn)
        {
            PartState state = Find(partId);
            if (state == null || state.Fasteners.Count == 0)
                return "";
            int start = -1;
            for (int i = 0; i < state.Fasteners.Count; i++)
            {
                if (state.Fasteners[i].Id == afterId)
                {
                    start = i;
                    break;
                }
            }
            int count = state.Fasteners.Count;
            for (int step = 0; step < count; step++)
            {
                FastenerState bolt = state.Fasteners[(start + 1 + step) % count];
                if (bolt.On == wantOn)
                    return bolt.Id;
            }
            return "";
        }

        public bool FastenerTorqued(string partId, string fastenerId)
        {
            return Tree.State(partId).Fastener(fastenerId).Torqued;
        }

        public int ConditionOf(string partId)
        {
            return Tree.State(partId).Condition;
        }

        public string TrayText()
        {
            if (Tray.Count == 0)
                return "Tray is empty";
            return string.Join("\n", Tray);
        }

        public StepResult UseDiag(string toolId)
        {
            DiagnosisBook.Entry spec = _diag == null ? null : _diag.Find(toolId);
            if (spec == null)
                return Fail("Unknown tool");
            string specVariant = spec.Variant ?? "";
            if (specVariant != "any" && specVariant != Tree.Variant)
                return Fail("That tool does not fit this forklift");
            string missing = MissingTool(spec.Tool ?? "");
            if (missing != "")
                return Blocked(missing);
            var lines = new List<string>();
            for (int i = 0; i < spec.Readings.Count; i++)
            {
                string partId = spec.Readings[i].Part ?? "";
                if (!Tree.Has(partId))
                    continue;
                string text = ReadingText(partId, spec.Readings[i].Kind ?? "");
                lines.Add(text);
                Findings.Add(new DiagFinding { Tool = toolId ?? "", Part = partId, Text = text });
            }
            DiagMinutes += MinDiag;
            return new StepResult
            {
                Ok = true,
                Reason = "",
                Requires = "",
                Minutes = MinDiag,
                Text = string.Join("\n", lines),
            };
        }

        public void PickFaults(IList<string> partIds)
        {
            Picks = new List<string>();
            if (partIds == null)
                return;
            for (int i = 0; i < partIds.Count; i++)
            {
                string partId = partIds[i] ?? "";
                if (Tree.Has(partId))
                    Picks.Add(partId);
            }
        }

        /// The part is in hand. A real fault is written onto the sheet.
        public StepResult SpotFault(string partId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            if (!state.Removed)
                return Fail("Take it off first");
            WearReport wear = WearLook.Describe(state);
            if (wear.Fault && !Picks.Contains(partId))
                Picks.Add(partId);
            return new StepResult
            {
                Ok = true,
                Reason = "",
                Requires = "",
                Minutes = 0,
                Fault = wear.Fault,
                Wear = wear.Kind,
                Text = wear.Label,
                Condition = wear.Condition,
            };
        }

        public bool CanQuote()
        {
            return Picks.Count > 0;
        }

        public StepResult RemoveFastener(string partId, string fastenerId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            FastenerState bolt = state.Fastener(fastenerId);
            if (bolt == null)
                return Fail("No such fastener");
            if (!bolt.On)
                return Fail("Already off");
            string missing = MissingAny(bolt.Tool, bolt.Also);
            if (missing != "")
                return Blocked(missing);
            string blocked = BlockerReason(state);
            if (blocked != "")
                return Fail(blocked);
            bolt.On = false;
            bolt.Torqued = false;
            state.Torqued = false;
            Tray.Add(state.Name + " — " + bolt.Name);
            return Spent(MinBolt);
        }

        public StepResult InstallFastener(string partId, string fastenerId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            if (state.Removed)
                return Fail("The part is still off");
            FastenerState bolt = state.Fastener(fastenerId);
            if (bolt == null)
                return Fail("No such fastener");
            if (bolt.On)
                return Fail("Already on");
            string missing = MissingAny(bolt.Tool, bolt.Also);
            if (missing != "")
                return Blocked(missing);
            bolt.On = true;
            bolt.Torqued = !bolt.Torque;
            SyncTorque(state);
            DropTray(state.Name + " — " + bolt.Name);
            return Spent(MinBolt);
        }

        public StepResult RemovePart(string partId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            if (state.Removed)
                return Fail("Already off");
            string missing = MissingAll(state.RemoveTools);
            if (missing != "")
                return Blocked(missing);
            if (state.LiftTool != "" && !Tools.HasTool(state.LiftTool))
                return Blocked(Registry.DisplayName(state.LiftTool));
            string blocked = BlockerReason(state);
            if (blocked != "")
                return Fail(blocked);
            if (state.Drain != "" && !Tree.Fluids[state.Drain].Drained)
            {
                LaborMinutes += MinMess;
                string fluidName = Tree.Fluids[state.Drain].Name;
                return new StepResult
                {
                    Ok = false,
                    Reason = "Drain the " + fluidName + " first",
                    Requires = "",
                    Minutes = MinMess,
                };
            }
            for (int i = 0; i < state.Fasteners.Count; i++)
            {
                if (state.Fasteners[i].On)
                    return Fail("Remove the fasteners first");
            }
            if (state.Crane)
            {
                if (!Tools.HasTool("battery_beam") && partId == "battery")
                    return Blocked(Registry.DisplayName("battery_beam"));
                if (!CraneAvailable)
                    return Fail("needs a crane truck");
            }
            state.Removed = true;
            state.Torqued = false;
            Tray.Add(state.Name);
            return Spent(state.MinutesRemove);
        }

        public StepResult CleanPart(string partId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            if (!state.Removed)
                return Fail("Take it off first");
            if (!state.Cleanable)
                return Fail("This part has to be replaced");
            string missing = MissingTool("hand_tools");
            if (missing != "")
                return Blocked(missing);
            state.Cleaned = true;
            state.Condition = CleanCondition;
            return Spent(MinClean);
        }

        public StepResult FitGasket(string partId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            if (!state.Gasket)
                return Fail("No gasket on this part");
            string missing = MissingTool("hand_tools");
            if (missing != "")
                return Blocked(missing);
            int orings;
            Stock.TryGetValue("oring", out orings);
            if (orings <= 0)
            {
                MarkWaiting("oring");
                return Fail("waiting on parts");
            }
            Stock["oring"] = orings - 1;
            state.GasketFitted = true;
            return Spent(MinGasket);
        }

        public StepResult InstallPart(string partId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            if (!state.Removed)
                return Fail("It is already on");
            string missing = MissingAll(state.InstallTools);
            if (missing != "")
                return Blocked(missing);
            if (state.Crane && !CraneAvailable)
                return Fail("needs a crane truck");
            string blocked = BlockerReason(state);
            if (blocked != "")
                return Fail(blocked);
            if (state.Cover || !state.Replace)
            {
                string loose = LooseUnder(partId);
                if (loose != "")
                    return Fail("Can't close it. Still out: " + loose);
            }
            else if (state.Gasket && !state.GasketFitted)
                return Fail("Fit a new gasket");
            else if (state.Cleaned)
            {
                // Washed parts go back on. They do not take a new one from stock.
            }
            else
            {
                int have;
                Stock.TryGetValue(partId, out have);
                if (have <= 0)
                {
                    MarkWaiting(partId);
                    return Fail("waiting on parts");
                }
                Stock[partId] = have - 1;
                state.Condition = 100;
                state.Cleaned = false;
            }
            state.Removed = false;
            DropTray(state.Name);
            return Spent(state.MinutesInstall);
        }

        public StepResult TorquePart(string partId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            if (state.Removed)
                return Fail("The part is still off");
            if (!state.NeedsTorque)
            {
                state.Torqued = true;
                return Spent(0);
            }
            for (int i = 0; i < state.Fasteners.Count; i++)
            {
                FastenerState bolt = state.Fasteners[i];
                if (bolt.Torque && !bolt.On)
                    return Fail("Bolts are still out");
            }
            string missing = MissingTool("torque_wrench");
            if (missing != "")
                return Blocked(missing);
            for (int i = 0; i < state.Fasteners.Count; i++)
            {
                FastenerState bolt = state.Fasteners[i];
                if (bolt.Torque)
                    bolt.Torqued = true;
            }
            state.Torqued = true;
            return Spent(MinTorque);
        }

        public StepResult TorqueFastener(string partId, string fastenerId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            if (state.Removed)
                return Fail("The part is still off");
            FastenerState bolt = state.Fastener(fastenerId);
            if (bolt == null)
                return Fail("No such fastener");
            if (!bolt.On)
                return Fail("The bolt is still out");
            if (!bolt.Torque)
            {
                bolt.Torqued = true;
                SyncTorque(state);
                return Spent(0);
            }
            string missing = MissingTool("torque_wrench");
            if (missing != "")
                return Blocked(missing);
            bolt.Torqued = true;
            SyncTorque(state);
            return Spent(MinTorque);
        }

        public StepResult SnugPart(string partId)
        {
            PartState state = Find(partId);
            if (state == null)
                return Fail("No such part");
            string missing = MissingTool("ratchet");
            if (missing != "")
                return Blocked(missing);
            for (int i = 0; i < state.Fasteners.Count; i++)
                state.Fasteners[i].Torqued = false;
            state.Torqued = false;
            return Spent(MinTorque);
        }

        public StepResult Drain(string fluidId)
        {
            FluidState fluid;
            if (Tree == null || fluidId == null || !Tree.Fluids.TryGetValue(fluidId, out fluid))
                return Fail("No such fluid");
            string missing = MissingAll(fluid.Tools);
            if (missing != "")
                return Blocked(missing);
            fluid.Drained = true;
            fluid.Filled = false;
            fluid.Bled = false;
            return Spent(MinDrain);
        }

        public StepResult Fill(string fluidId)
        {
            FluidState fluid;
            if (Tree == null || fluidId == null || !Tree.Fluids.TryGetValue(fluidId, out fluid))
                return Fail("No such fluid");
            string missing = MissingTool("hand_tools");
            if (missing != "")
                return Blocked(missing);
            fluid.Filled = true;
            fluid.Drained = false;
            return Spent(MinFill);
        }

        public StepResult Bleed(string fluidId)
        {
            FluidState fluid;
            if (Tree == null || fluidId == null || !Tree.Fluids.TryGetValue(fluidId, out fluid))
                return Fail("No such fluid");
            if (!fluid.Filled)
                return Fail("Fill it first");
            string missing = MissingTool("hand_tools");
            if (missing != "")
                return Blocked(missing);
            fluid.Bled = true;
            return Spent(MinBleed);
        }

        public StepResult Grease()
        {
            string missing = MissingTool("grease_gun");
            if (missing != "")
                return Blocked(missing);
            Greased = true;
            return Spent(MinGrease);
        }

        public bool ReadyForCrane()
        {
            if (Tree == null || !Tree.Has("battery") || IsRemoved("battery"))
                return false;
            if (!CraneAvailable || !Tools.HasTool("battery_beam"))
                return false;
            return IsRemoved("battery_cables") && IsRemoved("battery_retainer");
        }

        public TestRunResult TestRun()
        {
            var hard = new List<string>();
            bool callback = false;
            for (int i = 0; i < Tree.FluidIds.Count; i++)
            {
                FluidState fluid = Tree.Fluids[Tree.FluidIds[i]];
                if (fluid.Drained || !fluid.Filled)
                    hard.Add("Refill the " + fluid.Name);
                if (fluid.Bleed && !fluid.Bled)
                    hard.Add("Bleed the " + fluid.Name);
            }
            for (int i = 0; i < Tree.Order.Count; i++)
            {
                PartState state = Tree.State(Tree.Order[i]);
                if (state.Removed)
                {
                    hard.Add(state.Name + " is still off");
                    continue;
                }
                for (int f = 0; f < state.Fasteners.Count; f++)
                {
                    FastenerState bolt = state.Fasteners[f];
                    if (!bolt.On)
                        hard.Add(bolt.Name + " is still off");
                }
            }
            var systems = new HashSet<string>();
            for (int i = 0; i < Failed.Count; i++)
                systems.Add(Tree.State(Failed[i]).System ?? "");
            for (int i = 0; i < Tree.Order.Count; i++)
            {
                PartState state = Tree.State(Tree.Order[i]);
                if (!systems.Contains(state.System ?? ""))
                    continue;
                if (state.Cover)
                    continue;
                if (state.Condition < Threshold)
                {
                    hard.Add(state.Name + " is still bad");
                    callback = true;
                }
            }
            for (int i = 0; i < Tasks.Count; i++)
            {
                string label = Tasks[i] ?? "";
                if (label == "grease" && !Greased)
                    hard.Add("Grease the fittings");
                else if (label.StartsWith("clean:", StringComparison.Ordinal))
                {
                    string target = label.Substring(6);
                    if (Tree.Has(target))
                    {
                        PartState state = Tree.State(target);
                        if (!state.Cleaned && state.Condition < Threshold)
                        {
                            hard.Add("Clean the " + state.Name);
                            callback = true;
                        }
                    }
                }
            }
            bool looseTorque = false;
            for (int i = 0; i < Tree.Order.Count; i++)
            {
                PartState state = Tree.State(Tree.Order[i]);
                if (state.Removed || !state.NeedsTorque)
                    continue;
                if (!state.Torqued)
                    looseTorque = true;
            }
            if (looseTorque)
                callback = true;
            bool ok = hard.Count == 0;
            if (!ok)
                callback = true;
            return new TestRunResult
            {
                Ok = ok,
                Comeback = callback,
                Callback = callback,
                Labor = LaborMinutes,
                Diag = DiagMinutes,
                Reasons = string.Join("\n", hard),
                Torque = looseTorque,
            };
        }

        public PreviewResult Preview(string action, string partId)
        {
            var tools = new List<string>();
            string key = partId ?? "";
            if (action == "diag")
            {
                DiagnosisBook.Entry spec = _diag == null ? null : _diag.Find(key);
                if (spec != null)
                    tools.Add(spec.Tool ?? "");
            }
            else if (action == "torque")
                tools.Add("torque_wrench");
            else if (action == "grease")
                tools.Add("grease_gun");
            else if (action == "drain")
            {
                FluidState fluid;
                if (Tree != null && Tree.Fluids.TryGetValue(key, out fluid))
                    tools.AddRange(fluid.Tools);
            }
            else if (action == "remove")
            {
                if (Tree != null && Tree.Has(key))
                    tools.AddRange(Tree.State(key).RemoveTools);
            }
            else if (action == "install")
            {
                if (Tree != null && Tree.Has(key))
                    tools.AddRange(Tree.State(key).InstallTools);
            }
            for (int i = 0; i < tools.Count; i++)
            {
                string toolId = tools[i] ?? "";
                if (!Tools.HasTool(toolId))
                {
                    string display = Registry.DisplayName(toolId);
                    return new PreviewResult
                    {
                        Enabled = false,
                        Requires = display,
                        Text = "Requires: " + display,
                    };
                }
            }
            return new PreviewResult { Enabled = true, Requires = "", Text = "" };
        }

        PartState Find(string partId)
        {
            if (Tree == null || !Tree.Has(partId))
                return null;
            return Tree.State(partId);
        }

        string BlockerReason(PartState state)
        {
            for (int i = 0; i < state.BlockedBy.Count; i++)
            {
                string other = state.BlockedBy[i] ?? "";
                if (Tree.Has(other) && !Tree.State(other).Removed)
                    return "Remove the " + Tree.State(other).Name + " first";
            }
            return "";
        }

        string LooseUnder(string coverId)
        {
            for (int i = 0; i < Tree.Order.Count; i++)
            {
                string partId = Tree.Order[i];
                if (partId == coverId)
                    continue;
                PartState state = Tree.State(partId);
                if (!state.Removed)
                    continue;
                for (int b = 0; b < state.BlockedBy.Count; b++)
                {
                    if ((state.BlockedBy[b] ?? "") == coverId)
                        return state.Name;
                }
            }
            return "";
        }

        string MissingAll(IList<string> tools)
        {
            if (tools == null)
                return "";
            for (int i = 0; i < tools.Count; i++)
            {
                string missing = MissingTool(tools[i] ?? "");
                if (missing != "")
                    return missing;
            }
            return "";
        }

        string MissingAny(string primary, IList<string> extras)
        {
            if (Tools.HasTool(primary))
                return "";
            if (extras != null)
            {
                for (int i = 0; i < extras.Count; i++)
                {
                    if (Tools.HasTool(extras[i] ?? ""))
                        return "";
                }
            }
            return MissingTool(primary);
        }

        string MissingTool(string toolId)
        {
            if (Tools.HasTool(toolId))
                return "";
            return Registry.DisplayName(toolId);
        }

        static StepResult Blocked(string display)
        {
            return new StepResult
            {
                Ok = false,
                Reason = "Requires: " + display,
                Requires = display,
                Minutes = 0,
            };
        }

        static StepResult Fail(string reason)
        {
            return new StepResult { Ok = false, Reason = reason, Requires = "", Minutes = 0 };
        }

        StepResult Spent(int minutes)
        {
            LaborMinutes += minutes;
            return new StepResult { Ok = true, Reason = "", Requires = "", Minutes = minutes };
        }

        void MarkWaiting(string partId)
        {
            if (!Waiting.Contains(partId))
                Waiting.Add(partId);
            if (WaitingOnParts != null)
                WaitingOnParts(new List<string>(Waiting));
        }

        void DropTray(string label)
        {
            int index = Tray.IndexOf(label);
            if (index >= 0)
                Tray.RemoveAt(index);
        }

        void SyncTorque(PartState state)
        {
            if (!state.NeedsTorque)
            {
                state.Torqued = true;
                return;
            }
            for (int i = 0; i < state.Fasteners.Count; i++)
            {
                FastenerState bolt = state.Fasteners[i];
                if (bolt.Torque && (!bolt.On || !bolt.Torqued))
                {
                    state.Torqued = false;
                    return;
                }
            }
            state.Torqued = true;
        }

        string ReadingText(string partId, string kind)
        {
            PartState state = Tree.State(partId);
            int condition = state.Condition;
            bool bad = condition < Threshold;
            string name = state.Name;
            switch (kind)
            {
                case "volts":
                    if (bad)
                    {
                        double volts = Snapped(20.0 + condition * 0.15, 0.1);
                        return string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.0} V and falling. Cells are weak.", name, volts);
                    }
                    return string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.0} V under load.", name, 36.4);
                case "continuity":
                    if (bad)
                        return name + ": open. No continuity.";
                    return name + ": continuity is good.";
                case "starter_circuit":
                    if (bad)
                        return name + ": no crank. The solenoid only clicks.";
                    return name + ": starter draw is normal.";
                case "contactor":
                    if (bad)
                        return name + ": clicks, tips are burned.";
                    return name + ": tips are clean.";
                case "pressure":
                    int psi = bad ? 900 + condition * 8 : 2210;
                    if (bad)
                        return name + ": " + psi.ToString(CultureInfo.InvariantCulture) + " PSI, below the 2200 PSI spec.";
                    return name + ": " + psi.ToString(CultureInfo.InvariantCulture) + " PSI, in spec.";
                case "leak":
                    if (bad)
                        return name + ": wet. Oil is leaking.";
                    return name + ": dry.";
                case "tire":
                    return name + ": tread wear " + (100 - condition).ToString(CultureInfo.InvariantCulture) + "%.";
                case "chain_look":
                    if (bad)
                        return name + ": looks stretched.";
                    return name + ": looks even.";
                case "chain":
                    double stretch = Snapped((100 - condition) * 0.08, 0.1);
                    return string.Format(CultureInfo.InvariantCulture, "{0}: stretch {1:0.0}%.", name, stretch);
                case "soap":
                    if (bad)
                        return name + ": soapy water bubbles. It leaks.";
                    return name + ": no bubbles.";
                case "brake":
                    double thickness = Snapped(condition / 100.0 * 12.0, 0.1);
                    if (bad)
                        return string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.0} mm, under the 6 mm spec.", name, thickness);
                    return string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.0} mm.", name, thickness);
                case "code":
                    if (bad)
                        return name + ": stored fault code.";
                    return name + ": no stored code.";
                default:
                    return name + ": checked.";
            }
        }

        static double Snapped(double value, double step)
        {
            if (step == 0.0)
                return value;
            return Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
        }
    }
}
