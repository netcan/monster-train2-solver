using MonsterTrain2Poju.Fixtures;
using MonsterTrain2Poju.Model;

internal static class PartialTurnChecks
{
    internal static void Run(FixtureValue fixture)
    {
        var root = fixture.GetProperty("Root").Deserialize<BattleTurnState>()!;
        var initial = root;
        var route = fixture.GetProperty("Steps").Deserialize<BattleSearchStep[]>()!;
        int[] ends = route.Select((s, i) => s.IsEndTurn ? i + 1 : 0).Where(i => i > 0).ToArray();
        BattlePlanResult Window(BattleTurnState from, int start, int end)
        {
            var steps = route[start..end];
            var last = BattlePlannerChecks.Replay(from, steps, out var outcome);
            bool partial = outcome == RoomOutcome.Exchanged;
            return new BattlePlanResult(last, outcome, steps, BattlePlanner.Evaluate(last, outcome),
                steps.Count(s => s.IsEndTurn), 1, 0, 0, TimeSpan.Zero, partial, false, false, false,
                !partial, [], null, 257, partial, true);
        }

        using var keys = new BattleStateKeys();
        using var release = new ManualResetEventSlim();
        int calls = 0;
        using var session = new BattleAdviceSession((state, key, token, publish) =>
        {
            switch (++calls)
            {
                case 1: return new VerifiedSearchOutput(Window(state, 0, ends[1]), null, TimeSpan.Zero, false);
                case 2:
                    release.Wait(token);
                    return new VerifiedSearchOutput(Window(state, ends[0], ends[3]), null, TimeSpan.Zero, false);
                case 3: throw new InvalidOperationException("Optional search failed.");
                case 4: return new VerifiedSearchOutput(Window(state, ends[2], route.Length), null, TimeSpan.Zero, false);
                default: throw new InvalidOperationException("Unexpected search.");
            }
        }, daemonReuse: (candidate, history, state, _, _) =>
        {
            if (candidate.IsProgressive && (history.Count != 1 || history[0].Root != state))
                throw new InvalidOperationException("Progressive reuse included checkpoints from the previous plan.");
            return DaemonReuseResult.Unavailable;
        }, refineWholeBattleTurns: true);
        void WaitFor(Func<bool> ready)
        {
            if (!SpinWait.SpinUntil(() => { session.Poll(); return ready() || session.Error != null; }, 60000)
                || session.Error != null) throw new InvalidOperationException(session.Error ?? "Advice timed out.");
        }
        void Advance(int start, int end)
        {
            root = BattlePlannerChecks.Replay(root, route[start..end], out _);
            session.InvalidateForInput();
            session.Observe(root, keys.Key(root));
        }
        session.Observe(root, keys.Key(root));
        WaitFor(() => session.Current != null);
        Advance(0, 1);
        WaitFor(() => session.Current != null);
        if (calls != 1) throw new InvalidOperationException("Re-searched after one play.");
        Advance(1, ends[0]);
        WaitFor(() => session.Progressive != null && Volatile.Read(ref calls) == 2 || session.Current != null);
        if (session.Progressive is not { ReusedContinuation: true, Plan.TurnsCompleted: 1 } visible ||
            visible.Root != root || calls != 2) throw new InvalidOperationException("Missing partial forecast during refresh.");
        release.Set();
        WaitFor(() => session.Current != null);
        if (session.Current!.Plan.TurnsCompleted != 3) throw new InvalidOperationException("Longer forecast was lost.");
        Advance(ends[0], ends[1]);
        WaitFor(() => session.Current != null);
        if (calls != 3 || session.Current!.Plan.TurnsCompleted != 2) throw new InvalidOperationException("Failed refresh lost advice.");
        Advance(ends[1], ends[2]);
        WaitFor(() => session.Current != null);
        if (calls != 4 || session.Current!.Plan.Outcome != RoomOutcome.BattleWon)
            throw new InvalidOperationException("A complete win must replace a partial forecast even when it costs health.");
        BattleAdviceSession.Verify(root, session.Current.Plan);
        // Play while the background improvement is still pending.
        session.Invalidate();
        release.Reset();
        calls = 0;
        root = initial;
        session.Observe(root, keys.Key(root));
        WaitFor(() => session.Current != null);
        Advance(0, ends[0]);
        WaitFor(() => session.Progressive != null && Volatile.Read(ref calls) == 2);
        Advance(ends[0], ends[0] + 1);
        WaitFor(() => session.Current != null);
        if (calls != 2 || !session.Current!.ReusedContinuation)
            throw new InvalidOperationException("Re-searched after playing a progressive recommendation.");
        Console.WriteLine("PARTIAL-TURN PASS: one refresh per turn, retained fallback, longer window and winning replacement.");
    }
}
