using MonsterTrain2Poju.Fixtures;
using MonsterTrain2Poju.Model;

internal static class PreviewContinuationChecks
{
    internal static void Run(FixtureValue fixture)
    {
        FixtureValue record = fixture.GetProperty("PlannerRuns").EnumerateArray().Single();
        BattleTurnState root = record.GetProperty("Root").Deserialize<BattleTurnState>()!;
        BattleTurnState[] native = record.GetProperty("Actual").EnumerateArray()
            .Select(value => value.Deserialize<BattleTurnState>()!).ToArray();
        BattleSearchStep[] steps = record.GetProperty("Steps").EnumerateArray().Select(step => new BattleSearchStep(
            step.GetProperty("Action").ValueKind == FixtureKind.Null ? null : step.GetProperty("Action").Deserialize<PlayCardAction>(),
            step.GetProperty("IsEndTurn").GetBoolean())).ToArray();
        Require(steps.Length > 3 && native.Length == steps.Length && fixture.GetProperty("NativeWon").GetBoolean(),
            "A complete multi-step native winning fixture is required.");
        BattleTurnState planned = BattlePlannerChecks.Replay(root, steps, out RoomOutcome plannedOutcome);
        Require(plannedOutcome == RoomOutcome.BattleWon, "Expected a verified winning plan.");
        var plan = new BattlePlanResult(planned, RoomOutcome.BattleWon,
            steps, record.GetProperty("Score").GetDouble(), steps.Count(step => step.IsEndTurn),
            record.GetProperty("Nodes").GetInt32(), 0, 0, TimeSpan.Zero, false, false, false, false, true,
            Array.Empty<UnsupportedActionAttempt>(), null);

        string originalKey = Key(root);
        BattleTurnState step1 = native[0];
        BattleTurnState step2 = native[1];
        Require(step1.Spawn.Train.Context?.SpawnPoints != null, "Fixture requires captured SpawnPoints.");

        // 1. Single hover-preview ghost + NextUnitId shift + NextPreviewCopyId + TestRng advance after Step 1.
        BattleTurnState hoveredStep1 = WithPreviewGhost(step1, out int ghostId1, advanceTestRng: true);
        Require(PreviewContinuationReuse.CollectPreviewGhosts(hoveredStep1).Contains(ghostId1),
            "Destroyed unreferenced SpawnedInPreview ghost was not detected.");
        {
            int calls = 0;
            using var session = new BattleAdviceSession((state, _) =>
            {
                if (Interlocked.Increment(ref calls) == 1) return plan;
                throw new InvalidOperationException("Unexpected re-search after preview hover.");
            });
            session.Observe(root, originalKey); Pump(session, BattleAdviceStatus.Ready);
            session.InvalidateForInput();
            session.Observe(hoveredStep1, Key(hoveredStep1)); Pump(session, BattleAdviceStatus.Ready);
            BattleAdvice advice1 = session.Current!;
            Require(calls == 1 && advice1.ReusedContinuation && advice1.ReusedWinningContinuation &&
                advice1.Plan.Steps.Count == steps.Length - 1 && advice1.Plan.Outcome == RoomOutcome.BattleWon &&
                advice1.Plan.Score == plan.Score && advice1.RootKey == Key(hoveredStep1),
                "Hover preview ghost after Step 1 broke winning continuation reuse.");
            BattleAdviceSession.Verify(hoveredStep1, advice1.Plan);

            // 2. Follow-up Step 2 with a SECOND hover-preview ghost (accumulating ghosts across consecutive plays).
            BattleTurnState step2FromHovered = advice1.Plan.Steps[0].IsEndTurn
                ? BattleTurnModel.EndTurn(hoveredStep1, advice1.Plan.Steps[0].RelentlessDecisions).State!
                : BattleActionModel.PlayCard(hoveredStep1, advice1.Plan.Steps[0].Action!).State!;
            BattleTurnState hoveredStep2 = WithPreviewGhost(step2FromHovered, out int ghostId2, advanceTestRng: true);
            Require(ghostId2 > ghostId1 && PreviewContinuationReuse.CollectPreviewGhosts(hoveredStep2).Count >= 2,
                "Second hover preview ghost was not retained alongside the first.");
            session.InvalidateForInput();
            session.Observe(hoveredStep2, Key(hoveredStep2)); Pump(session, BattleAdviceStatus.Ready);
            BattleAdvice advice2 = session.Current!;
            Require(calls == 1 && advice2.ReusedContinuation && advice2.ReusedWinningContinuation &&
                advice2.Plan.Steps.Count == steps.Length - 2 && advice2.Plan.Score == plan.Score,
                "Consecutive hover preview ghosts broke continuation reuse.");
            BattleAdviceSession.Verify(hoveredStep2, advice2.Plan);
        }

        // 3. Hover-and-cancel on root (index == 0 with ghost unit, zero cards played).
        {
            BattleTurnState hoveredRoot = WithPreviewGhost(root, out _, advanceTestRng: true);
            int calls = 0;
            using var session = new BattleAdviceSession((_, _) =>
                Interlocked.Increment(ref calls) == 1 ? plan : throw new InvalidOperationException("Unexpected re-search on hover cancel."));
            session.Observe(root, originalKey); Pump(session, BattleAdviceStatus.Ready);
            session.InvalidateForInput();
            session.Observe(hoveredRoot, Key(hoveredRoot)); Pump(session, BattleAdviceStatus.Ready);
            Require(calls == 1 && session.Current!.ReusedContinuation && session.Current.Plan.Steps.Count == steps.Length,
                "Hover-and-cancel ghost unit restarted search.");
            BattleAdviceSession.Verify(hoveredRoot, session.Current.Plan);
        }

        // 4. Rapid unpolled 2-step play with preview ghosts on both checkpoints.
        {
            BattleTurnState rapidStep2 = WithPreviewGhost(WithPreviewGhost(step2, out _, advanceTestRng: true), out _, advanceTestRng: true);
            int calls = 0;
            using var session = new BattleAdviceSession((_, _) =>
                Interlocked.Increment(ref calls) == 1 ? plan : throw new InvalidOperationException("Unexpected re-search on rapid hover plays."));
            session.Observe(root, originalKey); Pump(session, BattleAdviceStatus.Ready);
            session.InvalidateForInput(); session.Observe(hoveredStep1, Key(hoveredStep1));
            session.InvalidateForInput(); session.Observe(rapidStep2, Key(rapidStep2));
            Pump(session, BattleAdviceStatus.Ready);
            Require(calls == 1 && session.Current!.ReusedContinuation && session.Current.Plan.Steps.Count == steps.Length - 2,
                "Rapid unpolled plays with hover ghosts lost verified continuation.");
            BattleAdviceSession.Verify(rapidStep2, session.Current.Plan);
        }

        // 4b. Preview-combat enemy summon ghost (e.g. Fleshweaver MiniFleshweaver):
        // SpawnedInPreview=true with Current/LastKnown=null, retained at RoomIndex=-1 with
        // Preview=false and IsDestroyed=false (no statistics listener or aura effect).
        {
            BattleTurnState combatSummonHover = WithPreviewGhost(step1, out int summonGhostId,
                advanceTestRng: true, retainedPreviewFlag: false, retainedDestroyedFlag: false);
            Require(PreviewContinuationReuse.CollectPreviewGhosts(combatSummonHover).Contains(summonGhostId),
                "Preview-combat summon ghost (preview=false, destroyed=false) was not detected.");
            int calls = 0;
            using var session = new BattleAdviceSession((_, _) =>
                Interlocked.Increment(ref calls) == 1 ? plan : throw new InvalidOperationException("Unexpected re-search on preview-combat summon ghost."));
            session.Observe(root, originalKey); Pump(session, BattleAdviceStatus.Ready);
            session.InvalidateForInput();
            session.Observe(combatSummonHover, Key(combatSummonHover)); Pump(session, BattleAdviceStatus.Ready);
            Require(calls == 1 && session.Current!.ReusedContinuation && session.Current.ReusedWinningContinuation &&
                session.Current.Plan.Steps.Count == steps.Length - 1,
                "Preview-combat summon ghost broke verified continuation reuse.");
            BattleAdviceSession.Verify(combatSummonHover, session.Current.Plan);
        }

        // 4c. Hover-preview ghost arriving MID-SEARCH must NOT cancel the in-flight search;
        // once the search finishes on the original root, the session rebases it onto the ghosted root.
        {
            BattleTurnState hoveredRoot = WithPreviewGhost(root, out _, advanceTestRng: true);
            string hoveredRootKey = Key(hoveredRoot);
            int calls = 0;
            bool sawCancel = false;
            using var entered = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            using var session = new BattleAdviceSession((state, token) =>
            {
                if (Interlocked.Increment(ref calls) != 1)
                    throw new InvalidOperationException("Unexpected second search when hover ghost arrived mid-search.");
                entered.Set();
                release.Wait(TimeSpan.FromSeconds(5));
                sawCancel = token.IsCancellationRequested;
                token.ThrowIfCancellationRequested();
                return plan;
            });
            session.Observe(root, originalKey);
            Require(entered.Wait(TimeSpan.FromSeconds(5)), "In-flight search did not start.");
            long genBeforeHover = session.Generation;
            PreparedBattleObservation preparedHover = session.PrepareObservationAsync(hoveredRoot).GetAwaiter().GetResult();
            Require(preparedHover.SameBattle, "Pure hover-preview ghost was not classified as SameBattle.");
            session.Observe(preparedHover);
            Require(session.Generation == genBeforeHover, "Pure hover-preview ghost bumped generation mid-search.");
            release.Set();
            Pump(session, BattleAdviceStatus.Ready);
            Require(!sawCancel && calls == 1 && session.Current != null && session.Current.RootKey == hoveredRootKey &&
                session.Current.ReusedContinuation && session.Current.Plan.Steps.Count == steps.Length,
                "In-flight search was cancelled or failed to rebase onto mid-search hover ghost.");
            BattleAdviceSession.Verify(hoveredRoot, session.Current.Plan);
        }

        // 5. Negative controls: gameplay/RNG/real-unit/live-preview divergences MUST NOT reuse.
        var badEnergy = Copy(hoveredStep1, energy: hoveredStep1.Energy + 1);
        BattleRngStream[] mutatedStreams = hoveredStep1.RngStreams.Select((stream, i) => i == 0
            ? new BattleRngStream(stream.Name, stream.Seed, new UnityRng(stream.State.S0 ^ 1, stream.State.S1, stream.State.S2, stream.State.S3))
            : stream).ToArray();
        var badRngStream = Copy(hoveredStep1, rng: mutatedStreams);
        var ctx = hoveredStep1.Spawn.Train.Context!;
        var badBattleRng = WithContext(hoveredStep1, ctx.WithBattleRng(new UnityRng(ctx.BattleRng.S0 ^ 1, ctx.BattleRng.S1, ctx.BattleRng.S2, ctx.BattleRng.S3)));
        var nonPreviewUnit = WithPreviewGhost(step1, out _, spawnedInPreview: false);
        var occupiedPreviewUnit = WithPreviewGhost(step1, out _, occupySlot: true);
        var referencedGhost = WithContext(hoveredStep1, ctx.WithLastSpawned(ghostId1));
        var statListenerGhost = WithPreviewGhost(step1, out _, retainedPreviewFlag: false, retainedDestroyedFlag: false, hasStatisticsListener: true);

        foreach (var (label, mutated) in new[]
        {
            ("Energy+1", badEnergy),
            ("RngStream^1", badRngStream),
            ("BattleRng^1", badBattleRng),
            ("NonPreviewUnit", nonPreviewUnit),
            ("OccupiedPreviewUnit", occupiedPreviewUnit),
            ("ReferencedGhost", referencedGhost),
            ("StatListenerGhost", statListenerGhost),
        })
        {
            int calls = 0;
            using var session = new BattleAdviceSession((_, _) =>
                Interlocked.Increment(ref calls) == 1 ? plan : throw new InvalidOperationException("Expected re-search for " + label));
            session.Observe(root, originalKey); Pump(session, BattleAdviceStatus.Ready);
            session.InvalidateForInput();
            session.Observe(mutated, Key(mutated)); Pump(session, BattleAdviceStatus.Unavailable);
            Require(calls == 2 && session.Current == null, "Negative control falsely reused preview continuation: " + label);
        }

        Console.WriteLine($"PREVIEW-CONTINUATION PASS steps={steps.Length}: hover ghost reuse, preview-combat summon ghosts, consecutive ghosts, hover-cancel, rapid unpolled hover plays, and 7 strict negative controls.");
    }

