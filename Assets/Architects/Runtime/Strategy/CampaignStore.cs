using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Architects.Strategy
{
    /// <summary>Saved campaigns, one readable file each. A file is written beside the old one and then swapped in, so a crash never leaves half a campaign.</summary>
    public sealed class CampaignStore
    {
        public const string Auto = "autosave"; public const int Slots = 3; readonly string dir;
        public CampaignStore(string dir) => this.dir = dir;
        public static CampaignStore Default => new(Path.Combine(Application.persistentDataPath, "Campaigns"));
        public static string Slot(int n) => $"slot{n}";
        string At(string slot) => Path.Combine(dir, slot + ".json");

        public bool Save(Campaign c, string slot, out string why)
        {
            try
            {
                Directory.CreateDirectory(dir); string path = At(slot), tmp = path + ".new"; File.WriteAllText(tmp, JsonUtility.ToJson(c), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(tmp, path, path + ".bak"); else File.Move(tmp, path); why = null; return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { why = e.Message; Debug.LogWarning("Campaign not saved: " + e.Message); return false; }
        }
        /// <summary>The campaign in a slot, or its previous version when the file is damaged, or null.</summary>
        public Campaign Load(string slot) => Read(At(slot)) ?? Read(At(slot) + ".bak");
        static Campaign Read(string path)
        {
            try { if (!File.Exists(path)) return null; var c = JsonUtility.FromJson<Campaign>(File.ReadAllText(path)); if (c is not { Agents: { Count: > 0 } } || c.Format > Campaign.Version) return null; c.Upgrade(); return c; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { Debug.LogWarning($"Campaign unreadable, {Path.GetFileName(path)}: {e.Message}"); return null; }
        }
        /// <summary>Everything that can be continued, newest first.</summary>
        public List<(string slot, Campaign c, DateTime when)> All()
        {
            var l = new List<(string, Campaign, DateTime)>(); foreach (var s in Enumerable.Range(1, Slots).Select(Slot).Prepend(Auto)) if (Load(s) is { } c) l.Add((s, c, File.Exists(At(s)) ? File.GetLastWriteTime(At(s)) : DateTime.MinValue)); return l.OrderByDescending(x => x.Item3).ToList();
        }
    }
}
