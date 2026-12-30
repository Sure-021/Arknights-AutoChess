using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArknightsAutoChess
{
    public sealed class TraitDef
    {
        public string Name;
        public string FirstChar;
        public bool IsFaction;
        public bool IsEconomy;
        public bool CountsBench;
        public int[] Tiers;
        public Color AccentColor;
        public string Description;
    }

    public sealed class TraitStatusEntry
    {
        public TraitDef Def;
        public int Count;
        public int ActiveTierIndex; // -1 if inactive
        public int NextThreshold;
        public int Stacks;
        public string DynamicSummary;
    }

    public sealed class DifficultyConfig
    {
        public int Index;
        public string Name;
        public float EnemyHpMult;
        public float EnemyAtkMult;
        public Color AccentColor;
    }

    public static class StrongholdTraitCatalog
    {
        public static readonly DifficultyConfig[] Difficulties =
        {
            new DifficultyConfig { Index = 0, Name = "普通", EnemyHpMult = 0.75f, EnemyAtkMult = 0.80f, AccentColor = new Color(0.24f, 0.78f, 0.96f) },
            new DifficultyConfig { Index = 1, Name = "困难", EnemyHpMult = 1.00f, EnemyAtkMult = 1.00f, AccentColor = new Color(0.18f, 0.90f, 0.68f) },
            new DifficultyConfig { Index = 2, Name = "绝境", EnemyHpMult = 1.45f, EnemyAtkMult = 1.30f, AccentColor = new Color(0.96f, 0.62f, 0.16f) },
            new DifficultyConfig { Index = 3, Name = "终极", EnemyHpMult = 2.20f, EnemyAtkMult = 1.70f, AccentColor = new Color(0.96f, 0.28f, 0.40f) },
        };

        public static DifficultyConfig GetDifficulty(int index)
        {
            return Difficulties[Mathf.Clamp(index, 0, Difficulties.Length - 1)];
        }

        public const int MaxStacks = 999;
        public const int UncappedMaxStacks = 99999999;
        public static bool UncappedStacksMode { get; set; }
        public static int EffectiveMaxStacks => UncappedStacksMode ? UncappedMaxStacks : MaxStacks;

        public const int RoundsPerStage = 8;
        public const int TotalStages = 6;
        public const int TotalRounds = RoundsPerStage * TotalStages; // 48

        public static string FormatRoundLabel(int round)
        {
            int r = Mathf.Max(1, round);
            int stage = ((r - 1) / RoundsPerStage) + 1;
            int sub = ((r - 1) % RoundsPerStage) + 1;
            return $"{stage}-{sub}";
        }

        public static readonly TraitDef[] AllTraits =
        {
            // 7 大盟约 (Factions)
            new TraitDef
            {
                Name = "整合运动", FirstChar = "整", IsFaction = true,
                Tiers = new[] { 4, 8 },
                AccentColor = new Color(0.98f, 0.57f, 0.24f),
                Description = "4整合：阵亡时为最近友方增加阵亡者 10%(+0.8%/层) 攻击与生命。8整合：归零先触发4整合再保持0血死战 10s(+0.12s/层)。"
            },
            new TraitDef
            {
                Name = "卡兹戴尔", FirstChar = "卡", IsFaction = true,
                Tiers = new[] { 4, 8 },
                AccentColor = new Color(0.91f, 0.47f, 0.98f),
                Description = "4卡兹戴尔：攻速 +10%(+0.8%/层)、法抗 +12（超过500%攻速上限的部分，每1%转化为+0.8%攻击力）。8卡兹戴尔：额外获得 30% 全能吸血。"
            },
            new TraitDef
            {
                Name = "化物", FirstChar = "化", IsFaction = true,
                Tiers = new[] { 4, 8 },
                AccentColor = new Color(0.64f, 0.90f, 0.21f),
                Description = "4化物：阵亡留下 4(+层/7) 次【化灵壁】，耗次为4格友方减伤 20%(+0.4%/层)。8化物：化灵壁产生半径1格法伤环；友方触发结界减伤时累加1层【化劲】(最多4层)，每层使下次攻击增伤 25%(+0.7%/层)。"
            },
            new TraitDef
            {
                Name = "海嗣", FirstChar = "海", IsFaction = true,
                Tiers = new[] { 4, 8 },
                AccentColor = new Color(0.22f, 0.74f, 0.97f),
                Description = "4海嗣：开局与击杀铺【溟痕】；敌方持续累神伤；海嗣踩中攻速 +15%(+0.8%/层)。8海嗣：伤害附带 5%(+0.2%/层) 神伤并加速敌方爆发冷却恢复。"
            },
            new TraitDef
            {
                Name = "深池", FirstChar = "深", IsFaction = true,
                Tiers = new[] { 3, 6 },
                AccentColor = new Color(0.51f, 0.55f, 0.97f),
                Description = "3深池：默认获得【折射】，加抗并提高攻击力(+12%+1%/层)。6深池：首次阵亡转化为【深池战士】，血攻随层数暴涨。"
            },
            new TraitDef
            {
                Name = "维多利亚", FirstChar = "维", IsFaction = true,
                Tiers = new[] { 4, 8 },
                AccentColor = new Color(0.98f, 0.75f, 0.14f),
                Description = "4维多利亚：城防炮周期轰炸(伤与频率随层↑)，造成伤害提升(+12%+1%/层)。8维多利亚：炮区范围内友方获减伤。"
            },
            new TraitDef
            {
                Name = "乌萨斯", FirstChar = "乌", IsFaction = true,
                Tiers = new[] { 4, 8 },
                AccentColor = new Color(0.97f, 0.44f, 0.44f),
                Description = "4乌萨斯：击杀夺取敌方攻血双防 10%(+0.4%/层)。8乌萨斯：每持有1金币提高 0.5%(+0.02%/层) 攻击力（收益上限50金币）。"
            },

            // 12 战斗小盟约 (Combat Classes)
            new TraitDef
            {
                Name = "盾卫", FirstChar = "盾", IsFaction = false,
                Tiers = new[] { 3, 6 },
                AccentColor = new Color(0.38f, 0.65f, 0.98f),
                Description = "3盾卫：增加双抗(随层↑)。6盾卫：将受到的伤害反弹给伤害来源(随层↑)。"
            },
            new TraitDef
            {
                Name = "主战", FirstChar = "主", IsFaction = false,
                Tiers = new[] { 3, 6 },
                AccentColor = new Color(0.98f, 0.45f, 0.09f),
                Description = "3主战：攻击力提升(+16%+1%/层)。6主战：攻击无视一定比例防御(22%+0.5%/层)。"
            },
            new TraitDef
            {
                Name = "致命", FirstChar = "致", IsFaction = false,
                Tiers = new[] { 3, 6 },
                AccentColor = new Color(0.96f, 0.25f, 0.37f),
                Description = "3致命：获得暴击率与暴伤(溢出暴击率转爆伤，随层↑)。6致命：暴击额外附带真伤并吸血。"
            },
            new TraitDef
            {
                Name = "狙击", FirstChar = "狙", IsFaction = false,
                Tiers = new[] { 3, 6 },
                AccentColor = new Color(0.18f, 0.83f, 0.75f),
                Description = "3狙击：攻速提升并优先索敌且增伤【起飞】。6狙击：射程+1，距离越远伤害越高。"
            },
            new TraitDef
            {
                Name = "术师", FirstChar = "术", IsFaction = false,
                Tiers = new[] { 3, 6 },
                AccentColor = new Color(0.75f, 0.52f, 0.99f),
                Description = "3术师：法伤提升并无视法抗(随层↑)。6术师：每次法伤永久削减目标法抗(可负值)。"
            },
            new TraitDef
            {
                Name = "元素", FirstChar = "元", IsFaction = false,
                Tiers = new[] { 2, 4 },
                AccentColor = new Color(0.13f, 0.83f, 0.93f),
                Description = "2元素：元素累积加速，全队爆发伤害提升(随层↑)。4元素：全队爆发再大幅提升并缩短全部元素内置冷却。"
            },
            new TraitDef
            {
                Name = "灼燃", FirstChar = "灼", IsFaction = false,
                Tiers = new[] { 2, 4 },
                AccentColor = new Color(0.98f, 0.44f, 0.52f),
                Description = "2灼燃：攻击附带灼燃损伤并额外造成比例法伤(随层↑)。4灼燃：灼燃爆发减法抗无限叠加(可负值)。"
            },
            new TraitDef
            {
                Name = "扩散", FirstChar = "扩", IsFaction = false,
                Tiers = new[] { 3, 6 },
                AccentColor = new Color(0.65f, 0.55f, 0.98f),
                Description = "3扩散：攻击命中削弱目标双抗(随层↑)。6扩散：造成伤害提升(随层↑)。"
            },
            new TraitDef
            {
                Name = "控制", FirstChar = "控", IsFaction = false,
                Tiers = new[] { 3, 6 },
                AccentColor = new Color(0.22f, 0.74f, 0.97f),
                Description = "3控制：敌方受控时承伤提高(随层↑)。6控制：控制时间延长且受控期间持续受法伤。"
            },
            new TraitDef
            {
                Name = "召唤", FirstChar = "召", IsFaction = false,
                Tiers = new[] { 2, 4 },
                AccentColor = new Color(0.29f, 0.87f, 0.50f),
                Description = "2召唤：召唤物血攻与次数怪受击次数提升(随层↑)。4召唤：阵亡自爆并替召唤者回血缩CD。"
            },
            new TraitDef
            {
                Name = "特异", FirstChar = "特", IsFaction = false,
                Tiers = new[] { 3, 6 },
                AccentColor = new Color(0.92f, 0.70f, 0.03f),
                Description = "3特异：特异单位生命上限提升(随层↑)，其他友军获一半。6特异：全体友军每秒按最大生命回血。"
            },
            new TraitDef
            {
                Name = "起飞", FirstChar = "起", IsFaction = false,
                Tiers = new[] { 2 },
                AccentColor = new Color(0.58f, 0.77f, 0.99f),
                Description = "2起飞：起飞单位对地面目标伤害提升(+25%+1.2%/层)。"
            },

            // 3 经济小盟约 (Economy Classes - CountsBench)
            new TraitDef
            {
                Name = "投资人", FirstChar = "投", IsFaction = false, IsEconomy = true, CountsBench = true,
                Tiers = new[] { 2 },
                AccentColor = new Color(1.00f, 0.78f, 0.22f),
                Description = "[场下生效] 2投资人：任意棋子【获得时】特质触发 2 次；层数达 100 层后触发 3 次。"
            },
            new TraitDef
            {
                Name = "远见", FirstChar = "远", IsFaction = false, IsEconomy = true, CountsBench = true,
                Tiers = new[] { 2 },
                AccentColor = new Color(0.24f, 0.84f, 1.00f),
                Description = "[场下生效] 2远见：每叠加 10 层获 2 金；达 80 层【远见】卡永久 -1 金；达 150 层全体卡永久 -1 金(覆盖80层，最低0金)。"
            },
            new TraitDef
            {
                Name = "奇迹", FirstChar = "奇", IsFaction = false, IsEconomy = true, CountsBench = true,
                Tiers = new[] { 2 },
                AccentColor = new Color(0.84f, 0.56f, 1.00f),
                Description = "[场下生效] 2奇迹：刷店有 18%+0.25%×层数(上限100%) 概率下次免费刷新；每 100 层获 20 金；达 100 层保底出 1 张当前最高费卡。"
            },
        };

        private static readonly Dictionary<string, TraitDef> ByName = BuildLookup();

        private static Dictionary<string, TraitDef> BuildLookup()
        {
            var dict = new Dictionary<string, TraitDef>(StringComparer.Ordinal);
            foreach (var t in AllTraits) dict[t.Name] = t;
            return dict;
        }

        public static string GetFirstChar(string traitName)
        {
            if (string.IsNullOrEmpty(traitName)) return "?";
            if (ByName.TryGetValue(traitName, out var def)) return def.FirstChar;
            return traitName.Substring(0, 1);
        }

        public static TraitDef GetByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return ByName.TryGetValue(name, out var def) ? def : null;
        }

        public static List<TraitStatusEntry> ComputeTraits(IEnumerable<UnityUnitDef> deployedUnits)
        {
            return ComputeTraits(deployedUnits, null, null);
        }

        public static List<TraitStatusEntry> ComputeTraits(
            IEnumerable<UnityUnitDef> deployedUnits,
            IEnumerable<UnityUnitDef> benchUnits,
            IReadOnlyDictionary<string, int> stacks)
        {
            var seenDeployed = new HashSet<int>();
            var seenAll = new HashSet<int>();
            var deployedCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var allCounts = new Dictionary<string, int>(StringComparer.Ordinal);

            void Accumulate(UnityUnitDef u, Dictionary<string, int> dict)
            {
                if (u.factions != null)
                {
                    foreach (var f in u.factions)
                    {
                        if (!string.IsNullOrEmpty(f) && ByName.ContainsKey(f))
                            dict[f] = dict.TryGetValue(f, out int cur) ? cur + 1 : 1;
                    }
                }
                if (u.classes != null)
                {
                    foreach (var c in u.classes)
                    {
                        if (!string.IsNullOrEmpty(c) && ByName.ContainsKey(c))
                            dict[c] = dict.TryGetValue(c, out int cur) ? cur + 1 : 1;
                    }
                }
            }

            if (deployedUnits != null)
            {
                foreach (var u in deployedUnits)
                {
                    if (u == null) continue;
                    if (seenDeployed.Add(u.id)) Accumulate(u, deployedCounts);
                    if (seenAll.Add(u.id)) Accumulate(u, allCounts);
                }
            }

            if (benchUnits != null)
            {
                foreach (var u in benchUnits)
                {
                    if (u == null) continue;
                    if (seenAll.Add(u.id)) Accumulate(u, allCounts);
                }
            }

            var result = new List<TraitStatusEntry>();
            foreach (var def in AllTraits)
            {
                var src = def.CountsBench ? allCounts : deployedCounts;
                int cnt = src.TryGetValue(def.Name, out int v) ? v : 0;
                int st = (stacks != null && stacks.TryGetValue(def.Name, out int sv)) ? Mathf.Clamp(sv, 0, EffectiveMaxStacks) : 0;
                if (cnt <= 0 && st <= 0) continue;

                int activeTier = -1;
                int nextThreshold = def.Tiers[def.Tiers.Length - 1];
                for (int i = 0; i < def.Tiers.Length; i++)
                {
                    if (cnt >= def.Tiers[i]) activeTier = i;
                    else
                    {
                        nextThreshold = def.Tiers[i];
                        break;
                    }
                }

                result.Add(new TraitStatusEntry
                {
                    Def = def,
                    Count = cnt,
                    ActiveTierIndex = activeTier,
                    NextThreshold = nextThreshold,
                    Stacks = st,
                    DynamicSummary = BuildDynamicDescription(def, st, activeTier),
                });
            }

            result.Sort((a, b) =>
            {
                bool aOn = a.ActiveTierIndex >= 0;
                bool bOn = b.ActiveTierIndex >= 0;
                if (aOn != bOn) return bOn.CompareTo(aOn);
                if (aOn && a.Def.IsEconomy != b.Def.IsEconomy) return b.Def.IsEconomy.CompareTo(a.Def.IsEconomy);
                int tierCmp = b.ActiveTierIndex.CompareTo(a.ActiveTierIndex);
                if (tierCmp != 0) return tierCmp;
                int stCmp = b.Stacks.CompareTo(a.Stacks);
                if (stCmp != 0) return stCmp;
                int cntCmp = b.Count.CompareTo(a.Count);
                if (cntCmp != 0) return cntCmp;
                return b.Def.IsFaction.CompareTo(a.Def.IsFaction);
            });
            return result;
        }

        public static string BuildDynamicDescription(TraitDef def, int st, int activeTier)
        {
            if (def == null) return "";
            st = Mathf.Clamp(st, 0, EffectiveMaxStacks);
            string baseLine;
            switch (def.Name)
            {
                case "整合运动":
                    baseLine = $"4整合运动：阵亡时传递 {(10f + st * 0.8f):0.#}% 攻击力与生命值\n8整合运动：归零后保持0血继续作战 {(10f + st * 0.12f):0.##}秒";
                    break;
                case "卡兹戴尔":
                    float kazAspdPct = 10f + st * 0.8f;
                    float kazOverflowAtkPct = Mathf.Max(0f, (100f + kazAspdPct) - 500f) * 0.8f;
                    string kazOverflowNote = kazOverflowAtkPct > 0.1f ? $"（已转化攻击力 +{kazOverflowAtkPct:0.#}%）" : "（超500%上限后每1%转+0.8%攻击）";
                    baseLine = $"4卡兹戴尔：攻击速度 +{kazAspdPct:0.#}%{kazOverflowNote}，法术抗性 +12\n8卡兹戴尔：额外获得 30% 全能吸血";
                    break;
                case "化物":
                    float perChargePct = 25f + st * 0.7f;
                    baseLine = $"4化物：留下 {4 + st / 7} 次受击【化灵壁】，提供 {Mathf.Min(85f, 20f + st * 0.4f):0.#}% 减伤\n8化物：法伤环 {(180f + st * 14f):0}/秒；触发结界减伤叠1层【化劲】(最多4层)，每层使下次攻击增伤 +{perChargePct:0.#}%";
                    break;
                case "海嗣":
                    baseLine = $"4海嗣：踩中溟痕攻速 +{(15f + st * 0.8f):0.#}%，敌方持续受 {(45f + st * 3.5f):0}/秒 神经损伤\n8海嗣：伤害附带 {(5f + st * 0.2f):0.#}% 神经损伤，恢复速度 +{(5f + st * 0.4f):0.#}";
                    break;
                case "深池":
                    baseLine = $"3深池：获得折射，法术抗性 +{Mathf.Min(85f, 18f + st * 0.4f):0.#}、攻击力 +{(12f + st * 1.0f):0.#}%\n6深池：阵亡转化为深池战士（{(45f + st * 0.8f):0.#}%生命 / {(60f + st * 1.0f):0.#}%攻击）";
                    break;
                case "维多利亚":
                    float cd = Mathf.Max(1.6f, 7.2f / (1f + st * 0.012f));
                    baseLine = $"4维多利亚：城防炮伤害 {(900f + st * 45f):0}（冷却 {cd:0.#}秒），造成伤害 +{(12f + st * 1.0f):0.#}%\n8维多利亚：炮击范围内我方单位获得 {Mathf.Min(85f, 25f + st * 0.4f):0.#}% 减伤（持续5秒）";
                    break;
                case "乌萨斯":
                    float ursPerGoldPct = 0.5f + st * 0.02f;
                    baseLine = $"4乌萨斯：击杀夺取目标 {Mathf.Min(150f, 10f + st * 0.4f):0.#}% 攻击、生命与双防\n8乌萨斯：每持有1金币提高 {ursPerGoldPct:0.##}% 攻击力（收益上限50金币，满额 +{50f * ursPerGoldPct:0.#}%）";
                    break;
                case "盾卫":
                    baseLine = $"3盾卫：防御力 +{140 + st * 8}，法术抗性 +{(12f + st * 0.35f):0.#}\n6盾卫：反弹所受伤害的 {Mathf.Min(250f, 22f + st * 0.8f):0.#}% 给伤害来源";
                    break;
                case "主战":
                    baseLine = $"3主战：攻击力提高 {(16f + st * 1.0f):0.#}%\n6主战：攻击无视目标 {Mathf.Min(90f, 22f + st * 0.5f):0.#}% 防御力";
                    break;
                case "致命":
                    float ccRaw = 22f + st * 0.6f;
                    float cc = Mathf.Min(100f, ccRaw);
                    float cdmg = 165f + st * 0.8f + Mathf.Max(0f, ccRaw - 100f);
                    baseLine = $"3致命：暴击率 {cc:0.#}%，暴击伤害 {cdmg:0.#}%\n6致命：暴击额外附带 {(15f + st * 0.6f):0.#}% 真实伤害，并获得 {(15f + st * 0.4f):0.#}% 吸血";
                    break;
                case "狙击":
                    baseLine = $"3狙击：攻击速度 +{(18f + st * 0.8f):0.#}%，对【起飞】单位伤害 +{(25f + st * 0.8f):0.#}%\n6狙击：攻击范围 +1，每格距离伤害提高 {(8f + st * 0.3f):0.#}%";
                    break;
                case "术师":
                    baseLine = $"3术师：法术伤害 +{(16f + st * 1.0f):0.#}%，无视法术抗性 {(10f + st * 0.35f):0.#}\n6术师：每次法术伤害永久削减目标 {(2.5f + st * 0.15f):0.#} 点法术抗性（可为负值）";
                    break;
                case "元素":
                    float cdr = 1f + 0.25f + st * 0.012f;
                    baseLine = $"2元素：元素损伤累积 +{(25f + st * 1.2f):0.#}%，全队元素爆发伤害 +{(25f + st * 1.5f):0.#}%\n4元素：爆发伤害额外再提高 {(60f + st * 2.5f):0.#}%，爆发冷却速度提升至 {cdr:0.##}倍";
                    break;
                case "灼燃":
                    baseLine = $"2灼燃：攻击附带 {110 + st * 6} 点灼燃损伤，并额外造成 {(14f + st * 0.8f):0.#}% 法术伤害\n4灼燃：灼燃爆发永久削减 {(20f + st * 0.15f):0.#} 点法术抗性，可无限叠加";
                    break;
                case "扩散":
                    baseLine = $"3扩散：攻击命中削弱目标 {Mathf.Min(85f, 16f + st * 0.4f):0.#}% 防御力与 {(10f + st * 0.4f):0.#} 点法术抗性\n6扩散：造成的全部伤害提高 {(22f + st * 1.2f):0.#}%";
                    break;
                case "控制":
                    baseLine = $"3控制：敌方受控期间受到的伤害提高 {(20f + st * 1.0f):0.#}%\n6控制：控制持续时间提升至 {Mathf.Min(3f, 1.25f + st * 0.008f):0.##}倍，受控期间每秒受到 {(180f + st * 14f):0} 点法术伤害";
                    break;
                case "召唤":
                    baseLine = $"2召唤：召唤物生命与攻击 +{(35f + st * 1.5f):0.#}%，受击次数 +{1 + st / 15}\n4召唤：召唤物阵亡时自爆造成 {(500f + st * 35f):0} 点法术伤害，并替召唤者回血缩短冷却";
                    break;
                case "特异":
                    baseLine = $"3特异：最大生命值提高 {(18f + st * 1.2f):0.#}%（其他友方获得一半加成）\n6特异：全体友方每秒恢复 {Mathf.Min(18f, 2.5f + st * 0.08f):0.#}% 最大生命值";
                    break;
                case "起飞":
                    baseLine = $"2起飞：起飞单位对地面目标造成的伤害提高 {(25f + st * 1.2f):0.#}%";
                    break;
                case "投资人":
                    int rep = st >= 100 ? 3 : 2;
                    baseLine = $"【场下生效】当前任意棋子【获得时】特质触发 {rep} 次\n100层质变：{(st >= 100 ? "已解锁触发 3 次" : $"再叠加 {100 - st} 层解锁触发 3 次")}";
                    break;
                case "远见":
                    string disc = st >= 150 ? "全体棋子购买价格已 -1 金币（覆盖80层效果）" : (st >= 80 ? $"【远见】棋子购买价格 -1 金币（再叠加 {150 - st} 层扩展为全体）" : $"再叠加 {80 - st} 层解锁【远见】棋子购买价格 -1 金币");
                    baseLine = $"【场下生效】每叠加 10 层获得 2 金币（已领取 {st / 10} 次）\n减费状态：{disc}";
                    break;
                case "奇迹":
                    float chance = Mathf.Min(100f, 18f + st * 0.25f);
                    baseLine = $"【场下生效】刷新商店免费概率：{chance:0.##}%\n每 100 层获得 20 金币 · 100层保底最高费卡：{(st >= 100 ? "已激活" : $"再叠加 {100 - st} 层激活")}";
                    break;
                default:
                    baseLine = def.Description;
                    break;
            }
            string stateTag = activeTier >= 0 ? "【已激活】" : "【未激活】";
            string capLabel = UncappedStacksMode ? "无上限" : MaxStacks.ToString();
            return $"{stateTag} 当前层数：{st} / {capLabel}\n{baseLine}";
        }
    }
}