    internal static BattleTurnState WithPreviewGhost(BattleTurnState source, out int ghostId,
        bool advanceTestRng = false, bool spawnedInPreview = true, bool occupySlot = false,
        bool retainedPreviewFlag = true, bool retainedDestroyedFlag = true, bool hasStatisticsListener = false)
    {
        CombatContext context = source.Spawn.Train.Context!;
        BattleSpawnPoints points = context.SpawnPoints!;
        ghostId = source.Spawn.NextUnitId;
        int nextUnitId = ghostId + 1;
        SpawnPointReference? current = occupySlot ? new SpawnPointReference(0, CombatTeam.Player, 0) : null;
        var units = points.Units.Append(new UnitSpawnPointState(ghostId, current, null, outerBoss: false, spawnedInPreview: spawnedInPreview)).ToArray();
        var updatedPoints = new BattleSpawnPoints(points.Groups, units, (points.NextPreviewCopyId ?? 1) + 16);
        CombatContext updatedContext = context.WithSpawnPoints(updatedPoints).WithNextUnitId(nextUnitId);
        if (updatedContext.Enchantments is EnchantmentWorld world)
        {
            CombatUnit template = source.Spawn.Train.Rooms.SelectMany(r => r.Units).First();
            CombatUnit ghostUnit = new CombatUnit(ghostId, template.AssetKey, CombatTeam.Player, template.BaseAttack, template.Health,
                template.MaxHealth, template.CanAttack, false, false, Array.Empty<CombatStatus>(),
                size: template.Size, statusImmunities: template.StatusImmunities, subtypes: template.Subtypes,
                statusRegistry: template.StatusRegistry,
                deathState: new UnitDeathState(false, false, hasStatisticsListener, null, false, false, false, retainedDestroyedFlag));
            var retained = world.RetainedUnits.Append(new EnchantmentRetainedUnit(ghostUnit, -1, retainedPreviewFlag)).ToArray();
            UnityRng testRng = advanceTestRng ? world.TestRng.Range(0, 100).State : world.TestRng;
            updatedContext = updatedContext.WithEnchantments(new EnchantmentWorld(world.Rooms, world.Movement,
                world.EnemySlotsPerRoom, retained, world.EnchanterIds, world.AllowUpdates, world.Updating,
                world.Preview, testRng, world.AutomaticLifecycle, world.TemporaryPreviewUnitIds));
        }
        return WithContext(source, updatedContext, nextUnitId);
    }

