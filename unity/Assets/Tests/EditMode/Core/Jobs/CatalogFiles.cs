using System;
using System.IO;
using Forklift.Core;

namespace Forklift.Tests
{
    public static class CatalogFiles
    {
        public static string FindCatalog()
        {
            string fromBase = Walk(AppContext.BaseDirectory);
            if (fromBase != null)
                return fromBase;
            string fromCwd = Walk(Directory.GetCurrentDirectory());
            if (fromCwd != null)
                return fromCwd;
            throw new FileNotFoundException("Could not find Assets/Resources/Data/jobs/catalog.json");
        }

        public static JobCatalog Load()
        {
            return JobCatalog.Parse(File.ReadAllText(FindCatalog()));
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
                {
                    string file = Path.Combine(data, "jobs", "catalog.json");
                    if (File.Exists(file))
                        return file;
                }
                dir = dir.Parent;
            }
            return null;
        }
    }
}
