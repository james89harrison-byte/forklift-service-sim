using System.IO;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class DataSyncTests
    {
        static readonly string[] Trees = { "jobs", "parts", "tools" };

        [Test]
        public void UnityDataMatchesRepoJsonByteForByte()
        {
            string repo = RepairFiles.RepoDataDir();
            string unity = RepairFiles.UnityDataDir();
            for (int t = 0; t < Trees.Length; t++)
            {
                string srcDir = Path.Combine(repo, Trees[t]);
                string dstDir = Path.Combine(unity, Trees[t]);
                Assert.IsTrue(Directory.Exists(srcDir), srcDir);
                Assert.IsTrue(Directory.Exists(dstDir), dstDir);
                string[] sources = Directory.GetFiles(srcDir, "*.json");
                Assert.Greater(sources.Length, 0, Trees[t]);
                for (int i = 0; i < sources.Length; i++)
                {
                    string name = Path.GetFileName(sources[i]);
                    string dst = Path.Combine(dstDir, name);
                    Assert.IsTrue(File.Exists(dst), dst);
                    byte[] left = File.ReadAllBytes(sources[i]);
                    byte[] right = File.ReadAllBytes(dst);
                    Assert.AreEqual(left.Length, right.Length, name);
                    for (int b = 0; b < left.Length; b++)
                        Assert.AreEqual(left[b], right[b], name + " byte " + b);
                }
                string[] copies = Directory.GetFiles(dstDir, "*.json");
                for (int i = 0; i < copies.Length; i++)
                {
                    string name = Path.GetFileName(copies[i]);
                    Assert.IsTrue(File.Exists(Path.Combine(srcDir, name)), name + " is only on the Unity side");
                }
            }
        }
    }
}
