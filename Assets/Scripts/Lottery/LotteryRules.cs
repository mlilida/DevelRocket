using System.Collections.Generic;
using UnityEngine;

internal static class LotteryRules
{
    internal static List<LotteryIconData> RollWeightedIcons(LotteryData data, float luckMultiplier)
    {
        List<LotteryIconData> candidates = data.availableIcons;
        int count = data.scratchCount;
        var result = new List<LotteryIconData>(Mathf.Max(0, count));
        if (candidates == null || candidates.Count == 0 || count <= 0)
        {
            return result;
        }

        // 추첨과 상세 화면에 같은 심볼 가중치를 사용한다.
        float totalWeight = 0f;
        var validIcons = new List<(LotteryIconData Icon, float Weight)>(candidates.Count);

        foreach (var icon in candidates)
        {
            float weight = data.GetSpawnWeight(icon, luckMultiplier);
            if (weight > 0f)
            {
                validIcons.Add((icon, weight));
                totalWeight += weight;
            }
        }

        if (totalWeight <= 0f)
        {
            var fallback = new List<LotteryIconData>();
            foreach (var icon in candidates)
            {
                if (icon != null) fallback.Add(icon);
            }

            if (fallback.Count == 0) return result;

            for (int i = 0; i < count; i++)
            {
                result.Add(fallback[UnityEngine.Random.Range(0, fallback.Count)]);
            }
            return result;
        }

        for (int i = 0; i < count; i++)
        {
            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float cumulative = 0f;
            LotteryIconData picked = validIcons[validIcons.Count - 1].Icon;

            foreach (var (icon, weight) in validIcons)
            {
                cumulative += weight;
                if (roll < cumulative)
                {
                    picked = icon;
                    break;
                }
            }
            result.Add(picked);
        }

        return result;
    }

    internal static int FindJackpotReward(List<LotteryIconData> candidates)
    {
        if (candidates == null || candidates.Count == 0) return 0;
        LotteryIconData lastIcon = candidates[candidates.Count - 1];

        if (lastIcon == null || lastIcon.matchPayouts == null || lastIcon.matchPayouts.Length == 0)
            return 0;

        return lastIcon.matchPayouts[lastIcon.matchPayouts.Length - 1];
    }

    internal static (int Reward, bool MatchedLowestProbability, List<int> MatchedSlots) Evaluate(
        LotteryData data, IReadOnlyList<LotteryIconData> rolledIcons, IReadOnlyList<int> openedSlots,
        float luckMultiplier)
    {
        var slotsByIcon = new Dictionary<LotteryIconData, List<int>>();

        foreach (int slotIdx in openedSlots)
        {
            if (slotIdx < 0 || slotIdx >= rolledIcons.Count) continue;

            LotteryIconData icon = rolledIcons[slotIdx];
            if (icon == null) continue;

            if (!slotsByIcon.TryGetValue(icon, out List<int> slots))
            {
                slots = new List<int>();
                slotsByIcon.Add(icon, slots);
            }
            slots.Add(slotIdx);
        }

        // 현재 복권에서 등장 확률이 가장 낮은 심볼 기준값 계산
        float lowestProb = float.MaxValue;
        foreach (var pair in slotsByIcon)
        {
            float prob = data.GetSymbolProbabilityPercent(pair.Key, luckMultiplier);
            if (prob < lowestProb)
            {
                lowestProb = prob;
            }
        }

        int totalReward = 0;
        var matchedSlots = new List<int>();
        bool matchedLowestProbSymbol = false;

        foreach (var pair in slotsByIcon)
        {
            LotteryIconData icon = pair.Key;
            int matchCount = pair.Value.Count;

            if (matchCount >= data.requiredMatchCount)
            {
                // 1개 매치 복권은 1개당 보상 * 나온 개수(누적합), 2개 이상 복권은 matchCount 기준 페이아웃
                int matchedPayout = (data.requiredMatchCount == 1)
                    ? icon.GetPayoutForMatchCount(1) * matchCount
                    : icon.GetPayoutForMatchCount(matchCount);

                totalReward += matchedPayout;

                float prob = data.GetSymbolProbabilityPercent(icon, luckMultiplier);
                if (Mathf.Approximately(prob, lowestProb))
                {
                    matchedLowestProbSymbol = true;
                }

                matchedSlots.AddRange(pair.Value);
            }
        }

        return (totalReward, matchedLowestProbSymbol, matchedSlots);
    }
}
