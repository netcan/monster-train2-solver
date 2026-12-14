using System.Diagnostics;
using MonsterTrain2Poju.Fixtures;
using MonsterTrain2Poju.Model;
using MonsterTrain2Poju.Probe;

internal static class DotNetWorkerChecks
{
    internal static void Run(FixtureValue fixture, string workerPath)
    {
        FixtureValue record = fixture.GetProperty("PlannerRuns").EnumerateArray().Single();
        BattleTurnState root = record.GetProperty("Root").Deserialize<BattleTurnState>()!;
        BattleTurnState[] native = record.GetProperty("Actual").EnumerateArray()
            .Select(value => value.Deserialize<BattleTurnState>()!).ToArray();
        string rootKey = Key(root);

        var logs = new List<string>();
        using var daemon = PersistentDotNetPlanner.TryCreate(
            info => logs.Add("INFO: " + info),
            warn => logs.Add("WARN: " + warn),
            explicitWorkerPath: workerPath);
        Require(daemon != null && daemon.IsAvailable, "Failed to resolve PojuPlannerWorker at: " + workerPath);

        // 1. End-to-end 6-worker whole-battle search through BattleAdviceSession + progressive streaming + exact verification.
        int progressiveCount = 0;
        int firstProgressivePyre = -1;
        long firstProgressiveMs = -1;
        int searches = 0;
        int daemonReuseCalls = 0;
        int daemonReuseHits = 0;
        var sessionWatch = Stopwatch.StartNew();
        using var session = new BattleAdviceSession((state, key, token, onVerifiedWin) =>
        {
            Interlocked.Increment(ref searches);
            var options = new BattlePlannerOptions(768, 3, 8, timeLimit: TimeSpan.FromSeconds(5),
                preferredDeploymentRoom: 2, allowShorterHorizon: true, searchToBattleEnd: true,
                maxSteps: 256, stopAtBestPyreHealth: true);
            bool ok = daemon!.TrySearch(state, key, options, 6, streamProgressive: true, retainPlans: true, token,
                win =>
                {
                    if (Interlocked.Increment(ref progressiveCount) == 1)
                    {
                        firstProgressiveMs = sessionWatch.ElapsedMilliseconds;
                        firstProgressivePyre = PyreHp(win.Plan.State);
                    }
                    onVerifiedWin?.Invoke(win);
                }, out VerifiedSearchOutput? output);
            Require(ok && output != null && output.AlreadyVerified && output.Continuation != null,
                "Persistent .NET 8 daemon failed to return a verified plan.");
            return output!;
        }, endlessActionFloor: 2,
        daemonReuse: (candidate, observations, actualRoot, actualRootKey, token) =>
        {
            Interlocked.Increment(ref daemonReuseCalls);
            DaemonReuseResult result = daemon!.TryReuse(candidate, observations, actualRoot, actualRootKey, token);
            if (result.Status == DaemonReuseStatus.Matched) Interlocked.Increment(ref daemonReuseHits);
            return result;
        });

        session.Observe(root, rootKey);
        Require(SpinWait.SpinUntil(() => { session.Poll(); return session.Status is BattleAdviceStatus.Ready or BattleAdviceStatus.Unavailable; }, 30000),
            "Daemon search did not finish.");
        Require(session.Status == BattleAdviceStatus.Ready && session.Current != null, "Daemon search failed: " + session.Error);
        BattleAdvice advice = session.Current!;
        int workerPid1 = daemon!.WorkerPid;
        Require(workerPid1 > 0 && advice.Plan.Outcome == RoomOutcome.BattleWon && advice.Plan.Steps.Count > 0 &&
            advice.Plan.SearchWorkers == 6 && searches == 1,
            $"Unexpected daemon result: pid={workerPid1} outcome={advice.Plan.Outcome} workers={advice.Plan.SearchWorkers}");
        BattleAdviceSession.Verify(root, advice.Plan);

        // 1b. Exact full-root step-0 continuation hits O(1) local path (ZERO daemon RPC, ZERO search).
        BattleTurnState afterStep0 = advice.Plan.Steps[0].IsEndTurn
            ? BattleTurnModel.EndTurn(root, advice.Plan.Steps[0].RelentlessDecisions).State!
            : BattleActionModel.PlayCard(root, advice.Plan.Steps[0].Action!).State!;
        session.InvalidateForInput();
        session.Observe(afterStep0, Key(afterStep0));
        Require(SpinWait.SpinUntil(() => { session.Poll(); return session.Status is BattleAdviceStatus.Ready or BattleAdviceStatus.Unavailable; }, 15000),
            "Exact continuation reuse did not finish.");
        Require(session.Status == BattleAdviceStatus.Ready && searches == 1 && daemonReuseCalls == 0 &&
            session.Current!.ReusedWinningContinuation && session.Current.Plan.Steps.Count == advice.Plan.Steps.Count - 1,
            $"Exact full-root continuation did not hit O(1) fast path: searches={searches} daemonReuseCalls={daemonReuseCalls}");

        // 1c. Hover-preview ghost on step 1 AFTER the O(1) exact hit must route through .NET 8 daemon reuse
        // (exercising worker cache suffix derivation + pipelined hashing + IPC integrity proof, ZERO search).
        BattleAdvice adviceStep0 = session.Current!;
        BattleTurnState afterStep1 = adviceStep0.Plan.Steps[0].IsEndTurn
            ? BattleTurnModel.EndTurn(afterStep0, adviceStep0.Plan.Steps[0].RelentlessDecisions).State!
            : BattleActionModel.PlayCard(afterStep0, adviceStep0.Plan.Steps[0].Action!).State!;
        BattleTurnState hoveredStep1 = PreviewContinuationChecks.WithPreviewGhost(afterStep1, out _, advanceTestRng: true);
        session.InvalidateForInput();
        session.Observe(hoveredStep1, Key(hoveredStep1));
        Require(SpinWait.SpinUntil(() => { session.Poll(); return session.Status is BattleAdviceStatus.Ready or BattleAdviceStatus.Unavailable; }, 15000),
            "Daemon preview-ghost reuse (step 1) did not finish.");
        Require(session.Status == BattleAdviceStatus.Ready && searches == 1 && daemonReuseCalls == 1 && daemonReuseHits == 1 &&
            daemon.WorkerPid == workerPid1 && session.Current!.ReusedWinningContinuation &&
            session.Current.Plan.Steps.Count == advice.Plan.Steps.Count - 2,
            $"Daemon preview-ghost reuse failed: searches={searches} calls={daemonReuseCalls} hits={daemonReuseHits}");
        BattleAdviceSession.Verify(hoveredStep1, session.Current.Plan);
        double daemonReuseMs1 = session.Current.ReuseCheckElapsed.TotalMilliseconds;

        // 1d. Consecutive preview-combat summon ghost on step 2 hits the newly cached worker entry directly.
        BattleAdvice adviceStep1 = session.Current!;
        if (adviceStep1.Plan.Steps.Count > 1)
        {
            BattleTurnState afterStep2 = adviceStep1.Plan.Steps[0].IsEndTurn
                ? BattleTurnModel.EndTurn(hoveredStep1, adviceStep1.Plan.Steps[0].RelentlessDecisions).State!
                : BattleActionModel.PlayCard(hoveredStep1, adviceStep1.Plan.Steps[0].Action!).State!;
            BattleTurnState combatGhostStep2 = PreviewContinuationChecks.WithPreviewGhost(afterStep2, out _,
                advanceTestRng: true, retainedPreviewFlag: false, retainedDestroyedFlag: false);
            session.InvalidateForInput();
            session.Observe(combatGhostStep2, Key(combatGhostStep2));
            Require(SpinWait.SpinUntil(() => { session.Poll(); return session.Status is BattleAdviceStatus.Ready or BattleAdviceStatus.Unavailable; }, 15000),
                "Daemon preview-combat ghost reuse (step 2) did not finish.");
            Require(session.Status == BattleAdviceStatus.Ready && searches == 1 && daemonReuseCalls == 2 && daemonReuseHits == 2 &&
                daemon.WorkerPid == workerPid1 && session.Current!.ReusedWinningContinuation &&
                session.Current.Plan.Steps.Count == advice.Plan.Steps.Count - 3,
                $"Second daemon reuse failed: searches={searches} calls={daemonReuseCalls} hits={daemonReuseHits}");
            BattleAdviceSession.Verify(combatGhostStep2, session.Current.Plan);
        }

        // 1e. Direct daemon TryReuse off-route miss and cache-miss keep the same warm worker PID alive.
        BattleAdvice latestAdvice = session.Current!;
        BattleTurnState divergedState = PreviewContinuationChecks.Copy(latestAdvice.Root, energy: latestAdvice.Root.Energy + 1);
        DaemonReuseResult missResult = daemon.TryReuse(latestAdvice,
            new[] { new SelectionAdviceReuse.Observation(divergedState) },
            divergedState, Key(divergedState), CancellationToken.None);
        Require(missResult.Status == DaemonReuseStatus.Miss && daemon.WorkerPid == workerPid1,
            $"Expected DaemonReuseStatus.Miss for diverged state, got {missResult.Status} pid={daemon.WorkerPid}/{workerPid1}");

        // A background search may cache another plan at the retained root.
        // A different length must fall back to verifying the caller's own plan.
        var mismatched = new BattleAdvice(latestAdvice.Root, latestAdvice.RootKey, advice.Plan,
            TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, 0, advice.Continuation);
        var unrelated = daemon.TryReuse(mismatched, new[] { new SelectionAdviceReuse.Observation(divergedState) },
            divergedState, Key(divergedState), CancellationToken.None);
        Require(unrelated.Status == DaemonReuseStatus.Unavailable,
            $"Worker used an unrelated cached plan at the same root: {unrelated.Status}");

        // Progressive and final searches can tie on both score and length
        // while proposing different actions. Neither may stand in for the other.
        var current = latestAdvice.Plan;
        var reordered = new BattlePlanResult(current.State, current.Outcome, current.Steps.Reverse().ToArray(),
            current.Score, current.TurnsCompleted, 0, 0, 0, TimeSpan.Zero, false, false, false, false, true,
            Array.Empty<UnsupportedActionAttempt>(), null);
        var sameScore = new BattleAdvice(latestAdvice.Root, latestAdvice.RootKey, reordered,
            TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, 0);
        var tied = daemon.TryReuse(sameScore, new[] { new SelectionAdviceReuse.Observation(divergedState) },
            divergedState, Key(divergedState), CancellationToken.None);
        Require(tied.Status == DaemonReuseStatus.Unavailable,
            $"Worker replaced a tied route with different actions: {tied.Status}");

        var fakeCandidate = new BattleAdvice(latestAdvice.Root, "UNKNOWN-CACHE-KEY-0000", latestAdvice.Plan,
            TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, 0, latestAdvice.Continuation);
        DaemonReuseResult cacheMissResult = daemon.TryReuse(fakeCandidate,
            new[] { new SelectionAdviceReuse.Observation(divergedState) },
            divergedState, Key(divergedState), CancellationToken.None);
        Require(cacheMissResult.Status == DaemonReuseStatus.Unavailable && daemon.IsAvailable && daemon.WorkerPid == workerPid1,
            $"Expected cache-miss Unavailable on warm PID, got {cacheMissResult.Status} available={daemon.IsAvailable} pid={daemon.WorkerPid}/{workerPid1}");

        // 2. Instant mid-search cancellation WITHOUT killing the persistent worker, followed by a warm second request on the SAME PID!
        using (var cts = new CancellationTokenSource(120))
        {
            bool cancelled = false;
            var cancelWatch = Stopwatch.StartNew();
            try
            {
                var slowOptions = new BattlePlannerOptions(4096, 3, 8, timeLimit: TimeSpan.FromSeconds(15),
                    preferredDeploymentRoom: 2, allowShorterHorizon: true, searchToBattleEnd: true,
                    maxSteps: 256, stopAtBestPyreHealth: false);
                daemon.TrySearch(root, rootKey, slowOptions, 6, true, true, cts.Token, null, out _);
            }
            catch (OperationCanceledException) { cancelled = true; }
            cancelWatch.Stop();
            Require(cancelled && cancelWatch.ElapsedMilliseconds < 4000,
                $"Cancellation did not abort promptly: cancelled={cancelled} ms={cancelWatch.ElapsedMilliseconds}");
        }
        int workerPidAfterCancel = daemon.WorkerPid;
        Require(workerPidAfterCancel == workerPid1,
            $"Cancellation restarted worker process unexpectedly: before={workerPid1} after={workerPidAfterCancel}");

        var warmWatch = Stopwatch.StartNew();
        var warmOptions = new BattlePlannerOptions(512, 3, 8, timeLimit: TimeSpan.FromSeconds(3),
            preferredDeploymentRoom: 2, allowShorterHorizon: true, searchToBattleEnd: true,
            maxSteps: 256, stopAtBestPyreHealth: true);
        Require(daemon.TrySearch(root, rootKey, warmOptions, 6, false, true, CancellationToken.None, null, out VerifiedSearchOutput? warmOut) &&
            warmOut != null && warmOut.AlreadyVerified && daemon.WorkerPid == workerPid1,
            "Warm second request did not reuse the same persistent worker PID.");
        warmWatch.Stop();
        BattleAdviceSession.Verify(root, warmOut!.Plan);

        // 2b. Deterministic model/planner fault (e.g. duplicate retained enchantment IDs) must NOT
        // kill or disable the healthy warm .NET 8 daemon even across 3 consecutive faults.
        BattleTurnState badEnchantmentRoot = WithDuplicateRetainedEnchantment(root);
        string badKey = Key(badEnchantmentRoot);
        for (int attempt = 0; attempt < 3; attempt++)
        {
            bool faultOk = daemon.TrySearch(badEnchantmentRoot, badKey, warmOptions, 2, false, true, CancellationToken.None, null, out _);
            Require(!faultOk && daemon.IsAvailable && daemon.WorkerPid == workerPid1,
                $"Planner fault prematurely killed or disabled healthy daemon on attempt {attempt + 1}: available={daemon.IsAvailable} pid={daemon.WorkerPid}/{workerPid1}");
        }
        Require(daemon.TrySearch(root, rootKey, warmOptions, 6, false, true, CancellationToken.None, null, out VerifiedSearchOutput? postFaultOut) &&
            postFaultOut != null && postFaultOut.AlreadyVerified && daemon.WorkerPid == workerPid1,
            "Daemon did not stay warm and usable after planner faults.");

        // 3. External crash triggers clean fallback (returns false without throwing) and allows recovery on next request.
        using (Process killed = Process.GetProcessById(workerPid1))
        {
            killed.Kill();
            killed.WaitForExit(3000);
        }
        bool crashedOk = daemon.TrySearch(root, rootKey, warmOptions, 4, false, true, CancellationToken.None, null, out VerifiedSearchOutput? recovered);
        Require(crashedOk && recovered != null && recovered.AlreadyVerified && daemon.WorkerPid > 0 && daemon.WorkerPid != workerPid1,
            "Daemon did not cleanly respawn after external worker termination.");
        int respawnedPid = daemon.WorkerPid;

        // 4. Clean disposal terminates the helper process (zero orphan processes).
        daemon.Dispose();
        bool exited = SpinWait.SpinUntil(() =>
        {
            try { using Process p = Process.GetProcessById(respawnedPid); return p.HasExited; }
            catch { return true; }
        }, 3000);
        Require(exited, "Disposing PersistentDotNetPlanner left an orphan worker process.");

        Console.WriteLine($"DOTNET-WORKER PASS pid={workerPid1} runtime={daemon.WorkerRuntime} workers=6 " +
            $"winPyre={PyreHp(advice.Plan.State)} steps={advice.Plan.Steps.Count} progressiveWins={progressiveCount} " +
            $"firstProgMs={firstProgressiveMs} firstProgPyre={firstProgressivePyre} warmMs={warmWatch.ElapsedMilliseconds} " +
            $"daemonReuseHits={daemonReuseHits} daemonReuseMs={daemonReuseMs1:F1} " +
            $"simulated={advice.Plan.SearchMetrics.SimulatedCandidates} verifyMs={advice.VerificationElapsed.TotalMilliseconds:F1} " +
            "cancelSamePid=true respawnOk=true cleanExit=true");
    }