    private static BattleTurnState WithContext(BattleTurnState source, CombatContext context, int? nextUnitId = null)
    {
        TrainCombatState train = CardSpellModel.WithContext(source.Spawn.Train, context);
        EnemySpawnState old = source.Spawn;
        var spawn = new EnemySpawnState(train, old.Waves, old.SelectedGroups, old.Phase, old.Looping, old.Rng,
            nextUnitId ?? old.NextUnitId, old.Treasures, old.TreasuresRemaining, old.TreasureEnabled, old.FirstTreasureTurn,
            old.FirstTreasureRoom, old.Turn, old.ExternalInteractions, old.CanonicalDecisionReferences,
            old.PendingDestroyedUnitIds, old.OuterBoss, old.QueuedOuterBoss, old.QueuedTrueFinalBoss, old.TrueFinalBoss);
        return new BattleTurnState(spawn, source.Energy, source.EnergyPerTurn, source.DrawPerTurn, source.ForgePoints,
            source.DragonsHoard, source.MoonPhase, source.RngStreams.ToArray(), source.OtherPiles, source.ExternalInteractions,
            source.PlayRules, source.BattlePreviewEnabled, source.UiRngIsolated, source.CanonicalDecisionReferences,
            source.CanonicalPhysicalReferences, source.SelectedRoom, source.MoonPhaseTrackingActive);
    }

    internal static BattleTurnState Copy(BattleTurnState state, int? energy = null, BattleRngStream[]? rng = null) =>
        new(state.Spawn, energy ?? state.Energy, state.EnergyPerTurn, state.DrawPerTurn, state.ForgePoints,
            state.DragonsHoard, state.MoonPhase, rng ?? state.RngStreams.ToArray(), state.OtherPiles, state.ExternalInteractions,
            state.PlayRules, state.BattlePreviewEnabled, state.UiRngIsolated, state.CanonicalDecisionReferences,
            state.CanonicalPhysicalReferences, state.SelectedRoom, state.MoonPhaseTrackingActive);

    private static string Key(BattleTurnState state) { using var keys = new BattleStateKeys(); return keys.Key(state); }
    private static void Pump(BattleAdviceSession session, BattleAdviceStatus expected)
    {
        Require(SpinWait.SpinUntil(() => { session.Poll(); return session.Status is BattleAdviceStatus.Ready or BattleAdviceStatus.Unavailable; }, 30000),
            "Preview continuation worker did not finish.");
        Require(session.Status == expected, "Unexpected preview continuation status: " + session.Status + "; " + session.Error);
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
