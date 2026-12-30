using System.Collections.Generic;
using UnityEngine;

namespace ArknightsAutoChess
{
    public enum UnitTraitTrigger
    {
        OnBuy,
        OnSell,
        OnBuyAndSell,
        OnPrepEnter,
        OnPrepEnd,
        OnCombatStart,
        CombatPassive,
        BenchBuyCounter,
        TwoCopyMerge,
        TwoPopBoss,
        StackMultiplierAura,
    }

    public sealed class UnitTraitDef
    {
        public UnitTraitTrigger Trigger;
        public bool WorksOnBench;
        public string PrimaryTrait;
        public string SecondaryTrait;
        public int BaseValue;
        public int CapValue; // 0 = uncapped
        public int BonusGold;
        public string Description;
    }

    public static class StrongholdUnitTraitCatalog
    {
        private static readonly Dictionary<int, UnitTraitDef> Traits = new Dictionary<int, UnitTraitDef>
        {
            // ===== 整合运动 (10) =====
            [1] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "整合运动", BaseValue = 1, Description = "每次阵亡时，为已激活的【整合运动】叠加1层" },
            [2] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "整合运动", BaseValue = 1, CapValue = 2, Description = "每击败1个敌方单位，为已激活的【整合运动】叠加1层，每回合最高叠加2层" },
            [4] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnd, PrimaryTrait = "AUTO_OWN", BaseValue = 1, Description = "每回合休整结束时，使自身已激活的盟约各叠加1层" },
            [3] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, Description = "攻击时伤害转化为弱点伤害（根据目标防御力和法术抗性，按较低一侧结算）" },
            [5] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "AUTO_OWN", BaseValue = 2, CapValue = 6, Description = "每次治疗友方单位时，使自身已激活的盟约各叠加2层，每回合最高叠加6层" },
            [6] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "整合运动", Description = "根据当前【整合运动】层数提高自身攻击速度" },
            [7] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnSell, PrimaryTrait = "整合运动", BaseValue = 1, Description = "出售时随机获得1名【整合运动】角色（2星时获得2名，3星时获得3名）" },
            [8] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "盾卫", BaseValue = 1, CapValue = 8, Description = "每承受1000点伤害，为【盾卫】叠加1层，每回合最高叠加8层" },
            [9] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "整合运动", SecondaryTrait = "术师", BaseValue = 1, CapValue = 8, Description = "释放冰环时，每对1个敌方单位造成伤害，为【整合运动】和【术师】各叠加1层，每回合最高各叠加8层" },
            [10] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "整合运动", Description = "根据当前【整合运动】层数提高自身攻击力" },

            // ===== 卡兹戴尔 (7, 不含 W) =====
            [11] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "AUTO_OWN", BaseValue = 1, CapValue = 1, Description = "每击败1个敌方单位，使自身已激活的盟约各叠加1层，每回合最高叠加1层" },
            [12] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, Description = "距离目标越远，自身的攻击力越高" },
            [13] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "卡兹戴尔", BaseValue = 1, CapValue = 2, Description = "自身眩晕的敌方单位每次受到伤害时，为【卡兹戴尔】叠加1层，每回合最高叠加2层" },
            [14] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "卡兹戴尔", Description = "根据当前【卡兹戴尔】层数提高自身攻击力" },
            [15] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, Description = "距离本单位最近的友方单位，其特质叠层上限提高75%" },
            [16] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "卡兹戴尔", BaseValue = 1, CapValue = 8, Description = "每次闪避攻击时，为【卡兹戴尔】叠加1层，每回合最高叠加8层" },
            [17] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnCombatStart, PrimaryTrait = "卡兹戴尔", BaseValue = 20, Description = "每回合战斗开始时，为【卡兹戴尔】叠加20层" },

            // ===== 化物 (9) =====
            [18] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "化物", BaseValue = 1, Description = "黄铜镜受击次数耗尽并销毁时，为【化物】叠加1层" },
            [19] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "化物", BaseValue = 1, CapValue = 2, Description = "召唤物无谓每次阵亡时，为【化物】叠加1层，每回合最高叠加2层" },
            [20] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnter, PrimaryTrait = "AUTO_OWN", BaseValue = 2, Description = "进入休整期时，使自身已激活的盟约各叠加2层" },
            [21] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "化物", BaseValue = 1, Description = "每次完成强化普攻后，为【化物】叠加1层" },
            [22] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnter, BonusGold = 2, Description = "进入休整期时，获得2金币" },
            [23] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnter, PrimaryTrait = "AUTO_OWN", BaseValue = 3, Description = "进入休整期时，使自身已激活的盟约各叠加3层" },
            [24] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "AUTO_OWN", BaseValue = 3, CapValue = 6, Description = "护盾每吸收1000点伤害，使自身已激活的盟约各叠加3层，每回合最高叠加6层" },
            [25] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnter, PrimaryTrait = "化物", BaseValue = 8, Description = "进入休整期时，为【化物】叠加8层" },
            [26] = new UnitTraitDef { Trigger = UnitTraitTrigger.TwoPopBoss, Description = "本单位占用2点部署人口，且仅计入1个羁绊数量" },

            // ===== 海嗣 (10) =====
            [27] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "海嗣", SecondaryTrait = "元素", BaseValue = 1, Description = "死亡时，为【海嗣】和【元素】各叠加1层" },
            [28] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, Description = "根据敌方目标已损失的生命比例获得物理穿透" },
            [29] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "海嗣", BaseValue = 2, CapValue = 6, Description = "每造成100点神经损伤，为【海嗣】叠加2层，每回合最高叠加6层" },
            [30] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "海嗣", SecondaryTrait = "召唤", BaseValue = 2, CapValue = 4, Description = "注亡拟嗣死亡时，为【海嗣】和【召唤】各叠加2层，每回合最高叠加4层" },
            [31] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnter, PrimaryTrait = "海嗣", BaseValue = 1, CapValue = 8, Description = "进入休整期时，场上每存在1格【溟痕】，为【海嗣】叠加1层，每回合最高叠加8层" },
            [32] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnd, PrimaryTrait = "AUTO_OWN", BaseValue = 4, Description = "休整期结束时，使自身已激活的盟约各叠加4层" },
            [33] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, Description = "自身位于【溟痕】上时，攻击力提高" },
            [34] = new UnitTraitDef { Trigger = UnitTraitTrigger.TwoPopBoss, Description = "本单位占用2点部署人口，且仅计入1个羁绊数量" },
            [35] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "AUTO_OWN", BaseValue = 2, CapValue = 8, Description = "本单位强化的友方单位阵亡时，为该单位已激活的盟约各叠加2层，每个盟约每回合最高叠加8层" },
            [36] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, Description = "自身半径3格范围内的【海嗣】单位叠层时，每次叠加的层数额外增加1层" },

            // ===== 深池 (7) =====
            [38] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, Description = "攻击时伤害转化为弱点伤害（根据目标防御力和法术抗性，按较低一侧结算）" },
            [37] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "深池", BaseValue = 2, CapValue = 4, Description = "触发元素爆发时，为【深池】叠加2层，每回合最高叠加4层" },
            [39] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, Description = "距离自身最近的友方单位，其特质叠层上限提高50%" },
            [40] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "深池", BaseValue = 1, CapValue = 6, Description = "距离自身最近的友方单位每次造成伤害时，为【深池】叠加1层，每回合最高叠加6层" },
            [41] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "深池", BaseValue = 2, Description = "从火灰状态完成复活时，为【深池】叠加2层" },
            [42] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnter, PrimaryTrait = "深池", BaseValue = 12, Description = "进入休整期时，为【深池】叠加12层" },
            [43] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnd, PrimaryTrait = "AUTO_OWN", BaseValue = 2, CapValue = 12, Description = "进入战斗时，本回合每获得1个单位，使自身已激活的盟约各叠加2层，每回合最高叠加12层" },

            // ===== 维多利亚 (8, 不含曼弗雷德) =====
            [44] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "AUTO_OWN", BaseValue = 1, CapValue = 4, Description = "城防炮每次轰炸落地时，使自身已激活的盟约各叠加1层，每回合最高叠加4层" },
            [45] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "维多利亚", SecondaryTrait = "狙击", BaseValue = 2, CapValue = 4, Description = "对被城防炮命中过的敌人造成伤害提高25%；击败该类敌人时，为【维多利亚】和【狙击】各叠加2层，每回合最高叠加4层" },
            [46] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "维多利亚", SecondaryTrait = "盾卫", BaseValue = 1, CapValue = 6, Description = "自身处于城防炮减伤范围内时，每承受1000点伤害，为【维多利亚】和【盾卫】各叠加1层，每回合最高叠加6层" },
            [47] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "扩散", BaseValue = 1, CapValue = 6, Description = "城防炮命中敌人时永久削减目标15点法术抗性，且每命中1个敌人为【扩散】叠加1层，每回合最高叠加6层" },
            [48] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "维多利亚", BaseValue = 3, CapValue = 9, Description = "自身每次释放3连轰炸时缩短城防炮冷却时间1.5秒，并为【维多利亚】叠加3层，每回合最高叠加9层" },
            [49] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "维多利亚", SecondaryTrait = "主战", BaseValue = 4, CapValue = 4, Description = "触发半血过载时立即呼叫1轮额外城防炮，并为【维多利亚】和【主战】各叠加4层（每场战斗限1次）" },
            [50] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "维多利亚", Description = "离地升空或进入第二阶段时，使本场城防炮伤害提高25%并追加1轮轰炸；同时根据【维多利亚】层数提高自身攻击力和护盾值" },
            [51] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnBuy, PrimaryTrait = "维多利亚", BaseValue = 6, Description = "获得时为【维多利亚】叠加6层，并使下一场战斗开局额外先手发射1轮城防炮（可受【投资人】重复触发）" },

            // ===== 乌萨斯 (9) =====
            [52] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnBuyAndSell, PrimaryTrait = "乌萨斯", BaseValue = 2, Description = "获得时为【乌萨斯】叠加2层；出售时为【乌萨斯】叠加2层" },
            [53] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnBuy, PrimaryTrait = "乌萨斯", SecondaryTrait = "狙击", BaseValue = 2, Description = "获得时为【乌萨斯】和【狙击】各叠加2层" },
            [54] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnSell, PrimaryTrait = "AUTO_OWN", BaseValue = 3, Description = "出售时使自身已激活的盟约各叠加3层，并立即获得1次免费刷新商店的机会" },
            [55] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnBuy, PrimaryTrait = "远见", SecondaryTrait = "乌萨斯", BaseValue = 3, Description = "获得时为【远见】叠加3层、为【乌萨斯】叠加2层；若本回合已购买至少3名角色，额外再为【远见】叠加3层" },
            [56] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnd, PrimaryTrait = "乌萨斯", SecondaryTrait = "扩散", BaseValue = 2, CapValue = 16, Description = "休整期结束时，本回合每购买1名角色，为【乌萨斯】和【扩散】各叠加2层，每回合最高叠加16层" },
            [57] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnBuy, PrimaryTrait = "奇迹", BaseValue = 4, Description = "获得时为【奇迹】叠加4层，并随机生成1张1费或2费的【乌萨斯】角色放入备战区" },
            [58] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnPrepEnter, PrimaryTrait = "乌萨斯", BaseValue = 2, CapValue = 16, Description = "进入休整期时，上回合每出售1名角色，为【乌萨斯】和【致命】各叠加2层，每回合最高叠加16层；本局累计买卖角色越多，自身攻击力和生命值越高" },
            [59] = new UnitTraitDef { Trigger = UnitTraitTrigger.OnBuy, PrimaryTrait = "投资人", SecondaryTrait = "乌萨斯", BaseValue = 10, BonusGold = 4, Description = "获得时为【投资人】和【乌萨斯】各叠加10层并获得4金币；在场期间，每次出售【乌萨斯】角色额外返还1金币并为【灼燃】叠加2层" },
            [60] = new UnitTraitDef { Trigger = UnitTraitTrigger.BenchBuyCounter, WorksOnBench = true, PrimaryTrait = "奇迹", SecondaryTrait = "乌萨斯", BaseValue = 6, Description = "本回合每购买3名角色，获得1次免费刷新商店的机会并为【奇迹】叠加6层、为【乌萨斯】叠加4层；与【不死的黑蛇】同时在场时，每次买卖角色额外为【乌萨斯】叠加2层" },

            // ===== 纯经济单卡 (5) =====
            [64] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "AUTO_OWN", BaseValue = 1, CapValue = 4, Description = "造成眩晕时，使自身半径1.5格范围内所有我方单位已激活的盟约各叠加1层，每回合最高合计叠加4层" },
            [62] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "投资人", BaseValue = 1, CapValue = 16, Description = "本单位会随机快速移动，自身半径1格范围内每有1个我方单位进入，为【投资人】叠加1层，每回合最高叠加16层" },
            [65] = new UnitTraitDef { Trigger = UnitTraitTrigger.TwoCopyMerge, WorksOnBench = true, Description = "仅需2只本单位即可升星（2只1星合成为2星，2只2星合成为3星）" },
            [61] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "奇迹", BaseValue = 3, CapValue = 6, Description = "每次造成伤害时，为【奇迹】叠加3层，每回合最高叠加6层" },
            [63] = new UnitTraitDef { Trigger = UnitTraitTrigger.CombatPassive, PrimaryTrait = "AUTO_OWN", BaseValue = 2, CapValue = 16, Description = "自身半径1.5格范围内的我方单位释放技能时，使自身已激活的盟约各叠加2层，每回合最高叠加16层" },
        };

        public static UnitTraitDef GetTrait(int unitId)
        {
            return Traits.TryGetValue(unitId, out var d) ? d : null;
        }

        public static int GetTraitCount() => Traits.Count;

        public static float GetStarMult(int star)
        {
            if (star >= 3) return 4.0f;
            if (star == 2) return 2.0f;
            return 1.0f;
        }

        public static int ScaleValue(int baseVal, int star)
        {
            return Mathf.Max(1, Mathf.RoundToInt(baseVal * GetStarMult(star)));
        }

        public static string FormatTraitSummary(int unitId, int star)
        {
            if (!Traits.TryGetValue(unitId, out var d)) return "";
            int s = Mathf.RoundToInt(GetStarMult(star));
            string benchTag = d.WorksOnBench ? "【场下生效】" : "";
            string body;
            switch (unitId)
            {
                case 1: body = $"每次阵亡时，为已激活的【整合运动】叠加{1 * s}层"; break;
                case 2: body = $"每击败1个敌方单位，为已激活的【整合运动】叠加{1 * s}层，每回合最高叠加{2 * s}层"; break;
                case 4: body = $"每回合休整结束时，使自身已激活的盟约各叠加{1 * s}层"; break;
                case 3:
                case 38: body = "攻击时伤害转化为弱点伤害（根据目标防御力和法术抗性，按较低一侧结算）"; break;
                case 5: body = $"每次治疗友方单位时，使自身已激活的盟约各叠加{2 * s}层，每回合最高叠加{6 * s}层"; break;
                case 6: body = $"根据当前【整合运动】层数提高自身攻击速度（每层提高{(1.2f * (star >= 3 ? 2.1f : (star == 2 ? 1.5f : 1f))):0.#}%）"; break;
                case 7: body = $"出售时随机获得{Mathf.Clamp(star, 1, 3)}名【整合运动】角色"; break;
                case 8: body = $"每承受1000点伤害，为【盾卫】叠加{1 * s}层，每回合最高叠加{8 * s}层"; break;
                case 9: body = $"释放冰环时，每对1个敌方单位造成伤害，为【整合运动】和【术师】各叠加{1 * s}层，每回合最高各叠加{8 * s}层"; break;
                case 10: body = $"根据当前【整合运动】层数提高自身攻击力（每层提高{(1.5f * (star >= 3 ? 2.1f : (star == 2 ? 1.5f : 1f))):0.#}%）"; break;

                case 11: body = $"每击败1个敌方单位，使自身已激活的盟约各叠加{1 * s}层，每回合最高叠加{1 * s}层"; break;
                case 12: body = $"距离目标越远攻击力越高（每格距离提高{(star >= 3 ? 22 : (star == 2 ? 16 : 12))}%）"; break;
                case 13: body = $"自身眩晕的敌方单位每次受到伤害时，为【卡兹戴尔】叠加{1 * s}层，每回合最高叠加{2 * s}层"; break;
                case 14: body = $"根据当前【卡兹戴尔】层数提高自身攻击力（每层提高{(star >= 3 ? 2.4f : (star == 2 ? 1.8f : 1.2f)):0.#}%）"; break;
                case 15: body = "距离本单位最近的友方单位，其特质叠层上限提高75%"; break;
                case 16: body = $"每次闪避攻击时，为【卡兹戴尔】叠加{1 * s}层，每回合最高叠加{8 * s}层"; break;
                case 17: body = $"每回合战斗开始时，为【卡兹戴尔】叠加{20 * s}层"; break;

                case 18: body = $"黄铜镜受击次数耗尽并销毁时，为【化物】叠加{1 * s}层"; break;
                case 19: body = $"召唤物无谓每次阵亡时，为【化物】叠加{1 * s}层，每回合最高叠加{2 * s}层"; break;
                case 20: body = $"进入休整期时，使自身已激活的盟约各叠加{2 * s}层"; break;
                case 21: body = $"每次完成强化普攻后，为【化物】叠加{1 * s}层"; break;
                case 22: body = $"进入休整期时，获得{2 * s}金币"; break;
                case 23: body = $"进入休整期时，使自身已激活的盟约各叠加{3 * s}层"; break;
                case 24: body = $"护盾每吸收1000点伤害，使自身已激活的盟约各叠加{3 * s}层，每回合最高叠加{6 * s}层"; break;
                case 25: body = $"进入休整期时，为【化物】叠加{8 * s}层"; break;
                case 26:
                case 34: body = "本单位占用2点部署人口，且仅计入1个羁绊数量"; break;

                case 27: body = $"死亡时，为【海嗣】和【元素】各叠加{1 * s}层"; break;
                case 28: body = $"根据敌方目标已损失的生命比例获得物理穿透，最高获得{(star >= 3 ? 90 : (star == 2 ? 75 : 60))}%"; break;
                case 29: body = $"每造成100点神经损伤，为【海嗣】叠加{2 * s}层，每回合最高叠加{6 * s}层"; break;
                case 30: body = $"注亡拟嗣死亡时，为【海嗣】和【召唤】各叠加{2 * s}层，每回合最高叠加{4 * s}层"; break;
                case 31: body = $"进入休整期时，场上每存在1格【溟痕】，为【海嗣】叠加{1 * s}层，每回合最高叠加{8 * s}层"; break;
                case 32: body = $"休整期结束时，使自身已激活的盟约各叠加{4 * s}层"; break;
                case 33: body = $"自身位于【溟痕】上时，攻击力提高{(star >= 3 ? 75 : (star == 2 ? 50 : 35))}%"; break;
                case 35: body = $"本单位强化的友方单位阵亡时，为该单位已激活的盟约各叠加{2 * s}层，每个盟约每回合最高叠加{8 * s}层"; break;
                case 36: body = "自身半径3格范围内的【海嗣】单位叠层时，每次叠加的层数额外增加1层"; break;

                case 37: body = $"触发元素爆发时，为【深池】叠加{2 * s}层，每回合最高叠加{4 * s}层"; break;
                case 39: body = "距离自身最近的友方单位，其特质叠层上限提高50%"; break;
                case 40: body = $"距离自身最近的友方单位每次造成伤害时，为【深池】叠加{1 * s}层，每回合最高叠加{6 * s}层"; break;
                case 41: body = $"从火灰状态完成复活时，为【深池】叠加{2 * s}层"; break;
                case 42: body = $"进入休整期时，为【深池】叠加{12 * s}层"; break;
                case 43: body = $"进入战斗时，本回合每获得1个单位，使自身已激活的盟约各叠加{2 * s}层，每回合最高叠加{12 * s}层"; break;

                case 44: body = $"城防炮每次轰炸落地时，使自身已激活的盟约各叠加{1 * s}层，每回合最高叠加{4 * s}层"; break;
                case 45: body = $"对被城防炮命中过的敌人造成伤害提高25%；击败该类敌人时，为【维多利亚】和【狙击】各叠加{2 * s}层，每回合最高叠加{4 * s}层"; break;
                case 46: body = $"自身处于城防炮减伤范围内时，每承受1000点伤害，为【维多利亚】和【盾卫】各叠加{1 * s}层，每回合最高叠加{6 * s}层"; break;
                case 47: body = $"城防炮命中敌人时永久削减目标15点法术抗性，且每命中1个敌人为【扩散】叠加{1 * s}层，每回合最高叠加{6 * s}层"; break;
                case 48: body = $"自身每次释放3连轰炸时缩短城防炮冷却时间1.5秒，并为【维多利亚】叠加{3 * s}层，每回合最高叠加{9 * s}层"; break;
                case 49: body = $"触发半血过载时立即呼叫1轮额外城防炮，并为【维多利亚】和【主战】各叠加{4 * s}层（每场战斗限1次）"; break;
                case 50: body = "离地升空或进入第二阶段时，使本场城防炮伤害提高25%并追加1轮轰炸；同时根据【维多利亚】层数提高自身攻击力和护盾值"; break;
                case 51: body = $"获得时为【维多利亚】叠加{6 * s}层，并使下一场战斗开局额外先手发射1轮城防炮"; break;

                case 52: body = $"获得时为【乌萨斯】叠加{2 * s}层；出售时为【乌萨斯】叠加{2 * s}层"; break;
                case 53: body = $"获得时为【乌萨斯】和【狙击】各叠加{2 * s}层"; break;
                case 54: body = $"出售时使自身已激活的盟约各叠加{3 * s}层，并立即获得1次免费刷新商店的机会"; break;
                case 55: body = $"获得时为【远见】叠加{3 * s}层、为【乌萨斯】叠加{2 * s}层；若本回合已购买至少3名角色，额外再为【远见】叠加{3 * s}层"; break;
                case 56: body = $"休整期结束时，本回合每购买1名角色，为【乌萨斯】和【扩散】各叠加{2 * s}层，每回合最高叠加{16 * s}层"; break;
                case 57: body = $"获得时为【奇迹】叠加{4 * s}层，并随机生成1张1费或2费的【乌萨斯】角色放入备战区"; break;
                case 58: body = $"进入休整期时，上回合每出售1名角色，为【乌萨斯】和【致命】各叠加{2 * s}层，每回合最高叠加{16 * s}层；本局累计买卖角色越多，自身攻击力和生命值越高"; break;
                case 59: body = $"获得时为【投资人】和【乌萨斯】各叠加{10 * s}层并获得{4 * s}金币；在场期间，出售【乌萨斯】角色额外返还1金币并为【灼燃】叠加{2 * s}层"; break;
                case 60: body = $"本回合每购买3名角色，获得1次免费刷新商店的机会并为【奇迹】叠加{6 * s}层、为【乌萨斯】叠加{4 * s}层；与【不死的黑蛇】同时在场时，每次买卖角色额外为【乌萨斯】叠加{2 * s}层"; break;

                case 64: body = $"造成眩晕时，使自身半径1.5格范围内所有我方单位已激活的盟约各叠加{1 * s}层，每回合最高合计叠加{4 * s}层"; break;
                case 62: body = $"本单位会随机快速移动，自身半径1格范围内每有1个我方单位进入，为【投资人】叠加{1 * s}层，每回合最高叠加{16 * s}层"; break;
                case 65: body = "仅需2只本单位即可升星（2只1星合成为2星，2只2星合成为3星）"; break;
                case 61: body = $"每次造成伤害时，为【奇迹】叠加{3 * s}层，每回合最高叠加{6 * s}层"; break;
                case 63: body = $"自身半径1.5格范围内的我方单位释放技能时，使自身已激活的盟约各叠加{2 * s}层，每回合最高叠加{16 * s}层"; break;
                default: body = d.Description; break;
            }
            return $"{benchTag}{body}";
        }
    }
}