    private static BattleTurnState WithDuplicateRetainedEnchantment(BattleTurnState source)
    {
        CombatContext ctx = source.Spawn.Train.Context!;
        EnchantmentWorld world = ctx.Enchantments!;
        CombatUnit template = source.Spawn.Train.Rooms.SelectMany(r => r.Units).First();
        CombatUnit offBoardDup = new CombatUnit(source.Spawn.NextUnitId + 100, template.AssetKey, template.Team,
            template.BaseAttack, template.Health, template.MaxHealth, template.CanAttack, false, false,
            Array.Empty<CombatStatus>(), size: template.Size);
        var retained = world.RetainedUnits
            .Append(new EnchantmentRetainedUnit(offBoardDup, -1, false))
            .Append(new EnchantmentRetainedUnit(offBoardDup, -1, false)).ToArray();
        var enchanters = world.EnchanterIds.Append(offBoardDup.Id).Distinct().ToArray();
        var badWorld = new EnchantmentWorld(world.Rooms, world.Movement, world.EnemySlotsPerRoom,
            retained, enchanters, allowUpdates: true, world.Updating, world.Preview,
            world.TestRng, world.AutomaticLifecycle, world.TemporaryPreviewUnitIds);
        TrainCombatState train = CardSpellModel.WithContext(source.Spawn.Train, ctx.WithEnchantments(badWorld));
        EnemySpawnState old = source.Spawn;
        var spawn = new EnemySpawnState(train, old.Waves, old.SelectedGroups, old.Phase, old.Looping, old.Rng,
            old.NextUnitId, old.Treasures, old.TreasuresRemaining, old.TreasureEnabled, old.FirstTreasureTurn,
            old.FirstTreasureRoom, old.Turn, old.ExternalInteractions, old.CanonicalDecisionReferences,
            old.PendingDestroyedUnitIds, old.OuterBoss, old.QueuedOuterBoss, old.QueuedTrueFinalBoss, old.TrueFinalBoss);
        return new BattleTurnState(spawn, source.Energy, source.EnergyPerTurn, source.DrawPerTurn, source.ForgePoints,
            source.DragonsHoard, source.MoonPhase, source.RngStreams.ToArray(), source.OtherPiles, source.ExternalInteractions,
            source.PlayRules, source.BattlePreviewEnabled, source.UiRngIsolated, source.CanonicalDecisionReferences,
            source.CanonicalPhysicalReferences, source.SelectedRoom, source.MoonPhaseTrackingActive);
    }

    private static int PyreHp(BattleTurnState state) => state.Spawn.Train.Rooms.SelectMany(r => r.Units)
        .Where(u => u.IsPyre).Select(u => u.Health).FirstOrDefault();
    private static string Key(BattleTurnState state) { using var keys = new BattleStateKeys(); return keys.Key(state); }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
