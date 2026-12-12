using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Forklift.Core
{
    /// Chapter 1 jobs. Core never reads files; the Game layer passes the JSON text.
    public sealed class JobCatalog
    {
        readonly List<JobDef> _jobs;
        readonly Dictionary<string, JobDef> _byId;

        JobCatalog(List<JobDef> jobs)
        {
            _jobs = jobs;
            _byId = new Dictionary<string, JobDef>();
            for (int i = 0; i < jobs.Count; i++)
                _byId[jobs[i].Id] = jobs[i];
        }

        public IReadOnlyList<JobDef> Jobs
        {
            get { return _jobs; }
        }

        public static JobCatalog Parse(string json)
        {
            if (json == null)
                throw new ArgumentException("Job catalog JSON is null");
            CatalogFile parsed = JsonConvert.DeserializeObject<CatalogFile>(json);
            if (parsed == null || parsed.Jobs == null)
                throw new ArgumentException("Job catalog did not parse");
            var jobs = new List<JobDef>();
            for (int i = 0; i < parsed.Jobs.Count; i++)
            {
                JobDef job = parsed.Jobs[i];
                if (job == null || string.IsNullOrEmpty(job.Id))
                    throw new ArgumentException("Job catalog row is missing an id");
                if (job.BadParts == null)
                    job.BadParts = new List<string>();
                if (job.Causes == null)
                    job.Causes = new List<string>();
                if (job.Tools == null)
                    job.Tools = new List<string>();
                if (job.Tasks == null)
                    job.Tasks = new List<string>();
                jobs.Add(job);
            }
            return new JobCatalog(jobs);
        }

        public bool Has(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public JobDef Find(string id)
        {
            JobDef job;
            if (id != null && _byId.TryGetValue(id, out job))
                return job;
            throw new ArgumentException("Unknown job: " + id);
        }

        public int IndexOf(string id)
        {
            for (int i = 0; i < _jobs.Count; i++)
            {
                if (_jobs[i].Id == id)
                    return i;
            }
            return -1;
        }

        public int CategoryWeight(string category)
        {
            int total = 0;
            for (int i = 0; i < _jobs.Count; i++)
            {
                if (_jobs[i].Category == category)
                    total += _jobs[i].Weight;
            }
            return total;
        }

        /// Weighted draw, no repeats, crane jobs left out. Port of JobData.pick.
        public List<string> Pick(string power, int count, IGameRandom rng)
        {
            var pool = new List<JobDef>();
            for (int i = 0; i < _jobs.Count; i++)
            {
                JobDef job = _jobs[i];
                if (job.NeedsCrane)
                    continue;
                if (job.Power == "any" || job.Power == power)
                    pool.Add(job);
            }
            var picked = new List<string>();
            for (int n = 0; n < count; n++)
            {
                if (pool.Count == 0)
                    break;
                int total = 0;
                for (int i = 0; i < pool.Count; i++)
                    total += pool[i].Weight;
                if (total <= 0)
                    break;
                int roll = rng.Below(total);
                int cursor = 0;
                for (int i = 0; i < pool.Count; i++)
                {
                    cursor += pool[i].Weight;
                    if (roll < cursor)
                    {
                        picked.Add(pool[i].Id);
                        pool.RemoveAt(i);
                        break;
                    }
                }
            }
            return picked;
        }

        sealed class CatalogFile
        {
            [JsonProperty("comment")] public string Comment;
            [JsonProperty("jobs")] public List<JobDef> Jobs;
        }
    }
}
