using System;
using System.Collections.Generic;
using System.Linq;
using MonsterTrain2Poju.Model;

namespace MonsterTrain2Poju.Probe
{
    internal static class AdvisorForecastPresentation
    {
        internal const string CurrentActionOnly = "仅建议当前操作 · 后续波次未验证";

        internal static string SearchScope(bool wholeBattle, int horizon) =>
            wholeBattle ? "整场搜索" : "未来 " + horizon + " 回合";

        internal static bool IsTerminal(RoomOutcome outcome) =>
            outcome is RoomOutcome.BattleWon or RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate;

        internal static string Describe(RoomOutcome outcome, int turns, int currentHp, int forecastHp,
            BattleTurnState? forecast = null, int defeatedWitnesses = 0)
        {
            int loss = Math.Max(0, currentHp - forecastHp);
            if (outcome == RoomOutcome.BattleWon && forecastHp <= 0)
                return "终局存疑 · 薪火 " + currentHp + " → " + forecastHp +
                    " 血\n该终局薪火已耗尽，未按胜利处理";
            if (!IsTerminal(outcome))
            {
                var bosses = forecast?.Spawn.Train.Rooms.SelectMany(r => r.Units)
                    .Where(u => u.Team == CombatTeam.Enemy && u.IsBoss == true && u.Health > 0).ToArray();
                if (bosses is { Length: > 0 })
                    return "部分方案 · 仅预测 " + turns + " 回合\n窗口末预计薪火 " + forecastHp +
                        " 血 · " + (bosses.Length == 1 ? "Boss 剩 " + bosses[0].Health + " 血" : "仍有存活的 Boss") +
                        "\nBoss 战未结束，整场战损尚未确定" + WitnessLine(defeatedWitnesses);
                return "部分方案 · 仅预测 " + turns + " 回合\n窗口末预计薪火 " + forecastHp +
                    " 血 · 窗口内预计损失 " + loss + "\n整场战损尚未确定" + WitnessLine(defeatedWitnesses);
            }
            string result = outcome == RoomOutcome.BattleWon ? "整场预计获胜" :
                outcome == RoomOutcome.PlayerDefeated ? "整场预计战败" : "预计僵持";
            return result + " · 薪火 " + currentHp + " → " + forecastHp + " 血 · 后续预计损失 " + loss;
        }

        // Explored defeat terminals make the unresolved-window wording honest.
        private static string WitnessLine(int defeatedWitnesses) => defeatedWitnesses > 0
            ? "\n已探索 " + defeatedWitnesses + " 条失败终局 · 模型内未找到胜利线"
            : "";

        internal static string Ability(string unit, string ability, int sourceRoom, int? currentCost) =>
            "【单位技能】" + unit + "：" + ability +
            (currentCost.HasValue ? " · 当前 " + currentCost + " 费" : "") +
            (sourceRoom >= 0 ? "\n来源：当前第 " + (sourceRoom + 1) + " 层的 " + unit : "");

        internal static string Choices(PlayCardAction action, Func<int, string> cardName, Func<string, string> summonName)
        {
            var cardChoices = action.RecursionSelections.Where(choice => choice.CardInstanceIds.Count != 0).Select(choice =>
                (choice.EffectIndex, Label: "选择 " + string.Join("、", choice.CardInstanceIds.Select(cardName))));
            var summonChoices = action.SummonSelections.Select(choice =>
                (choice.EffectIndex, Label: "选择 " + summonName(choice.CardDataId)));
            var draftChoices = action.MixSelections.OrderBy(choice => choice.EffectIndex).ThenBy(choice => choice.MixNumber)
                .Select((choice, index) => (choice.EffectIndex, Label: MixChoice(index, choice.ChoiceIndex)));
            return string.Concat(cardChoices.Concat(summonChoices).Concat(draftChoices)
                .OrderBy(choice => choice.EffectIndex).Select(choice => " · " + choice.Label));
        }

        internal static string MixChoice(int draftIndex, int choiceIndex) =>
            "第 " + (draftIndex + 1) + " 次备选中选第 " + (choiceIndex + 1) + " 项";

        internal static int SummonOfferIndex(IReadOnlyList<string?> offers, string expectedId)
        {
            int match = -1;
            for (int index = 0; index < offers.Count; index++)
            {
                if (!string.Equals(offers[index], expectedId, StringComparison.Ordinal)) continue;
                if (match >= 0) return -1;
                match = index;
            }
            return match;
        }

        internal static string ChoiceCard(string title, bool duplicate, string? position, string? upgrades) =>
            !duplicate ? title : title + "（" + string.Join("，", new[] { position, upgrades }
                .Where(value => !string.IsNullOrEmpty(value))) + "）";

        internal static string ChoiceHandPosition(int index) => "手牌左起第 " + (index + 1) + " 张";

        internal static string ChoiceDeckPosition(int index, int columns) =>
            "从上往下第 " + (index / columns + 1) + " 行，左起第 " + (index % columns + 1) + " 列";

        internal static string EndTurn(BattleSearchStep step) => "结束回合" +
            (step.RelentlessDecisions?.Count > 0 ? "；" + string.Join("；", step.RelentlessDecisions.Select(choice =>
                "第 " + (choice.RoomIndex + 1) + " 层第 " + choice.CompletedRounds + " 轮" + (choice.Continue ? "继续" : "放弃"))) : "");
    }

    internal sealed class AdvisorMixChoice
    {
        private readonly ElixirMixSelection[] ordered;
        private readonly bool craftedSpike;
        private int index;
        private bool open;

        internal AdvisorMixChoice(PlayCardAction action, bool craftedSpike = false)
        {
            ordered = action.MixSelections.OrderBy(choice => choice.EffectIndex).ThenBy(choice => choice.MixNumber).ToArray();
            this.craftedSpike = craftedSpike;
        }

        internal bool Open(bool isCraftedSpike = false)
        {
            if (isCraftedSpike != craftedSpike || open || index >= ordered.Length) return false;
            open = true;
            return true;
        }

        internal string? Prompt(bool screenActive, int offerCount) => open && screenActive &&
            ordered[index].ChoiceIndex >= 0 && ordered[index].ChoiceIndex < offerCount
            ? AdvisorForecastPresentation.MixChoice(index, ordered[index].ChoiceIndex) : null;

        internal bool Choose(int actualIndex)
        {
            if (!open) return false;
            open = false;
            index = actualIndex >= 0 && actualIndex == ordered[index].ChoiceIndex ? index + 1 : ordered.Length;
            return index < ordered.Length;
        }
    }
}
