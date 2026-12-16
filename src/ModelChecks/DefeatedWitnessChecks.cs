using MonsterTrain2Poju.Model;
using MonsterTrain2Poju.Probe;

internal static class DefeatedWitnessChecks
{
    internal static void Run()
    {
        string witnessed = AdvisorForecastPresentation.Describe(RoomOutcome.Exchanged, 7, 72, 1, null, 5);
        if (!witnessed.Contains("已探索 5 条失败终局") || !witnessed.Contains("模型内未找到胜利线") ||
            !witnessed.Contains("整场战损尚未确定"))
            throw new InvalidOperationException("Defeat witnesses missing from the partial forecast.");
        string plain = AdvisorForecastPresentation.Describe(RoomOutcome.Exchanged, 7, 72, 1, null, 0);
        if (plain.Contains("失败终局"))
            throw new InvalidOperationException("Defeat witness line leaked into a zero-witness forecast.");
        BattlePlanResult plan = new BattlePlanResult(null!, RoomOutcome.Exchanged, Array.Empty<BattleSearchStep>(),
            0, 7, 100, 0, 0, TimeSpan.FromSeconds(1), true, false, false, false, false,
            Array.Empty<UnsupportedActionAttempt>(), null, defeatedWitnesses: 5);
        PlannerWorkerProtocol.WirePlan wire = PlannerWorkerProtocol.ToWire(plan);
        if (wire.DefeatedWitnesses != 5) throw new InvalidOperationException("Worker wire lost defeat witnesses.");
        BattlePlanResult back = PlannerWorkerProtocol.FromWire(wire);
        if (back.DefeatedWitnesses != 5) throw new InvalidOperationException("Worker wire restore lost defeat witnesses.");
        Console.WriteLine("DEFEATED-WITNESSES PASS presentation and worker-protocol round-trip.");
    }
}