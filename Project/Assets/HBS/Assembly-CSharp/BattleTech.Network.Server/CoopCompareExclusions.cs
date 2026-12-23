using System;
using System.Collections.Generic;

namespace BattleTechPort
{
    // Stats that each peer of a co-op combat legitimately holds its own value of, left out of the co-op compares (the CMP-9
    // MECHS compare in MechStatsReporter and the N8 hashes in CoopDesyncDetector). Empty unless a mod adapter in the
    // bootstrap names one: issue 24 fault H, CustomUnits' CUSeenByPlayer, which CustomMechRepresentation.OnPlayerVisibilityChanged
    // creates and sets when the local player first sees the unit (only its boss-appear animation reads it), so the host and
    // the guest disagree whenever one has seen a unit the other has not. Linked into both the bootstrap and Assembly-CSharp:
    // AppDomain data carries the one list across the two copies of this type.
    public static class CoopCompareExclusions
    {
        private const string Key = "BattleTech.UCU.CoopCompareExclusions.v1";

        public static void Add(string statName)
        {
            if (string.IsNullOrEmpty(statName)) return;
            AppDomain domain = AppDomain.CurrentDomain;
            lock (domain)
            {
                string[] names = domain.GetData(Key) as string[] ?? new string[0];
                if (Array.IndexOf(names, statName) >= 0) return;
                List<string> next = new List<string>(names) { statName };
                domain.SetData(Key, next.ToArray());
            }
        }

        // The stat key as StatCollection.GetStatKeyValues gives it; a stat's own " History Event " entries are already left out.
        public static bool Excluded(string statKey)
        {
            string[] names = AppDomain.CurrentDomain.GetData(Key) as string[];
            return names != null && names.Length != 0 && Array.IndexOf(names, statKey) >= 0;
        }
    }
}
