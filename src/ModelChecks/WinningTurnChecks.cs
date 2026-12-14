using MonsterTrain2Poju.Fixtures;
using MonsterTrain2Poju.Model;
using MonsterTrain2Poju.Probe;

internal static class WinningTurnChecks
{
    internal static void Run(FixtureValue snapshot, string? workerPath)
    {
        var root = snapshot.GetProperty("Root").Deserialize<BattleTurnState>()!;
        var next = BattleTurnModel.EndTurn(root).State!;
        var saved = snapshot.GetProperty("Plan");
        var steps = saved.GetProperty("Steps").Deserialize<BattleSearchStep[]>()!;
        var final = saved.GetProperty("State").Deserialize<BattleTurnState>()!;
        var plan = new BattlePlanResult(final, RoomOutcome.BattleWon, steps, saved.GetProperty("Score").GetDouble(),
            saved.GetProperty("TurnsCompleted").GetInt32(), 0, 0, 0, TimeSpan.Zero, false, false, false, false,
            true, [], null, searchedToBattleEnd: true);
        using var keys = new BattleStateKeys();
        using var daemon = workerPath == null ? null : PersistentDotNetPlanner.TryCreate(
            Console.WriteLine, Console.WriteLine, explicitWorkerPath: workerPath);
        if (workerPath != null && daemon == null) throw new InvalidOperationException("Missing worker.");
        using var release = new ManualResetEventSlim();
        int calls = 0;
        using var session = new BattleAdviceSession((state, key, token, publish) =>
        {
            if (++calls == 1) return new VerifiedSearchOutput(plan, null, TimeSpan.Zero, false);
            release.Wait(token);
            if (daemon != null)
            {
                var options = new BattlePlannerOptions(7677, 3, 8, timeLimit: TimeSpan.FromSeconds(10),
                    allowShorterHorizon: true, searchToBattleEnd: true, stopAtBestPyreHealth: true);
                if (daemon.TrySearch(state, key, options, 6, true, true, token, publish, out var output))
                    return output!;
            }
            throw new InvalidOperationException("Simulated optional search failure.");
        }, refineWholeBattleTurns: true);
        void WaitFor(Func<bool> done)
        {
            if (!SpinWait.SpinUntil(() => { session.Poll(); return done() || session.Error != null; }, 30000)
                || session.Error != null) throw new InvalidOperationException(session.Error ?? "Advice timed out.");
        }
        session.Observe(root, keys.Key(root));
        WaitFor(() => session.Current != null);
        session.InvalidateForInput();
        session.Observe(next, keys.Key(next));
        WaitFor(() => session.Progressive != null || session.Current != null);
        if (session.Progressive is not { ReusedWinningContinuation: true } visible || visible.Root != next)
            throw new InvalidOperationException("Expected a verified winning suffix while improving.");
        release.Set();
        WaitFor(() => session.Current != null);
        static int Hp(BattleAdvice advice) => advice.Plan.State.Spawn.Train.Rooms
            .SelectMany(r => r.Units).Single(u => u.IsPyre).Health;
        if (calls != 2 || session.Current!.IsProgressive ||
            (daemon == null ? session.Current.Plan != visible.Plan : Hp(session.Current) <= Hp(visible)))
            throw new InvalidOperationException("Failed search lost the original win.");
        Console.WriteLine($"Winning turn {Hp(visible)} -> {Hp(session.Current)}");
        if (daemon == null)
        {
            session.Invalidate();
            release.Reset();
            calls = 0;
            session.Observe(root, keys.Key(root));
            WaitFor(() => session.Current != null);
            session.InvalidateForInput();
            session.Observe(next, keys.Key(next));
            WaitFor(() => session.Progressive != null);
            var action = session.Progressive!.Plan.Steps[0].Action!;
            var after = BattleActionModel.PlayCard(next, action).State!;
            session.InvalidateForInput();
            session.Observe(after, keys.Key(after));
            WaitFor(() => session.Current != null);
            if (calls != 2 || session.Current!.Root != after || !session.Current.ReusedWinningContinuation)
                throw new InvalidOperationException("Input did not cancel refinement and preserve its suffix.");
        }
        Console.WriteLine("WINNING-TURN PASS");
    }
}
