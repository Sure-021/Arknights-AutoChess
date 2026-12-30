using System.Collections.Generic;
using UnityEngine;

namespace ArknightsAutoChess
{
    public sealed class SharedCardPool
    {
        // Classic TFT / Golden Spatula pool sizes per cost (1..5)
        public static readonly int[] PoolCountByCost = { 0, 29, 22, 18, 12, 10 };

        private readonly Dictionary<int, int> _remaining = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _maxCount = new Dictionary<int, int>();

        public void Initialize(Dictionary<int, UnityUnitDef> byId)
        {
            _remaining.Clear();
            _maxCount.Clear();
            if (byId == null) return;
            foreach (var kv in byId)
            {
                var def = kv.Value;
                if (def == null) continue;
                int c = Mathf.Clamp(def.cost, 1, 5);
                int max = PoolCountByCost[c];
                _maxCount[def.id] = max;
                _remaining[def.id] = max;
            }
        }

        public int GetRemaining(int unitId)
        {
            return _remaining.TryGetValue(unitId, out int v) ? v : 0;
        }

        public int GetMaxCount(int unitId)
        {
            return _maxCount.TryGetValue(unitId, out int v) ? v : 0;
        }

        public int TotalRemainingCopies()
        {
            int total = 0;
            foreach (var kv in _remaining) total += kv.Value;
            return total;
        }

        public int TotalMaxCopies()
        {
            int total = 0;
            foreach (var kv in _maxCount) total += kv.Value;
            return total;
        }

        public static int GetCopiesForStar(int unitId, int star)
        {
            int mergeCnt = unitId == 65 ? 2 : 3;
            if (star <= 1) return 1;
            if (star == 2) return mergeCnt;
            return mergeCnt * mergeCnt;
        }

        public UnityUnitDef DrawRandomByCost(int preferredCost, List<UnityUnitDef>[] byCost)
        {
            if (byCost == null) return null;
            int pref = Mathf.Clamp(preferredCost, 1, 5);
            int[] offsets = { 0, -1, 1, -2, 2, -3, 3, -4, 4 };
            for (int oi = 0; oi < offsets.Length; oi++)
            {
                int cost = pref + offsets[oi];
                if (cost < 1 || cost > 5) continue;
                var bucket = byCost[cost];
                if (bucket == null || bucket.Count == 0) continue;

                int weightSum = 0;
                for (int i = 0; i < bucket.Count; i++)
                {
                    if (bucket[i] != null) weightSum += GetRemaining(bucket[i].id);
                }
                if (weightSum <= 0) continue;

                int roll = Random.Range(0, weightSum);
                int acc = 0;
                for (int i = 0; i < bucket.Count; i++)
                {
                    var d = bucket[i];
                    if (d == null) continue;
                    int rem = GetRemaining(d.id);
                    if (rem <= 0) continue;
                    acc += rem;
                    if (roll < acc)
                    {
                        _remaining[d.id] = rem - 1;
                        return d;
                    }
                }
            }
            return null;
        }

        public bool TryTakeCopy(int unitId)
        {
            if (!_remaining.TryGetValue(unitId, out int rem) || rem <= 0) return false;
            _remaining[unitId] = rem - 1;
            return true;
        }

        public void ReturnSingleCopy(int unitId)
        {
            if (!_maxCount.TryGetValue(unitId, out int max)) return;
            _remaining.TryGetValue(unitId, out int rem);
            _remaining[unitId] = Mathf.Min(max, rem + 1);
        }

        public void ReturnUnitCopies(int unitId, int star)
        {
            if (!_maxCount.TryGetValue(unitId, out int max)) return;
            int copies = GetCopiesForStar(unitId, star);
            _remaining.TryGetValue(unitId, out int rem);
            _remaining[unitId] = Mathf.Min(max, rem + copies);
        }

        public string GetPoolDebugSummary()
        {
            return $"卡池剩余 {TotalRemainingCopies()}/{TotalMaxCopies()}";
        }
    }
}
