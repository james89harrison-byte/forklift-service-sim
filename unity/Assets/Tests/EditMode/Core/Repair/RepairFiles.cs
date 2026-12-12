using System;
using System.IO;
using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public static class RepairFiles
    {
        public static string Shared;
        public static string Electric;
        public static string Lpg;
        public static string Diagnosis;
        public static string ToolsJson;
        public static string CatalogJson;
        public static JobCatalog Jobs;
        public static ToolRegistry Registry;
        public static ToolCatalog Catalog;

        public static void Ensure()
        {
            if (Shared != null)
                return;
            string data = UnityDataDir();
            Shared = File.ReadAllText(Path.Combine(data, "parts", "shared.json"));
            Electric = File.ReadAllText(Path.Combine(data, "parts", "electric.json"));
            Lpg = File.ReadAllText(Path.Combine(data, "parts", "lpg.json"));
            Diagnosis = File.ReadAllText(Path.Combine(data, "parts", "diagnosis.json"));
            ToolsJson = File.ReadAllText(Path.Combine(data, "tools", "tools.json"));
            CatalogJson = File.ReadAllText(Path.Combine(data, "tools", "catalog.json"));
            Jobs = JobCatalog.Parse(File.ReadAllText(Path.Combine(data, "jobs", "catalog.json")));
            Registry = ToolRegistry.Parse(ToolsJson);
            Catalog = ToolCatalog.Parse(CatalogJson);
        }

        public static string UnityDataDir()
        {
            string fromBase = Walk(AppContext.BaseDirectory);
            if (fromBase != null)
                return fromBase;
            string fromCwd = Walk(Directory.GetCurrentDirectory());
            if (fromCwd != null)
                return fromCwd;
            throw new FileNotFoundException("Could not find Assets/Resources/Data");
        }

        public static string RepoDataDir()
        {
            string unity = UnityDataDir();
            string repo = Path.GetFullPath(Path.Combine(unity, "..", "..", "..", ".."));
            string data = Path.Combine(repo, "data");
            if (!Directory.Exists(data))
                throw new FileNotFoundException("Could not find repo data/ next to " + unity);
            return data;
        }

        public static RepairSession Session(ToolInventory tools, string variant)
        {
            Ensure();
            var session = new RepairSession(tools, Registry);
            session.LoadData(Shared, Electric, Lpg, Diagnosis);
            session.Setup(variant);
            return session;
        }

        public static RepairSession Job(ToolInventory tools, string jobId)
        {
            Ensure();
            var session = new RepairSession(tools, Registry);
            session.LoadData(Shared, Electric, Lpg, Diagnosis);
            session.ApplyJob(Jobs.Find(jobId));
            return session;
        }

        public static void Arm(ToolInventory tools, params string[] ids)
        {
            for (int i = 0; i < ids.Length; i++)
                tools.AddTool(ids[i]);
        }

        public static void OwnAll(ToolInventory tools)
        {
            Ensure();
            tools.Reset();
            for (int i = 0; i < Registry.Ids.Count; i++)
                tools.AddTool(Registry.Ids[i]);
        }

        public static void BoltsOff(RepairSession session, string partId)
        {
            var ids = session.FastenerIds(partId);
            for (int i = 0; i < ids.Count; i++)
            {
                if (!session.FastenerOn(partId, ids[i]))
                    continue;
                StepResult result = session.RemoveFastener(partId, ids[i]);
                Assert.IsTrue(result.Ok, "bolt off " + partId + " " + ids[i] + " (" + result.Reason + ")");
            }
        }

        public static void BoltsOn(RepairSession session, string partId)
        {
            var ids = session.FastenerIds(partId);
            for (int i = 0; i < ids.Count; i++)
            {
                if (session.FastenerOn(partId, ids[i]))
                    continue;
                StepResult result = session.InstallFastener(partId, ids[i]);
                Assert.IsTrue(result.Ok, "bolt on " + partId + " " + ids[i] + " (" + result.Reason + ")");
            }
        }

        public static void Off(RepairSession session, string partId)
        {
            BoltsOff(session, partId);
            StepResult result = session.RemovePart(partId);
            Assert.IsTrue(result.Ok, "remove " + partId + " (" + result.Reason + ")");
        }

        public static void On(RepairSession session, string partId)
        {
            StepResult result = session.InstallPart(partId);
            Assert.IsTrue(result.Ok, "install " + partId + " (" + result.Reason + ")");
            BoltsOn(session, partId);
            if (session.Tree.State(partId).NeedsTorque)
            {
                StepResult torqued = session.TorquePart(partId);
                Assert.IsTrue(torqued.Ok, "torque " + partId + " (" + torqued.Reason + ")");
            }
        }

        static string Walk(string start)
        {
            if (string.IsNullOrEmpty(start))
                return null;
            var dir = new DirectoryInfo(start);
            while (dir != null)
            {
                string data = Path.Combine(dir.FullName, "Assets", "Resources", "Data");
                if (Directory.Exists(data))
                    return data;
                dir = dir.Parent;
            }
            return null;
        }
    }
}
