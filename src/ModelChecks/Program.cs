using System.Collections.Concurrent;
using MonsterTrain2Poju.Model;
using MonsterTrain2Poju.Fixtures;
if (args.Length == 2 && args[0] == "--juice-exhaust")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var opening = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    var draw = BattlePlannerChecks.Replay(opening, new[] { new BattleSearchStep(null, true),
        new BattleSearchStep(null, true) }, out var outcome);
    var card = draw.Spawn.Train.Context!.FindCard(7)!;
    if (outcome != RoomOutcome.Exchanged || card.Temporary.Upgrades is not [{ Stats.Cost: -1, RemoveOnDiscard: true }])
        throw new InvalidOperationException("Expected a randomized discount on Tome of Horrors.");
    var play = BattleActionModel.EnumerateSupportedPlays(draw).First(a => a.CardInstanceId == 7 && a.RoomIndex == 0);
    var result = BattleActionModel.PlayCard(draw, play);
    var train = result.State?.Spawn.Train ?? throw new InvalidOperationException(result.Reason);
    var units = train.Rooms[0].Units;
    if (!units.Any(u => u.AssetKey == "AttackerT2_Basic" && u.Status("unstable")?.Stacks == 100) ||
        !units.Any(u => u.AssetKey == "ClericT2_DiscipleofRuin" && u.Status("undying")?.Stacks == 2) ||
        !train.Context!.OtherPiles!.Single(p => p.Name == "Exhausted").Cards.Any(c => c.InstanceId == 7))
        throw new InvalidOperationException("Expected two independently targeted doubled effects and exhaustion.");
    var first = BattleTurnModel.EndTurn(opening).State!;
    var workspace = new BattleSearchWorkspace();
    var deployed = BattleTacticalPolicy.Choose(first, out _, 2, workspace)!.Result.State!;
    var spike = BattleActionModel.EnumerateActions(deployed, 16, false).SupportedCandidates;
    if (spike.Count(c => c.Result.State!.Spawn.Train.Rooms.SelectMany(r => r.Units)
            .Any(u => u.IsBoss == true && u.Status("undying")?.Stacks == 2)) != 2)
        throw new InvalidOperationException("Expected two legal random-target casts that revive a boss.");
    var baseline = BattleTacticalPolicy.Choose(deployed, out _, 2, workspace)!.Action;
    if (baseline.CardInstanceId != 9 || baseline.MixSelections.Count != 2 ||
        baseline.MixSelections.Any(m => m.ChoiceIndex != 0))
        throw new InvalidOperationException("Expected stable Mix instead of a wasted or harmful revive.");
    string Draft(int seed)
    {
        var choice = BattleTacticalPolicy.Choose(deployed, out _, 2, workspace, exploration: new Random(seed))!;
        if (choice.Action.CardInstanceId != 9 || !BattleActionModel.PlayCard(deployed, choice.Action).Supported)
            throw new InvalidOperationException("Expected a replayable alternative Mix.");
        return string.Join(",", choice.Action.MixSelections.Select(m => m.ChoiceIndex));
    }
    var drafts = Enumerable.Range(0, 10).Select(Draft).ToArray();
    if (drafts.Distinct().Count() < 2 || drafts[0] != Draft(0))
        throw new InvalidOperationException("Expected deterministic diversity across Mix exploration seeds.");
    Console.WriteLine("Juice, random draw cost, random spell targets, Mix exploration and exhaust passed.");
    return;
}
if (args.Length == 2 && args[0] == "--preview-enemy-reset")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var opening = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    var train = opening.Spawn.Train;
    var captured = train.Context!.Enchantments!.RetainedUnits.Single(u => u.Preview && u.Unit.Team == CombatTeam.Enemy);
    if (captured.Unit.DeathState?.PreviewPrimary != null || captured.Unit.Statuses.Count == 0)
        throw new InvalidOperationException("Expected a captured preview summon without its private primary.");
    for (int i = 0; i < 2; i++)
    {
        var result = BattlePreviewModel.Refresh(train, opening.PlayRules);
        train = result.State ?? throw new InvalidOperationException(result.UnsupportedReason);
        var reset = train.Context!.Enchantments!.RetainedUnits.Single(u => u.Unit.Id == captured.Unit.Id);
        if (reset.Preview || reset.RoomIndex != -1 || reset.Unit.AssetKey != captured.Unit.AssetKey ||
            reset.Unit.Statuses.Count != 0 || reset.Unit.Triggers.Any(t => t.HasTriggered) ||
            reset.Unit.Health != reset.Unit.MaxHealth || reset.Unit.MoonPhaseMask != 4)
            throw new InvalidOperationException("Preview enemy retained simulated effects after reset.");
    }
    Console.WriteLine("Captured enemy summon and consecutive preview resets passed.");
    return;
}
if (args.Length == 2 && args[0] == "--chaos-cost")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var opening = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    var relics = opening.Spawn.Train.Context!.Relics!;
    var acquired = relics.Single(r => r.DataId == RelicRandomDrawCostModel.DataId);
    var owner = relics.Single(r => r.DataId == RelicRandomDrawCostModel.ChaosCostId);
    if (RelicModel.Validate(relics) != null ||
        RelicModel.Validate(relics.Where(r => r != acquired).ToArray()) == null ||
        RelicModel.Validate(relics.Append(acquired).ToArray()) == null ||
        RelicModel.Validate(relics.Append(owner).ToArray()) == null)
        throw new InvalidOperationException("ChaosCost requires exactly one grant and one acquired draw-cost relic.");
    var draw = BattleTurnModel.EndTurn(opening);
    if (draw.State?.Spawn.Turn != 1 || BattleActionModel.EnumerateSupportedPlays(draw.State).Count == 0)
        throw new InvalidOperationException(draw.UnsupportedReason ?? "Expected playable cards after the opening draw.");
    Console.WriteLine("ChaosCost grant, randomized opening draw and invalid relic combinations passed.");
    return;
}
if (args.Length == 2 && args[0] == "--true-final-rank-ten-relics")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var opening = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    var first = BattleTurnModel.EndTurn(opening);
    if (first.State?.Spawn.TrueFinalBoss == null || first.State.Spawn.QueuedTrueFinalBoss != null)
        throw new InvalidOperationException(first.UnsupportedReason ?? "Expected true final boss birth.");
    var next = BattleTurnModel.EndTurn(first.State);
    if (next.State == null) throw new InvalidOperationException(next.UnsupportedReason);
    var checkedShell = false;
    var deployed = new HashSet<string>();
    foreach (var action in BattleActionModel.EnumerateSupportedPlays(opening))
    {
        var played = BattleActionModel.PlayCard(opening, action).State!;
        var ally = played.Spawn.Train.Rooms.SelectMany(room => room.Units).SingleOrDefault(unit => !unit.IsPyre);
        if (ally == null) continue;
        deployed.Add(ally.AssetKey);
        var born = BattleTurnModel.EndTurn(played);
        if (born.State?.Spawn.TrueFinalBoss == null)
            throw new InvalidOperationException(ally.AssetKey + " " + born.UnsupportedReason);
        if (ally.AssetKey != "ShatteredShell" || action.RoomIndex != 2) continue;
        var turn = born.State;
        var plays = BattleActionModel.EnumerateSupportedPlays(turn);
        foreach (var (id, attack, health) in new[] { (14, 70, 10), (15, 10, 70), (18, 82, 8), (22, 70, 30) })
        {
            var play = plays.Single(a => a.CardInstanceId == id && a.TargetUnitId == ally.Id);
            var result = BattleActionModel.PlayCard(turn, play).State!;
            var target = result.Spawn.Train.Rooms[2].Units.Single(u => u.Id == ally.Id);
            if (target.BaseAttack != attack || target.MaxHealth != health ||
                id == 14 && target.Status("regen") == null ||
                id == 22 && !target.EquipmentCards.Contains(id))
                throw new InvalidOperationException($"Unexpected linked combat stats after card {id}.");
            var exchange = BattleTurnModel.EndTurn(result);
            if (exchange.State == null) throw new InvalidOperationException(exchange.UnsupportedReason);
        }
        var secondTurn = BattleTurnModel.EndTurn(turn).State!;
        var summons = BattleActionModel.EnumerateSupportedPlays(secondTurn);
        foreach (int room in Enumerable.Range(0, 3))
        foreach (int cardId in new[] { 4, 12 })
        {
            var summon = summons.First(a => a.CardInstanceId == cardId && a.RoomIndex == room);
            var spawned = BattleActionModel.PlayCard(secondTurn, summon).State!;
            var train = spawned.Spawn.Train;
            var body = train.Rooms[room].Units.Single(u => u.SpawnerCardId == cardId && u.Team == CombatTeam.Player);
            if (cardId == 4)
            {
                if (body is not { AssetKey: "MonsterHollowGolem", MaxHealth: 85, BaseAttack: 27 } ||
                    TrueFinalBossCombatModel.SupportsAlly(body, train.Context, beforeSpawn: true))
                    throw new InvalidOperationException("Hollow must gain 60 health exactly once after relic setup.");
            }
            else if (body is not { AssetKey: "MonsterDoubleEdgedBearer", BaseAttack: 10, MaxHealth: 1,
                         EquipmentCards: [var equipment] } || body.Status("multistrike")?.Stacks != 1 ||
                     body.Status("unit_grafted_equipment")?.Stacks != 1 ||
                     train.Context!.FindCard(cardId)?.GraftedEquipmentCardId != equipment ||
                     train.Context.FindCard(equipment)?.EquippedUnitId != body.Id)
                throw new InvalidOperationException("Graft equipment must remain bound to the bearer.");
            var exchange = BattleTurnModel.EndTurn(spawned);
            if (exchange.State == null) throw new InvalidOperationException(exchange.UnsupportedReason);
        }
        checkedShell = true;
    }
    // The original draw order gives the hammer on turn one with these two units.
    BattleTurnState PlayOnBottom(BattleTurnState state, int card, int target = 0)
    {
        var move = BattleActionModel.EnumerateSupportedPlays(state).First(a =>
            a.CardInstanceId == card && a.RoomIndex == 0 && a.TargetUnitId == target &&
            (target != 0 || a.PlayerPosition == 0));
        return BattleActionModel.PlayCard(state, move).State!;
    }
    BattleTurnState Advance(BattleTurnState state)
    {
        var result = BattleTurnModel.EndTurn(state);
        return result.State ?? throw new InvalidOperationException(result.UnsupportedReason);
    }
    var formation = PlayOnBottom(PlayOnBottom(opening, 2), 6);
    var draw = Advance(formation);
    var shell = draw.Spawn.Train.Rooms[0].Units.Single(u => u.AssetKey == "ShatteredShell");
    var armed = PlayOnBottom(draw, 23, shell.Id);
    var preview = Advance(armed);
    var live = Advance(preview);
    var before = preview.Spawn.Train;
    var after = live.Spawn.Train;
    if (before.Rooms[0].Units.Single(u => u.Id == shell.Id).BaseAttack != 90 ||
        before.Context!.RoomCapacities![0].PlayerMaximum != 7 ||
        after.Rooms[0].Units.Single(u => u.Id == shell.Id).BaseAttack != 106 ||
        after.Context!.RoomCapacities![0].PlayerMaximum != 11 ||
        after.Rooms[0].Units.Single(u => u.AssetKey == "Boss_Level9_Entropy_Bot_V2").Health != 4132)
        throw new InvalidOperationException("Expected four slays and two linked hits without preview leakage.");
    if (!checkedShell) throw new InvalidOperationException("Missing top-floor Shattered Shell.");
    if (deployed.Count != 6) throw new InvalidOperationException("Expected six distinct opening units.");
    var route = fixture.RootElement.GetProperty("Actions").Deserialize<PlayCardAction?[]>()!
        .Select(a => new BattleSearchStep(a, a == null)).ToArray();
    var fifth = BattlePlannerChecks.Replay(opening, route, out var outcome);
    if (fifth.Spawn.Turn != 5 || outcome != RoomOutcome.Exchanged)
        throw new InvalidOperationException("Expected a live fifth turn for the hammer.");
    var targets = BattleActionModel.EnumerateSupportedPlays(fifth)
        .Where(a => a.CardInstanceId == 23 && a.RoomIndex == 2).Select(a => a.TargetUnitId).ToHashSet();
    var allies = fifth.Spawn.Train.Rooms[2].Units.Where(u => u.Team == CombatTeam.Player).ToArray();
    if (allies.Length != 4 || !targets.SetEquals(allies.Select(u => u.Id)))
        throw new InvalidOperationException("Hammer must support both fresh and replacement targets.");
    foreach (var host in allies.Where(u => u.EquipmentCards.Count == 1))
    {
        int previous = host.EquipmentCards.Single();
        var changed = BattleActionModel.PlayCard(fifth, new PlayCardAction(23, 2, targetUnitId: host.Id)).State!;
        var train = changed.Spawn.Train;
        var equipped = train.Rooms[2].Units.Single(u => u.Id == host.Id);
        if (equipped.EquipmentCards is not [23] || train.Context!.FindCard(previous)?.EquippedUnitId != 0 ||
            train.Context.FindCard(23)?.EquippedUnitId != host.Id ||
            !(previous switch
            {
                22 => equipped is { BaseAttack: 61, MaxHealth: 208, Health: 208 } &&
                    !equipped.Triggers.Any(t => t.Effects.Any(e => e.Type == "CardEffectAdjustMaxHealth")),
                31 => equipped.BaseAttack == 20 && equipped.Status("unit_grafted_equipment") == null &&
                    equipped.Status("multistrike") == null,
                _ => false
            })) throw new InvalidOperationException($"Invalid equipment replacement on {host.AssetKey}.");
        Advance(changed);
    }
    Console.WriteLine("True final boss birth, spells, summons, sweep and equipment replacement passed.");
    return;
}
if (args.Length == 2 && args[0] == "--undo-winning-turn")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var opening = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    var restored = fixture.RootElement.GetProperty("Undo").Deserialize<BattleTurnState>()!;
    var line = fixture.RootElement.GetProperty("Actions").Deserialize<PlayCardAction?[]>()!
        .Select(a => new BattleSearchStep(a, a == null)).ToArray();
    var start = BattlePlannerChecks.Replay(opening, line.Take(14).ToArray(), out _);
    var suffix = line.Skip(14).ToArray();
    var final = BattlePlannerChecks.Replay(start, suffix, out var outcome);
    var winning = new BattlePlanResult(final, outcome, suffix, BattlePlanner.Evaluate(final, outcome),
        suffix.Count(s => s.IsEndTurn), 1, 0, 0, TimeSpan.Zero, false, false, false, false, true,
        Array.Empty<UnsupportedActionAttempt>(), null, searchedToBattleEnd: true);
    using var session = new BattleAdviceSession((_, _) => winning);
    void ObserveUndo(BattleTurnState state, BattleAdvice? anchor = null)
    {
        session.Observe(session.PrepareObservationAsync(state).GetAwaiter().GetResult(), undo: anchor);
        if (!SpinWait.SpinUntil(() => { session.Poll(); return session.Status != BattleAdviceStatus.Planning; }, 30000)
            || session.Current == null) throw new InvalidOperationException(session.Error ?? "Undo replay timed out.");
    }
    ObserveUndo(start);
    var played = BattleActionModel.PlayCard(start, suffix[0].Action!).State!;
    session.InvalidateForInput();
    ObserveUndo(played);
    var anchor = session.WinningTurnStart ?? throw new InvalidOperationException("Lost winning turn.");
    if (anchor.Root != start || UndoAdviceReplay.TryRestore(anchor, played, session.Current!.RootKey, default) != null)
        throw new InvalidOperationException("Undo anchor advanced or accepted changed hand.");
    session.Invalidate();
    ObserveUndo(restored, anchor);
    var advice = session.Current!;
    if (session.SearchCount != 1 || !advice.ReusedWinningContinuation || advice.Plan.Steps.Count != 61 ||
        advice.Plan.State.Spawn.Train.Rooms.SelectMany(r => r.Units).Single(u => u.IsPyre).Health != 20)
        throw new InvalidOperationException("Failed to recover the renumbered victory.");
    BattleAdviceSession.Verify(restored, advice.Plan);
    using (var fallback = new BattleAdviceSession((_, _) => VerifiedAdviceContinuation.Remaining(winning, 1)))
    {
        fallback.Observe(fallback.PrepareObservationAsync(played).GetAwaiter().GetResult(), undo: anchor);
        if (!SpinWait.SpinUntil(() => { fallback.Poll(); return fallback.Status != BattleAdviceStatus.Planning; }, 30000)
            || fallback.SearchCount != 1 || fallback.Current is not { ReusedWinningContinuation: false })
            throw new InvalidOperationException("Changed hand must fall back to search.");
    }
    Console.WriteLine("UNDO PASS 61 verified steps, no additional search.");
    return;
}
if (args.Length == 2 && args[0] is "--sweep-formation" or "--mid-battle-sweep")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    // Read only the live snapshot. No original plan or undo cache is available to the search.
    bool midBattle = args[0] == "--mid-battle-sweep";
    var opening = fixture.RootElement.GetProperty(midBattle ? "Undo" : "Root").Deserialize<BattleTurnState>()!;
    using var formationKeys = new BattleStateKeys();
    string before = formationKeys.Key(opening);
    var shortBudget = new BattlePlannerOptions(12288, timeLimit: TimeSpan.FromSeconds(10),
        allowShorterHorizon: true, searchToBattleEnd: true);
    if (SweepFormationSearch.TryPlan(opening, shortBudget, 6, System.Diagnostics.Stopwatch.StartNew(),
        default, out int shortNodes) != null || shortNodes != 0)
        throw new InvalidOperationException("Short searches must keep their original budget.");
    var options = new BattlePlannerOptions(12288, 3, 8, timeLimit: TimeSpan.FromSeconds(120),
        allowShorterHorizon: true, searchToBattleEnd: true);
    var plan = SweepFormationSearch.TryPlan(opening, options, 6, System.Diagnostics.Stopwatch.StartNew(),
        default, out int spent) ?? throw new InvalidOperationException("Missing sweep formation win.");
    BattleAdviceSession.Verify(opening, plan);
    if (midBattle && (opening.Spawn.Turn != 2 ||
        plan.State.Spawn.Train.Rooms.SelectMany(r => r.Units).Single(u => u.IsPyre).Health < 20))
        throw new InvalidOperationException("Mid-battle search lost the verified survival bound.");
    if (plan.Outcome != RoomOutcome.BattleWon || plan.UsedShorterHorizon || spent > options.MaxNodes / 2 ||
        before != formationKeys.Key(opening))
        throw new InvalidOperationException("Invalid sweep formation search result or budget.");
    Console.WriteLine($"Sweep formation passed, {plan.Steps.Count} steps in {spent} nodes, {plan.Elapsed}.");
    return;
}
if (args.Length == 2 && args[0] == "--discount-juice-pseudoscience")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var opening = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    var context = opening.Spawn.Train.Context!;
    var spell = opening.PlayRules!.Cards.Single(card => card.AssetKey == "Pseudoscience");
    var statuses = spell.Effects.Single().Statuses;
    if (context.FindCard(27)?.DataId != spell.DataId ||
        !statuses.Select(s => (s.Id, s.Stacks)).SequenceEqual(new[] { ("lifesteal", 2), ("undying", 1), ("spikes", 6) }))
        throw new InvalidOperationException("Unexpected Pseudoscience definition.");
    foreach (var status in statuses)
    {
        var scaled = StatusScalingModel.Apply(context, 27, CombatTeam.Player, status.Id, status.Stacks);
        if (!scaled.Supported || scaled.Stacks != 2 * status.Stacks)
            throw new InvalidOperationException(scaled.UnsupportedReason ?? status.Id);
    }
    var result = BattleTurnModel.EndTurn(opening);
    if (result.State == null) throw new InvalidOperationException(result.UnsupportedReason);
    Console.WriteLine("Discounted Juice Pseudoscience passed.");
    return;
}
if (args.Length == 2 && args[0] == "--revenge-harvest-trial")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var opening = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    var first = BattleTurnModel.EndTurn(opening).State!;
    var second = BattleTurnModel.EndTurn(first).State!;
    var units = second.Spawn.Train.Rooms.SelectMany(room => room.Units);
    var savage = units.Single(unit => unit.AssetKey == "Boss_Level6_AngelDuo_Savage_Variant3_RevengeAttack");
    var entropic = units.Single(unit => unit.AssetKey == "Boss_Level6_AngelDuo_Entropic_Variant3_HarvestHealth");
    if (savage.Health != 1687 || entropic.Attack != 16 ||
        savage.Triggers.Single(t => t.Kind == "OnHit").Effects.Single().Value != 2 ||
        entropic.Triggers.Single(t => t.Kind == "OnAnyHeroDeathOnFloor").Effects.Single().Value != 70)
        throw new InvalidOperationException("Unexpected Angel Duo trial growth.");
    var current = opening;
    for (int i = 0; i < 80; i++)
    {
        var chosen = BattleTacticalPolicy.Choose(current, out var rejected);
        if (rejected.Any(attempt => attempt.Reason.Contains("Tower trigger targeting")))
            throw new InvalidOperationException("Missing remote targets during Angel Duo retaliation.");
        var next = chosen?.Result.State ?? BattleTurnModel.EndTurn(current).State;
        if (next == null || next.Spawn.Turn >= 10) break;
        current = next;
    }
    // Exercise one refinement partition even on hosts with fewer than six workers.
    using var trialKeys = new BattleStateKeys();
    var options = new BattlePlannerOptions(2048, 3, 8, timeLimit: TimeSpan.FromSeconds(60),
        allowShorterHorizon: true, searchToBattleEnd: true, stopAtBestPyreHealth: true);
    var plan = BattlePlanner.PlanCore(opening, trialKeys.Key, options, null, default, true,
        beamPartitionIndex: 3, beamPartitionStride: 6, skipPrimarySeed: true, explorationRoom: 2);
    BattleAdviceSession.Verify(opening, plan);
    // Replaying each mutation from deployment previously took 518 nodes.
    if (plan.Outcome != RoomOutcome.BattleWon || plan.UsedShorterHorizon || plan.ExpandedNodes > 450 ||
        plan.State.Spawn.Train.Rooms.SelectMany(room => room.Units).Single(u => u.IsPyre).Health != 35)
        throw new InvalidOperationException("Expected a verified no-loss Angel Duo victory.");
    Console.WriteLine($"Revenge and Harvest trial passed, verified {plan.Steps.Count} steps.");
    return;
}
if (args.Length == 2 && args[0] == "--opening-corruption-horde")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var opening = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    if (RelicModel.Validate(opening.Spawn.Train.Context!) is string error)
        throw new InvalidOperationException(error);
    var first = BattleTurnModel.EndTurn(opening).State!;
    var counts = first.Spawn.Train.Rooms.Select(room =>
        room.Units.Count(unit => unit.AssetKey == "HordeT2_DeathAddsCorruption"));
    // The normal wave also brings three of the same unit to the bottom floor.
    if (!counts.SequenceEqual(new[] { 3, 5, 4, 0 }))
        throw new InvalidOperationException("Unexpected corruption horde distribution.");
    Console.WriteLine("Corruption horde opening passed.");
    return;
}
if (args.Length == 2 && args[0] == "--forced-turn-search")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ForcedTurnSearchChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--lower-ember-moon")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var start = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    using var stateKeys = new BattleStateKeys();
    var initialKey = stateKeys.Key(start);
    var state = start;
    for (int turn = 1; turn <= 5; turn++)
    {
        var next = BattleTurnModel.EndTurn(state);
        state = next.State ?? throw new InvalidOperationException(next.UnsupportedReason);
        if (state.Spawn.Turn != turn || state.Energy != 2 ||
            state.MoonPhase != (turn % 2 == 1 ? "Full" : "New") ||
            state.Spawn.Train.Context!.RoomCapacities!.Count(r => !r.IsPyre && r.PlayerMaximum == 7) != 3)
            throw new InvalidOperationException($"Unexpected moon, energy or capacity on turn {turn}.");
    }
    if (stateKeys.Key(start) != initialKey) throw new InvalidOperationException("Changed deployment root.");
    Console.WriteLine("LOWER-EMBER-MOON PASS turns=5 energy=2 capacity=7");
    return;
}
if (args.Length == 2 && args[0] == "--arkion-pyre-moon-trial")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var start = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    using var stateKeys = new BattleStateKeys();
    var initialKey = stateKeys.Key(start);
    var first = BattleTurnModel.EndTurn(start);
    var born = first.State ?? throw new InvalidOperationException(first.UnsupportedReason);
    var arkion = born.Spawn.Train.Rooms.SelectMany(r => r.Units)
        .Single(u => OuterBossDefinitions.IsArkionPyre(u.AssetKey));
    if (start.MoonPhase != "New" || born.MoonPhase != "Full" ||
        arkion is not { Attack: 9, Health: 825, MoonPhaseMask: 6 } || arkion.Status("multistrike")?.Stacks != 1)
        throw new InvalidOperationException("Wrong Arkion birth phase, Covenant stats or attack trial.");
    var result = BattlePlanner.Plan(start, stateKeys.Key, new BattlePlannerOptions(128, 3, 8,
        timeLimit: TimeSpan.FromSeconds(60), useTacticalSeed: true, searchToBattleEnd: true,
        allowShorterHorizon: true, stopAtBestPyreHealth: true));
    if (result.Outcome != RoomOutcome.BattleWon || result.UsedShorterHorizon)
        throw new InvalidOperationException("Expected a complete Arkion trial win.");
    BattleAdviceSession.Verify(start, result);
    if (stateKeys.Key(start) != initialKey) throw new InvalidOperationException("Changed deployment root.");
    Console.WriteLine($"ARKION-PYRE-MOON PASS steps={result.Steps.Count}");
    return;
}
if (args.Length == 2 && args[0] == "--titanskin-moon")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var start = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    using var stateKeys = new BattleStateKeys();
    var initialKey = stateKeys.Key(start);
    var first = BattleTurnModel.EndTurn(start);
    var second = BattleTurnModel.EndTurn(first.State ?? throw new InvalidOperationException(first.UnsupportedReason));
    var enemies = (second.State ?? throw new InvalidOperationException(second.UnsupportedReason))
        .Spawn.Train.Rooms.SelectMany(r => r.Units).Where(u => u.Team == CombatTeam.Enemy).ToArray();
    if (enemies.Count(u => u.Status("titanskin")?.Stacks == 1) != 3 ||
        enemies.Single(u => u.AssetKey == "TreasureBagLvl1Gold").Status("titanskin") != null)
        throw new InvalidOperationException("Moon refresh changed trial status or treasure exclusion.");
    var result = BattlePlanner.Plan(start, stateKeys.Key, new BattlePlannerOptions(128, 3, 8,
        timeLimit: TimeSpan.FromSeconds(30), useTacticalSeed: true, searchToBattleEnd: true,
        allowShorterHorizon: true, stopAtBestPyreHealth: true));
    if (result.Outcome != RoomOutcome.BattleWon || result.UsedShorterHorizon ||
        result.State.Spawn.Train.Rooms.SelectMany(r => r.Units).Single(u => u.IsPyre).Health != 35)
        throw new InvalidOperationException("Expected a zero-loss win with Titanskin and floor transition damage.");
    BattleAdviceSession.Verify(start, result);
    if (stateKeys.Key(start) != initialKey) throw new InvalidOperationException("Changed deployment root.");
    Console.WriteLine($"TITANSKIN-MOON PASS steps={result.Steps.Count} pyre=35");
    return;
}
if (args.Length == 2 && args[0] == "--savagery-birth")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SavageryBirthChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--partial-turn-refresh")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PartialTurnChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--upgraded-ability-preview")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AbilityCacheContinuationChecks.Upgraded(fixture.RootElement);
    return;
}
if (args.Length >= 2 && args[0] == "--discover-battle-wins")
{
    foreach (string path in args.Skip(1))
    {
        using var fixture = ModelJson.ReadFixture(path);
        // Deliberately load only the initial observation, never recorded actions or successors.
        var discoveryRoot = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
        using var keys = new BattleStateKeys();
        string initial = keys.Key(discoveryRoot);
        var options = new BattlePlannerOptions(12288, 3, 8, timeLimit: TimeSpan.FromSeconds(30),
            allowShorterHorizon: true, searchToBattleEnd: true, stopAtBestPyreHealth: true);
        var plan = ParallelBattlePlanner.Plan(discoveryRoot, options, maxWorkers: 6);
        var replay = BattlePlannerChecks.Replay(discoveryRoot, plan.Steps, out var outcome);
        int hp = replay.Spawn.Train.Rooms.SelectMany(r => r.Units).FirstOrDefault(u => u.IsPyre)?.Health ?? 0;
        Console.WriteLine($"DISCOVERY {Path.GetFileName(path)} {outcome} pyre={hp} steps={plan.Steps.Count} nodes={plan.ExpandedNodes}");
        if (outcome != RoomOutcome.BattleWon || plan.Outcome != outcome || plan.UsedShorterHorizon ||
            plan.ExpandedNodes > options.MaxNodes || keys.Key(replay) != keys.Key(plan.State) || keys.Key(discoveryRoot) != initial)
            throw new InvalidOperationException($"Failed to discover and replay a complete victory from {path}.");
    }
    return;
}
if (args.Length == 2 && args[0] is "--corrupter-trial-rank-ten-only" or "--fragile-trial-rank-ten-only")
{
    bool fragile = args[0] == "--fragile-trial-rank-ten-only";
    using var fixture = ModelJson.ReadFixture(args[1]);
    var deployment = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
    var actor = deployment.Spawn.QueuedOuterBoss!.Actor;
    var ids = actor.BirthStats!.CovenantIds;
    bool Accepted(EnemyBirthStatAdjustment? stats) => TrueFinalBossCovenantModel.CalibratedOuterBossOwners(
        deployment.Spawn.Train.Context, actor.Unit.AssetKey, stats);
    if (!Accepted(actor.BirthStats) || Accepted(null) ||
        Accepted(new EnemyBirthStatAdjustment(0, 3500, ids.Reverse().ToArray())) ||
        Accepted(new EnemyBirthStatAdjustment(0, 3501, ids)) ||
        Accepted(new EnemyBirthStatAdjustment(1, 3500, ids)))
        throw new InvalidOperationException("Expected original rank-ten birth stats and ordered sources.");
    if (TrueFinalBossCovenantModel.CalibratedOuterBossOwners(deployment.Spawn.Train.Context,
        fragile ? "Boss_Level8_Corrupter_TitanTrial" : "Boss_Level8_Fragile_TitanTrial", actor.BirthStats))
        throw new InvalidOperationException("Trial substitution accepted the wrong boss.");
    var result = BattleTurnModel.EndTurn(deployment);
    if (!result.Supported) throw new InvalidOperationException(result.UnsupportedReason);
    var boss = result.State!.Spawn.Train.Rooms.SelectMany(r => r.Units)
        .Single(u => u.AssetKey == (fragile ? "Boss_Level8_Fragile_TitanTrial" : "Boss_Level8_Corrupter_TitanTrial"));
    if (boss.MaxHealth != (fragile ? 6500 : 6300)) throw new InvalidOperationException($"Unexpected boss health {boss.MaxHealth}");
    if (fixture.RootElement.TryGetProperty("Victory", out _))
        CorrupterTacticalChecks.Run(fixture.RootElement, deployment);
    Console.WriteLine(fragile ? "FRAGILE-TRIAL-RANK-TEN PASS" : "CORRUPTER-TRIAL-RANK-TEN PASS");
    return;
}
if (args.Length is 2 or 3 && args[0] == "--improve-winning-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    WinningTurnChecks.Run(fixture.RootElement, args.ElementAtOrDefault(2));
    return;
}
if (args.Length == 2 && args[0] == "--original-endless-loop2-advisor-first-end-turn-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalEndlessFirstWaveChecks.Loop2AdvisorFirstEndTurn(archive.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-endless-loop2-advisor-handoff-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalEndlessFirstWaveChecks.Loop2AdvisorHandoff(archive.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-silver-natural-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalSilverPostBattleChecks.Natural(archive.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-endless-loop2-advisor-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalEndlessFirstWaveChecks.Loop2Advisor(archive.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--original-endless-loop2-horde-death-only")
{
    using var opening = ModelJson.ReadFixture(args[1]);
    using var death = ModelJson.ReadFixture(args[2]);
    OriginalEndlessFirstWaveChecks.Loop2HordeDeath(opening.RootElement, death.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--original-silver-postbattle-only")
{
    using var health = ModelJson.ReadFixture(args[1]);
    using var attack = ModelJson.ReadFixture(args[2]);
    OriginalSilverPostBattleChecks.Pair(health.RootElement, attack.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--original-battle-setup-only")
{
    using var stock = ModelJson.ReadFixture(args[1]);
    using var modified = ModelJson.ReadFixture(args[2]);
    OriginalBattleSetupChecks.Pair(stock.RootElement, modified.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-savagery-combat-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalDominionDeckUpgradeChecks.SavageryCombat(archive.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-savagery-deck-upgrade-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalDominionDeckUpgradeChecks.Savagery(archive.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-dominion-copy-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalDominionDeckUpgradeChecks.Native(archive.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-endless-factors-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalEndlessFirstWaveChecks.Factors(archive.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--original-endless-first-wave-only")
{
    using var transition = ModelJson.ReadFixture(args[1]);
    using var natural = ModelJson.ReadFixture(args[2]);
    using var controlled = ModelJson.ReadFixture(args[3]);
    OriginalEndlessFirstWaveChecks.Native(transition.RootElement, natural.RootElement, controlled.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--original-endless-forecast-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    using var boss = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    OriginalEndlessFirstWaveChecks.Forecast(archive.RootElement, boss?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-endless-waves-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalEndlessFirstWaveChecks.Waves(archive.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-endless-ring2-second-wave-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalEndlessFirstWaveChecks.Ring2SecondWave(archive.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--original-endless-ring2-late-boss-only" &&
    (args.Length == 2 || args[2] is "--full-world" or "--paid-full-world"))
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalEndlessFirstWaveChecks.Ring2LateBoss(archive.RootElement, fullWorld: args.Length == 3,
        requirePaid: args.Length == 3 && args[2] == "--paid-full-world");
    return;
}
if (args.Length == 2 && args[0] == "--original-endless-arkion-terminal-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    OriginalEndlessFirstWaveChecks.ArkionTerminal(archive.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--endless-enemy-birth-scope-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    EndlessEnemyBirthScopeChecks.Run(archive.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-zariel-devotion-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalZarielDevotionChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-embedded-room-model-only")
{
    RoomCapacityChecks.Run();
    RelicRoomAttachmentReplicationChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-embedded-room-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalEmbeddedRoomChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-zariel-pain-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalZarielPainChecks.Native(document.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--original-fecundity-oncast-only" &&
    (args.Length == 2 || args[2] == "--observe-only"))
{
    using var observation = ModelJson.ReadFixture(args[1]);
    OriginalFullCostReductionChecks.NativeCast(observation.RootElement, observeOnly: args.Length == 3);
    return;
}
if (args.Length == 2 && args[0] is "--original-discounted-flicker-only" or "--original-discounted-inferno-only")
{
    using var observation = ModelJson.ReadFixture(args[1]);
    OriginalDiscountedSpellCopyChecks.Native(observation.RootElement, inferno: args[0] == "--original-discounted-inferno-only");
    return;
}
if (args.Length == 2 && args[0] == "--original-armored-unit-recall-only")
{
    using var observation = ModelJson.ReadFixture(args[1]);
    OriginalArmoredUnitRecallChecks.Native(observation.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--original-full-cost-reduction-only")
{
    using var observation = ModelJson.ReadFixture(args[1]);
    using var randomHand = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    OriginalFullCostReductionChecks.Native(observation.RootElement, randomHand?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-lifemother-infested-horde-branch")
{
    using var component = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedChecks.HordeBranch(component.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-lifemother-infested-chamber-branch")
{
    using var component = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedChecks.ChamberBranch(component.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-lifemother-infested-later-combat")
{
    using var component = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedChecks.FirstCombat(component.RootElement, later: true);
    return;
}
if (args.Length == 3 && args[0] == "--export-native-lifemother-infested-later-combat")
{
    LifemotherInfestedChecks.ExportFirstCombat(args[1], args[2], later: true);
    return;
}
if (args.Length == 2 && args[0] == "--native-lifemother-infested-first-combat")
{
    using var component = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedChecks.FirstCombat(component.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--export-native-lifemother-infested-first-combat")
{
    LifemotherInfestedChecks.ExportFirstCombat(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--native-lifemother-infested-first-turn")
{
    using var component = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedChecks.FirstTurnComponent(component.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--export-native-lifemother-infested-first-turn")
{
    LifemotherInfestedChecks.ExportFirstTurn(args[1], args[2], args[3]);
    return;
}

if (args.Length == 3 && args[0] == "--export-native-infested-draws")
{
    LifemotherInfestedChecks.ExportDraws(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--native-infested-draws")
{
    using var capture = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedChecks.Draws(capture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-infested-spawns")
{
    using var capture = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedChecks.Spawns(capture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--export-native-infested-spawns")
{
    LifemotherInfestedChecks.ExportSpawns(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--native-lifemother-infested-first-turn")
{
    LifemotherInfestedChecks.FirstTurn(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--native-lifemother-infested-opening-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedChecks.Opening(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--export-native-hivemind")
{
    HivemindChecks.Export(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--export-native-hivemind-first-turn")
{
    HivemindChecks.ExportTurnComponent(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--export-native-hivemind-second-turn")
{
    HivemindChecks.ExportTurnComponent(args[1], args[2], index: 1);
    return;
}
if (args.Length == 3 && args[0] == "--export-native-hivemind-third-turn")
{
    HivemindChecks.ExportTurnComponent(args[1], args[2], index: 2);
    return;
}
if (args.Length == 2 && args[0] is "--native-hivemind-first-turn-component" or "--native-hivemind-second-turn-component" or "--native-hivemind-third-turn-component")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HivemindChecks.TurnComponent(fixture.RootElement, args[0] switch
    {
        "--native-hivemind-second-turn-component" => 1,
        "--native-hivemind-third-turn-component" => 2,
        _ => 0
    });
    return;
}
if (args.Length == 2 && args[0] == "--native-hivemind-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HivemindChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-hivemind-first-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HivemindChecks.Turn(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-sprout-t1-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HivemindChecks.NativeSproutT1(fixture.RootElement);
    return;
}
if (args.Length >= 2 && args[0] == "--native-sprout-death-only")
{
    foreach (string archive in args.Skip(1))
    {
        using var fixture = ModelJson.ReadFixture(archive);
        HivemindChecks.NativeSproutDeath(fixture.RootElement);
    }
    return;
}
if (args.Length == 2 && args[0] == "--native-hivemind-second-draw-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HivemindChecks.DrawRefresh(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-hivemind-terminal-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HivemindChecks.Turn(fixture.RootElement, index: 3);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--native-hivemind-callbacks-only")
{
    if (args.Length == 3 && args[2] != "--preview-feed")
        throw new ArgumentException("Expected --preview-feed or no mode.");
    using var fixture = ModelJson.ReadFixture(args[1]);
    HivemindChecks.Callbacks(fixture.RootElement, requirePreviewFeed: args.Length == 3);
    return;
}
if (args.Length == 3 && args[0] == "--export-indulgent-gorge-component")
{
    IndulgentGorgeChecks.Export(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--native-indulgent-gorge-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    IndulgentGorgeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--lifemother-debuffs-mixed-only")
{
    LifemotherDebuffsChecks.MixedPreview(args[1], args[2], args[3]);
    return;
}
if (args.Length == 2 && args[0] == "--lifemother-debuffs-only")
{
    LifemotherDebuffsChecks.Native(args[1]);
    return;
}
if (args.Length == 3 && args[0] == "--export-lifemother-infested-component")
{
    LifemotherInfestedChecks.Export(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--native-lifemother-infested-terminal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedTerminalChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-lifemother-infested-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    LifemotherInfestedChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--export-indulgent-capacity-component")
{
    IndulgentCapacityChecks.Export(args[1], args[2]);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--native-indulgent-trample-casting-only")
{
    using var birth = ModelJson.ReadFixture(args[1]);
    using var phases = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    IndulgentCastingChecks.Native(birth.RootElement, phases?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-indulgent-capacity-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    IndulgentCapacityChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--export-lifemother-reanimate-component")
{
    LifemotherReanimateChecks.Export(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--native-lifemother-reanimate-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    LifemotherReanimateChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--railforged-kill-bump-only")
{
    RailforgedKillBumpChecks.Native(args[1]);
    return;
}
if (args.Length == 3 && args[0] == "--extract-railforged-kill-bump")
{
    RailforgedKillBumpChecks.Extract(args[1], args[2]);
    return;
}
if (args.Length == 4 && args[0] == "--export-native-indulgent-titanskin")
{
    IndulgentTitanskinChecks.Export(args[1], args[2], args[3]);
    return;
}
if (args.Length == 2 && args[0] == "--native-indulgent-titanskin-only")
{
    using var component = ModelJson.ReadFixture(args[1]);
    IndulgentTitanskinChecks.Native(component.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-hand-and-ember-ephemeral-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HandAndEmberChecks.Ephemeral(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--native-hand-and-ember-only")
{
    using var combined = ModelJson.ReadFixture(args[1]);
    using var stock = ModelJson.ReadFixture(args[2]);
    HandAndEmberChecks.Pair(combined.RootElement, stock.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-spell-damage-move-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SpellDamageMoveChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-big-monsters-creation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BigMonstersCreationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-placement-mutators-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PlacementMutatorChecks.Native(fixture.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--native-unruly-post-combat-only")
{
    if (args.Length == 3 && args[2] != "--observe-only")
        throw new ArgumentException("Expected --observe-only or no mode.");
    using var fixture = ModelJson.ReadFixture(args[1]);
    UnrulyPostCombatChecks.Native(fixture.RootElement, replay: args.Length == 2);
    return;
}
if (args.Length == 2 && args[0] == "--native-disabled-room-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    DisabledRoomPreviewChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-entropy-draw-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EntropyDrawChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-pact-draw-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PactDrawChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-fhyra-gold-on-pyre-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    FhyraGoldChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--native-pyre-ability-cooldown-only")
{
    using var withOwner = ModelJson.ReadFixture(args[1]);
    using var withoutOwner = ModelJson.ReadFixture(args[2]);
    PyreAbilityCooldownChecks.Native(withOwner.RootElement, withoutOwner.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--native-pyre-ability-cooldown-reuse-only")
{
    using var withOwner = ModelJson.ReadFixture(args[1]);
    using var withoutOwner = ModelJson.ReadFixture(args[2]);
    PyreAbilityCooldownChecks.NativeReuse(withOwner.RootElement, withoutOwner.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-random-spell-targets-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RandomSpellTargetsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-random-just-cause-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RandomSpellTargetsChecks.JustCause(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-persistent-monster-hp-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PersistentMonsterHpChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--native-persistent-monster-hp-campaign-only")
{
    using var battle = ModelJson.ReadFixture(args[1]);
    using var checkpoint = ModelJson.ReadFixture(args[2]);
    using var reload = ModelJson.ReadFixture(args[3]);
    PersistentMonsterHpChecks.Campaign(battle.RootElement, checkpoint.RootElement, reload.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-savior-champion-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSaviorChampionChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-lazarus-devour-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalLazarusDevourChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-glutton-onfeed-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalGluttonOnFeedChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-blighted-totem-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBlightedTotemChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] is "--native-advisor-restart-only" or "--native-advisor-undo-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    NativeAdvisorRestartChecks.Native(fixture.RootElement, undo: args[0] == "--native-advisor-undo-only");
    return;
}
if (args.Length == 2 && args[0] == "--native-advisor-end-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    NativeAdvisorEndTurnChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-advisor-rejected-deployment-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    NativeAdvisorRejectedDeploymentChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-little-fade-endless-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalLittleFadeEndlessChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-little-fade-buff-friendly-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalLittleFadeEndlessChecks.NativeBuffFriendly(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-little-fade-permanent-spikes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalLittleFadeEndlessChecks.NativePermanentSpikes(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-lose-money-on-hit-only")
{
    LoseMoneyOnHitChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--native-lose-money-on-hit-battle-only")
{
    LoseMoneyOnHitChecks.Battle(args[1]);
    return;
}
if (args.Length == 4 && args[0] == "--export-more-treasure-units-component")
{
    MoreTreasureUnitsChecks.Export(args[1], args[2], args[3]);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--native-more-treasure-units-only")
{
    MoreTreasureUnitsChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--native-skull-collectors-only" &&
    (args.Length == 2 || args[2] == "--observe-only"))
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SkullCollectorsChecks.Native(fixture.RootElement, observeOnly: args.Length == 3);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--native-front-reanimation-only" &&
    (args.Length == 2 || args[2] is "--observe-only" or "--whole-turns"))
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFrontReanimationChecks.Native(fixture.RootElement,
        observeOnly: args.Length == 3 && args[2] == "--observe-only", wholeTurns: args.Length == 3 && args[2] == "--whole-turns");
    return;
}
if (args.Length == 2 && args[0] == "--native-second-floor-enemy-opening-only")
{
    SecondFloorEnemyOpeningChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--native-all-unit-subtypes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalAllSubtypesChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-all-unit-subtypes-battle-only")
{
    OriginalAllSubtypesChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--native-surgical-strike-subtypes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SurgicalStrikeSubtypeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-prevent-monster-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PreventMonsterDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--advisor-choice-presentation-only")
{
    AdvisorChoicePresentationChecks.Native(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--advisor-mix-modal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AdvisorChoicePresentationChecks.MixModal(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--advisor-unit-mix-modal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AdvisorChoicePresentationChecks.UnitMixModal(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--advisor-summon-modal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AdvisorChoicePresentationChecks.SummonModal(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--advisor-duplicate-choice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AdvisorChoicePresentationChecks.DuplicateHand(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--pile-spawn-upgrade-batch-only")
{
    PileSpawnUpgradeMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--pile-spawn-upgrade-battle-only")
{
    PileSpawnUpgradeMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--pyre-capacity-carryover-only")
{
    OpeningCapacityChecks.Carryover(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--after-draw-spawn-only")
{
    AfterDrawSpawnChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--holdover-grant-only")
{
    HoldoverGrantChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--thik-deck-change-only")
{
    ThikDeckChangeChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--elle-only")
{
    ElleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--goldie-only")
{
    GoldieChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--beeziebub-only")
{
    BeeziebubChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--opening-pyre-damage-only")
{
    OpeningPyreDamageChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--turn-end-bump-only")
{
    TurnEndBumpChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--showtime-only")
{
    ShowtimeChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--gold-magic-power-only")
{
    GoldMagicPowerChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--opening-capacity-only")
{
    OpeningCapacityChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--before-draw-pair-only")
{
    BeforeDrawOrderChecks.Battle(args[1], componentOnly: true);
    return;
}
if (args.Length == 2 && args[0] == "--before-draw-order-only")
{
    BeforeDrawOrderChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--relentless-draw-batch-only")
{
    RelentlessDrawMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--relentless-draw-battle-only")
{
    RelentlessDrawMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--occupied-floor-draw-batch-only")
{
    OccupiedFloorDrawMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--occupied-floor-draw-battle-only")
{
    OccupiedFloorDrawMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--turn-energy-batch-only")
{
    TurnEnergyMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--turn-energy-battle-only")
{
    TurnEnergyMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--spawn-status-scaling-batch-only")
{
    SpawnStatusScalingMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--spawn-status-scaling-battle-only")
{
    SpawnStatusScalingMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--pyre-damage-taken-batch-only")
{
    PyreDamageTakenMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--pyre-damage-taken-battle-only")
{
    PyreDamageTakenMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--juice-upgrade-batch-only")
{
    JuiceUpgradeMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--juice-upgrade-battle-only")
{
    JuiceUpgradeMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--late-attack-batch-only")
{
    LateAttackMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-late-attack-only")
{
    LateAttackMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--percentage-stats-batch-only")
{
    PercentageStatsMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-percentage-stats-only")
{
    PercentageStatsMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--juice-mechanism-batch-only")
{
    JuiceMechanismChecks.Batch(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-juice-upgrades-only")
{
    JuiceMechanismChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-mollis-cycle-only")
{
    JuiceMechanismChecks.MollisCycleOfLife(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-mollis-shelter-only")
{
    JuiceMechanismChecks.MollisShelter(args[1]);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--solver-stage-case-only")
{
    SolverStageChecks.Native(args[1], expectedCase: args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length == 3 && args[0] == "--native-branch-module-only")
{
    NativeBranchObservationChecks.CheckModuleIdentity(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--native-equipment-selection-only")
{
    NativeBranchObservationChecks.CheckEquipmentSelection(args[1], Guid.ParseExact(args[2], "D"));
    return;
}
if (args.Length == 3 && args[0] == "--native-branch-replay-only")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    var branch = archive.RootElement;
    var rows = NativeBranchObservationChecks.Replay(branch, branch.GetProperty("Request").GetProperty("Reason").GetString()!,
        expectedGameModule: Guid.ParseExact(args[2], "D"));
    Console.WriteLine($"NATIVE-BRANCH-REPLAY PASS module={args[2]} inputs={rows.Length}");
    return;
}
if (args.Length == 2 && args[0] == "--native-red-crown-equipment")
{
    using var archive = ModelJson.ReadFixture(args[1]);
    RedCrownEquipmentChecks.Native(archive.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--room-health-mechanism-batch-only")
{
    RoomHealthMechanismChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length == 2 && args[0] is "--original-summon-choice-only" or "--summon-choice-selection-search-only" or "--summon-choice-repeated-search-only")
{
    OriginalSummonChoiceChecks.Native(args[1], searchOnly: args[0] == "--summon-choice-selection-search-only",
        repeatedSearchOnly: args[0] == "--summon-choice-repeated-search-only");
    return;
}
if (args.Length == 3 && args[0] == "--summon-choice-offers-only")
{
    SummonChoiceChecks.Native(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--punished-champion-definitions-only")
{
    PunishedChampionDefinitionChecks.Native(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--original-punished-skills-only")
{
    OriginalPunishedSkillsChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-spite-equipment-only")
{
    OriginalSpiteEquipmentChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-punished-spike-only")
{
    OriginalPunishedSpikeChecks.Native(args[1]);
    return;
}
if (args.Length == 4 && args[0] == "--pyre-spikes-only")
{
    PyreSpikesChecks.Native(args.Skip(1).ToArray());
    return;
}
if (args.Length == 2 && args[0] == "--original-punished-spells-only")
{
    OriginalPunishedSpellsChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-missing-health-status-only")
{
    OriginalMissingHealthStatusChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-punished-units-only")
{
    OriginalPunishedUnitsChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--room-health-card-hover-only")
{
    RoomHealthCardHoverChecks.Native(args[1]);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--original-room-health-attack-only" &&
    (args.Length == 2 || args[2] is "--lifecycle-only" or "--search-only" or "--deep-search"))
{
    if (args.Length == 3 && args[2] == "--search-only") OriginalRoomHealthAttackChecks.SearchOnly(args[1]);
    else OriginalRoomHealthAttackChecks.Native(args[1], withSearch: args.Length == 2 || args[2] == "--deep-search",
        deepSearch: args.Length == 3 && args[2] == "--deep-search");
    return;
}
if (args.Length is 2 or 3 && args[0] == "--original-halo-only")
{
    OriginalHaloChecks.Native(args[1]);
    if (args.Length == 3) OriginalHaloChecks.Catalog(args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--original-penitent-only")
{
    OriginalPenitentChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-cloister-only")
{
    OriginalCloisterChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-spare-only")
{
    OriginalSpareChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-exaltation-only")
{
    OriginalExaltationChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-upgrade-enchantment-only")
{
    OriginalUpgradeEnchantmentChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-friendly-damage-status-only")
{
    OriginalFriendlyDamageStatusChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-missing-health-upgrade-only")
{
    OriginalMissingHealthUpgradeChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-devote-treasure-only")
{
    OriginalDevoteTreasureChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-devotion-upgrade-only")
{
    OriginalDevotionUpgradeChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-drag-them-down-only")
{
    OriginalDragThemDownChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-wicked-fervor-only")
{
    OriginalWickedFervorChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--health-percent-only")
{
    HealthPercentChecks.Component(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-arbitrary-verdict-only")
{
    HealthPercentChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--queued-attack-statistics-only")
{
    QueuedAttackStatisticsChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--oncast-groups-hover-only")
{
    OnCastGroupsChecks.Hover(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--oncast-groups-battle-only")
{
    OnCastGroupsChecks.Battle(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--healing-damage-card-preview-only")
{
    HealingDamageCardPreviewChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--damage-composition-boundaries-preview-only")
{
    DamageCompositionCardPreviewChecks.Native(args[1], boundaries: true);
    return;
}
if (args.Length == 2 && args[0] == "--damage-composition-card-preview-only")
{
    DamageCompositionCardPreviewChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--random-damage-card-preview-only")
{
    RandomDamageCardPreviewChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--composite-damage-card-preview-only")
{
    DirectDamageCardPreviewChecks.Native(args[1], composite: true);
    return;
}
if (args.Length == 2 && args[0] == "--direct-damage-card-preview-only")
{
    DirectDamageCardPreviewChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--maximum-health-lethal-preview-only")
{
    MaximumHealthLethalPreviewChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--true-final-boss-maximum-card-preview-only")
{
    TrueFinalBossMaximumCardPreviewChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--true-final-boss-maximum-preview-only")
{
    TrueFinalBossMaximumPreviewChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--lethal-maximum-battle-only")
{
    LethalMaximumBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--horde-maximum-battle-only")
{
    ZealHordeBattleChecks.Native(args[1], maximumHealth: true);
    return;
}
if (args.Length == 2 && args[0] == "--horde-maximum-only")
{
    HordeMaximumChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--zeal-horde-battle-only")
{
    ZealHordeBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--zeal-horde-only")
{
    ZealHordeChecks.Native(args[1]);
    return;
}
if (args.Length == 3 && args[0] == "--relentless-battle-pair-only")
{
    RelentlessBattleChecks.NativePair(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--relentless-battle-only")
{
    RelentlessBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--relentless-search-only")
{
    RelentlessSearchChecks.NativeComponent(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--relentless-only")
{
    RelentlessChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--floor-damage-battle-only")
{
    FloorDamageBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--devote-battle-only")
{
    DevoteBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--chained-remote-queue-only")
{
    ChainedRemoteQueueChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--chained-battle-only")
{
    ChainedBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--chained-status-only")
{
    ChainedStatusChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--celebrate-health-battle-only")
{
    CelebrateHealthBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--devotion-late-spawn-battle-only")
{
    DevotionLateSpawnBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--damaged-floor-energy-battle-only")
{
    DamagedFloorEnergyBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--tenacious-battle-only")
{
    TenaciousBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--devotion-spawn-battle-only")
{
    DevotionSpawnBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--devotion-damage-battle-only")
{
    DevotionDamageBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--devotion-only")
{
    DevotionChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--zeal-status-only")
{
    ZealStatusChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--damage-threshold-draw-battle-only")
{
    DamageThresholdDrawBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--game231-friendly-trigger-damage-only")
{
    Game231FriendlyTriggerDamageChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--damage-reaction-battle-only")
{
    DamageReactionBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-deathwish-attack-only")
{
    OriginalDeathwishAttackChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--half-health-trigger-installation-only")
{
    HalfHealthTriggerInstallationChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--half-health-battle-only")
{
    HalfHealthBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--damage-reaction-final-death-only")
{
    DamageReactionChecks.NativeFinalDeath(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--native-revival-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (!fixture.RootElement.TryGetProperty("Revivals", out var revivals) || revivals.GetArrayLength() == 0)
        throw new InvalidOperationException("Focused revival check requires native revival records.");
    RevivalChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--damage-reaction-revival-only")
{
    DamageReactionChecks.NativeRevival(args[1]);
    return;
}
if (args.Length == 1 && args[0] == "--attack-trigger-pure")
{
    AttackTriggerChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--damage-reactions-only")
{
    DamageReactionChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--half-health-upgrade-effects-only")
{
    HalfHealthUpgradeEffectChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--half-health-upgrade-only")
{
    HalfHealthUpgradeChecks.Native(args[1]);
    return;
}
if (args.Length == 1 && args[0] == "--unit-health-pure")
{
    UnitHealthChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--half-health-maximum-only")
{
    HalfHealthMaximumChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--half-health-lifecycle-only")
{
    HalfHealthLifecycleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--half-health-deathwish-only")
{
    HalfHealthDeathwishChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--monster-damage-statistics-only")
{
    MonsterDamageStatisticsChecks.Native(args[1]);
    return;
}
if (args.Length is >= 2 and <= 5 && args[0] == "--hellfurnace-rax-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length >= 4 ? ModelJson.ReadFixture(args[3]) : null;
    using var original2 = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    if (repaired == null) HellfurnaceRaxExitChecks.Native(fixture.RootElement);
    else HellfurnaceRaxExitChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement, original2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 5 && args[0] == "--hellfurnace-rax-entry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length >= 4 ? ModelJson.ReadFixture(args[3]) : null;
    using var original2 = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    if (repaired == null) HellfurnaceRaxEntryChecks.Native(fixture.RootElement);
    else HellfurnaceRaxEntryChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement, original2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 5 && args[0] == "--hellfurnace-light-entry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length >= 4 ? ModelJson.ReadFixture(args[3]) : null;
    using var original2 = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    if (repaired == null) HellfurnaceLightEntryChecks.Native(fixture.RootElement);
    else HellfurnaceLightEntryChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement, original2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 5 && args[0] == "--hellfurnace-heavy-entry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length >= 4 ? ModelJson.ReadFixture(args[3]) : null;
    using var original2 = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    if (repaired == null) HellfurnaceHeavyEntryChecks.Native(fixture.RootElement);
    else HellfurnaceHeavyEntryChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement, original2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 5 && args[0] == "--hellfurnace-pyre-entry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length >= 4 ? ModelJson.ReadFixture(args[3]) : null;
    using var original2 = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    if (repaired == null) HellfurnacePyreEntryChecks.Native(fixture.RootElement);
    else HellfurnacePyreEntryChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement, original2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 5 && args[0] == "--hellfurnace-dark-sweep-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length >= 4 ? ModelJson.ReadFixture(args[3]) : null;
    using var original2 = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    if (repaired == null) HellfurnaceDarkSweepExitChecks.Native(fixture.RootElement);
    else HellfurnaceDarkSweepExitChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement, original2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 5 && args[0] == "--hellfurnace-light-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length >= 4 ? ModelJson.ReadFixture(args[3]) : null;
    using var original2 = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    if (repaired == null) HellfurnaceLightExitChecks.Native(fixture.RootElement);
    else HellfurnaceLightExitChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement, original2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 5 && args[0] == "--hellfurnace-heavy-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length >= 4 ? ModelJson.ReadFixture(args[3]) : null;
    using var original2 = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    if (repaired == null) HellfurnaceHeavyExitChecks.Native(fixture.RootElement);
    else HellfurnaceHeavyExitChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement, original2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--mushy-rax-entry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) MushyRaxEntryChecks.Native(fixture.RootElement);
    else MushyRaxEntryChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is 3 or 5 && args[0] == "--random27-ring7-refined-defeat-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RandomCampaignChecks.RefinedDefeatPair(source.RootElement, replay.RootElement,
        args.Length == 5 ? int.Parse(args[3]) : 55, args.Length == 5 ? int.Parse(args[4]) : 780);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--mushy-dark-entry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) MushyDarkEntryChecks.Native(fixture.RootElement);
    else MushyDarkEntryChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--mushy-heavy-t3-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) MushyHeavyT3ExitChecks.Native(fixture.RootElement);
    else MushyHeavyT3ExitChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--occupied-preview-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) OccupiedPreviewBirthChecks.Native(fixture.RootElement);
    else OccupiedPreviewBirthChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--mushy-rax-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) MushyRaxMovementChecks.Native(fixture.RootElement);
    else MushyRaxMovementChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--mushy-feeder-health-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) MushyFeederHealthChecks.Native(fixture.RootElement);
    else MushyFeederHealthChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--mushy-heavy-health-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) MushyHeavyHealthChecks.Native(fixture.RootElement);
    else MushyHeavyHealthChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--mushy-pyre-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) MushyPyreMovementChecks.Native(fixture.RootElement);
    else MushyPyreMovementChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--green-recruit-souls-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) GreenRecruitSoulsPreviewChecks.Native(fixture.RootElement);
    else GreenRecruitSoulsPreviewChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--mushy-moon-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) MushyMoonMovementChecks.Native(fixture.RootElement);
    else MushyMoonMovementChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--green-recruit-blade-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var repaired2 = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    if (repaired == null) GreenRecruitBladePreviewChecks.Native(fixture.RootElement);
    else GreenRecruitBladePreviewChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2?.RootElement);
    return;
}
if (args.Length == 5 && args[0] == "--unreferenced-preview-birth-only")
{
    using var first = ModelJson.ReadFixture(args[1]);
    using var second = ModelJson.ReadFixture(args[2]);
    using var repaired = ModelJson.ReadFixture(args[3]);
    using var repaired2 = ModelJson.ReadFixture(args[4]);
    UnreferencedPreviewBirthChecks.Native(first.RootElement, second.RootElement, repaired.RootElement, repaired2.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--twin-sycophant-seven-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TwinSycophantPreviewChecks.Native(fixture.RootElement, replay?.RootElement, sevenWrites: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--twin-sycophant-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TwinSycophantPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--steward-whelp-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ArmorChampionPreviewChecks.Native(fixture.RootElement, replay?.RootElement, stewardWhelp: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--armor-champion-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ArmorChampionPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--club-wounded-companions-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ClubStewardPreviewChecks.Native(fixture.RootElement, replay?.RootElement, woundedCompanions: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--club-upgraded-steward-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ClubStewardPreviewChecks.Native(fixture.RootElement, replay?.RootElement, upgradedChampion: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--club-steward-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ClubStewardPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--club-nine-horde-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ClubNineHordeChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lava-fan-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LavaFanPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lava-six-writes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LavaSixWritesChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--six-horde-retired-puffball-five-writes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SixHordeRetiredPuffballFiveWritesChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lava-steward-live-horde-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LavaStewardPreviewChecks.Native(fixture.RootElement, replay?.RootElement, liveLava: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lava-steward-horde-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LavaStewardPreviewChecks.Native(fixture.RootElement, replay?.RootElement, realHorde: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lava-steward-five-writes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LavaStewardPreviewChecks.Native(fixture.RootElement, replay?.RootElement, fiveWrites: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lava-steward-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LavaStewardPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--triple-horde-eight-writes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TripleHordeRetiredCompanionsChecks.Native(fixture.RootElement, replay?.RootElement, eightWrites: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--triple-horde-retired-companions-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TripleHordeRetiredCompanionsChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--single-horde-sycophant-attack24-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SingleHordeSycophantChecks.Native(fixture.RootElement, replay?.RootElement, attack24: true);
    return;
}
if (args.Length is 4 or 6 or 8 && args[0] == "--triple-horde-retired-combat-only")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var phases = ModelJson.ReadFixture(args[3]);
    using var independent = args.Length >= 6 ? ModelJson.ReadFixture(args[4]) : null;
    using var second = args.Length >= 6 ? ModelJson.ReadFixture(args[5]) : null;
    using var independentPhase = args.Length == 8 ? ModelJson.ReadFixture(args[6]) : null;
    using var secondPhase = args.Length == 8 ? ModelJson.ReadFixture(args[7]) : null;
    TripleHordeRetiredCombatChecks.Native(original.RootElement, replay.RootElement, phases.RootElement, independent?.RootElement, second?.RootElement, independentPhase?.RootElement, secondPhase?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--horde-phase-diagnostic")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    DualTraceHordeChecks.DiagnosePhase(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--horde-identity-diagnostic")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    DualTraceHordeChecks.Diagnose(fixture.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--horde-identity-map-only")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var first = ModelJson.ReadFixture(args[2]);
    using var second = ModelJson.ReadFixture(args[3]);
    DualTraceHordeChecks.Correspondence(original.RootElement, first.RootElement, second.RootElement);
    return;
}
if (args.Length is 3 or 4 && args[0] == "--dual-trace-horde-only")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var timeline = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    DualTraceHordeChecks.Native(original.RootElement, timeline.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-heavy-inferno-new-moon-entry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveHeavyInfernoNewMoonEntryChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 6 && args[0] == "--triple-horde-phase-boundary-only")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var experiment = ModelJson.ReadFixture(args[2]);
    using var phases = ModelJson.ReadFixture(args[3]);
    using var timeline = ModelJson.ReadFixture(args[4]);
    using var replayTimeline = ModelJson.ReadFixture(args[5]);
    TripleHordePhaseBoundaryChecks.Native(original.RootElement, experiment.RootElement, phases.RootElement, timeline.RootElement, replayTimeline.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-missing-horde-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubMissingHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--four-horde-goldy-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FourHordeGoldyPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--four-horde-retired-companions-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FourHordeRetiredCompanionsChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-whelp-death-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubWhelpDeathChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--triple-horde-lava-target-death-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TripleHordeTargetDeathChecks.Native(fixture.RootElement, replay?.RootElement, lava: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--bone-dog-preview-leak-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    BoneDogPreviewLeakChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-injured-recruit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubInjuredCompanionChecks.Native(fixture.RootElement, replay?.RootElement, greenRecruit: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--four-horde-two-writes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FourHordeTwoWritesChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-injured-companion-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubInjuredCompanionChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--six-horde-short-owner-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SixHordeShortOwnerChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--four-horde-combat-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FourHordeCombatBirthChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--four-horde-retired-enchanter-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FourHordeEightWritesChecks.Native(fixture.RootElement, replay?.RootElement, retiredEnchanter: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--four-horde-eight-writes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FourHordeEightWritesChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-fourth-write-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubFourthWriteChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-outer-boss-moon-birth-only")
{
    InactiveOuterBossMoonBirthChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--dusk-mantle-recruit-boss-preview-only")
{
    UnderlegionThirdTroopPreviewChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length == 3 && args[0] == "--parallel-lower-opening-only")
{
    using var previous = ModelJson.ReadFixture(args[1]);
    using var route = ModelJson.ReadFixture(args[2]);
    ParallelOpeningPortfolioChecks.Lower(previous.RootElement, route.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--underlegion-third-troop-preview-only")
{
    UnderlegionThirdTroopPreviewChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--generated-moon-first-transition-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    GeneratedMoonTrackingChecks.FirstTransition(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inferno-placement-policy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InfernoPlacementPolicyChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-moon-attachment-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    GeneratedMoonTrackingChecks.InactiveRoomAttachment(fixture.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--generated-moon-tracking-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    GeneratedMoonTrackingChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-moon-refresh-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveMoonRefreshChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-moon-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveMoonMovementChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-inferno-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveInfernoMovementChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-inferno-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveInfernoExitChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-mushy-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveMushyMovementChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-mushy-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveMushyTurnChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-inferno-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveInfernoTurnChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-mushy-two-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveMushyTwoTurnChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-hellfurnace-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveHellfurnaceMovementChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-room-batch-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveRoomBatchChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-trigger-rooms-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveRoomBatchChecks.TriggerRooms(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-original-room-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveOriginalRoomTurnChecks.Native(fixture.RootElement);
    return;
}
if (args.Length is 2 or 5 && args[0] == "--inactive-new-moon-horde-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) InactiveNewMoonHordeChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        InactiveNewMoonHordeChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length is 2 or 5 && args[0] == "--inactive-full-moon-basher-fresh-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) InactiveFullMoonFreshBasherChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        InactiveFullMoonFreshBasherChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length is 2 or 5 && args[0] == "--unit-purge-relic-observation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) UnitPurgeRelicChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        UnitPurgeRelicChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length is 2 or 5 && args[0] == "--inactive-full-moon-basher-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) InactiveFullMoonBasherBumpChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        InactiveFullMoonBasherBumpChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length is 2 or 5 && args[0] == "--inactive-new-moon-boss-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) InactiveNewMoonBossBumpChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        InactiveNewMoonBossBumpChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length is 2 or 5 && args[0] == "--inactive-new-moon-zealot-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) InactiveNewMoonZealotBumpChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        InactiveNewMoonZealotBumpChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length is 2 or 5 && args[0] == "--inactive-new-moon-bump-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) InactiveNewMoonBumpChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        InactiveNewMoonBumpChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length is 2 or 5 && args[0] == "--copy-imp-text-cache-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) CopyImpTextCacheChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        CopyImpTextCacheChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length is 2 or 5 && args[0] == "--inactive-bump-moon-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) InactiveBumpMoonChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        InactiveBumpMoonChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length is 2 or 5 && args[0] == "--hellfurnace-dark-sweep-entry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) HellfurnaceDarkSweepEntryChecks.Native(fixture.RootElement);
    else
    {
        using var repaired = ModelJson.ReadFixture(args[2]);
        using var repaired2 = ModelJson.ReadFixture(args[3]);
        using var original2 = ModelJson.ReadFixture(args[4]);
        HellfurnaceDarkSweepEntryChecks.Pair(fixture.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
    }
    return;
}
if (args.Length == 2 && args[0] == "--native-action-chain-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleActionChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-room-train-only")
{
    RoomCombatChecks.NativeObservedRooms(args[1]);
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrainCombatChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inferno-pre-combat-positions-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InfernoPreCombatPositionsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--terminal-pyre-capture-only")
{
    TerminalPyreCaptureChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--underlegion-third-troop-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    UnderlegionThirdTroopUpgradeChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--green-recruit-boss-preview-only")
{
    GreenRecruitBossPreviewChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inferno-removal-queue-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InfernoRemovalQueueChecks.Native(fixture.RootElement, args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--champion-meat-shield-boss-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ChampionMeatShieldBossPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--champion-meat-shield-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ChampionMeatShieldPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--room-pre-combat-world-root-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomPreCombatWorldChecks.NativeRoot(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--multistrike-equipment-target-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    MultistrikeEquipmentTargetChecks.Native(source.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--multistrike-equipment-alternative-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    MultistrikeEquipmentTargetChecks.Alternative(source.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--relentless-companion-bump-counterexample-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    RelentlessCompanionBumpChecks.Counterexample(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--relentless-companion-bump-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RelentlessCompanionBumpChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--preview-death-spawn-shift-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    PreviewDeathSpawnShiftChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--ephemeral-equipment-counterexample-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    EphemeralEquipmentRoutingChecks.Counterexample(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--ephemeral-equipment-routing-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    EphemeralEquipmentRoutingChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--green-recruit-room-preview-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    GreenRecruitRoomPreviewChecks.Native(source.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--green-recruit-endturn-counterexample-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    GreenRecruitPreviewIdentityChecks.EndTurnCounterexample(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--green-recruit-endturn-identity-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    GreenRecruitPreviewIdentityChecks.EndTurnNative(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--green-recruit-preview-counterexample-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    GreenRecruitPreviewIdentityChecks.Counterexample(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--green-recruit-preview-identity-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    GreenRecruitPreviewIdentityChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--endless-upgrade-target-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    EndlessUpgradeTargetChecks.Native(source.RootElement);
    return;
}
if (args.Length is 3 or 5 && args[0] == "--harvest-angel-moon-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 5 ? ModelJson.ReadFixture(args[3]) : null;
    using var replayBirth = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    HarvestAngelMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay?.RootElement, replayBirth?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--rank-three-room-slay-execution-only")
{
    RankThreeRoomSlayExecutionChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--rank-three-room-slay-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RankThreeRoomSlayChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 or 4 && args[0] == "--echo-remnant-pact-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var endTurn = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    EchoRemnantPactChecks.Native(source.RootElement, endTurn?.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--ascend-destruction-boundary-only")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var settled = ModelJson.ReadFixture(args[2]);
    AscendDestructionBoundaryChecks.Native(original.RootElement, settled.RootElement);
    return;
}
if (args.Length is 2 or 3 or 4 && args[0] == "--echo-waxen-relics-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var endTurn = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    EchoWaxenRelicsChecks.Native(source.RootElement, endTurn?.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--moon-silence-shift-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    MoonSilenceShiftChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--lazarus-juice-multi-conduit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var cast = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    LazarusJuiceMultiConduitChecks.Native(source.RootElement, cast?.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--eaten-unstable-counterexample-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    EatenUnstableChecks.Counterexample(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--eaten-unstable-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    EatenUnstableChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--fixed-attack-equipment-target-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    FixedAttackEquipmentTargetChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lazarus-juice-conduit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LazarusJuiceConduitChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--summon-capacity-rejection-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SummonCapacityRejectionChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--unit-ability-mix-choices-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    UnitAbilityMixChoicesChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--echo-juice-lower-preview-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    EchoJuiceLowerPreviewChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 or 4 && args[0] == "--echo-just-cause-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var endTurn = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    EchoJustCauseChecks.Native(source.RootElement, endTurn?.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 or 4 && args[0] == "--lazarus-juice-spike-only")
{
    using var refusal = ModelJson.ReadFixture(args[1]);
    using var cast = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    LazarusJuiceSpikeChecks.Native(refusal.RootElement, cast?.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 or 4 && args[0] == "--echo-juice-spike-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var endTurn = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    EchoJuiceSpikeChecks.Native(source.RootElement, endTurn?.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--unplaced-moremass-moon-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    UnplacedMoreMassMoonChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--moremass-moon-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    MoreMassMoonBirthChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 or 4 && args[0] == "--echo-waxen-spike-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var endTurn = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    EchoWaxenSpikeChecks.Native(source.RootElement, endTurn?.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--terminal-ui-statistics-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var retention = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    CombatVictoryStatisticsChecks.TerminalUiNative(fixture.RootElement, retention?.RootElement);
    return;
}
if (args.Length is 2 or 3 or 4 && args[0] == "--combat-victory-statistics-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var retention = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    CombatVictoryStatisticsChecks.Native(fixture.RootElement, replay?.RootElement, retention?.RootElement);
    RoomCombatChecks.NativeRoomOnly(args[1]);
    if (retention != null) RoomCombatChecks.NativeRoomOnly(args[3]);
    return;
}
if (args.Length == 3 && args[0] == "--uninjured-pending-boss-only")
{
    using var early = ModelJson.ReadFixture(args[1]);
    using var late = ModelJson.ReadFixture(args[2]);
    UninjuredPendingBossChecks.Run(early.RootElement, late.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inherent-juice-curse-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InherentJuiceCurseChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--inherent-juice-spike-only")
{
    using var refusal = ModelJson.ReadFixture(args[1]);
    using var source = ModelJson.ReadFixture(args[2]);
    using var replay = ModelJson.ReadFixture(args[3]);
    InherentJuiceSpikeChecks.Native(refusal.RootElement, source.RootElement, replay.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--unbox-moon-relic-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    UnboxMoonRelicChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--room-upgrade-provenance-only")
{
    using var counterexample = ModelJson.ReadFixture(args[1]);
    using var repaired = ModelJson.ReadFixture(args[2]);
    RoomUpgradeProvenanceChecks.Native(counterexample.RootElement, repaired.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--double-juice-curse-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    DoubleJuiceCurseChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 3 or 5 && args[0] == "--fragile-moon-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 5 ? ModelJson.ReadFixture(args[3]) : null;
    using var replayBirth = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    FragileMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay?.RootElement, replayBirth?.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--double-juice-spike-only")
{
    using var refusal = ModelJson.ReadFixture(args[1]);
    using var source = ModelJson.ReadFixture(args[2]);
    using var replay = ModelJson.ReadFixture(args[3]);
    DoubleJuiceSpikeChecks.Native(refusal.RootElement, source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--triple-juice-curse-cast-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    TripleJuiceCurseCastChecks.Native(source.RootElement, replay.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--triple-juice-curse-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TripleJuiceCurseChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--triple-juice-search-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    TripleJuiceSearchChecks.Native(source.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--triple-juice-spike-only")
{
    using var refused = ModelJson.ReadFixture(args[1]);
    using var source = ModelJson.ReadFixture(args[2]);
    using var replay = ModelJson.ReadFixture(args[3]);
    TripleJuiceSpikeChecks.Native(refused.RootElement, source.RootElement, replay.RootElement);
    return;
}
if (args.Length is 2 or 4 && args[0] == "--stasis-shatter-only")
{
    using var battle = ModelJson.ReadFixture(args[1]);
    using var source = args.Length == 4 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    StasisShatterChecks.Native(battle.RootElement, source?.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 4 && args[0] == "--untouchable-front-relic-only")
{
    using var battle = ModelJson.ReadFixture(args[1]);
    using var source = args.Length == 4 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    UntouchableFrontRelicChecks.Native(battle.RootElement, source?.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 4 && args[0] == "--untouchable-room-attachment-only")
{
    using var battle = ModelJson.ReadFixture(args[1]);
    using var source = args.Length == 4 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    UntouchableRoomAttachmentChecks.Native(battle.RootElement, source?.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 3 or 4 && args[0] == "--ability-cache-continuation-only")
{
    using var mismatch = ModelJson.ReadFixture(args[1]);
    using var display = ModelJson.ReadFixture(args[2]);
    using var native = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    AbilityCacheContinuationChecks.Native(mismatch.RootElement, display.RootElement, native?.RootElement);
    return;
}
if (args.Length is 2 or 4 && args[0] == "--moon-silence-reset-only")
{
    using var battle = ModelJson.ReadFixture(args[1]);
    using var source = args.Length == 4 ? ModelJson.ReadFixture(args[2]) : null;
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    MoonSilenceResetChecks.Native(battle.RootElement, source?.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--automatic-focus-preview-only")
{
    using var mismatch = ModelJson.ReadFixture(args[1]);
    using var prefix = ModelJson.ReadFixture(args[2]);
    AutomaticFocusPreviewChecks.Native(mismatch.RootElement, prefix.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--automatic-view-continuation-only")
{
    using var mismatch = ModelJson.ReadFixture(args[1]);
    using var battle = ModelJson.ReadFixture(args[2]);
    AutomaticViewContinuationChecks.Native(mismatch.RootElement, battle.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--prepared-selection-publication-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    PreparedSelectionPublicationChecks.Native(source.RootElement);
    return;
}
if (args.Length == 5 && args[0] is "--retired-haste-preview-only" or "--retired-haste-combat-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var repaired = ModelJson.ReadFixture(args[3]);
    using var repairedReplay = ModelJson.ReadFixture(args[4]);
    RetiredHastePreviewChecks.Native(source.RootElement, replay.RootElement, repaired.RootElement, repairedReplay.RootElement,
        combat: args[0] == "--retired-haste-combat-only");
    return;
}
if (args.Length == 2 && args[0] == "--pyremaniac2-upgrade-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    PyremaniacUpgradeChecks.NativeSecond(source.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--pyremaniac-upgrade-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    PyremaniacUpgradeChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--sentient-draw-upgrade-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) SentientDrawUpgradeChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); SentientDrawUpgradeChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length == 3 && args[0] == "--shardtail-imp-cost-only")
{
    using var deployment = ModelJson.ReadFixture(args[1]);
    using var observation = ModelJson.ReadFixture(args[2]);
    ShardtailImpCostChecks.Native(deployment.RootElement, observation.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--unsupported-card-ranking-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    UnsupportedCardRankingChecks.Run(source.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--effect-test-rng-counterexample-only")
{
    HandHighlightRngChecks.EffectCounterexample(args[1], args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--hand-highlight-rng-counterexample-only")
{
    HandHighlightRngChecks.Counterexample(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--hand-highlight-rng-native-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    HandHighlightRngChecks.Native(source.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--hand-highlight-rng-pair-only")
{
    if (string.Equals(Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Hand highlight calibration requires two distinct native archives.");
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    HandHighlightRngChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--unit-ability-duality-counterexample-only")
{
    UnitAbilityDualityChecks.Counterexample(args[1]);
    return;
}
if (args.Length == 3 && args[0] == "--unit-ability-duality-pair-only")
{
    if (string.Equals(Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Unit ability calibration requires two distinct native archives.");
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    UnitAbilityDualityChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--terminal-companion-roster-only")
{
    TerminalCompanionRosterChecks.Native(args[1]);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--relic-damage-tower-roster-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        RelicDamageTowerRosterChecks.Native(source.RootElement, replay.RootElement);
    }
    else RelicDamageTowerRosterChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--last-attack-statistic-refresh-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        LastAttackStatisticRefreshChecks.Native(source.RootElement, replay.RootElement);
    }
    else LastAttackStatisticRefreshChecks.Native(source.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--juice-tome-pair-only")
{
    using var refused = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var source = ModelJson.ReadFixture(args[3]);
    JuiceTomeChecks.Pair(refused.RootElement, source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--room-status-policy-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    RoomStatusPolicyChecks.Native(source.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--juice-magic-pair-only")
{
    using var refused = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var source = ModelJson.ReadFixture(args[3]);
    JuiceMagicChecks.Pair(refused.RootElement, source.RootElement, replay.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--corrupt-diadem-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        CorruptDiademChecks.Native(source.RootElement, replay.RootElement);
    }
    else CorruptDiademChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--boxed-copy-trait-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        BoxedCopyTraitChecks.Native(source.RootElement, replay.RootElement);
    }
    else BoxedCopyTraitChecks.Native(source.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--slay-enchantment-order-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) SlayEnchantmentOrderChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); SlayEnchantmentOrderChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length == 2 && args[0] == "--sentry-only")
{
    SentryChecks.Run();
    using var source = ModelJson.ReadFixture(args[1]);
    SentryChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--retained-sentry-target-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) RetainedSentryTargetChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); RetainedSentryTargetChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length == 2 && args[0] == "--card-corruption-attack-queries-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    CardCorruptionAttackUpgradeChecks.NaturalQueries(source.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-lady-ephemeral-attack-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    OriginalLadyEphemeralAttackChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--triple-juice-starstruck-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) TripleJuiceStarstruckChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); TripleJuiceStarstruckChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length == 3 && args[0] == "--unit-copy-birth-catalog-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    UnitCopyBirthCatalogChecks.Native(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--green-recruit-preview-retirement-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    GreenRecruitPreviewRetirementChecks.Native(source.RootElement, args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--reanimate-terminal-point-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    ReanimateTerminalPointChecks.Native(source.RootElement, args[1]);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--moon-advance-consume-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) MoonAdvanceConsumeChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); MoonAdvanceConsumeChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--mirrored-existing-horde-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) MirroredExistingHordeChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); MirroredExistingHordeChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--starstruck-retired-target-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) StarstruckRetiredTargetChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); StarstruckRetiredTargetChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--discard-equipment-turn-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) DiscardEquipmentTurnChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); DiscardEquipmentTurnChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--champion-aura-preview-retirement-only")
{
    ChampionAuraPreviewRetirementChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] is "--troop-birth-world-only" or "--athane-summon-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    if (args[0] == "--troop-birth-world-only") TroopAuraBirthWorldChecks.Native(source.RootElement, replay?.RootElement);
    else AthaneSummonChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--troop-birth-world-request")
{
    TroopAuraBirthWorldChecks.ExportRequest(args[1], args[2]);
    return;
}
if (args.Length == 4 && args[0] == "--athane-summon-request")
{
    AthaneSummonChecks.ExportRequest(args[1], args[2], args[3]);
    return;
}
if (args.Length == 3 && args[0] == "--pyregel-powerstone-juice-cast-request")
{
    PyregelJuiceChecks.ExportCastRequest(args[1], args[2], 18, 11, PyregelPowerstoneJuiceChecks.CastReason);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--pyregel-powerstone-juice-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length >= 3 ? ModelJson.ReadFixture(args[2]) : null;
    using var cast = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    PyregelPowerstoneJuiceChecks.Native(source.RootElement, replay?.RootElement, cast?.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--pyregel-juice-cast-request")
{
    PyregelJuiceChecks.ExportCastRequest(args[1], args[2]);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--pyregel-juice-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) PyregelJuiceChecks.Native(source.RootElement);
    else {
        using var replay = ModelJson.ReadFixture(args[2]);
        if (args.Length == 3) PyregelJuiceChecks.Native(source.RootElement, replay.RootElement);
        else { using var cast = ModelJson.ReadFixture(args[3]); PyregelJuiceChecks.Native(source.RootElement, replay.RootElement, cast.RootElement); }
    }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--champion-enemy-death-preview-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) ChampionEnemyDeathPreviewChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); ChampionEnemyDeathPreviewChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--treasure-despawn-movement-only")
{
    TreasureDespawnMovementChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--titan-skin-hit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) TitanSkinHitChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); TitanSkinHitChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--mirrored-meddler-moon-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) MirroredMeddlerMoonChecks.Native(source.RootElement);
    else {
        using var replay = ModelJson.ReadFixture(args[2]);
        if (args.Length == 3) MirroredMeddlerMoonChecks.Native(source.RootElement, replay.RootElement);
        else { using var raw = ModelJson.ReadFixture(args[3]); MirroredMeddlerMoonChecks.Native(source.RootElement, replay.RootElement, raw.RootElement); }
    }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--mirrored-troop-aura-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) MirroredTroopAuraBirthChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); MirroredTroopAuraBirthChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--mirrored-horde-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) MirroredHordeBirthChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); MirroredHordeBirthChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--cael-moon-null-relic-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) CaelMoonNullRelicChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); CaelMoonNullRelicChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--starstruck-conduit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) StarstruckConduitChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); StarstruckConduitChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--starstruck-reduce-cost-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) StarstruckReduceCostChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); StarstruckReduceCostChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--starstruck-reduce-cost-cast-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) StarstruckReduceCostChecks.Cast(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); StarstruckReduceCostChecks.Cast(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--triple-juice-starstruck-cast-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) TripleJuiceStarstruckChecks.Cast(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); TripleJuiceStarstruckChecks.Cast(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--triple-juice-starstruck-curse-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) TripleJuiceStarstruckChecks.Curse(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); TripleJuiceStarstruckChecks.Curse(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length == 2 && args[0] == "--consumed-curse-cleanse-terminal-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    ConsumedCurseCleanseChecks.Native(source.RootElement, terminal: true);
    return;
}
if (args.Length == 2 && args[0] == "--unplayed-curse-cleanse-terminal-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    ConsumedCurseCleanseChecks.NativeUnplayedTerminal(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--consumed-curse-cleanse-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) ConsumedCurseCleanseChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); ConsumedCurseCleanseChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--moon-trial-gold-relic-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) MoonTrialGoldRelicChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); MoonTrialGoldRelicChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--underlegion-troop-upgrade-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) UnderlegionTroopUpgradeChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); UnderlegionTroopUpgradeChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--underlegion-second-troop-upgrade-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) UnderlegionSecondTroopUpgradeChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); UnderlegionSecondTroopUpgradeChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--card-corruption-attack-upgrade-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) CardCorruptionAttackUpgradeChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); CardCorruptionAttackUpgradeChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--unbox-relic-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) UnboxRelicChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); UnboxRelicChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--companion-world-roster-only")
{
    CompanionWorldRosterChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--outer-boss-pyre-attachment-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) OuterBossPyreAttachmentChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); OuterBossPyreAttachmentChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length == 3 && args[0] == "--preview-birth-stage-only")
{
    PreviewBirthStageChecks.Native(args[1], args[2]);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--recursion-draw-callbacks-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) RecursionDrawCallbacksChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); RecursionDrawCallbacksChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length == 3 && args[0] == "--preview-birth-binding-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PreviewBirthBindingChecks.Native(source.RootElement, replay.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--first-of-kin-exhaust-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) FirstOfKinExhaustChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); FirstOfKinExhaustChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--corrupt-room-attachment-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) CorruptRoomAttachmentChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); CorruptRoomAttachmentChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--pyre-ascension-queue-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) PyreAscensionQueueChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); PyreAscensionQueueChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--consume-equipment-order-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ConsumeEquipmentOrderChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--champion-troop-titanskin-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ChampionTroopTitanskinChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-fragile-buff-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopFragileBuffChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--retired-titanskin-troop-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RetiredTitanskinTroopChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-pyre-damage-inferno-exit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactivePyreDamageInfernoExitChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--pending-physical-harvest-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    PendingPhysicalHarvestChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-buffed-zealot-inferno-exit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveBuffedZealotInfernoExitChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 3 or 4 && args[0] == "--third-troop-fragile-preview-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var rng = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    ThirdTroopFragilePreviewChecks.Native(source.RootElement, rng.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-fragile-upper-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopFragileUpperPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-fragile-upper-combat-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopFragileUpperCombatChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-fragile-mixed-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopFragileMixedPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-heavy-inferno-entry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveHeavyInfernoEntryChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-fragile-two-live-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopFragileTwoLiveChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--preview-two-live-identity-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    PreviewTwoLiveIdentityChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-sycophant-two-live-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopSycophantTwoLiveChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-fightclub-mixed-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopFightClubMixedChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--third-troop-meat-shield-preview-only")
{
    using var wrackingPain = ModelJson.ReadFixture(args[1]);
    using var fightClub = ModelJson.ReadFixture(args[2]);
    ThirdTroopMeatShieldPreviewChecks.Native(wrackingPain.RootElement, fightClub.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-original-mixed-combat-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopOriginalMixedCombatChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--triple-horde-target-death-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TripleHordeTargetDeathChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--retained-preview-physical-shift-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RetainedPreviewPhysicalShiftChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--single-horde-sycophant-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SingleHordeSycophantChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-upgraded-recruit-boss-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubStewardRecruitBossChecks.Native(fixture.RootElement, replay?.RootElement, upgradedChampion: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-wounded-companions-boss-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubStewardRecruitBossChecks.Native(fixture.RootElement, replay?.RootElement, woundedCompanions: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-wounded-steward-boss-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubStewardRecruitBossChecks.Native(fixture.RootElement, replay?.RootElement, woundedSteward: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-steward-recruit-boss-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubStewardRecruitBossChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-dying-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubDyingPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--six-horde-fight-club-companions-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SixHordeFightClubCompanionsChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--six-horde-companions-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SixHordeCompanionsPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--six-horde-puffball-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SixHordePuffballPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lava-fightclub-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LavaFightClubPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lava-sycophant-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LavaSycophantPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--wounded-horde-steward-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    WoundedHordeStewardPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--wounded-horde-preview-identity-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    WoundedHordePreviewIdentityChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-fightclub-retired-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopFightClubRetiredPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--lava-retired-recruits-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    LavaRetiredRecruitsPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--single-horde-fightclub-lava-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SingleHordeSycophantChecks.Native(fixture.RootElement, replay?.RootElement, fightClubLava: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-lava-boss-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubLavaBossPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--six-horde-retired-puffball-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SixHordePuffballPreviewChecks.Native(fixture.RootElement, replay?.RootElement, retiredPuffball: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--troop-cache-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TroopCacheOnlyChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--six-horde-fightclub-five-writes-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SixHordeFightClubCompanionsChecks.Native(fixture.RootElement, replay?.RootElement, fiveWrites: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--generated-moon-mixed-retired-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    GeneratedMoonRetiredEnemiesChecks.Native(fixture.RootElement, replay?.RootElement, mixedRetired: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--generated-moon-ten-retired-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    GeneratedMoonRetiredEnemiesChecks.Native(fixture.RootElement, replay?.RootElement, tenRetired: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--generated-moon-retired-enemies-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    GeneratedMoonRetiredEnemiesChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-two-retired-mixed-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopTwoRetiredMixedPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inactive-once-buffed-multistrike-zealot-alternative-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InactiveOnceBuffedMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, alternative: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--two-plain-companions-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement, threeHorde: true, twoPlainCompanions: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--steward-companion-missing-target-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement, missingTarget: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--steward-companion-seven-writes-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement, sevenWrites: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--three-companions-missing-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement, threeHorde: true, threeCompanionsMissing: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--steward-companion-three-horde-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement, threeHorde: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--steward-companion-six-horde-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fight-club-wounded-steward-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    FightClubWoundedStewardPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--steward-fan-five-triple-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    StewardFanSixHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement, fiveTripleWrites: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--steward-fan-six-horde-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    StewardFanSixHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--steward-whelp-preview-id-only")
{
    using var partial = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    StewardWhelpPreviewIdChecks.Native(partial.RootElement, replay.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--retired-six-horde-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RetiredSixHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-twelve-buffed-multistrike-zealot-inferno-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveThriceBuffedMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, replay?.RootElement, twelveBuffs: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-thrice-buffed-multistrike-zealot-inferno-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveThriceBuffedMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-once-buffed-multistrike-zealot-inferno-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveOnceBuffedMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-retired-four-horde-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopRetiredFourHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-four-horde-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopFourHordePreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-whelp-combat-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopWhelpCombatChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-recruit-combat-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopRecruitCombatChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-sycophant-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopSycophantPreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-triple-two-live-combat-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopTripleTwoLiveCombatChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--preview-existing-horde-identity-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    PreviewExistingHordeIdentityChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-multistrike-zealot-inferno-exit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--third-troop-two-live-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    ThirdTroopTwoLivePreviewChecks.Native(fixture.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-fragile-inferno-exit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveFragileInfernoExitChecks.Native(source.RootElement, replay?.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(args[1]))).ToLowerInvariant());
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-heavy-inferno-exit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveHeavyInfernoExitChecks.Native(source.RootElement, replay?.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(args[1]))).ToLowerInvariant());
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-fullmoon-inferno-exit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveFullMoonInfernoExitChecks.Native(source.RootElement, replay?.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(args[1]))).ToLowerInvariant());
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-fragile-inferno-new-moon-entry-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveFragileInfernoEntryChecks.Native(source.RootElement, replay?.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(args[1]))).ToLowerInvariant(), newMoonEntry: true);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--inactive-fragile-inferno-entry-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    InactiveFragileInfernoEntryChecks.Native(source.RootElement, replay?.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(args[1]))).ToLowerInvariant());
    return;
}
if (args.Length is 2 or 3 && args[0] == "--enemy-statistics-listeners-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    EnemyStatisticsListenerChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--harvest-listener-snapshot-only")
{
    HarvestListenerSnapshotChecks.Native(args[1], args.Length == 3 ? args[2] : null);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--enchantment-boss-preview-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    EnchantmentBossPreviewChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--enchantment-preview-death-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    EnchantmentPreviewDeathChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--floor-transition-piercing-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) FloorTransitionPiercingChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); FloorTransitionPiercingChecks.Native(source.RootElement, replay.RootElement); }
    return;
}

if (args.Length is 2 or 3 && args[0] == "--corrupt-equipment-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) CorruptEquipmentChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); CorruptEquipmentChecks.Native(source.RootElement, replay.RootElement); }
    return;
}

if (args.Length == 4 && args[0] == "--juice-justcause-pair-only")
{
    using var refused = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var source = ModelJson.ReadFixture(args[3]);
    JuiceJustCauseChecks.Pair(refused.RootElement, source.RootElement, replay.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--triggered-corruption-relic-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) TriggeredCorruptionRelicChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); TriggeredCorruptionRelicChecks.Native(source.RootElement, replay.RootElement); }
    return;
}

if (args.Length == 3 && args[0] == "--post-battle-reward-combat-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PostBattleRewardCombatChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--intrinsic-infusion-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) IntrinsicInfusionChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); IntrinsicInfusionChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length == 2 && args[0] == "--corruption-scaling-policy-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    CorruptionScalingPolicyChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--echoes-past-recast-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) EchoesPastRecastChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); EchoesPastRecastChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--challenge-recast-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) ChallengeRecastChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); ChallengeRecastChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--corrupt-bloodsuit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) CorruptBloodsuitChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); CorruptBloodsuitChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--justcause-consume-copy-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) JustCauseConsumeCopyChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); JustCauseConsumeCopyChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--x-room-status-policy-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) XRoomStatusPolicyChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); XRoomStatusPolicyChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--fracture-recast-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) FractureRecastChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); FractureRecastChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--monster-spell-no-teammates-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) MonsterSpellNoTeammatesChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); MonsterSpellNoTeammatesChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--terminal-companion-slot-only")
{
    if (args.Length == 2) TerminalCompanionSlotChecks.Native(args[1]);
    else TerminalCompanionSlotChecks.Pair(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--terminal-companion-slot-observation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TerminalCompanionSlotChecks.Observation(fixture.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--liquid-courage-recast-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) LiquidCourageRecastChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); LiquidCourageRecastChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--zero-energy-x-policy-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) ZeroEnergyXPolicyChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); ZeroEnergyXPolicyChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--unobserved-preview-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) UnobservedPreviewBirthChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); UnobservedPreviewBirthChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 3 or 4 && args[0] == "--player-egg-catalog-only")
{
    using var missing = ModelJson.ReadFixture(args[1]);
    using var complete = ModelJson.ReadFixture(args[2]);
    if (args.Length == 3) PlayerEggCatalogChecks.Native(missing.RootElement, complete.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[3]); PlayerEggCatalogChecks.Native(missing.RootElement, complete.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--spent-monster-spell-relic-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) SpentMonsterSpellRelicChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); SpentMonsterSpellRelicChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--wurmkin-spike-copy-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) WurmkinSpikeCopyChecks.Copy(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); WurmkinSpikeCopyChecks.Copy(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--wurmkin-spike-copy-deployment-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) WurmkinSpikeCopyChecks.Deployment(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); WurmkinSpikeCopyChecks.Deployment(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--justcause-retain-copy-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) JustCauseRetainCopyChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); JustCauseRetainCopyChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--teleport-adjacent-order-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) TeleportAdjacentOrderChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); TeleportAdjacentOrderChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length is 2 or 3 && args[0] == "--justcause-monster-spell-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) JustCauseMonsterSpellChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); JustCauseMonsterSpellChecks.Native(source.RootElement, replay.RootElement); }
    return;
}
if (args.Length == 2 && args[0] == "--retaliation-revival-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RetaliationRevivalChecks.Original(document.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--unowned-relic-copy-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    UnownedRelicCopyChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--revived-sacrifice-attribution-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RevivedSacrificeAttributionChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--draft-upgrade-combat-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) DraftUpgradeCombatChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); DraftUpgradeCombatChecks.Native(source.RootElement, replay.RootElement); }
    return;
}

if (args.Length == 2 && args[0] == "--friendly-room-damage-policy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    FriendlyRoomDamagePolicyChecks.Native(fixture.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--removed-ability-self-only")
{
    UnitTriggerUpgradeChecks.Run();
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 2) RemovedAbilitySelfChecks.Native(source.RootElement);
    else { using var replay = ModelJson.ReadFixture(args[2]); RemovedAbilitySelfChecks.Pair(source.RootElement, replay.RootElement); }
    return;
}

if (args.Length == 3 && args[0] == "--pyre-payment-world-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PyrePaymentWorldChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--card-type-sequence-reset-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    CardTypeSequenceResetChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--pyre-max-health-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PyreMaxHealthChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--sacrifice-preview-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    SacrificePreviewChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--sacrifice-policy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SacrificePolicyChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--consume-kill-copy-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var observation = ModelJson.ReadFixture(args[3]);
    ConsumeKillCopyChecks.Pair(source.RootElement, replay.RootElement, observation.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--triggered-corruption-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        TriggeredCorruptionChecks.Native(source.RootElement, replay.RootElement);
    }
    else TriggeredCorruptionChecks.Native(source.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--juice-fracture-pair-only")
{
    using var refused = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var observation = ModelJson.ReadFixture(args[3]);
    JuiceFractureChecks.Pair(refused.RootElement, observation.RootElement, replay.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--juice-ritual-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var observation = ModelJson.ReadFixture(args[3]);
    JuiceRitualChecks.Pair(source.RootElement, replay.RootElement, observation.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--infusion-trigger-merge-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    InfusionTriggerMergeChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--natural-hydra-graft-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NaturalHydraCatalogChecks.GeneratedPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--natural-hydra-catalog-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NaturalHydraCatalogChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--natural-angel-pair-cache-only")
{
    NaturalAngelPairCacheChecks.Pair(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--slay-corruption-callback-native-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    SlayCorruptionCallbackChecks.Native(source.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--slay-corruption-callback-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    SlayCorruptionCallbackChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--undying-copy-effects-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    UndyingCopyOnPlayChecks.EffectsPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--undying-copy-deployment-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    UndyingCopyOnPlayChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--undying-copy-effects-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    UndyingCopyOnPlayChecks.Effects(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--exact-browse-continuation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ExactBrowseContinuationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--outer-boss-attachment-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    OuterBossAttachmentBirthChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--sweep-boss-preview-stop-native-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    SweepBossPreviewStopChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--boss-preview-test-rng-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    BossPreviewTestRngChecks.Native(native.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--boss-preview-test-rng-pair-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    BossPreviewTestRngChecks.Pair(native.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--guaranteed-status-test-rng-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    GuaranteedStatusTestRngChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--guaranteed-status-test-rng-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    GuaranteedStatusTestRngChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 6 && args[0] == "--reverse-copy-consume")
{
    using var first = ModelJson.ReadFixture(args[1]);
    using var second = ModelJson.ReadFixture(args[2]);
    using var repaired = ModelJson.ReadFixture(args[3]);
    using var repeated = ModelJson.ReadFixture(args[4]);
    ReverseCopyBeforeConsumeChecks.Check(first.RootElement, second.RootElement, repaired.RootElement, repeated.RootElement, bool.Parse(args[5]));
    return;
}
if (args.Length == 5 && args[0] == "--copy-before-consume-notification-repaired")
{
    using var first = ModelJson.ReadFixture(args[1]);
    using var second = ModelJson.ReadFixture(args[2]);
    using var repaired = ModelJson.ReadFixture(args[3]);
    using var repeated = ModelJson.ReadFixture(args[4]);
    CopyBeforeConsumeNotificationChecks.Repaired(first.RootElement, second.RootElement, repaired.RootElement, repeated.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--copy-before-consume-notification-native")
{
    using var first = ModelJson.ReadFixture(args[1]);
    using var second = ModelJson.ReadFixture(args[2]);
    CopyBeforeConsumeNotificationChecks.Native(first.RootElement, second.RootElement);
    return;
}
if (args.Length == 5 && args[0] == "--copy-before-consume-draw-repaired")
{
    using var first = ModelJson.ReadFixture(args[1]);
    using var second = ModelJson.ReadFixture(args[2]);
    using var repaired = ModelJson.ReadFixture(args[3]);
    using var repeated = ModelJson.ReadFixture(args[4]);
    CopyBeforeConsumeDrawChecks.Repaired(first.RootElement, second.RootElement, repaired.RootElement, repeated.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--copy-before-consume-draw-native")
{
    using var first = ModelJson.ReadFixture(args[1]);
    using var second = ModelJson.ReadFixture(args[2]);
    CopyBeforeConsumeDrawChecks.Native(first.RootElement, second.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--random-refined-campaign-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RandomCampaignChecks.RefinedPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 9 && args[0] == "--random-refined-campaign-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RandomCampaignChecks.RefinedPair(source.RootElement, replay.RootElement, int.Parse(args[3]), int.Parse(args[4]),
        int.Parse(args[5]), args[6], args[7], int.Parse(args[8]));
    return;
}
if (args.Length == 2 && args[0] == "--discard-holdover-return-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    DiscardHoldoverReturnChecks.Native(native.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--discard-holdover-return-pair-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    DiscardHoldoverReturnChecks.Pair(native.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--terminal-enemy-slot-stages-only")
{
    TerminalEnemySlotChecks.Stages(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--terminal-enemy-slot-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TerminalEnemySlotChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--terminal-enemy-slot-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    TerminalEnemySlotChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--corrupt-restricted-state-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CorruptRestrictedStateChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--corrupt-restricted-state-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    CorruptRestrictedStateChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--attachment-reinstall-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AttachmentReinstallChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--attachment-reinstall-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    AttachmentReinstallChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--unstable-revival-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    UnstableRevivalChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--unstable-revival-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    UnstableRevivalChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--status-callback-room-sync-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    StatusCallbackRoomSyncChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--status-callback-room-sync-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    StatusCallbackRoomSyncChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--ephemeral-consume-order-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EphemeralConsumeOrderChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--ephemeral-consume-order-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    EphemeralConsumeOrderChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--generated-discard-guard-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    GeneratedDiscardGuardChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length > 1 && args[0] == "--triggered-status-controls-only")
{
    TriggeredStatusChecks.Run();
    foreach (string path in args.Skip(1))
    {
        using var fixture = ModelJson.ReadFixture(path);
        if (fixture.RootElement.GetProperty("ModifierScenario").GetString() != "triggered-status")
            throw new InvalidOperationException("Expected a triggered-status native control.");
        TriggeredStatusChecks.Native(fixture.RootElement);
    }
    return;
}

if (args.Length == 2 && args[0] == "--guaranteed-status-preview-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    GuaranteedStatusPreviewChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--guaranteed-status-preview-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    GuaranteedStatusPreviewChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--corrupt-source-alignment-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CorruptSourceAlignmentChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--corrupt-source-alignment-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    CorruptSourceAlignmentChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--relic-attachment-replacement-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicAttachmentReplacementChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--relic-attachment-replacement-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RelicAttachmentReplacementChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--enemy-command-attack-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EnemyCommandAttackChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--enemy-command-attack-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    EnemyCommandAttackChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--corrupt-before-play-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CorruptBeforePlayChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--corrupt-before-play-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    CorruptBeforePlayChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--destroyed-feeder-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    DestroyedFeederChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--destroyed-feeder-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var raw = ModelJson.ReadFixture(args[3]);
    DestroyedFeederChecks.Pair(source.RootElement, replay.RootElement, raw.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--corrupt-copyability-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CorruptCopyabilityChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--corrupt-copyability-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    CorruptCopyabilityChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--friendly-relic-piercing-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    FriendlyRelicPiercingChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--friendly-relic-piercing-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    FriendlyRelicPiercingChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--recursion-target-text-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    RecursionTargetTextChecks.Native(native.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--recursion-target-text-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RecursionTargetTextChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 4 && args[0] == "--despawn-frame-removal-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var observation = ModelJson.ReadFixture(args[3]);
    CombatRemovalTimingChecks.DespawnFramePair(source.RootElement, replay.RootElement, observation.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--despawn-listeners-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    CombatRemovalTimingChecks.DespawnNative(native.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--despawn-listeners-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    CombatRemovalTimingChecks.DespawnPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--heal-combat-removal-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var observation = ModelJson.ReadFixture(args[3]);
    CombatRemovalTimingChecks.HealPair(source.RootElement, replay.RootElement, observation.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--overcharge-cleanup-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    OverchargeCleanupChecks.Native(native.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--overcharge-cleanup-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    OverchargeCleanupChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--heal-growth-record-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    HealGrowthRecordChecks.Native(native.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--heal-growth-record-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    HealGrowthRecordChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--ability-attack-compaction-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    AbilityAttackCompactionChecks.Native(native.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--ability-attack-compaction-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    AbilityAttackCompactionChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--dead-caster-status-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    DeadCasterStatusChecks.Native(native.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--dead-caster-status-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    DeadCasterStatusChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--authored-consume-copy-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    AuthoredConsumeCopyChecks.Native(native.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--authored-consume-copy-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    AuthoredConsumeCopyChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--feeding-spell-routing-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    FeedingSpellRoutingChecks.Native(native.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--feeding-spell-routing-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    FeedingSpellRoutingChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--merchant-permafrost-observation-only")
{
    using var before = ModelJson.ReadFixture(args[1]);
    using var source = ModelJson.ReadFixture(args[2]);
    RandomCampaignChecks.MerchantPermafrost(before.RootElement, source.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--moonbeam-copy-lifecycle-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    MoonbeamCopyChecks.Lifecycle(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--moonbeam-copy-deployment-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    MoonbeamCopyChecks.Deployment(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--boss-ember-moon-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    BossEmberMoonChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--random-campaign-curated-only")
{
    RandomCampaignChecks.Curated(args[1]);
    return;
}

if (args.Length is 7 or 8 && args[0] == "--random-campaign-source-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    RandomCampaignChecks.Source(source.RootElement, int.Parse(args[2]), int.Parse(args[3]), int.Parse(args[4]), args[5], args[6], args.Length == 8 ? int.Parse(args[7]) : 3000);
    return;
}

if (args.Length is 8 or 9 && args[0] == "--random-campaign-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RandomCampaignChecks.Pair(source.RootElement, replay.RootElement, int.Parse(args[3]), int.Parse(args[4]), int.Parse(args[5]), args[6], args[7], args.Length == 9 ? int.Parse(args[8]) : 3000);
    return;
}
if (args.Length is 8 or 9 && args[0] == "--random-campaign-defeat-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, int.Parse(args[3]), int.Parse(args[4]), int.Parse(args[5]), args[6], args[7], args.Length == 9 ? int.Parse(args[8]) : 3000);
    return;
}

if (args.Length == 1 && args[0] == "--defeated-witnesses-only")
{
    DefeatedWitnessChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--tentative-advice-only")
{
    TentativeAdviceProgressChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--advice-history-only")
{
    AdviceDiagnosticJournalChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--live-arkion-pyre-observed-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RollingAdviceChecks.ObservedSuccessors(fixture.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--live-arkion-pyre-native-only")
{
    using var native = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    LiveArkionPyreChecks.Native(native.RootElement, birth.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--live-arkion-pyre-only")
{
    using var live = ModelJson.ReadFixture(args[1]);
    using var native = ModelJson.ReadFixture(args[2]);
    LiveArkionPyreChecks.Run(live.RootElement, native.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--early-stop-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EarlyStopChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 4 && args[0] == "--early-stop-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var healing = ModelJson.ReadFixture(args[2]);
    using var loss = ModelJson.ReadFixture(args[3]);
    EarlyStopChecks.Run(fixture.RootElement, healing.RootElement, loss.RootElement);
    return;
}

if (args.Length >= 2 && args[0] is "--search-pruning-only" or "--search-frontier-only")
{
    SearchPruningChecks.Run(args.Skip(1).ToArray(), args[0] == "--search-pruning-only");
    return;
}

if (args.Length >= 3 && args[0] == "--search-train-validation-only")
{
    SearchPruningChecks.TrainValidation(args[1], args.Skip(2).Select(int.Parse).ToArray());
    return;
}

if (args.Length == 2 && args[0] == "--deployment-advice-budget-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    DeploymentAdviceBudgetChecks.Run(fixture.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--original-randomized-waves-only" &&
    (args.Length == 2 || args[2] == "--nontrivial"))
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EnemySpawningChecks.OriginalRandomizedWaves(fixture.RootElement, requireNontrivial: args.Length == 3);
    return;
}

if (args.Length == 3 && args[0] == "--export-original-randomized-waves")
{
    EnemySpawningChecks.ExportRandomizedWaves(args[1], args[2]);
    return;
}

if (args.Length == 3 && args[0] == "--project-live-forsaken")
{
    OpeningForsakenTrialChecks.ProjectLive(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] is "--original-opening-forsaken-only" or "--original-opening-spikerocks-only" or "--live-forsaken-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--original-opening-forsaken-only") OpeningForsakenTrialChecks.Native(fixture.RootElement);
    else if (args[0] == "--original-opening-spikerocks-only") OpeningForsakenTrialChecks.NativeSpikeRocks(fixture.RootElement);
    else OpeningForsakenTrialChecks.Live(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--live-moon-continuation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    LiveMoonContinuationChecks.Run(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--live-moon-composition-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    LiveMoonContinuationChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 4 && args[0] == "--player-fleshweaver-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NativeCovenantCampaignChecks.FleshweaverPair(source.RootElement, replay.RootElement, args[3]);
    return;
}

if (args.Length == 3 && args[0] is "--fleshweaver-birth-only" or "--fleshweaver-baseline-only" or "--fleshweaver-growth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--fleshweaver-birth-only") FleshweaverChecks.Birth(fixture.RootElement, args[2]);
    else FleshweaverChecks.Battle(fixture.RootElement, args[1], args[2], args[0] == "--fleshweaver-growth-only");
    return;
}

if (args.Length == 2 && args[0] == "--native-fleshweaver-spike-trial")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    FleshweaverChecks.SpikeTrialSubstitution(fixture.RootElement);
    return;
}

if (args.Length == 4 && args[0] == "--native-fleshweaver-trial-substitution")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var placement = ModelJson.ReadFixture(args[2]);
    FleshweaverChecks.TrialSubstitution(fixture.RootElement, placement.RootElement, args[3]);
    return;
}

if (args.Length == 2 && args[0] == "--native-fleshweaver-spike-trial-battle")
{
    FleshweaverChecks.SpikeTrialBattle(args[1]);
    return;
}

if (args.Length is 3 or 4 && args[0] == "--native-fleshweaver-trial-battle" &&
    (args.Length == 3 || args[3] == "--require-corruption-transfer"))
{
    FleshweaverChecks.TrialBattle(args[1], args[2], requireCorruptionTransfer: args.Length == 4);
    return;
}

if (args.Length == 3 && args[0] == "--player-arkion-push-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NativeCovenantCampaignChecks.ArkionPushPair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--arkion-push-birth-only" or "--arkion-push-baseline-only" or "--arkion-push-growth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--arkion-push-birth-only") ArkionPushChecks.Birth(fixture.RootElement);
    else ArkionPushChecks.Battle(fixture.RootElement, args[1], args[0] == "--arkion-push-growth-only");
    return;
}

if (args.Length == 3 && args[0] == "--player-arkion-rage-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NativeCovenantCampaignChecks.ArkionRagePair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--arkion-rage-birth-only" or "--arkion-rage-baseline-only" or "--arkion-rage-growth-only" or
    "--arkion-rage-natural-birth-only" or "--arkion-rage-natural-baseline-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    bool natural = args[0].Contains("natural", StringComparison.Ordinal);
    if (args[0].EndsWith("birth-only", StringComparison.Ordinal)) ArkionRageChecks.Birth(fixture.RootElement, natural);
    else ArkionRageChecks.Battle(fixture.RootElement, args[1], args[0] == "--arkion-rage-growth-only", natural);
    return;
}

if (args.Length == 3 && args[0] == "--player-arkion-pyre-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NativeCovenantCampaignChecks.ArkionPyrePair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--arkion-pyre-birth-only" or "--arkion-pyre-baseline-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--arkion-pyre-birth-only") ArkionPyreChecks.Birth(fixture.RootElement);
    else ArkionPyreChecks.Battle(fixture.RootElement, args[1]);
    return;
}

if (args.Length == 4 && args[0] == "--player-cael-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NativeCovenantCampaignChecks.CaelPair(source.RootElement, replay.RootElement, args[3]);
    return;
}

if (args.Length == 2 && args[0] == "--athane-relentless-focus-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AthaneSummonChecks.RelentlessFocus(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--merged-frostpiercer-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EquipmentMergeChecks.Frostpiercer(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--cael-shield-rank-ten-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CaelChecks.RankTenShield(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] is "--cael-birth-only" or "--cael-baseline-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--cael-birth-only") CaelChecks.Birth(fixture.RootElement, args[2]);
    else CaelChecks.Battle(fixture.RootElement, args[1], args[2]);
    return;
}

if (args.Length == 3 && args[0] == "--native-cael-shield-trial")
{
    using var substitution = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    CaelChecks.ShieldTrial(substitution.RootElement, birth.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--native-cael-shield-trial-battle")
{
    CaelChecks.ShieldTrialBattle(args[1]);
    return;
}

if (args.Length == 4 && args[0] == "--native-cael-trial")
{
    using var substitution = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    CaelChecks.Trial(substitution.RootElement, birth.RootElement, args[3]);
    return;
}

if (args.Length == 3 && args[0] == "--native-cael-trial-battle")
{
    CaelChecks.TrialBattle(args[1], args[2]);
    return;
}

if (args.Length == 3 && args[0] == "--native-cael-shield-rank-two-trial")
{
    using var substitution = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    CaelChecks.Trial(substitution.RootElement, birth.RootElement, "DamageShield", rankedShield: true);
    return;
}

if (args.Length == 2 && args[0] == "--native-cael-shield-rank-two-trial-battle")
{
    CaelChecks.TrialBattle(args[1], "DamageShield", rankedShield: true);
    return;
}

if (args.Length == 2 && args[0] is "--angel-duo-harvest-death-only" or "--angel-duo-harvest-death-battle-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--angel-duo-harvest-death-only") AngelDuoHarvestChecks.Native(fixture.RootElement);
    else
    {
        BattleTurnChecks.Native(fixture.RootElement);
        RoomCombatChecks.NativeRoomOnly(args[1]);
    }
    return;
}

if (args.Length == 2 && args[0] is "--angel-duo-revenge-harvest-only" or "--angel-duo-revenge-only" or "--angel-duo-revenge-baseline-only" or "--angel-duo-revenge-harvest-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--angel-duo-revenge-harvest-birth-only") AngelDuoVariantChecks.Birth(fixture.RootElement, "RevengeHarvest");
    else AngelDuoVariantChecks.RevengeHarvest(fixture.RootElement, args[1],
        args[0] != "--angel-duo-revenge-baseline-only", args[0] != "--angel-duo-revenge-only");
    return;
}

if (args.Length == 3 && args[0] == "--ordinary-advice-budget-recovery-only")
{
    using var failure = ModelJson.ReadFixture(args[1]);
    using var source = ModelJson.ReadFixture(args[2]);
    OrdinaryAdviceBudgetChecks.NativeRecovery(failure.RootElement, source.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--ordinary-advice-budget-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OrdinaryAdviceBudgetChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--atomic-advice-budget-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AtomicAdviceBudgetChecks.Run(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--angel-duo-loop-resolve-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AngelDuoVariantChecks.Birth(fixture.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--player-angel-duo-loop-resolve-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NativeCovenantCampaignChecks.AngelDuoVariantPair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--player-angel-duo-revenge-harvest-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NativeCovenantCampaignChecks.AngelDuoVariantPair(source.RootElement, replay.RootElement, "RevengeHarvest");
    return;
}

if (args.Length == 2 && args[0] == "--angel-duo-loop-resolve-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AngelDuoVariantChecks.Battle(fixture.RootElement, args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--angel-duo-catalog-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AngelDuoCatalogChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--angel-duo-relentless-entry-only" or "--angel-duo-paired-phases-only" or "--angel-duo-paired-pyre-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--angel-duo-relentless-entry-only") AngelDuoRelentlessChecks.Entry(fixture.RootElement);
    else if (args[0] == "--angel-duo-paired-phases-only") AngelDuoRelentlessChecks.Phases(fixture.RootElement);
    else AngelDuoRelentlessChecks.Pyre(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--angel-duo-companion-phase-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AngelDuoCompanionPhaseChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--angel-duo-death-battle-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleTurnChecks.Native(fixture.RootElement);
    TrainCombatChecks.Native(fixture.RootElement);
    RoomCombatChecks.NativeRoomOnly(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--angel-duo-death-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AngelDuoDeathChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--angel-duo-forced-relentless-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AngelDuoForcedRelentlessChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--angel-duo-incant-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AngelDuoIncantChecks.Native(fixture.RootElement);
    BattleActionChecks.Native(fixture.RootElement);
    BattleTurnChecks.Native(fixture.RootElement);
    TrainCombatChecks.Native(fixture.RootElement);
    RoomCombatChecks.NativeRoomOnly(args[1]);
    return;
}
if (args.Length == 2 && args[0] is "--angel-duo-battle-only" or "--angel-duo-natural-battle-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AngelDuoBirthChecks.Battle(fixture.RootElement, args[1], args[0] == "--angel-duo-natural-battle-only");
    return;
}
if (args.Length == 2 && args[0] is "--angel-duo-birth-only" or "--angel-duo-natural-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AngelDuoBirthChecks.Native(fixture.RootElement, args[0] == "--angel-duo-natural-birth-only");
    return;
}

if (args.Length == 3 && args[0] == "--player-angel-duo-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NativeCovenantCampaignChecks.AngelDuoPair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 5 && args[0] is "--player-native-covenant-campaign-pair-only" or "--player-native-covenant-campaign-default-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    if (args[0] == "--player-native-covenant-campaign-default-pair-only")
        NativeCovenantCampaignChecks.DefaultPair(source.RootElement, replay.RootElement, int.Parse(args[3]), int.Parse(args[4]));
    else NativeCovenantCampaignChecks.Pair(source.RootElement, replay.RootElement, int.Parse(args[3]), int.Parse(args[4]));
    return;
}

if (args.Length == 2 && args[0] == "--observed-successors-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RollingAdviceChecks.ObservedSuccessors(fixture.RootElement);
    TrainCombatChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--harvester-component-only")
{
    using var observation = ModelJson.ReadFixture(args[1]);
    using var fixture = ModelJson.ReadFixture(args[2]);
    HarvesterBirthChecks.Component(observation.RootElement, fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--harvester-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HarvesterBirthChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--endless-spell-routing-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EndlessSpellRoutingChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--endless-return-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EndlessReturnChecks.Run();
    EndlessReturnChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--endless-spell-routing-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    EndlessSpellRoutingChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--player-boss-corrupter-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerOuterBossChecks.CorrupterWinningPair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--player-campaign-trial-gold-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    CampaignTrialGoldBattleChecks.PlayerPair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-allied-lethal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossAlliedLethalChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-pyre-command-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossCommandedAttackChecks.Native(fixture.RootElement, pyreCommand: true);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-commanded-attack-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossCommandedAttackChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-allied-paid-spell-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossPaidSpellChecks.Native(fixture.RootElement, allied: true);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-protected-spell-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossProtectedSpellChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--true-final-boss-triggered-command-only" or "--true-final-boss-triggered-pyre-command-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossCommandedAttackChecks.Native(fixture.RootElement,
        pyreCommand: args[0] == "--true-final-boss-triggered-pyre-command-only", triggeredAlly: true);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-triggered-paid-spell-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossPaidSpellChecks.Native(fixture.RootElement, allied: true, triggeredAlly: true);
    return;
}

if (args.Length == 3 && args[0] == "--player-true-final-boss-avenger-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerTrueFinalBossChecks.Pair(source.RootElement, replay.RootElement, ordinaryAlly: true, triggeredAlly: true);
    return;
}

if (args.Length == 3 && args[0] == "--player-true-final-boss-avenger-upgraded-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerTrueFinalBossChecks.Pair(source.RootElement, replay.RootElement, ordinaryAlly: true, upgradedAlly: true, triggeredAlly: true);
    return;
}

if (args.Length == 3 && args[0] == "--player-true-final-boss-ordinary-upgraded-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerTrueFinalBossChecks.Pair(source.RootElement, replay.RootElement, ordinaryAlly: true, upgradedAlly: true);
    return;
}

if (args.Length == 3 && args[0] == "--player-true-final-boss-ordinary-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerTrueFinalBossChecks.Pair(source.RootElement, replay.RootElement, ordinaryAlly: true);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-ordinary-ally-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossOrdinaryAllyChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-ally-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossAllyUpgradeChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-paid-spell-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossPaidSpellChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-lethal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossLethalChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--true-final-boss-relentless-only" or "--true-final-boss-relentless-phases-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--true-final-boss-relentless-phases-only") TrueFinalBossRelentlessChecks.Phases(fixture.RootElement.GetProperty("Actions"));
    else TrueFinalBossRelentlessChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-dormant-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossDormantChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--true-final-boss-allied-only" or "--true-final-boss-multi-allied-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossAlliedChecks.Native(fixture.RootElement, args[0] == "--true-final-boss-multi-allied-only");
    return;
}

if (args.Length == 2 && args[0] == "--terminal-death-only")
{
    TerminalDeathChecks.Run();
    using var fixture = ModelJson.ReadFixture(args[1]);
    TerminalDeathChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--chosen-incant-attack-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    StartingCovenantChecks.ChosenNative(fixture.RootElement, args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--native-covenant-startup-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    StartingCovenantChecks.Native(fixture.RootElement, args[1]);
    return;
}
if (args.Length == 4 && args[0] is "--native-covenant-final-boss-only" or "--player-native-covenant-final-boss-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var other = ModelJson.ReadFixture(args[2]);
    if (args[0] == "--native-covenant-final-boss-only")
        StartingCovenantChecks.FinalNative(source.RootElement, other.RootElement, args[1], int.Parse(args[3]));
    else StartingCovenantChecks.FinalPair(source.RootElement, other.RootElement, int.Parse(args[3]));
    return;
}
if (args.Length == 5 && args[0] is "--native-covenant-outer-boss-only" or "--player-native-covenant-outer-boss-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var other = ModelJson.ReadFixture(args[2]);
    if (args[0] == "--native-covenant-outer-boss-only")
        StartingCovenantChecks.OuterNative(source.RootElement, other.RootElement, args[1], args[3], int.Parse(args[4]));
    else StartingCovenantChecks.OuterPair(source.RootElement, other.RootElement, args[3], int.Parse(args[4]));
    return;
}
if (args.Length == 3 && args[0].StartsWith("--player-native-covenant-startup-", StringComparison.Ordinal) &&
    args[0].EndsWith("pair-only", StringComparison.Ordinal))
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    int level = args[0] == "--player-native-covenant-startup-pair-only" ? 1 :
        int.Parse(args[0]["--player-native-covenant-startup-".Length..^"-pair-only".Length]);
    StartingCovenantChecks.Pair(source.RootElement, replay.RootElement, level);
    return;
}

if (args.Length == 5 && args[0] is "--covenant-outer-boss-only" or "--player-covenant-outer-boss-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var other = ModelJson.ReadFixture(args[2]);
    if (args[0] == "--covenant-outer-boss-only")
        CovenantOuterBossChecks.Native(source.RootElement, other.RootElement, args[3], bool.Parse(args[4]));
    else CovenantOuterBossChecks.Pair(source.RootElement, other.RootElement, args[3], bool.Parse(args[4]));
    return;
}

if (args.Length == 2 && args[0] == "--covenant-enemy-stats-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CovenantEnemyStatsChecks.Native(fixture.RootElement, args[1]);
    return;
}

if (args.Length == 3 && args[0] is "--player-covenant-enemy-stats-pair-only" or "--player-covenant-enemy-stats-ftue-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    CovenantEnemyStatsChecks.Pair(source.RootElement, replay.RootElement, args[0] == "--player-covenant-enemy-stats-ftue-pair-only");
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-covenant-battle-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossBattleChecks.Covenant(fixture.RootElement, args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-battle-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossBattleChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--true-final-boss-spell-slot-pair-only")
{
    using var battle = ModelJson.ReadFixture(args[1]);
    using var donor = ModelJson.ReadFixture(args[2]);
    TrueFinalBossBattleChecks.SpellUpgradeSlotOwner(battle.RootElement, donor.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--true-final-boss-spell-slot-native-only")
{
    TrueFinalBossBattleChecks.NativeSpellUpgradeSlotOwner(args[1], args[2]);
    return;
}

if (args.Length == 2 && args[0] is "--true-final-boss-preview-only" or "--true-final-boss-preview-rooms-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossPreviewChecks.Native(fixture.RootElement, args[0] == "--true-final-boss-preview-rooms-only");
    return;
}

if (args.Length == 2 && args[0] == "--train-only")
{
    TrainCombatChecks.Run();
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrainCombatChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-train-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossTrainChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--post-combat-only")
{
    PostCombatHealingChecks.Run();
    using var fixture = ModelJson.ReadFixture(args[1]);
    PostCombatHealingChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-post-combat-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossPostCombatChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--unit-turns-only")
{
    UnitTurnBeginChecks.Run();
    using var fixture = ModelJson.ReadFixture(args[1]);
    UnitTurnBeginChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-unit-turns-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossUnitTurnChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--true-final-boss-continuation-only" or "--true-final-boss-passive-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--true-final-boss-passive-only") TrueFinalBossCombatFlowChecks.Passive(fixture.RootElement);
    else TrueFinalBossCombatFlowChecks.Continuation(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-scheduled-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossScheduledChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--true-final-boss-phases-only" or "--true-final-boss-controllers-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--true-final-boss-phases-only") TrueFinalBossPhaseChecks.Phases(fixture.RootElement);
    else TrueFinalBossPhaseChecks.Controllers(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--pyrebane-targets-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PyreBaneChecks.Native(fixture.RootElement);
    return;
}

if (args.Length >= 2 && args[0] is "--true-final-boss-death-only" or "--true-final-boss-terminal-damage-only")
{
    foreach (string path in args.Skip(1))
    {
        using var fixture = ModelJson.ReadFixture(path);
        TrueFinalBossDeathChecks.Native(fixture.RootElement, args[0] == "--true-final-boss-terminal-damage-only");
    }
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossDamageChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-maximum-sacrifice-matrix")
{
    TrueFinalBossMaximumSacrificeChecks.Matrix(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-maximum-command-only")
{
    TrueFinalBossMaximumCommandChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-maximum-sacrifice-only")
{
    TrueFinalBossMaximumSacrificeChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--true-final-boss-early-entropy-only")
{
    TrueFinalBossMaximumSacrificeChecks.EarlyEntropy(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-maximum-battle-only")
{
    TrueFinalBossMaximumBattleChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-maximum-health-only")
{
    TrueFinalBossMaximumHealthChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-health-updates-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossHealthChecks.Native(fixture.RootElement);
    LinkedBossHealthChecks.Bridge(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-world-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    LinkedBossHealthChecks.Capture(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-life-link-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    LifeLinkChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-health-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    LinkedHealthChecks.Native(fixture.RootElement);
    return;
}

if (args.Length > 1 && args[0] == "--true-final-boss-covenants-matrix-only")
{
    TrueFinalBossCovenantMatrixChecks.Native(args.Skip(1));
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-spawn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossSpawnChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--true-final-boss-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrueFinalBossChecks.Birth(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--shorter-advice-budget-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ShorterAdviceBudgetChecks.Run(fixture.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--player-state-key-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    BattleStateKeyChecks.NativePair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-natural-ring7-default-win-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NaturalRing7TacticsChecks.DefaultWinningPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] is "--player-natural-ring7-clean-pair-only" or "--player-natural-ring7-default-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NaturalRing7TacticsChecks.RestartPair(source.RootElement, replay.RootElement,
        defaults: args[0] == "--player-natural-ring7-default-pair-only");
    return;
}

if (args.Length == 3 && args[0] == "--player-natural-ring7-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    NaturalRing7TacticsChecks.PlayerPair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--natural-fragile-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    NaturalFragileChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--natural-ring7-tactics-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    NaturalRing7TacticsChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--tactical-ability-target-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TacticalTargetChecks.NativeAbilityBoundary(fixture.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--tactical-target-only")
{
    TacticalTargetChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--enemy-spell-reaction-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    TargetedDamageChecks.EnemySpellReaction(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--targeted-damage-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    TargetedDamageChecks.Native(document.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--targeted-damage-alternative-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TargetedDamageChecks.Alternative(document.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--attack-buff-damage-target-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    AttackBuffDamageTargetChecks.Native(source.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--burnout-heal-target-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    BurnoutHealTargetChecks.Native(source.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--burnout-heal-alternative-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    BurnoutHealTargetChecks.Alternative(source.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--relentless-outer-bump-counterexample-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    RelentlessOuterBossBumpChecks.Counterexample(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--relentless-outer-bump-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RelentlessOuterBossBumpChecks.Native(source.RootElement, replay?.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--triple-juice-purifying-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TripleJuicePurifyingCleanseChecks.Native(source.RootElement, replay?.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--duplicate-retain-order-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    DuplicateRetainOrderChecks.Native(source.RootElement, replay?.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--moon-burnout-relic-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    MoonBurnoutRelicChecks.Native(source.RootElement, replay?.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--moon-burnout-hand-refresh-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MoonBurnoutRelicChecks.NativeHandRefresh(fixture.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--triple-juice-consume-cleanse-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TripleJuiceConsumeCleanseChecks.Native(source.RootElement, replay?.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--triple-juice-consume-cleanse-cast-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TripleJuiceConsumeCleanseChecks.Cast(source.RootElement, replay?.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--triple-juice-purifying-cast-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TripleJuicePurifyingCleanseChecks.Cast(source.RootElement, replay?.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--natural-movement-capture-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    NaturalMovementCaptureChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--terminal-copy-target-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PlayerTerminalCopyChecks.TargetBoundary(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-terminal-copy-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerTerminalCopyChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] is "--terminal-purge-copy-boundary-only" or "--terminal-purge-copy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--terminal-purge-copy-boundary-only") TerminalPurgeCopyChecks.Boundary(fixture.RootElement);
    else TerminalPurgeCopyChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] is "--terminal-copy-boundary-only" or "--terminal-copy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args[0] == "--terminal-copy-boundary-only") TerminalCopyOnPlayChecks.Boundary(fixture.RootElement);
    else TerminalCopyOnPlayChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] is "--copy-on-play-only" or "--natural-copy-on-play-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CopyOnPlayChecks.Native(fixture.RootElement, natural: args[0] == "--natural-copy-on-play-only");
    return;
}

if (args.Length == 3 && args[0] == "--player-event-graft-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerEventGraftChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--retired-aura-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RetiredAuraChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--ember-train-heal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EmberTrainHealChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--ember-train-heal-x-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EmberTrainHealChecks.XCost(fixture.RootElement);
    RoomCombatChecks.NativeRoomOnly(args[1]);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 2 && args[0] == "--titanite-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TitaniteChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--titanite-combinations-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TitaniteCombinationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--titanite-weakness-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TitaniteWeaknessChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--boss-preview-sweep-only")
{
    BossPreviewSweepChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--event-graft-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EventGraftChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--permanent-traits-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PermanentTraitChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--belief-battle-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleBeliefChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--fixture-archive-only")
{
    FixtureArchiveChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--tactical-selection-cache-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TacticalSelectionChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--cost-rejection-cache-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TacticalSelectionChecks.CostRejections(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--parallel-opening-portfolio-only")
{
    using var openingRoot = ModelJson.ReadFixture(args[1]);
    using var route = ModelJson.ReadFixture(args[2]);
    ParallelOpeningPortfolioChecks.Run(openingRoot.RootElement, route.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--parallel-horizon-only")
{
    using var shallow = ModelJson.ReadFixture(args[1]);
    using var route = ModelJson.ReadFixture(args[2]);
    ParallelHorizonChecks.Run(shallow.RootElement, route.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--parallel-planner-merge-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var alternative = ModelJson.ReadFixture(args[2]);
    ParallelPlannerChecks.Merge(fixture.RootElement, alternative.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--pending-boss-loss-order-only")
{
    using var early = ModelJson.ReadFixture(args[1]);
    using var late = ModelJson.ReadFixture(args[2]);
    using var prediction = ModelJson.ReadFixture(args[3]);
    PendingBossLossOrderChecks.Run(early.RootElement, late.RootElement, prediction.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--resumed-moon-capture-only")
{
    using var counterexample = ModelJson.ReadFixture(args[1]);
    using var source = ModelJson.ReadFixture(args[2]);
    using var replay = ModelJson.ReadFixture(args[3]);
    ResumedMoonCaptureChecks.Pair(counterexample.RootElement, source.RootElement, replay.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--room-death-preview-identity-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RoomDeathPreviewIdentityChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--moon-conduit-birth-order-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    MoonConduitBirthOrderChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--moon-null-boss-relic-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    MoonNullBossRelicChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--titan-curse-preview-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TitanCursePreviewChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 3 or 4 && args[0] == "--remote-preview-frame-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    RemotePreviewFrameChecks.Native(source.RootElement, args[2], replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--troop-dead-cache-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TroopDeadCacheBirthChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--troop-write-world-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TroopWriteWorldChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--troop-last-haste-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TroopLastHasteChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 3 or 4 && args[0] == "--troop-combat-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    TroopCombatBirthChecks.Native(source.RootElement, args[2], replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--troop-retired-source-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TroopRetiredSourceChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--troop-birth-addition-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TroopBirthAdditionChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--complete-native-battle-only")
{
    CompleteNativeBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--conduit-retirement-battle-only")
{
    ConduitRetirementChecks.CompletedBattle(args[1]);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--troop-preview-addition-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TroopPreviewAdditionChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 3 or 4 && args[0] == "--conduit-retirement-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var counterexample = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    ConduitRetirementChecks.Native(source.RootElement, counterexample.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 3 or 4 && args[0] == "--generated-conduit-copy-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var counterexample = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    GeneratedConduitCopyChecks.Native(source.RootElement, counterexample.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 3 or 4 && args[0] == "--retired-actor-frame-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var ownerDeath = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 4 ? ModelJson.ReadFixture(args[3]) : null;
    RetiredActorFrameChecks.Native(source.RootElement, ownerDeath.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--retained-player-preview-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RetainedPlayerPreviewChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--troop-enchantment-noop-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    TroopEnchantmentNoOpChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length is 3 or 5 && args[0] == "--angel-duo-moon-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 5 ? ModelJson.ReadFixture(args[3]) : null;
    using var replayBirth = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    AngelDuoMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay?.RootElement, replayBirth?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--conduit-view-continuation-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    ConduitViewContinuationChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--ability-presentation-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var repaired = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    AbilityPresentationChecks.Native(source.RootElement, repaired?.RootElement);
    return;
}
if (args.Length is 3 or 5 && args[0] == "--arkion-moon-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 5 ? ModelJson.ReadFixture(args[3]) : null;
    using var replayBirth = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    ArkionMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay?.RootElement, replayBirth?.RootElement);
    return;
}
if (args.Length is 3 or 5 && args[0] == "--fleshweaver-merchant-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 5 ? ModelJson.ReadFixture(args[3]) : null;
    using var replayBirth = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    FleshweaverMerchantBirthChecks.Native(source.RootElement, birth.RootElement, replay?.RootElement, replayBirth?.RootElement);
    return;
}
if (args.Length is 3 or 5 && args[0] == "--cael-lifesteal-moon-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    if (args.Length == 3) CaelMoonBirthChecks.Native(source.RootElement, birth.RootElement, lifesteal: true);
    else { using var replay = ModelJson.ReadFixture(args[3]); using var replayBirth = ModelJson.ReadFixture(args[4]);
        CaelMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay.RootElement, replayBirth.RootElement, lifesteal: true); }
    return;
}
if (args.Length is 3 or 5 && args[0] == "--cael-moon-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 5 ? ModelJson.ReadFixture(args[3]) : null;
    using var replayBirth = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    CaelMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay?.RootElement, replayBirth?.RootElement);
    return;
}
if (args.Length is 3 or 5 && args[0] == "--outer-boss-moon-birth-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var replay = args.Length == 5 ? ModelJson.ReadFixture(args[3]) : null;
    using var replayBirth = args.Length == 5 ? ModelJson.ReadFixture(args[4]) : null;
    OuterBossMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay?.RootElement, replayBirth?.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--room-slay-status-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RoomSlayStatusChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--terminal-coroutine-planes-only")
{
    using var counterexample = ModelJson.ReadFixture(args[1]);
    using var source = ModelJson.ReadFixture(args[2]);
    using var replay = ModelJson.ReadFixture(args[3]);
    TerminalCoroutinePlaneChecks.Pair(counterexample.RootElement, source.RootElement, replay.RootElement);
    TerminalEnemySlotChecks.Stages(args[2]);
    TerminalEnemySlotChecks.Stages(args[3]);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--room-death-retained-cleanup-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    RoomDeathRetainedCleanupChecks.Native(source.RootElement, replay?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--parallel-planner-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ParallelPlannerChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--parallel-shorter-fallback-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ParallelPlannerChecks.ShorterFallback(fixture.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--parallel-planner-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    ParallelPlannerChecks.NativePair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--exact-battle-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ExactBattleChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--exact-battle-multi-turn-only")
{
    ExactBattleChecks.NativeMultiTurn(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--clone-refresh-only")
{
    CardGenerationChecks.Run();
    CloneUpgradeRefreshChecks.Run();
    using var fixture = ModelJson.ReadFixture(args[1]);
    CloneUpgradeRefreshChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--holdover-variants-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HoldoverVariantChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--starting-duality-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    StartingDualityChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--holdover-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HoldoverChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 3 && args[0] == "--refresh-green-recruit-predictions")
{
    OriginalGreenRecruitChecks.RefreshPredictions(args[1], args[2]);
    return;
}

if (args.Length == 1 && args[0] == "--original-purge-to-exhaust-pure")
{
    OriginalPurgeToExhaustChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-purge-to-exhaust-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPurgeToExhaustChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--pyregel-on-ascend-pure")
{
    OriginalPyregelOnAscendChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--pyregel-on-ascend-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPyregelOnAscendChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 1 && args[0] == "--selection-state-pure")
{
    SelectionStateChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--combat-effects-pure")
{
    CombatEffectChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--conserve-ember-pure")
{
    ConserveEmberChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-conserve-ember-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ConserveEmberChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--unstable-explosion-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    UnstableExplosionChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-nefarious-overflow-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalNefariousOverflowChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-uncontrolled-group-pure")
{
    OriginalUncontrolledGroupChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-uncontrolled-group-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalUncontrolledGroupChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-copy-first-spell-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCopyFirstSpellChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-copy-first-spell-pure")
{
    OriginalCopyFirstSpellChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-copy-first-consume-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCopyFirstConsumeChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-copy-first-consume-pure")
{
    OriginalCopyFirstConsumeChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-copy-consumed-card-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCopyConsumedCardChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-copy-consumed-card-pure")
{
    OriginalCopyConsumedCardChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-mothers-remnant3-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMothersRemnant3Checks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-mothers-remnant3-pure")
{
    OriginalMothersRemnant3Checks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--original-triboulet-pure")
{
    OriginalTribouletChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--cooldown-on-damage-pure")
{
    RelicCardDamageStatusChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--deck-turn-draw-pure")
{
    RelicDeckTurnDrawChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--card-play-damage-pure")
{
    RelicCardPlayDamageChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--consume-damage-pure")
{
    RelicConsumeDamageChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--eaten-damage-pure")
{
    RelicEatenDamageChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--more-capacity-pure")
{
    OriginalMoreCapacityChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--burnout-damage-pure")
{
    RelicBurnoutDamageChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--heal-damage-pure")
{
    RelicHealDamageChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--kill-attack-pure")
{
    OriginalKillAttackChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--random-freeze-pure")
{
    OriginalRandomFreezeChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--random-hand-upgrade-pure")
{
    OriginalRandomHandUpgradeChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--start-turn-propagation-pure")
{
    OriginalStartTurnPropagationChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--mooncycle-fae-pure")
{
    OriginalMooncycleFaeChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--random-draw-cost-pure")
{
    OriginalRandomDrawCostChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--suppress-exhaust-pure")
{
    OriginalSuppressExhaustChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--expensive-card-upgrade-pure")
{
    OriginalExpensiveCardUpgradeChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--wolos-bloodletter-pure")
{
    OriginalWolosBloodletterChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--card-type-sequence-pure")
{
    OriginalCardTypeSequenceChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--whelp-cooldown-pure")
{
    OriginalWhelpCooldownChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--spawn-retreat-pure")
{
    OriginalSpawnRetreatChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-spawn-retreat-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSpawnRetreatChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-opening-deck-spawn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalOpeningDeckSpawnChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-perkeo-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPerkeoChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-corrupted-angels-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCorruptedAngelsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-opening-morsels-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalOpeningMorselsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--restoration-detonation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RestorationDetonationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--run-card-generation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RunCardGenerationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--armament-drive-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ArmamentDriveChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--preserve-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PreserveChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--mixalot-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MixalotChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--surviving-partial-selection-only")
{
    using var partial = ModelJson.ReadFixture(args[1]);
    using var defeat = ModelJson.ReadFixture(args[2]);
    using var native = ModelJson.ReadFixture(args[3]);
    SurvivingPartialSelectionChecks.Run(partial.RootElement, defeat.RootElement, native.RootElement);
    return;
}
if (args.Length == 5 && args[0] == "--deferred-harvest-tower-four")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var originalReplay = ModelJson.ReadFixture(args[2]);
    using var repaired = ModelJson.ReadFixture(args[3]);
    using var repairedReplay = ModelJson.ReadFixture(args[4]);
    DeferredHarvestTowerChecks.Four(original.RootElement, originalReplay.RootElement, repaired.RootElement, repairedReplay.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--deferred-harvest-tower-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        DeferredHarvestTowerChecks.Native(source.RootElement, replay.RootElement);
    }
    else DeferredHarvestTowerChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--spell-harvest-tower-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        SpellHarvestTowerChecks.Native(source.RootElement, replay.RootElement);
    }
    else SpellHarvestTowerChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--spell-angel-death-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        SpellAngelDeathChecks.Native(source.RootElement, replay.RootElement);
    }
    else SpellAngelDeathChecks.Native(source.RootElement);
    return;
}
if (args.Length is 3 or 4 && args[0] == "--equipment-preview-owner-only")
{
    using var failure = ModelJson.ReadFixture(args[1]);
    using var source = ModelJson.ReadFixture(args[2]);
    if (args.Length == 4)
    {
        using var replay = ModelJson.ReadFixture(args[3]);
        EquipmentPreviewOwnerChecks.Native(failure.RootElement, source.RootElement, replay.RootElement);
    }
    else EquipmentPreviewOwnerChecks.Native(failure.RootElement, source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--pre-discard-spell-rng-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        PreDiscardSpellRngChecks.Native(source.RootElement, replay.RootElement);
    }
    else PreDiscardSpellRngChecks.Native(source.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--stronger-corruption-copy-effects-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    StrongerCorruptionCopyChecks.Effects(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--stronger-corruption-copy-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        StrongerCorruptionCopyChecks.Native(source.RootElement, replay.RootElement);
    }
    else StrongerCorruptionCopyChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--corrupt-poison-combat-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        CorruptPoisonCombatChecks.Native(source.RootElement, replay.RootElement);
    }
    else CorruptPoisonCombatChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--outer-boss-death-statistics-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        OuterBossDeathStatisticsChecks.Native(source.RootElement, replay.RootElement);
    }
    else OuterBossDeathStatisticsChecks.Native(source.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--unbox-conduit-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3)
    {
        using var replay = ModelJson.ReadFixture(args[2]);
        UnboxConduitChecks.Native(source.RootElement, replay.RootElement);
    }
    else UnboxConduitChecks.Native(source.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--small-box-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SmallBoxChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--magnetic-relay-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MagneticRelayChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--transcend-imp-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TranscendImpChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--fused-weaponry-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EquipmentMergeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-room-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRoomCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-forge-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalForgeCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-status-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalStatusCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-moon-card-upgrades-only")
{
    using var moonCardBattleDocument = ModelJson.ReadFixture(args[1]);
    OriginalMoonCardUpgradesChecks.Native(moonCardBattleDocument.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--moon-copied-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MoonCardUpgradeChecks.NativeCopiedUpgrade(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--moon-card-upgrade-only")
{
    using var moonUpgradeDocument = ModelJson.ReadFixture(args[1]);
    MoonCardUpgradeChecks.Native(moonUpgradeDocument.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-discard-draw-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalDiscardDrawChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-spell-compositions-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSpellCompositionsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-positive-status-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPositiveStatusChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-scaled-moon-phase-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalScaledMoonPhaseChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-draw-upgrade-scaling-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalDrawUpgradeScalingChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-consumed-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalConsumedUpgradeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-status-compositions-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalStatusCompositionsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-grafted-equipment-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalGraftedEquipmentChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-hall-grafted-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HallGraftedBirthChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-hall-extra-spawn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HallGraftedBirthChecks.NativeExtraSpawn(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-double-units-ordinary-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HallGraftedBirthChecks.NativeOrdinaryExtraSpawn(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-double-units-spawn-or-status-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HallGraftedBirthChecks.NativeSpawnOrStatusExtraSpawn(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--native-double-units-first-shield-only" or "--native-double-units-spawn-armor-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    HallGraftedBirthChecks.NativePaidBirthStatus(fixture.RootElement, armor: args[0] == "--native-double-units-spawn-armor-only");
    return;
}
if (args.Length == 2 && args[0] == "--native-double-units-triggered-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    DoubleUnitsTriggeredChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-self-attack-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSelfAttackChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-healing-cleanse-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalHealingCleanseChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-on-kill-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalOnKillChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-on-kill-generation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalOnKillGenerationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-morsel-eaten-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMorselEatenChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-unit-buffs-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalUnitBuffsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-kill-copy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalKillCopyChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-kill-resources-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalKillResourcesChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-friendly-statuses-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFriendlyStatusesChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-basic-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBasicDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-resource-spells-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalResourceSpellsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-hostile-statuses-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalHostileStatusesChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--status-callback-pure")
{
    StatusCallbackChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--fuel-pure")
{
    FuelChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-fuel-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFuelChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--triggered-typed-draw-pure")
{
    TriggeredTypedDrawChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--triggered-health-pure")
{
    TriggeredHealthChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-support-units-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSupportUnitsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--attack-override-pure")
{
    AttackOverrideChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-attack-overrides-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalAttackOverridesChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--last-attacker-pure")
{
    LastAttackerTargetChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-reactive-units-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalReactiveUnitsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-base-champions-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBaseChampionsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-status-units-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalStatusUnitsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-null-scourges-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalNullScourgeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-equipment-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalEquipmentCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--steelguard-pure")
{
    OriginalSupportSpellsChecks.Steelguard();
    return;
}
if (args.Length == 2 && args[0] == "--original-support-spells-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSupportSpellsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--zephyr-coroutine-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ZephyrCoroutineChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-rearrange-spells-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRearrangeSpellsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-movement-spells-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMovementSpellsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-scaled-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalScaledDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-pile-status-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPileStatusChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-scaled-buff-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalScaledBuffChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-pile-recursion-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPileRecursionChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-pile-draw-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPileDrawChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-card-draw-potion-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCardDrawPotionChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-accelerated-incubation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalAcceleratedIncubationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-tome-of-contracts-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalTomeOfContractsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-eager-conscript-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalEagerConscriptChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-copy-morsel-twice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCopyMorselTwiceChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-lazarus-league-spike-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalLazarusLeagueSpikeChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-effect-applications-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalEffectApplicationsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-status-removal-scaling-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalStatusRemovalScalingChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-scaled-energy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalScaledEnergyChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-specific-card-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSpecificCardDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-status-stack-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalStatusStackDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-corrupt-restricted-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCorruptRestrictedChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-overflow-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalOverflowCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-permafrost-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPermafrostCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-unplayable-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalUnplayableCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-monster-hand-costs-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMonsterHandCostsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-limited-range-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalLimitedRangeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-hand-costs-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalHandCostsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-unpurgable-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalUnpurgableCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-room-status-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRoomStatusDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-corruption-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCorruptionDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-x-status-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalXStatusCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-x-banished-spike-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalXBanishedSpikeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-x-luna-spike-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalXLunaSpikeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-x-stygian-spike-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalXStygianSpikeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-x-wurmkin-spike-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalXWurmkinSpikeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-mine-collapse-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMineCollapseChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-imp-olate-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalImpOlateChecks.Native(fixture.RootElement, expectImp: true);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-imp-olate-zero-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalImpOlateChecks.Native(fixture.RootElement, expectImp: false);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-pyreshot-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPyreshotChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-retch-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRetchChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-x-damage-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalXDamageCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-strong-magic-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalStrongMagicCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-consume-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalConsumeCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--inferno-room-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    InfernoRoomChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-piercing-cards-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPiercingCardsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--mushy-room-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MushyRoomChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--grow-room-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    GrowRoomChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--planetarium-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PlanetariumChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--memorial-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MemorialChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--zone-of-silence-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ZoneOfSilenceChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--stewards-quarters-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    StewardsQuartersChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--engine-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EngineUpgradeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--goldmance-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    GoldmanceChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-deck-spell-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalDeckSpellChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-deep-offering-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalDeepOfferingChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-molded-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMoldedChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-broken-memories-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBrokenMemoriesChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-wicked-blaze-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalWickedBlazeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] is "--original-offering-token-only" or "--original-offering-token-draw-discard-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalOfferingTokenChecks.Native(fixture.RootElement, discardDrawn: args[0] == "--original-offering-token-draw-discard-only");
    return;
}
if (args.Length == 2 && args[0] == "--offering-token-frontier-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OfferingTokenFrontierChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--stardust-heal-draw-frontier-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    StardustHealDrawFrontierChecks.Native(fixture.RootElement);
    return;
}
if (args.Length is 2 or 3 && args[0] == "--hallowed-halls-draft-relic-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    using var donor = args.Length == 3 ? ModelJson.ReadFixture(args[2]) : null;
    HallowedHallsDraftRelicChecks.Run(fixture.RootElement, donor?.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-moon-ritual-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMoonRitualChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-self-purge-energy-gain-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSelfPurgeEnergyGainChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-smelted-treasure-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSmeltedTreasureChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-pyre-gro-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPyreGroChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-deadly-variant-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalDeadlyVariantChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-drain-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalDrainChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-starter-frostbite-discard-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalStarterFrostbiteDiscardChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-feeding-frenzy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFeedingFrenzyChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-titans-gratitude-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalTitansGratitudeChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-perfect-insanity-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPerfectInsanityChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-starter-reform-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalStarterReformChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-rapid-raise-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRapidRaiseChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-spawning-pods-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSpawningPodsChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-minds-of-their-own-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMindsOfTheirOwnChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-metallurgy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMetallurgyChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-fertile-ground-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFertileGroundChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-cover-of-night-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCoverOfNightChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-waxen-spike-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalWaxenSpikeChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-imp-pressive-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalImpPressiveChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-tome-of-evergrowth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalTomeOfEvergrowthChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-tome-of-the-lost-path-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalTomeOfTheLostPathChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-make-it-rain-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMakeItRainChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-deathroar-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalDeathroarChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-secret-ingredient-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSecretIngredientChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-green-recruit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalGreenRecruitChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-primordium-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPrimordiumChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-primordium-action-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPrimordiumChecks.ActionOnly(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-primordium-model-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPrimordiumChecks.ModelOnly(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-cheery-deathcap-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCheeryDeathcapChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-enthusiastic-fan-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalEnthusiasticFanChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--eclipse-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EclipseChamberChecks.Movement(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--eclipse-callbacks-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EclipseChamberChecks.Callbacks(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--eclipse-chamber-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EclipseChamberChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--adaptive-mutation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    AdaptiveMutationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--card-duplicate-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CardDuplicateChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--soldier-of-fortune-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SoldierOfFortuneChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--forced-feeding-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ForcedFeedingChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-shroud-spike-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ForcedFeedingChecks.Native(fixture.RootElement, requireOriginalSource: true);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--card-backed-feeding-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CardBackedFeedingChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--native-source-backed-feeding")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SourceBackedFeedingChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--decay-death-pure")
{
    OriginalDecayDeathChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-decay-death-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalDecayDeathChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--bone-dog-pure")
{
    OriginalBoneDogChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-bone-dog-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBoneDogChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--gros-michel-pure")
{
    OriginalGrosMichelChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-gros-michel-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalGrosMichelChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-whelp-cooldown-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalWhelpCooldownChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-card-type-sequence-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCardTypeSequenceChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-wolos-bloodletter-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalWolosBloodletterChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-expensive-card-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalExpensiveCardUpgradeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-suppress-exhaust-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSuppressExhaustChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-random-draw-cost-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRandomDrawCostChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-mooncycle-fae-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMooncycleFaeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-start-turn-propagation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalStartTurnPropagationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-random-hand-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRandomHandUpgradeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-random-freeze-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRandomFreezeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--freeze-cost-pure")
{
    OriginalFreezeReduceCostChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-freeze-cost-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFreezeReduceCostChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--spawn-silence-pure")
{
    OriginalSpawnSilenceChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-spawn-silence-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSpawnSilenceChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-kill-attack-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalKillAttackChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-heal-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicHealDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-burnout-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicBurnoutDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-more-capacity-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMoreCapacityChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-eaten-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicEatenDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-consume-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicConsumeDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-card-play-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicCardPlayDamageChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-deck-turn-draw-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicDeckTurnDrawChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-triboulet-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalTribouletChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-cooldown-on-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicCardDamageStatusChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-monster-spell-targeting-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicMonsterSpellTargetingChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-funguy-deck-pure")
{
    OriginalFunguyDeckScalingChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-funguy-deck-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFunguyDeckScalingChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--native-funguy-deck-double-units-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFunguyDeckScalingChecks.NativeDoubleUnits(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-card-draw-on-heal-pure")
{
    OriginalCardDrawOnHealChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-card-draw-on-heal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCardDrawOnHealChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-broken-rail-pure")
{
    OriginalBrokenRailChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--original-rage-on-burnout-stack-loss-pure")
{
    OriginalRageOnBurnoutStackLossChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-rage-on-burnout-stack-loss-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRageOnBurnoutStackLossChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-pyre-revenge-pure")
{
    OriginalPyreRevengeChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-pyre-revenge-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPyreRevengeChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-broken-rail-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBrokenRailChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-nefarious-overflow-pure")
{
    OriginalNefariousOverflowChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--mix-catalog-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MixCatalogChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-mix-relic-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMixRelicChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-card-type-cost-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCardTypeCostChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--relic-card-type-cost-pure")
{
    RelicCardTypeCostChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--card-type-cost-order-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicCardTypeCostOrderChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--damage-by-units-killed-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    DamageByUnitsKilledChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--room-corruption-pure")
{
    RoomCorruptionChecks.Run();
    StatisticQueryChecks.Run();
    UnitUpgradeScalingChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--moon-phase-transition-pure")
{
    MoonPhaseTransitionChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--no-player-units-status-pure")
{
    ConditionalNoPlayerUnitChecks.Run();
    return;
}

if (args.Length >= 2 && args[0] == "--outer-boss-pyre-turn-only")
{
    foreach (string path in args.Skip(1))
    {
        using var fixture = ModelJson.ReadFixture(path);
        OuterBossPyreChecks.Turns(fixture.RootElement);
    }
    return;
}

if (args.Length >= 2 && args[0] == "--outer-boss-pyre-only")
{
    foreach (string path in args.Skip(1))
    {
        using var fixture = ModelJson.ReadFixture(path);
        OuterBossPyreChecks.Native(fixture.RootElement);
    }
    return;
}

if (args.Length == 4 && args[0] == "--outer-boss-fragile-relentless-only")
{
    using var phases = ModelJson.ReadFixture(args[1]);
    using var pyre = ModelJson.ReadFixture(args[2]);
    using var turns = ModelJson.ReadFixture(args[3]);
    OuterBossPhaseChecks.Native(phases.RootElement, "Boss_Level8_Fragile");
    OuterBossPyreChecks.Native(pyre.RootElement, "Boss_Level8_Fragile", pyreHealthControl: true);
    OuterBossPyreChecks.Turns(turns.RootElement, "Boss_Level8_Fragile", pyreHealthControl: true);
    return;
}

if (args.Length == 3 && args[0] == "--player-boss-fragile-bounded-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerOuterBossChecks.FragileBoundedPair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--player-true-final-boss-bounded-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerTrueFinalBossChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] is "--player-true-final-boss-covenant00-pair-only" or "--player-true-final-boss-covenant01-pair-only" or
    "--player-true-final-boss-covenant04-pair-only" or "--player-true-final-boss-covenant08-pair-only" or
    "--player-true-final-boss-covenants-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    string covenant = args[0] switch
    {
        "--player-true-final-boss-covenant00-pair-only" => "Covenant00_FTUE",
        "--player-true-final-boss-covenant01-pair-only" => "Covenant01_StrongerEnemiesMoreCards",
        "--player-true-final-boss-covenant08-pair-only" => "Covenant08_StrongerEnemies",
        "--player-true-final-boss-covenants-pair-only" => "Covenant00_FTUE;Covenant01_StrongerEnemiesMoreCards;Covenant04_StrongerBosses;Covenant08_StrongerEnemies",
        _ => "Covenant04_StrongerBosses"
    };
    PlayerTrueFinalBossChecks.Pair(source.RootElement, replay.RootElement, covenantAsset: covenant);
    return;
}

if (args.Length == 3 && args[0] == "--player-boss-corrupter-bounded-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerOuterBossChecks.CorrupterBoundedPair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 4 && args[0] == "--player-boss-trial-bounded-pair-only")
{
    using var source = ModelJson.ReadFixture(args[2]);
    using var replay = ModelJson.ReadFixture(args[3]);
    PlayerOuterBossChecks.TrialBoundedPair(args[1], source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 6 && args[0] == "--outer-boss-trial-only")
{
    using var battle = ModelJson.ReadFixture(args[2]);
    using var birth = ModelJson.ReadFixture(args[3]);
    using var phases = ModelJson.ReadFixture(args[4]);
    using var controller = ModelJson.ReadFixture(args[5]);
    OuterBossTrialChecks.Native(args[1], battle.RootElement, birth.RootElement, phases.RootElement, controller.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--outer-boss-trial-pair-only")
{
    using var source = ModelJson.ReadFixture(args[2]);
    using var replay = ModelJson.ReadFixture(args[3]);
    OuterBossTrialChecks.Pair(args[1], source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 5 && args[0] == "--outer-boss-trial-relentless-only")
{
    using var battle = ModelJson.ReadFixture(args[2]);
    using var phases = ModelJson.ReadFixture(args[3]);
    OuterBossTrialChecks.Control(battle.RootElement, args[1]);
    OuterBossCorrupterChecks.Relentless(battle.RootElement, phases.RootElement, OuterBossTrialChecks.Boss(args[1]), int.Parse(args[4]));
    return;
}
if (args.Length == 5 && args[0] == "--outer-boss-corrupter-only")
{
    using var battle = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var phases = ModelJson.ReadFixture(args[3]);
    using var controller = ModelJson.ReadFixture(args[4]);
    OuterBossCorrupterChecks.Native(battle.RootElement, birth.RootElement, phases.RootElement, controller.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--outer-boss-corrupter-pure")
{
    TriggeredStatusChecks.Run();
    RelicChecks.Run();
    return;
}

if (args.Length == 3 && args[0] == "--outer-boss-corrupter-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    OuterBossCorrupterChecks.Pair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 3 && args[0] == "--outer-boss-corrupter-relentless-only")
{
    using var battle = ModelJson.ReadFixture(args[1]);
    using var phases = ModelJson.ReadFixture(args[2]);
    OuterBossCorrupterChecks.Relentless(battle.RootElement, phases.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--fragile-default-planner-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PlayerOuterBossChecks.FragileDefaultModel(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--fragile-short-budget-planner-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PlayerOuterBossChecks.FragileShortBudgetModel(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-boss-fragile-short-budget-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerOuterBossChecks.FragileShortBudgetPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-boss-fragile-default-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerOuterBossChecks.FragileDefaultPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-boss-fragile-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerOuterBossChecks.FragileWinningPair(source.RootElement, replay.RootElement);
    return;
}

if (args.Length == 5 && args[0] == "--outer-boss-fragile-only")
{
    using var battle = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var phases = ModelJson.ReadFixture(args[3]);
    using var controller = ModelJson.ReadFixture(args[4]);
    OuterBossVariantChecks.Fragile(battle.RootElement, birth.RootElement, phases.RootElement, controller.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--outer-boss-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (args.Length == 3) OuterBossBirthChecks.Native(fixture.RootElement, args[2]);
    else OuterBossBirthChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--outer-boss-deployment-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OuterBossTurnChecks.Deployment(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--outer-boss-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OuterBossTurnChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--outer-boss-variant-phase-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    string boss = fixture.RootElement.GetProperty("Actions")[0].GetProperty("Before").GetProperty("Boss").GetProperty("AssetKey").GetString()!;
    if (!OuterBossDefinitions.Supports(boss)) throw new InvalidOperationException("Uncalibrated outer-boss phase definition.");
    OuterBossPhaseChecks.Native(fixture.RootElement, boss);
    return;
}

if (args.Length == 2 && args[0] == "--outer-boss-phase-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OuterBossPhaseChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--boss-action-controller-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BossActionControllerChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--boss-action-target-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BossActionTargetChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--retired-unit-destruction-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RetiredUnitDestructionChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--corruption-status-only")
{
    CorruptionStatusChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--undying-boss-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    UndyingBossPreviewChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--intrinsic-opening-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    IntrinsicOpeningDrawChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--native-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleTurnChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--unit-upgrade-scaling-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (fixture.RootElement.GetProperty("ModifierScenario").GetString() != "unit-upgrade-scaling" ||
        !fixture.RootElement.GetProperty("NativeWon").GetBoolean() ||
        new[] { "CaptureFailures", "Mismatches", "Unsupported", "Pending" }.Any(name => fixture.RootElement.GetProperty(name).GetInt32() != 0))
        throw new InvalidDataException("The requested fixture has no complete native unit-upgrade scaling battle.");
    UnitUpgradeScalingChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--conditional-pyre-lethal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ConditionalPyreDamageChecks.Lethal(fixture.RootElement);
    RoomCombatChecks.NativeRoomOnly(args[1]);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 2 && args[0] == "--conditional-pyre-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ConditionalPyreDamageChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 1 && args[0] == "--self-attack-status-pure")
{
    SelfAttackStatusChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--no-player-units-status-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ConditionalNoPlayerUnitChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--self-attack-status-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SelfAttackStatusChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--moon-phase-transition-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MoonPhaseTransitionChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--moon-phase-advance-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MoonPhaseTransitionChecks.NativeAdvance(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--moon-phase-callbacks-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MoonPhaseTransitionChecks.NativeCallbacks(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--room-corruption-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomCorruptionChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--corruption-unit-trigger-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomCorruptionChecks.NativeUnitTrigger(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 2 && args[0] == "--corruption-carver-trigger-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomCorruptionChecks.NativeCarver(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 2 && args[0] == "--corruption-keeper-trigger-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomCorruptionChecks.NativeKeeper(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 2 && args[0] == "--corruption-relic-trigger-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomCorruptionChecks.NativeRelicTrigger(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 2 && args[0] == "--permanent-corruption-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomCorruptionChecks.NativePermanent(fixture.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--scorch-pure")
{
    ScorchStatusChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--scorch-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ScorchStatusChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--overheal-pure")
{
    OverhealChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--overheal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OverhealChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--status-upgrade-pure")
{
    StatusUpgradeChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--status-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    StatusUpgradeChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--train-heal-pure")
{
    TrainHealingChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--train-heal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TrainHealingChecks.Native(fixture.RootElement);
    return;
}

if (args.Length is 2 or 3 && args[0] == "--rolling-advice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RollingAdviceChecks.Native(fixture.RootElement, calibration: args.Length == 3 ? args[2] : null);
    return;
}

if (args.Length == 2 && args[0] == "--player-advisor-presentation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RollingAdviceChecks.Presentation(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--player-advisor-off-route-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RollingAdviceChecks.OffRoute(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--player-advisor-mix-prompt-only" or "--player-advisor-unit-mix-prompt-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RollingAdviceChecks.MixPrompt(fixture.RootElement, unitAbility: args[0] == "--player-advisor-unit-mix-prompt-only");
    return;
}

if (args.Length == 2 && args[0] == "--player-advisor-summon-prompt-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RollingAdviceChecks.SummonPrompt(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--player-advisor-rapid-continuation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RollingAdviceChecks.RapidContinuation(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--advisor-future-target-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RollingAdviceChecks.FutureTargets(fixture.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--player-native-covenant-default-loss-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    NativeCovenantCampaignChecks.DefaultLoss(fixture.RootElement, int.Parse(args[2]), int.Parse(args[3]));
    return;
}
if (args.Length == 2 && args[0] == "--eclipse-enemy-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EclipseChamberChecks.EnemyMovement(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--eclipse-enemy-callbacks-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (!fixture.RootElement.GetProperty("EclipseChamberEnemyCallbacks").GetBoolean())
        throw new InvalidOperationException("Missing opposing original callback carrier.");
    EclipseChamberChecks.EnemyMovement(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--eclipse-enemy-conduit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EclipseChamberChecks.EnemyConduit(fixture.RootElement);
    EnemySpawningChecks.StartingConduitGuard();
    return;
}
if (args.Length == 2 && args[0] == "--eclipse-mixed-conduit-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MixedConduitChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-mixed-conduit-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    MixedConduitChecks.PlayerPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--moon-covenant-startup-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MoonCovenantCompositionChecks.Startup(fixture.RootElement,
        fixture.RootElement.GetProperty("RollingDecisions")[0].GetProperty("Root").Deserialize<BattleTurnState>()!.Spawn.Train.Context!,
        int.Parse(args[2]), guards: true);
    return;
}
if (args.Length == 3 && args[0] is "--player-moon-room-spells-pair-only" or "--player-moon-room-healing-relic-pair-only" or "--player-moon-room-phase-heal-relic-pair-only" or "--player-moon-room-phase-energy-relic-pair-only" or "--player-moon-room-hand-power-relic-pair-only" or "--player-moon-room-status-relic-pair-only" or "--player-moon-room-covenant03-pair-only" or "--player-moon-room-threshold-relic-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    if (args[0] == "--player-moon-room-threshold-relic-pair-only")
    {
        MoonSpellThresholdCompositionChecks.PlayerPair(source.RootElement, replay.RootElement);
        return;
    }
    PlayerMoonRoomSpellChecks.Pair(source.RootElement, replay.RootElement,
        requireHealingRelic: args[0] == "--player-moon-room-healing-relic-pair-only",
        requirePhaseHealRelic: args[0] == "--player-moon-room-phase-heal-relic-pair-only",
        requirePhaseEnergyRelic: args[0] == "--player-moon-room-phase-energy-relic-pair-only",
        requireHandPowerRelic: args[0] == "--player-moon-room-hand-power-relic-pair-only",
        requireStatusRelic: args[0] == "--player-moon-room-status-relic-pair-only",
        requireCovenant03: args[0] == "--player-moon-room-covenant03-pair-only");
    return;
}
if (args.Length == 2 && args[0] == "--player-moon-room-turn-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PlayerMoonRoomSpellChecks.TurnBoundary(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--room-moon-spell-upgrades-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomMoonSpellUpgradeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--moon-spell-threshold-component-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MoonSpellThresholdCompositionChecks.Component(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--retained-callbacks-only")
{
    RetainedCallbackChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--moon-spell-threshold-card-plays-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MoonSpellThresholdCompositionChecks.CardPlays(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--moon-hand-power-callbacks-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomMoonSpellUpgradeChecks.HandPowerCallbacks(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--moon-status-callbacks-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    MoonStatusCompositionChecks.Callbacks(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--room-moon-callback-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomMoonCallbackChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] is "--status-trigger-order-only" or "--large-status-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    StatusTriggerOrderChecks.Native(fixture.RootElement, damage: args[0] == "--large-status-damage-only");
    return;
}
if (args.Length == 2 && args[0] == "--unplayed-pyre-preview-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    UnplayedPyrePreviewChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--conduit-movement-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ConduitMovementChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-room-moon-enemy-conduit-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerRoomMoonChecks.EnemyConduitPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-room-moon-enemy-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerRoomMoonChecks.EnemyCallbacksPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-room-moon-movement-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerRoomMoonChecks.MovementPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-room-moon-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerRoomMoonChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-conduit-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerConduitChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-boss-winning-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerOuterBossChecks.WinningPair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-boss-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerOuterBossChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-moon-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    PlayerMoonPhaseChecks.Pair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--rolling-replay-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RollingAdviceChecks.FrozenPair(source.RootElement, replay.RootElement);
    BattleAdviceChecks.Native(source.RootElement, requireBoss: false);
    return;
}
if (args.Length == 3 && args[0] == "--rolling-prefix-resume-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    RollingAdviceChecks.PrefixResumePair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--rolling-advice-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var baseline = ModelJson.ReadFixture(args[3]);
    RollingAdviceChecks.Pair(source.RootElement, replay.RootElement, baseline.RootElement);
    return;
}
if (args.Length >= 10 && (args.Length - 1) % 3 == 0 && args[0] == "--rolling-advice-suite-only")
{
    var fixtures = args.Skip(1).Select(ModelJson.ReadFixture).ToArray();
    try { RollingAdviceChecks.Suite(fixtures.Select(fixture => fixture.RootElement).ToArray()); }
    finally { foreach (var fixture in fixtures) fixture.Dispose(); }
    return;
}
if (args.Length == 2 && args[0] == "--native-advice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleAdviceChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--ordinary-advice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OrdinaryAdviceChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--terminal-advice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OrdinaryAdviceChecks.TerminalLoss(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--room-attachment-birth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RoomAttachmentBirthChecks.Observed(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-ordinary-advice-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    OrdinaryAdviceChecks.NativePair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--floor-browse-advice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    FloorBrowseAdviceChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--floor-browse-selection-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    FloorBrowseAdviceChecks.SelectionBoundary(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--live-floor-scroll-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    FloorBrowseAdviceChecks.LiveScroll(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--player-floor-browse-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    FloorBrowseAdviceChecks.NativePair(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--winning-advice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    WinningAdviceChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--preview-continuation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PreviewContinuationChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--dotnet-worker-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    DotNetWorkerChecks.Run(fixture.RootElement, args[2]);
    return;
}
if (args.Length == 3 && args[0] == "--suffix-repair-only")
{
    using var boss = ModelJson.ReadFixture(args[1]);
    using var loss = ModelJson.ReadFixture(args[2]);
    EndgameSuffixRepairChecks.Run(boss.RootElement, loss.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--battle-advice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleAdviceChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--untouchable-troop-aura-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    UntouchableTroopAuraChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 5 && args[0] == "--arkion-push-moon-original")
{
    using var first = ModelJson.ReadFixture(args[1]);
    using var birth = ModelJson.ReadFixture(args[2]);
    using var second = ModelJson.ReadFixture(args[3]);
    using var secondBirth = ModelJson.ReadFixture(args[4]);
    ArkionPushMoonBirthChecks.Native(first.RootElement, birth.RootElement, second.RootElement, secondBirth.RootElement);
    return;
}
if (args.Length == 7 && args[0] == "--arkion-push-moon-repaired")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var originalBirth = ModelJson.ReadFixture(args[2]);
    using var first = ModelJson.ReadFixture(args[3]);
    using var firstBirth = ModelJson.ReadFixture(args[4]);
    using var second = ModelJson.ReadFixture(args[5]);
    using var secondBirth = ModelJson.ReadFixture(args[6]);
    ArkionPushMoonBirthChecks.Repaired(original.RootElement, originalBirth.RootElement, first.RootElement, firstBirth.RootElement, second.RootElement, secondBirth.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--exhausted-advice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    ExhaustedAdviceChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--exhausted-advice-native-pair")
{
    using var before = ModelJson.ReadFixture(args[1]);
    using var after = ModelJson.ReadFixture(args[2]);
    ExhaustedAdviceChecks.NativePair(before.RootElement, after.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--untouchable-troop-aura-native")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var observation = ModelJson.ReadFixture(args[2]);
    UntouchableTroopAuraChecks.Independent(original.RootElement, observation.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--untouchable-troop-trace-pair")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var first = ModelJson.ReadFixture(args[2]);
    using var second = ModelJson.ReadFixture(args[3]);
    UntouchableTroopAuraChecks.TracePair(original.RootElement, first.RootElement, second.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--untouchable-troop-repaired")
{
    using var original = ModelJson.ReadFixture(args[1]);
    using var first = ModelJson.ReadFixture(args[2]);
    using var second = ModelJson.ReadFixture(args[3]);
    UntouchableTroopAuraChecks.RepairedPair(original.RootElement, first.RootElement, second.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--planner-replay-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattlePlannerChecks.NativePlan(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--planner-pair-only")
{
    using var first = ModelJson.ReadFixture(args[1]);
    using var second = ModelJson.ReadFixture(args[2]);
    BattlePlannerChecks.Pair(first.RootElement, second.RootElement);
    return;
}
if (args.Length == 4 && args[0] == "--rolling-advice-victory-pair-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    using var baseline = ModelJson.ReadFixture(args[3]);
    RollingAdviceChecks.VictoryPair(source.RootElement, replay.RootElement, baseline.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--tactical-shift-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TacticalShiftChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--tactical-shift-safety-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    TacticalShiftChecks.LethalRestoration(fixture.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--spell-shield-target-only")
{
    using var source = ModelJson.ReadFixture(args[1]);
    using var replay = ModelJson.ReadFixture(args[2]);
    SpellShieldTargetChecks.Native(source.RootElement, replay.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--planner-deployment-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PlannerDeploymentChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--planner-plateau-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    PlannerPlateauChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--deployment-forecast-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleHeuristicChecks.DeploymentForecast(fixture.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] is "--rolling-forecast-only" or "--rolling-player-forecast-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleHeuristicChecks.RollingForecast(fixture.RootElement, args.Length >= 3 ? int.Parse(args[2]) : 256,
        args.Length == 4 ? int.Parse(args[3]) : 2, retainCurrentTurn: args[0] == "--rolling-player-forecast-only");
    return;
}
if (args.Length is 2 or 3 && args[0] == "--heuristic-forecast-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleHeuristicChecks.Forecast(fixture.RootElement, args.Length == 3 ? int.Parse(args[2]) : 2);
    return;
}
if (args.Length == 4 && args[0] == "--battle-planner-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattlePlannerChecks.Native(fixture.RootElement, int.Parse(args[2]), int.Parse(args[3]));
    return;
}
if (args.Length == 2 && args[0] == "--state-key-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleStateKeyChecks.Run(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--natural-ring7-default-planner-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    NaturalRing7TacticsChecks.DefaultBudget(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] is "--tactical-planner-only" or "--natural-ring7-planner-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattlePlannerChecks.TacticalSeed(fixture.RootElement, naturalRing7: args[0] == "--natural-ring7-planner-only");
    return;
}
if (args.Length == 2 && args[0] == "--battle-search-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleSearchChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--battle-frontier-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleSearchChecks.FrontierDiagnostics(fixture.RootElement);
    return;
}
if (args.Length is >= 2 and <= 4 && args[0] == "--rolling-frontier-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleSearchChecks.RollingFrontiers(fixture.RootElement, args.Length >= 3 ? int.Parse(args[2]) : 64,
        args.Length == 4 ? int.Parse(args[3]) : null);
    return;
}

if (args.Length == 2 && args[0] == "--egg-transformation-only")
{
    EggTransformationChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--original-egg-card-only")
{
    OriginalEggCardChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--original-egg-card-delayed-only")
{
    OriginalEggCardChecks.Native(args[1], delayed: true);
    return;
}

if (args.Length == 2 && args[0] == "--unplayed-card-trigger-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleTurnChecks.UnplayedCardTrigger(fixture.RootElement);
    int schema = fixture.RootElement.GetProperty("Schema").GetInt32();
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={schema} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 2 && args[0] == "--unplayed-card-effects-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    BattleTurnChecks.UnplayedCardEffects(fixture.RootElement);
    BattleTurnChecks.Native(fixture.RootElement);
    BattleActionChecks.Native(fixture.RootElement);
    TrainCombatChecks.Native(fixture.RootElement);
    int schema = fixture.RootElement.GetProperty("Schema").GetInt32();
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={schema} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 2 && args[0] == "--remove-all-status-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RemoveAllStatusChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 2 && args[0] == "--explain-frontier")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var rejected = new SortedDictionary<string, int>(StringComparer.Ordinal);
    int decisions = fixture.RootElement.GetProperty("Actions").GetArrayLength();
    foreach (var entry in fixture.RootElement.GetProperty("Actions").EnumerateArray())
    {
        BattleTurnState before = entry.GetProperty("Before").Deserialize<BattleTurnState>()!;
        BattleActionEnumeration frontier = BattleActionModel.EnumerateActions(before);
        foreach (UnsupportedActionAttempt attempt in frontier.UnsupportedAttempts)
        {
            PlayCardAction? action = attempt.Action;
            CardToken? card = action == null ? null : before.Spawn.Train.Context!.Cards.Hand
                .FirstOrDefault(item => item.InstanceId == action.CardInstanceId);
            CardPlayRule? rule = card == null ? null : before.PlayRules!.Cards
                .FirstOrDefault(item => item.DataId == card.DataId);
            string identity = rule?.AssetKey ?? (action?.ActivatorUnitId > 0 ? "<unit ability>" : "<frontier>");
            string key = identity + " | " + attempt.Reason;
            rejected[key] = rejected.TryGetValue(key, out int count) ? count + 1 : 1;
        }
    }
    Console.WriteLine($"ACTION-FRONTIER actionSnapshots={decisions} rejectedKinds={rejected.Count}");
    foreach (var item in rejected) Console.WriteLine($"REJECTED x{item.Value} {item.Key}");
    return;
}

if (args.Length == 1 && args[0] == "--card-cycle-pure")
{
    CardCycleChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--card-cycle-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CardCycleChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--card-spells-pure")
{
    CardSpellChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--card-recursion-pure")
{
    CardRecursionChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--card-recursion-choice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CardRecursionChecks.SearchChoices(fixture.RootElement, "ChooseToDeck");
    return;
}

if (args.Length == 2 && args[0] == "--card-recursion-hand-choice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CardRecursionChecks.SearchChoices(fixture.RootElement, "ChooseToHand");
    return;
}

if (args.Length == 2 && args[0] == "--card-recursion-filter-choice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CardRecursionChecks.SearchChoices(fixture.RootElement, "ChooseToDeck", expectedCandidateCount: 5);
    return;
}

if (args.Length == 2 && args[0] == "--card-recursion-discard-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CardRecursionChecks.SearchChoices(fixture.RootElement, "ChooseToHand", sourceTarget: "Discard");
    return;
}

if (args.Length == 2 && args[0] == "--card-recursion-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CardRecursionChecks.SearchUpgrade(fixture.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--ephemeral-card-routing-pure")
{
    CardModifierChecks.Run();
    CardCycleChecks.Run();
    RelicCardModifierChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--room-combat-only")
{
    RoomCombatChecks.NativeRoomOnly(args[1]);
    return;
}

if (args.Length == 1 && args[0] == "--attack-with-unit-pure")
{
    AttackWithUnitChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--status-per-other-effect-pure")
{
    StatusPerOtherEffectChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--native-spurned")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SpurnedChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--native-spurned-health")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    SpurnedChecks.HealthThreshold(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--native-spurned-battle")
{
    SpurnedChecks.FullBattle(args[1]);
    return;
}

if (args.Length == 1 && args[0] == "--titan-skin-pure")
{
    TitanSkinChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--unit-ability-pure")
{
    UnitAbilityChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--damage-per-hp-pure")
{
    DamagePerHpChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--unit-teleport-pure")
{
    UnitTeleportChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--unit-ability-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    UnitAbilityChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--unit-teleport-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    UnitTeleportChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--equipment-native-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    EquipmentChecks.Native(fixture.RootElement);
    int schema = fixture.RootElement.GetProperty("Schema").GetInt32();
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={schema} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}

if (args.Length == 1 && args[0] == "--relic-floor-capacity-pure")
{
    RelicFloorCapacityChecks.Run();
    RelicResourceChecks.Run();
    RoomCapacityChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--original-floor-capacity-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalFloorCapacityRelicChecks.Native(document.RootElement, required: true, replayBattle: true);
    return;
}

if (args.Length == 2 && args[0] == "--mageblade-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    MagebladeChecks.Native(document.RootElement, required: true);
    return;
}

if (args.Length == 2 && args[0] == "--original-card-play-magic-power-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RelicCardPlayMagicPowerChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-two-charges-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RelicCardPlayCorruptionChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-two-charges-model-only")
{
    RelicCardPlayCorruptionChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-chance-for-spell-weakness-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalChanceForSpellWeaknessChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-chance-for-spell-weakness-model-only")
{
    OriginalChanceForSpellWeaknessChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-chance-to-cleanse-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalChanceToCleanseChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-chance-to-cleanse-model-only")
{
    OriginalChanceToCleanseChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-extra-feed-trigger-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalExtraFeedTriggerChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-extra-feed-trigger-model-only")
{
    OriginalExtraFeedTriggerChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-changed-temp-upgrade-relics-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalChangedTempUpgradeRelicsChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-opening-passive-relics-only")
{
    using var document = MonsterTrain2Poju.Fixtures.FixtureDocument.Read(args[1]);
    OriginalOpeningPassiveRelicsChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-hephs-blueprints-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalHephsBlueprintsChecks.Native(document.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={document.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={document.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-hephs-blueprints-model-only")
{
    OriginalHephsBlueprintsChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-summon-with-avarice-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalSummonWithAvariceChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-summon-with-avarice-model-only")
{
    OriginalSummonWithAvariceChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-card-draw-on-card-play-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RelicCardDrawOnCardPlayChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-carriage-jack-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RelicCardPlayRoomCapacityChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-carriage-jack-model-only")
{
    RelicCardPlayRoomCapacityChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-first-room-attachment-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalFirstRoomAttachmentChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-first-room-attachment-model-only")
{
    RelicRoomAttachmentReplicationChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-start-room-attachment-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalStartRoomAttachmentChecks.Native(document.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={document.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={document.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--installed-inferno-rooms-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    InstalledInfernoRoomChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--relic-card-draw-on-card-play-model-only")
{
    RelicCardDrawOnCardPlayChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-room-entry-status-relics-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalRoomEntryStatusRelicChecks.Native(document.RootElement, required: true);
    return;
}
if (args.Length == 2 && args[0] == "--original-moon-phase-energy-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalMoonPhaseEnergyRelicChecks.Native(document.RootElement);
    Console.WriteLine($"NATIVE-MOON-PHASE-FIXTURE bytes={new FileInfo(args[1]).Length} uniqueNodes={document.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-moon-phase-heal-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalMoonPhaseHealRelicChecks.Native(document.RootElement);
    Console.WriteLine($"NATIVE-MOON-PHASE-HEAL-FIXTURE bytes={new FileInfo(args[1]).Length} uniqueNodes={document.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-moon-phase-status-pure")
{
    OriginalMoonPhaseStatusChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-moon-phase-status-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMoonPhaseStatusChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-upgrade-count-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RelicUpgradeCountChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-healing-power-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalHealingPowerChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-start-combat-energy-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalStartCombatEnergyChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-start-combat-hoard-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalStartCombatHoardChecks.Native(document.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={document.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={document.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-start-combat-hoard-pure")
{
    OriginalStartCombatHoardChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-forge-conservation-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RelicForgeConservationChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-opening-corruption-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RelicOpeningCorruptionChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--campaign-relics-only")
{
    CampaignRelicChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-gold-reward-multiplier-only")
{
    CampaignRelicChecks.GoldMultiplierNative(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-spell-play-thresholds-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalSpellPlayThresholdChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-conduit-relics-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalConduitChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-equipment-growth-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalEquipmentGrowthChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--campaign-drafts-only")
{
    CampaignDraftChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--campaign-post-battle-only")
{
    CampaignPostBattleChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--campaign-battle-resources-only")
{
    CampaignBattleResourceChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--campaign-battle-resource-natural-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CampaignBattleResourceChecks.Natural(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-health-choice-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalHealthChoiceChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-after-draw-generation-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalAfterDrawGenerationChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-add-snack-on-kill-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalAddSnackOnKillChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-final-ending-artifact-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFinalEndingArtifactChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-balatro-event-yorick-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBalatroEventYorickChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-balatro-event-cavendish-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBalatroEventCavendishChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-garfield-box-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalGarfieldBoxRandomCardChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-part-factory-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPartFactoryChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-big-damage-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBigDamageFromManyMorselsChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-big-damage-replay-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalBigDamageFromManyMorselsChecks.Replay(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-early-discard-energy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalEarlyDiscardEnergyChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-early-discard-energy-pure")
{
    OriginalEarlyDiscardEnergyChecks.Run();
    HandRemovalChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--original-extract-for-ember-and-echos-pure")
{
    OriginalExtractForEmberAndEchosChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-extract-for-ember-and-echos-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalExtractForEmberAndEchosChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-cheaper-spell-cost-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalCheaperSpellCostChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-cheaper-spell-cost-pure")
{
    OriginalCheaperSpellCostChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--original-moon-phase-hand-upgrade-pure")
{
    OriginalMoonPhaseRoomsGainMagicPowerChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-affordable-nonplayable-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalAffordableNonPlayableChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--nonplayable-card-witness-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMoonPhaseRoomsGainMagicPowerChecks.NonPlayableWitness(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-moon-phase-hand-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalMoonPhaseRoomsGainMagicPowerChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--original-propagate-on-status-effect-applied-pure")
{
    OriginalPropagateOnStatusEffectAppliedChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-propagate-on-status-effect-applied-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalPropagateOnStatusEffectAppliedChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--relic-first-card-cost-pure")
{
    RelicFirstCardCostChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--relic-pyre-card-cost-pure")
{
    RelicPayCardCostWithPyreHealthChecks.Run();
    return;
}
if ((args.Length == 2 || args.Length == 3 && args[2] == "--isolated-preview") && args[0] == "--original-pyre-health-card-cost-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicPayCardCostWithPyreHealthChecks.Native(fixture.RootElement, requireIsolatedPreview: args.Length == 3);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-first-card-cost-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    RelicFirstCardCostChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 1 && args[0] == "--original-rebalance-valor-pure")
{
    OriginalRebalanceValorChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-rebalance-valor-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalRebalanceValorChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-unit-resources-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalUnitResourceChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-opening-draw-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalOpeningDrawChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--campaign-purge-gold-only")
{
    CampaignPurgeGoldChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--campaign-draft-enhancer-count-only")
{
    CampaignDraftEnhancerCountChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--campaign-deck-copy-only")
{
    CampaignDeckCopyChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-null-relic-only")
{
    OriginalNullRelicChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--original-turn-draw-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalTurnDrawChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-unit-phase-upgrades-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalUnitPhaseUpgradeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-solo-unit-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalSoloUnitUpgradeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-front-room-health-upgrade-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFrontRoomHealthUpgradeChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-champion-start-turn-heal-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalChampionStartTurnHealChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-nims-oath-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalNimsOathChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-judges-scales-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalJudgesScalesChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-no-upgrade-card-cost-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalNoUpgradeCardCostChecks.Native(fixture.RootElement);
    Console.WriteLine($"NATIVE-FIXTURE-METADATA schema={fixture.RootElement.GetProperty("Schema").GetInt32()} bytes={new FileInfo(args[1]).Length} uniqueNodes={fixture.UniqueNodeCount}");
    return;
}
if (args.Length == 2 && args[0] == "--original-combat-trigger-relics-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalCombatTriggerBatchChecks.Native(document.RootElement);
    return;
}
if (args.Length == 1 && args[0] == "--campaign-relics-pure")
{
    CampaignRelicChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--original-more-spikes-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalMoreSpikesChecks.Native(document.RootElement);
    BattleTurnChecks.Native(document.RootElement);
    BattleActionChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-stealth-slay-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalStealthSlayChecks.Native(document.RootElement);
    BattleTurnChecks.Native(document.RootElement);
    BattleActionChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-relic-count-attack-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalRelicCountAttackChecks.Native(document.RootElement);
    BattleTurnChecks.Native(document.RootElement);
    BattleActionChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-card-attack-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RelicCardAttackChecks.Native(document.RootElement);
    return;
}

if (args.Length == 1 && args[0] == "--mageblade-pure")
{
    BattleActionChecks.MagebladeStartingStatusSummon();
    StatusAttackDamageChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--relic-magic-power-pure")
{
    RelicMagicPowerChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--relic-card-play-magic-power-pure")
{
    RelicCardPlayMagicPowerChecks.Run();
    RelicCardDrawOnCardPlayChecks.Run();
    RelicCardPlayRoomCapacityChecks.Run();
    RelicRoomAttachmentReplicationChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--relic-card-attack-pure")
{
    RelicCardAttackChecks.Run();
    RelicUpgradeCountChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--relic-room-entry-status-pure")
{
    RelicRoomEntryStatusChecks.Run();
    return;
}
if (args.Length == 1 && args[0] == "--spell-weakness-pure")
{
    SpellWeaknessChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--gold-pyre-pure")
{
    GoldPyreChecks.Run();
    PyreGoldSpellChecks.Run();
    RelicResourceChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--pyre-resource-refresh-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    PyreResourceRefreshChecks.Native(document.RootElement, required: true, replayBattle: true);
    return;
}

if (args.Length == 1 && args[0] == "--relic-resources-pure")
{
    RelicResourceChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--original-equilibrius-draw-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    RelicResourceChecks.NativeEquilibriusDraw(document.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--original-resource-relics-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalResourceRelicBatchChecks.Native(document.RootElement, required: true, replayBattle: true);
    return;
}

if (args.Length == 1 && args[0] == "--relic-status-decay-pure")
{
    RelicStatusDecayChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--original-decay-relics-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalDecayRelicBatchChecks.Native(document.RootElement, required: true, replayBattle: true);
    return;
}

if (args.Length == 1 && args[0] == "--relic-lifecycle-pure")
{
    RelicCharacterTriggerChecks.Run();
    RevivalChecks.Run();
    UnitAbilityChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--relic-unit-upgrade-triggers-pure")
{
    RelicUnitUpgradeTriggerChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--relic-status-magnitudes-pure")
{
    RelicStatusMagnitudeChecks.Run();
    StatusAttackDamageChecks.Run();
    return;
}

if (args.Length == 1 && args[0] == "--relic-status-stacks-pure")
{
    RelicStatusStackChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--original-room-status-spells-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalRoomStatusSpellsChecks.Check(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-double-status-effects-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalDoubleStatusEffectsChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-double-friendly-health-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalDoubleFriendlyHealthChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-pyre-steward-damage-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalPyreStewardDamageChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-both-sides-units-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalBothSidesUnitsChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-shuffle-units-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalShuffleUnitsChecks.Native(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-moon-status-magnitude-deployment-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalStatusMagnitudeDeploymentChecks.Check(document.RootElement);
    return;
}

if (args.Length == 2 && args[0] is "--original-status-magnitude-witness-only" or "--original-moon-status-magnitude-witness-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalStatusMagnitudeWitnessChecks.Check(document.RootElement, moon: args[0] == "--original-moon-status-magnitude-witness-only");
    return;
}
if (args.Length == 2 && args[0] == "--original-heal-on-ascend-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalHealOnAscendChecks.Check(document.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-magnitude-relics-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalMagnitudeRelicBatchChecks.Native(document.RootElement, required: true, replayBattle: true);
    return;
}

if (args.Length == 2 && args[0] == "--original-lifecycle-relics-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalLifecycleRelicBatchChecks.Native(document.RootElement, required: true, replayBattle: true);
    return;
}

if (args.Length == 2 && args[0] == "--original-status-relics-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalStatusRelicBatchChecks.Native(document.RootElement, required: true);
    return;
}

if (args.Length == 3 && args[0] == "--original-trigger-relics-combined")
{
    using var deaths = ModelJson.ReadFixture(args[1]);
    using var shifts = ModelJson.ReadFixture(args[2]);
    OriginalTriggerRelicBatchChecks.Combined(deaths.RootElement, shifts.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--original-trigger-relics-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    OriginalTriggerRelicBatchChecks.Native(document.RootElement, required: true);
    return;
}

if (args.Length == 1 && args[0] == "--relic-triggers-pure")
{
    RelicCharacterTriggerChecks.Run();
    RelicSpawnStatusChecks.Run();
    TriggeredStatusTransferChecks.Run();
    RelicCardlessUpgradeChecks.Run();
    return;
}

if (args.Length == 2 && args[0] == "--original-unit-relics-only")
{
    using var relicDocument = ModelJson.ReadFixture(args[1]);
    OriginalUnitRelicBatchChecks.Native(relicDocument.RootElement, required: true);
    return;
}

if (args.Length == 1 && args[0] == "--typed-draw-pure")
{
    TypedDrawChecks.Run();
    CardMagicPowerChecks.Run();
    CardExhaustChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--typed-draw-only")
{
    using var typedDocument = ModelJson.ReadFixture(args[1]);
    TypedDrawNativeChecks.Native(typedDocument.RootElement, required: true);
    return;
}

if (args.Length == 1 && args[0] == "--sacrifice-pure")
{
    SacrificeChecks.Run();
    Console.WriteLine("SACRIFICE-PURE-CHECKS PASS");
    return;
}
if (args.Length == 2 && args[0] == "--native-actions-only")
{
    using var actionDocument = ModelJson.ReadFixture(args[1]);
    BattleActionChecks.Native(actionDocument.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--heavenfall-focus-prefix-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    HeavenfallFocusChecks.Prefix(document.RootElement);
    return;
}
if (args.Length >= 3 && args[0] == "--game231-recorded-chain-triage")
{
    Game231RecordedChainTriage.Run(args[1], args[2], args[3..]);
    return;
}
if (args.Length >= 4 && args[0] == "--register-game231-native-battle")
{
    NativeBattleRegistration.Run(args[1], args[2], args[3], args[4..]);
    return;
}
if ((args.Length == 2 || args.Length == 3 && args[2] == "--frontiers") && args[0] == "--recorded-chain-diagnose")
{
    using var chainDocument = ModelJson.ReadFixture(args[1]);
    RecordedBattleChecks.Native(chainDocument.RootElement);
    if (args.Length == 3)
    {
        if (chainDocument.RootElement.GetProperty("Actions").GetArrayLength() > 0)
            BattleSearchChecks.RecordedFrontiers(chainDocument.RootElement, requireZeroUnsupported: true);
        BattleSearchChecks.RecordedEndTurnFrontiers(chainDocument.RootElement, choiceBudget: 64);
        Console.WriteLine("NATIVE-RECORDED-END-TURN-FRONTIERS PASS.");
    }
    Console.WriteLine("RECORDED-CHAIN-DIAGNOSTIC: replay used the archived native input and successor snapshots.");
    return;
}
if (args.Length == 2 && args[0] == "--recorded-decision-diagnose")
{
    using var document = ModelJson.ReadFixture(args[1]);
    if (!RecordedBattleChecks.DiagnoseDecisions(document.RootElement)) Environment.ExitCode = 1;
    return;
}
if (args.Length == 2 && args[0] == "--recorded-frontier-diagnose")
{
    using var document = ModelJson.ReadFixture(args[1]);
    if (!BattleSearchChecks.DiagnoseRecordedFrontiers(document.RootElement, choiceBudget: 64)) Environment.ExitCode = 1;
    return;
}
if (args.Length == 3 && args[0] == "--native-region-alternate-only")
{
    RegionRunAlternateChecks.Native(args[1], args[2]);
    return;
}
if (args.Length == 2 && args[0] == "--choose-discard-only")
{
    using var choiceDocument = ModelJson.ReadFixture(args[1]);
    ChooseDiscardChecks.Native(choiceDocument.RootElement);
    return;
}
if (args.Length == 3 && args[0] == "--grow-room-smelt-only")
{
    using var query = ModelJson.ReadFixture(args[1]);
    using var battle = ModelJson.ReadFixture(args[2]);
    GrowRoomSmeltChecks.Native(query.RootElement, battle.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-smelt-ember-only")
{
    using var smeltDocument = ModelJson.ReadFixture(args[1]);
    ChooseDiscardChecks.NativeSmeltRelic(smeltDocument.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--choose-discard-others-only")
{
    using var choiceDocument = ModelJson.ReadFixture(args[1]);
    ChooseDiscardChecks.NativeOthers(choiceDocument.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--forge-points-only")
{
    using var forgeDocument = ModelJson.ReadFixture(args[1]);
    ForgePointsChecks.Native(forgeDocument.RootElement, required: true);
    return;
}
if (args.Length == 2 && args[0] == "--relic-card-modifiers-only")
{
    using var relicDocument = ModelJson.ReadFixture(args[1]);
    RelicCardModifierChecks.Native(relicDocument.RootElement, required: true);
    return;
}
if (args.Length == 2 && args[0] == "--relic-card-upgrades-only")
{
    RelicCardUpgradeChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--branch-card-masks-only")
{
    using var branchDocument = ModelJson.ReadFixture(args[1]);
    CardBranchMaskChecks.Native(branchDocument.RootElement, required: true);
    return;
}
if (args.Length == 1 && args[0] == "--card-upgrade-lifecycle-pure")
{
    CardUpgradeLifecycleChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--card-upgrade-lifecycle-only")
{
    CardUpgradeLifecycleChecks.Native(args[1]);
    return;
}
if (args.Length == 1 && args[0] == "--owned-card-mask-pure")
{
    CardOwnedMaskChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--owned-card-mask-only")
{
    CardOwnedMaskChecks.Native(args[1]);
    return;
}
if (args.Length == 1 && args[0] == "--card-status-composition-pure")
{
    CardStatusCompositionChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--card-status-composition-only")
{
    CardStatusCompositionChecks.Native(args[1]);
    return;
}
if (args.Length == 1 && args[0] == "--trait-composition-pure")
{
    CardTraitCompositionChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--trait-composition-only")
{
    CardTraitCompositionChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--modifier-overflow-only")
{
    CardModifierOverflowChecks.Native(args[1]);
    return;
}

if (args.Length == 1 && args[0] == "--upgrade-mask-pure")
{
    CardUpgradeMaskChecks.Run();
    return;
}
if (args.Length == 2 && args[0] == "--upgrade-mask-only")
{
    CardUpgradeMaskChecks.Run();
    CardUpgradeMaskChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--physical-decision-only")
{
    using var document = ModelJson.ReadFixture(args[1]);
    var physicalRoot = document.RootElement;
    if (physicalRoot.GetProperty("CaptureFailures").GetInt32() != 0 || physicalRoot.GetProperty("Pending").GetInt32() != 0 ||
        physicalRoot.GetProperty("DecisionSpawnPoints").GetArrayLength() == 0)
        throw new InvalidDataException("Physical decision mappings are incomplete.");
    BattleSpawnPointChecks.DecisionReferences(physicalRoot);
    return;
}
if (args.Length == 2 && args[0] == "--physical-plane-only")
{
    PhysicalPlaneChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--preview-birth-only")
{
    PreviewBirthChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--preview-reference-only")
{
    PreviewReferenceChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--enchantment-summon-only")
{
    EnchantmentSummonChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--character-removal-only")
{
    CharacterRemovalChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--enchantment-source-order-only")
{
    EnchantmentSourceOrderChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--enchantment-world-only")
{
    EnchantmentWorldChecks.Native(args[1]);
    return;
}
if (args.Length == 2 && args[0] == "--enchantment-combat-only")
{
    EnchantmentCombatChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--enchantment-lifecycle-only")
{
    EnchantmentLifecycleChecks.Native(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--hero-copy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (fixture.RootElement.GetProperty("ModifierScenario").GetString() != "hero-copy" ||
        fixture.RootElement.GetProperty("HeroCopyOperations").GetArrayLength() == 0)
        throw new InvalidDataException("The requested fixture has no hero-copy observations.");
    HeroCopyChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--unit-copy-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (fixture.RootElement.GetProperty("ModifierScenario").GetString() != "unit-copy" ||
        fixture.RootElement.GetProperty("UnitCopyOperations").GetArrayLength() == 0)
        throw new InvalidDataException("The requested fixture has no paid unit-copy observations.");
    UnitCopyChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--unit-clone-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (fixture.RootElement.GetProperty("ModifierScenario").GetString() is not ("unit-clone" or "spawn-status-relics-clones" or "spawn-status-relics-mixed-cardless-order" or "spawn-status-relics-team-wide") ||
        fixture.RootElement.GetProperty("UnitCloneOperations").GetArrayLength() == 0)
        throw new InvalidDataException("The requested fixture has no ordinary clone observations.");
    UnitCloneChecks.Native(fixture.RootElement);
    RelicSpawnStatusChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--bump-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (fixture.RootElement.GetProperty("ModifierScenario").GetString() != "bump" ||
        fixture.RootElement.GetProperty("BumpOperations").GetArrayLength() == 0)
        throw new InvalidDataException("The requested fixture has no native Bump observations.");
    BumpChecks.Native(fixture.RootElement);
    RelicFloorTransitionDamageChecks.Native(fixture.RootElement);
    OriginalPyregelOnAscendChecks.Native(fixture.RootElement);
    BattleActionChecks.Native(fixture.RootElement);
    return;
}

if (args.Length == 2 && args[0] == "--ability-incant-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (fixture.RootElement.GetProperty("ModifierScenario").GetString() != "ability-incant" ||
        fixture.RootElement.GetProperty("CaptureFailures").GetInt32() != 0 || fixture.RootElement.GetProperty("Pending").GetInt32() != 0)
        throw new InvalidDataException("The requested fixture has no complete native relic ability Incant observations.");
    RelicChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--relic-spawn-status-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    if (fixture.RootElement.GetProperty("ModifierScenario").GetString() is not ("spawn-status-relics" or "spawn-status-relics-clones" or "spawn-status-relics-mixed-cardless-order" or "spawn-status-relics-stealth-waxers" or "spawn-status-relics-team-wide" or "spawn-status-relics-tuned-gear" or "spawn-status-relics-egg-hatch" or "spawn-status-relics-boss-mute" or "spawn-status-relics-combat"))
        throw new InvalidDataException("The requested fixture has no native relic spawn status observations.");
    RelicSpawnStatusChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-first-imp-bonus-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFirstImpBonusChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--original-first-imp-bonus-diagnose")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    OriginalFirstImpBonusChecks.Diagnose(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--covenant-character-filter-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    CovenantCharacterFilterChecks.Native(fixture.RootElement);
    return;
}
if (args.Length == 2 && args[0] == "--incant-only")
{
    using var fixture = ModelJson.ReadFixture(args[1]);
    var observed = fixture.RootElement;
    if (observed.GetProperty("ModifierScenario").GetString() is not ("incant" or "incant-thresholds" or "incant-relic" or "incant-relic-combined") ||
        observed.GetProperty("CaptureFailures").GetInt32() != 0 || observed.GetProperty("Pending").GetInt32() != 0)
        throw new InvalidDataException("The requested fixture has no complete native Incant observations.");
    IncantChecks.Native(observed);
    TriggerCountChecks.Native(observed);
    return;
}

if (args.Length > 0 && args[0].StartsWith("--", StringComparison.Ordinal))
{
    Console.Error.WriteLine($"Unknown ModelChecks option or arguments: {args[0]}");
    Environment.ExitCode = 2;
    return;
}

const string steward = "d14a50f3-728d-43e1-87f0-ef1b013f6678";
FixtureArchiveChecks.Run();
var input = new CombatProjectionData
{
    Scenario = "Level1BattleJunker",
    Turn = 0,
    Energy = 4,
    PyreHealth = 80,
    PyreMaxHealth = 80,
    GameplayRng = "fixed-seed",
    Hand = [new CardToken(1, steward), new CardToken(2, steward)],
    Draw = [new CardToken(3, "other")],
    DiscardBuffer = [new CardToken(4, "buffered")],
    Monsters = [new UnitToken(10, "PyreHeartStarter", 3, 0, 45, 80, 80, 0, "")],
    Rooms =
    [
        new RoomToken(0, 0, 5, 0, 0, 5, 0, 0),
        new RoomToken(3, 0, 5, 0, 0, 5, 0, 0)
    ]
};
var root = new CombatProjection(input);
input.Hand.Clear();
Check(root.Hand.Count == 2, "Capture did not isolate the caller's list.");

var errors = new ConcurrentQueue<string>();
Parallel.For(0, 32, index =>
{
    int handIndex = index % 2;
    int playedId = handIndex + 1;
    ModelStep step = SimpleUnitPlayModel.Apply(root,
        new SimpleUnitPlay(handIndex, playedId, 0, 1, 3, "TrainStewardBig", 8, 25));
    CombatProjection? branch = step.State;
    if (branch == null || branch.Energy != 3 || branch.Hand.Count != 1 ||
        branch.Hand[0].InstanceId == playedId || branch.Draw[0].InstanceId != 3 ||
        branch.DiscardBuffer.Count != 1 || branch.DiscardBuffer[0].InstanceId != 4 ||
        branch.Monsters.Count != 2 || branch.Monsters[1].InstanceId != 11 ||
        branch.Monsters[1].Health != 25 || branch.Rooms[0].MonsterCapacity != 3 ||
        branch.Rooms[0].MonsterNextSpawn != 0 || branch.GameplayRng != "fixed-seed")
    {
        errors.Enqueue("Branch " + index + " differed from the expected isolated transition.");
    }
});
Check(errors.IsEmpty, string.Join(" ", errors));
Check(root.Hand.Count == 2 && root.Energy == 4 && root.Monsters.Count == 1 &&
    root.Rooms[0].MonsterCapacity == 0, "A branch mutated its parent.");
Check(!SimpleUnitPlayModel.Apply(root,
    new SimpleUnitPlay(0, 2, 0, 1, 3, "TrainStewardBig", 8, 25)).Supported,
    "A different identical card instance was accepted.");
var lowEnergy = new CombatProjection(new CombatProjectionData
{
    Scenario = "Level1BattleJunker",
    Turn = 0,
    Energy = 0,
    Hand = [new CardToken(1, steward)],
    Rooms = [new RoomToken(0, 0, 5, 0, 0, 5, 0, 0),
        new RoomToken(3, 0, 5, 0, 0, 5, 0, 0)]
});
Check(!SimpleUnitPlayModel.Apply(lowEnergy,
    new SimpleUnitPlay(0, 1, 0, 1, 3, "TrainStewardBig", 8, 25)).Supported,
    "An unaffordable action was accepted.");
var unknownCard = new CombatProjection(new CombatProjectionData
{
    Scenario = "Level1BattleJunker",
    Turn = 0,
    Energy = 4,
    Hand = [new CardToken(5, "unknown-card")],
    Rooms = [new RoomToken(0, 0, 5, 0, 0, 5, 0, 0),
        new RoomToken(3, 0, 5, 0, 0, 5, 0, 0)]
});
Check(!SimpleUnitPlayModel.Apply(unknownCard,
    new SimpleUnitPlay(0, 5, 0, 1, 3, "TrainStewardBig", 8, 25)).Supported,
    "An unknown card was accepted as a simple unit play.");
Console.WriteLine("MODEL-CHECKS PASS: independent branches, card identity, and unsupported actions.");
CardCycleChecks.Run();
BonusDrawChecks.Run();
RoomCapacityChecks.Run();
CombatEffectChecks.Run();
StatusRegistryChecks.Run();
StatusCallbackChecks.Run();
PurifyChecks.Run();
IncantChecks.Run();
PersistentEnchantmentChecks.Run();
PreviewCopyChecks.Run();
ContextReferenceChecks.Run();
UnitUpgradeCallbackChecks.Run();
RetainedCallbackChecks.Run();
ConditionalTriggerChecks.Run();
TriggerRepeatChecks.Run();
CompanionBossChecks.Run();
SentryChecks.Run();
AbilityCooldownChecks.Run();
AbilityLifecycleChecks.Run();
AbilityEffectChecks.Run();
AbilityUpgradeChecks.Run();
HordeStatChecks.Run();
HordeStatusChecks.Run();
HordeMergeChecks.Run();
HarvestChecks.Run();
RevivalChecks.Run();
HordeRemovalChecks.Run();
HordeDeathChecks.Run();
AbilityCardChecks.Run();
StatusUpgradeChecks.Run();
OverhealChecks.Run();
RoomCorruptionChecks.Run();
MoonPhaseTransitionChecks.Run();
OriginalMoonPhaseStatusChecks.Run();
ScorchStatusChecks.Run();
UnitAbilityChecks.Run();
RelicChecks.Run();
TriggerCountChecks.Run();
RelicCardlessUpgradeChecks.Run();
RelicSpawnStatusChecks.Run();
RelicCharacterTriggerChecks.Run();
TriggeredStatusTransferChecks.Run();
RelicUnitUpgradeTriggerChecks.Run();
CovenantCharacterFilterChecks.Run();
RelicCardModifierChecks.Run();
RelicCardTypeCostChecks.Run();
ConserveEmberChecks.Run();
    RelicCardAttackChecks.Run();
RelicUpgradeCountChecks.Run();
RelicMagicPowerChecks.Run();
RelicCardPlayMagicPowerChecks.Run();
RelicCardDrawOnCardPlayChecks.Run();
RelicCardPlayRoomCapacityChecks.Run();
RelicRoomAttachmentReplicationChecks.Run();
RelicStatusStackChecks.Run();
OriginalRageOnBurnoutStackLossChecks.Run();
OriginalPyreRevengeChecks.Run();
RelicStatusMagnitudeChecks.Run();
TitanSkinChecks.Run();
DamageOverflowChecks.Run();
RelicStatusDecayChecks.Run();
RelicResourceChecks.Run();
OriginalEarlyDiscardEnergyChecks.Run();
OriginalCheaperSpellCostChecks.Run();
OriginalMoonPhaseRoomsGainMagicPowerChecks.Run();
OriginalPropagateOnStatusEffectAppliedChecks.Run();
RelicFirstCardCostChecks.Run();
RelicPayCardCostWithPyreHealthChecks.Run();
OriginalNefariousOverflowChecks.Run();
OriginalUncontrolledGroupChecks.Run();
OriginalCopyFirstSpellChecks.Run();
OriginalCopyFirstConsumeChecks.Run();
OriginalCopyConsumedCardChecks.Run();
OriginalMothersRemnant3Checks.Run();
OriginalTribouletChecks.Run();
RelicCardDamageStatusChecks.Run();
RelicDeckTurnDrawChecks.Run();
RelicCardPlayDamageChecks.Run();
RelicConsumeDamageChecks.Run();
RelicEatenDamageChecks.Run();
OriginalMoreCapacityChecks.Run();
RelicBurnoutDamageChecks.Run();
RelicHealDamageChecks.Run();
OriginalKillAttackChecks.Run();
OriginalSpawnSilenceChecks.Run();
OriginalFreezeReduceCostChecks.Run();
OriginalRandomFreezeChecks.Run();
OriginalRandomHandUpgradeChecks.Run();
OriginalStartTurnPropagationChecks.Run();
OriginalMooncycleFaeChecks.Run();
OriginalRandomDrawCostChecks.Run();
OriginalSuppressExhaustChecks.Run();
OriginalExpensiveCardUpgradeChecks.Run();
OriginalWolosBloodletterChecks.Run();
OriginalCardTypeSequenceChecks.Run();
OriginalWhelpCooldownChecks.Run();
OriginalSpawnRetreatChecks.Run();
OriginalGrosMichelChecks.Run();
OriginalBoneDogChecks.Run();
OriginalDecayDeathChecks.Run();
OriginalOpeningMorselsChecks.Run();
OriginalOpeningDeckSpawnChecks.Run();
RelicMonsterSpellTargetingChecks.Run();
RelicFloorTransitionDamageChecks.Run();
OriginalCardDrawOnHealChecks.Run();
OriginalBrokenRailChecks.Run();
RelicFloorCapacityChecks.Run();
StatusAttackDamageChecks.Run();
TypedDrawChecks.Run();
CardMagicPowerChecks.Run();
CardExhaustChecks.Run();
CardUpgradeMaskChecks.Run();
CardTraitCompositionChecks.Run();
CardStatusCompositionChecks.Run();
CardOwnedMaskChecks.Run();
CardUpgradeLifecycleChecks.Run();
BattleStatisticsChecks.Run();
StatisticOverflowChecks.Run();
StatisticZeroIncrementChecks.Run();
StatisticCacheChecks.Run();
StatisticQueryChecks.Run();
DamageScalingChecks.Run();
StatusScalingChecks.Run();
DynamicStatisticChecks.Run();
EnergyChecks.Run();
ForgePointsChecks.Run();
CardCostChecks.Run();
CardModifierChecks.Run();
TerminalSpellChecks.Run();
UnitModifierChecks.Run();
UnitUpgradeScalingChecks.Run();
UnitTriggerUpgradeChecks.Run();
SpawnTriggerChecks.Run();
UnitTurnBeginChecks.Run();
TeamTurnBeginChecks.Run();
PreHandDiscardChecks.Run();
PreCombatChecks.Run();
TriggeredHealingChecks.Run();
PostCombatHealingChecks.Run();
TriggeredDamageChecks.Run();
DamageDeathQueueChecks.Run();
TerminalDeathChecks.Run();
HitKillChecks.Run();
DyingUpgradeChecks.Run();
AttackTriggerChecks.Run();
TriggeredStatusChecks.Run();
ConditionalNoPlayerUnitChecks.Run();
SelfAttackStatusChecks.Run();
HandUpgradeChecks.Run();
HealingChecks.Run();
GoldRewardChecks.Run();
CampaignRelicChecks.Run();
HealingTriggerChecks.Run();
TriggerUpgradeChecks.Run();
EnemySpawningChecks.Run();
BattleActionChecks.Run();
TacticalTargetChecks.Run();
SelectionStateChecks.Run();
EndlessReturnChecks.Run();
DecisionReferenceChecks.Run();
UnitIdentityChecks.Run();
CardSpellChecks.Run();
CardRecursionChecks.Run();
AttackWithUnitChecks.Run();
SacrificeChecks.Run();
RoomSpellChecks.Run();
StatusPerOtherEffectChecks.Run();
RandomSpellChecks.Run();
RandomStatusChecks.Run();
TrainSpellChecks.Run();
CrossRoomSpellChecks.Run();
UnitAttackChecks.Run();
UnitHealthChecks.Run();
NumericRangeChecks.Run();
TargetFilterChecks.Run();
DrawSpellChecks.Run();
HandRemovalChecks.Run();
RandomDiscardChecks.Run();
SharedPileChecks.Run();
CardGenerationChecks.Run();
CloneUpgradeRefreshChecks.Run();
TrainCombatChecks.Run();
foreach (string path in args.Where(path => path.Contains("full-battle-original-conduit-relics-physical", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OriginalConduitChecks.Native(fixture.RootElement);
}
// This partial failure archive is checked as observed successors below; it
// intentionally has no accepted terminal battle or historical forecast.
foreach (string path in args.Where(path => Path.GetFileName(path) is
    "player-endless-spell-routing-calibration.mt2f" or "player-endless-spell-routing-replay-calibration.mt2f"))
{
    using var observation = ModelJson.ReadFixture(path);
    EndlessSpellRoutingChecks.Native(observation.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is
    "player-feeding-spell-routing-calibration.mt2f" or "player-feeding-spell-routing-replay-calibration.mt2f"))
{
    using var observation = ModelJson.ReadFixture(path);
    FeedingSpellRoutingChecks.Native(observation.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).Replace("-replay-calibration.mt2f", "-calibration.mt2f", StringComparison.Ordinal) is
    "player-authored-consume-copy-calibration.mt2f" or "player-ephemeral-copy-full-hand-calibration.mt2f" or
    "player-ephemeral-copy-hand-space-calibration.mt2f").Select(path => ModelJson.RelatedFixture(path,
        Path.GetFileName(path).Replace("-replay-calibration.mt2f", "-calibration.mt2f", StringComparison.Ordinal))).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        Path.GetFileName(path).Replace("-calibration.mt2f", "-replay-calibration.mt2f", StringComparison.Ordinal)));
    AuthoredConsumeCopyChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-dead-caster-status-calibration.mt2f" or
    "player-dead-caster-status-replay-calibration.mt2f").Select(path => ModelJson.RelatedFixture(path,
        "player-dead-caster-status-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-dead-caster-status-replay-calibration.mt2f"));
    DeadCasterStatusChecks.Pair(source.RootElement, replay.RootElement);
    TacticalTargetChecks.NativeAbilityBoundary(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-ability-attack-compaction-calibration.mt2f" or
    "player-ability-attack-compaction-replay-calibration.mt2f").Select(path => ModelJson.RelatedFixture(path,
        "player-ability-attack-compaction-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-ability-attack-compaction-replay-calibration.mt2f"));
    AbilityAttackCompactionChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-heal-growth-record-calibration.mt2f" or
    "player-heal-growth-record-replay-calibration.mt2f").Select(path => ModelJson.RelatedFixture(path,
        "player-heal-growth-record-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-heal-growth-record-replay-calibration.mt2f"));
    HealGrowthRecordChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-recursion-target-text-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-recursion-target-text-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-recursion-target-text-replay-calibration.mt2f"));
    RecursionTargetTextChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-friendly-relic-piercing-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-friendly-relic-piercing-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-friendly-relic-piercing-replay-calibration.mt2f"));
    FriendlyRelicPiercingChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-restricted-return-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-restricted-return-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-restricted-return-replay-calibration.mt2f"));
    CorruptRestrictedStateChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-restricted-holdover-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-restricted-holdover-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-restricted-holdover-replay-calibration.mt2f"));
    CorruptRestrictedStateChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-restricted-state-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-restricted-state-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-restricted-state-replay-calibration.mt2f"));
    CorruptRestrictedStateChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-terminal-enemy-slot-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-terminal-enemy-slot-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-terminal-enemy-slot-replay-calibration.mt2f"));
    TerminalEnemySlotChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-terminal-enemy-slot-calibration.mt2f"))
    TerminalEnemySlotChecks.Stages(path);
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-attachment-reinstall-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-attachment-reinstall-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-attachment-reinstall-replay-calibration.mt2f"));
    AttachmentReinstallChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-unstable-revival-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-unstable-revival-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unstable-revival-replay-calibration.mt2f"));
    UnstableRevivalChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-moon-silence-shift-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-moon-silence-shift-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moon-silence-shift-replay-calibration.mt2f"));
    MoonSilenceShiftChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-juice-purifying-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-triple-juice-purifying-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-purifying-replay-calibration.mt2f"));
    using var cast = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-purifying-cast-calibration.mt2f"));
    using var castReplay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-purifying-cast-replay-calibration.mt2f"));
    TripleJuicePurifyingCleanseChecks.Native(source.RootElement, replay.RootElement);
    TripleJuicePurifyingCleanseChecks.Cast(cast.RootElement, castReplay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lazarus-juice-multi-conduit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-lazarus-juice-multi-conduit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var cast = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lazarus-juice-multi-conduit-cast-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lazarus-juice-multi-conduit-cast-replay-calibration.mt2f"));
    LazarusJuiceMultiConduitChecks.Native(source.RootElement, cast.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-eaten-unstable-shield-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-eaten-unstable-shield-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-eaten-unstable-shield-replay-calibration.mt2f"));
    EatenUnstableChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-status-callback-room-sync-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-status-callback-room-sync-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-status-callback-room-sync-replay-calibration.mt2f"));
    StatusCallbackRoomSyncChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-ephemeral-consume-order-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-ephemeral-consume-order-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-ephemeral-consume-order-replay-calibration.mt2f"));
    EphemeralConsumeOrderChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-generated-discard-guard-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-generated-discard-guard-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-generated-discard-guard-replay-calibration.mt2f"));
    GeneratedDiscardGuardChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-boss-preview-test-rng-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-boss-preview-test-rng-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-boss-preview-test-rng-replay-calibration.mt2f"));
    BossPreviewTestRngChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-pyre-payment-world-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-pyre-payment-world-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pyre-payment-world-replay-calibration.mt2f"));
    PyrePaymentWorldChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-draft-upgrade-combat-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-draft-upgrade-combat-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-draft-upgrade-combat-replay-calibration.mt2f"));
    DraftUpgradeCombatChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-post-battle-reward-combat-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-post-battle-reward-combat-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-post-battle-reward-combat-replay-calibration.mt2f"));
    PostBattleRewardCombatChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-teleport-adjacent-order-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-teleport-adjacent-order-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-teleport-adjacent-order-replay-calibration.mt2f"));
    TeleportAdjacentOrderChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-justcause-monster-spell-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-justcause-monster-spell-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-justcause-monster-spell-replay-calibration.mt2f"));
    JustCauseMonsterSpellChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-liquid-courage-recast-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-liquid-courage-recast-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-liquid-courage-recast-replay-calibration.mt2f"));
    LiquidCourageRecastChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-monster-spell-no-teammates-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-monster-spell-no-teammates-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-monster-spell-no-teammates-replay-calibration.mt2f"));
    MonsterSpellNoTeammatesChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fracture-recast-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-fracture-recast-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fracture-recast-replay-calibration.mt2f"));
    FractureRecastChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-x-room-status-policy-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-x-room-status-policy-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-x-room-status-policy-replay-calibration.mt2f"));
    XRoomStatusPolicyChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-zero-energy-x-policy-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-zero-energy-x-policy-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-zero-energy-x-policy-replay-calibration.mt2f"));
    ZeroEnergyXPolicyChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-unobserved-preview-birth-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-unobserved-preview-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unobserved-preview-birth-replay-calibration.mt2f"));
    UnobservedPreviewBirthChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-room-death-preview-identity-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-room-death-preview-identity-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-room-death-preview-identity-replay-calibration.mt2f"));
    RoomDeathPreviewIdentityChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-moonbeam-copy-deployment-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-moonbeam-copy-deployment-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moonbeam-copy-deployment-replay-calibration.mt2f"));
    MoonbeamCopyChecks.Deployment(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-moonbeam-copy-lifecycle-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-moonbeam-copy-lifecycle-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moonbeam-copy-lifecycle-replay-calibration.mt2f"));
    MoonbeamCopyChecks.Lifecycle(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-remote-preview-frame-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-remote-preview-frame-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-remote-preview-frame-replay-calibration.mt2f"));
    RemotePreviewFrameChecks.Native(source.RootElement, ModelJson.RelatedFixture(path, "player-remote-preview-frame-counterexample-calibration.mt2f"), replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-sentient-draw-upgrade-", StringComparison.OrdinalIgnoreCase) ||
        Path.GetFileName(path).StartsWith("player-sentient-draw-upgrade2-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, Path.GetFileName(path).StartsWith("player-sentient-draw-upgrade2-", StringComparison.OrdinalIgnoreCase)
        ? "player-sentient-draw-upgrade2-calibration.mt2f" : "player-sentient-draw-upgrade-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, Path.GetFileName(path).Replace("-calibration.mt2f", "-replay-calibration.mt2f")));
    SentientDrawUpgradeChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-automatic-view-calibration.mt2f"))
{
    using var mismatch = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-prepared-selection-publication-calibration.mt2f"));
    using var battle = ModelJson.ReadFixture(path);
    AutomaticViewContinuationChecks.Native(mismatch.RootElement, battle.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-ability-presentation-mutation-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var render = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-ability-cache-display-replay-calibration.mt2f"));
    AbilityPresentationChecks.Native(source.RootElement, render.RootElement);
    using var win = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-ability-cache-winning-continuation-calibration.mt2f"));
    AbilityCacheContinuationChecks.Native(source.RootElement, render.RootElement, win.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-auto-focus-no-preview-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var prefix = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-auto-focus-no-preview-prefix-calibration.mt2f"));
    AutomaticFocusPreviewChecks.Native(source.RootElement, prefix.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-triple-juice-search-failure-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    TripleJuiceSearchChecks.Native(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-triple-juice-curse-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-curse-replay-calibration.mt2f"));
    TripleJuiceCurseChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-triple-juice-curse-cast-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-curse-cast-replay-calibration.mt2f"));
    TripleJuiceCurseCastChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-triple-juice-spike-refusal-calibration.mt2f"))
{
    using var refused = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-spike-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-spike-replay-calibration.mt2f"));
    TripleJuiceSpikeChecks.Native(refused.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-double-juice-spike-refusal-calibration.mt2f"))
{
    using var refusal = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-double-juice-spike-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-double-juice-spike-replay-calibration.mt2f"));
    DoubleJuiceSpikeChecks.Native(refusal.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-double-juice-curse-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-double-juice-curse-replay-calibration.mt2f"));
    DoubleJuiceCurseChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-unbox-moon-relic-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unbox-moon-relic-replay-calibration.mt2f"));
    UnboxMoonRelicChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-dusk-mantle-recruit-boss-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-dusk-mantle-recruit-boss-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    UnderlegionThirdTroopPreviewChecks.Native(path, ModelJson.RelatedFixture(path, "player-dusk-mantle-recruit-boss-preview-replay-calibration.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-pyregel-powerstone-juice-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-pyregel-powerstone-juice-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pyregel-powerstone-juice-replay-calibration.mt2f"));
    using var cast = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pyregel-powerstone-juice-cast-calibration.mt2f"));
    PyregelPowerstoneJuiceChecks.Native(source.RootElement, replay.RootElement, cast.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-fragile-moon-birth-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-fragile-moon-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    InactiveOuterBossMoonBirthChecks.Native(path, ModelJson.RelatedFixture(path, "player-inactive-fragile-moon-birth-replay-calibration.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-fragile-inferno-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-fragile-inferno-exit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-fragile-inferno-exit-replay-calibration.mt2f"));
    InactiveFragileInfernoExitChecks.Native(source.RootElement, replay.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant());
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-fragile-inferno-new-moon-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-fragile-inferno-new-moon-entry-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-fragile-inferno-new-moon-entry-replay-calibration.mt2f"));
    InactiveFragileInfernoEntryChecks.Native(source.RootElement, replay.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant(), newMoonEntry: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-fragile-inferno-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-fragile-inferno-entry-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-fragile-inferno-entry-replay-calibration.mt2f"));
    InactiveFragileInfernoEntryChecks.Native(source.RootElement, replay.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant());
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-heavy-inferno-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-heavy-inferno-exit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-heavy-inferno-exit-replay-calibration.mt2f"));
    InactiveHeavyInfernoExitChecks.Native(source.RootElement, replay.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant());
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-fullmoon-inferno-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-fullmoon-inferno-exit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-fullmoon-inferno-exit-replay-calibration.mt2f"));
    InactiveFullMoonInfernoExitChecks.Native(source.RootElement, replay.RootElement,
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant());
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-two-live-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-two-live-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-two-live-preview-replay-calibration.mt2f"));
    ThirdTroopTwoLivePreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-retired-four-horde-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-retired-four-horde-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-retired-four-horde-preview-replay-calibration.mt2f"));
    ThirdTroopRetiredFourHordePreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-injured-recruit-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-injured-recruit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-injured-recruit-replay-calibration.mt2f"));
    FightClubInjuredCompanionChecks.Native(fixture.RootElement, replay.RootElement, greenRecruit: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-injured-companion-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-injured-companion-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-injured-companion-replay-calibration.mt2f"));
    FightClubInjuredCompanionChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-horde-retired-combat-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-triple-horde-retired-combat-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-calibration.mt2f"));
    using var historical = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-experiment.mt2f"));
    using var oldPhase = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-stage.mt2f"));
    using var first = ModelJson.ReadFixture(path);
    using var second = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-retired-combat-replay-calibration.mt2f"));
    using var firstPhase = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-retired-combat-phase.mt2f"));
    using var secondPhase = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-retired-combat-replay-phase.mt2f"));
    TripleHordeRetiredCombatChecks.Native(original.RootElement, historical.RootElement, oldPhase.RootElement, first.RootElement, second.RootElement, firstPhase.RootElement, secondPhase.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-horde-identity-map-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-triple-horde-identity-map-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-calibration.mt2f"));
    using var first = ModelJson.ReadFixture(path);
    using var second = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-identity-map-replay-calibration.mt2f"));
    DualTraceHordeChecks.Correspondence(original.RootElement, first.RootElement, second.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-horde-dual-trace-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-triple-horde-dual-trace-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-calibration.mt2f"));
    using var timeline = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-dual-trace-replay-calibration.mt2f"));
    DualTraceHordeChecks.Native(original.RootElement, timeline.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-horde-phase-boundary-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var experiment = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-experiment.mt2f"));
    using var phases = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-stage.mt2f"));
    using var timeline = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-timeline.mt2f"));
    using var replayTimeline = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-phase-boundary-timeline-replay.mt2f"));
    TripleHordePhaseBoundaryChecks.Native(original.RootElement, experiment.RootElement, phases.RootElement, timeline.RootElement, replayTimeline.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-missing-horde-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-missing-horde-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-missing-horde-preview-replay-calibration.mt2f"));
    FightClubMissingHordePreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-fourth-write-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-fourth-write-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-fourth-write-replay-calibration.mt2f"));
    FightClubFourthWriteChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-lava-boss-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-lava-boss-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-lava-boss-preview-replay-calibration.mt2f"));
    FightClubLavaBossPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-upgraded-recruit-boss-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-upgraded-recruit-boss-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-upgraded-recruit-boss-replay-calibration.mt2f"));
    FightClubStewardRecruitBossChecks.Native(fixture.RootElement, replay.RootElement, upgradedChampion: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-wounded-companions-boss-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-wounded-companions-boss-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-wounded-companions-boss-replay-calibration.mt2f"));
    FightClubStewardRecruitBossChecks.Native(fixture.RootElement, replay.RootElement, woundedCompanions: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-wounded-steward-boss-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-wounded-steward-boss-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-wounded-steward-boss-replay-calibration.mt2f"));
    FightClubStewardRecruitBossChecks.Native(fixture.RootElement, replay.RootElement, woundedSteward: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-steward-recruit-boss-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-steward-recruit-boss-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-steward-recruit-boss-replay-calibration.mt2f"));
    FightClubStewardRecruitBossChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-dying-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-dying-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-dying-preview-replay-calibration.mt2f"));
    FightClubDyingPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-six-horde-fight-club-five-writes-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-six-horde-fight-club-five-writes-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-six-horde-fight-club-five-writes-replay-calibration.mt2f"));
    SixHordeFightClubCompanionsChecks.Native(fixture.RootElement, replay.RootElement, fiveWrites: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-six-horde-fight-club-companions-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-six-horde-fight-club-companions-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-six-horde-fight-club-companions-replay-calibration.mt2f"));
    SixHordeFightClubCompanionsChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-six-horde-companions-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-six-horde-companions-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-six-horde-companions-preview-replay-calibration.mt2f"));
    SixHordeCompanionsPreviewChecks.Native(fixture.RootElement, replay.RootElement);
    using var health = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-six-horde-companions-health-calibration.mt2f"));
    using var healthReplay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-six-horde-companions-health-replay-calibration.mt2f"));
    SixHordeCompanionsPreviewChecks.Native(health.RootElement, healthReplay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-retired-puffball-five-writes-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-retired-puffball-five-writes-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-retired-puffball-five-writes-replay-calibration.mt2f"));
    SixHordeRetiredPuffballFiveWritesChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-six-horde-retired-puffball-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-six-horde-retired-puffball-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-six-horde-retired-puffball-replay-calibration.mt2f"));
    SixHordePuffballPreviewChecks.Native(fixture.RootElement, replay.RootElement, retiredPuffball: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-six-horde-puffball-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-six-horde-puffball-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-six-horde-puffball-preview-replay-calibration.mt2f"));
    SixHordePuffballPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-horde-target-death-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-triple-horde-target-death-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-target-death-replay-calibration.mt2f"));
    TripleHordeTargetDeathChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-retained-preview-physical-shift-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-retained-preview-physical-shift-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-retained-preview-physical-shift-replay-calibration.mt2f"));
    RetainedPreviewPhysicalShiftChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-single-horde-fightclub-lava-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-single-horde-fightclub-lava-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-single-horde-fightclub-lava-replay-calibration.mt2f"));
    SingleHordeSycophantChecks.Native(fixture.RootElement, replay.RootElement, fightClubLava: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-single-horde-sycophant-attack24-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-single-horde-sycophant-attack24-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-single-horde-sycophant-attack24-replay-calibration.mt2f"));
    SingleHordeSycophantChecks.Native(fixture.RootElement, replay.RootElement, attack24: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-single-horde-sycophant-", StringComparison.OrdinalIgnoreCase) && !Path.GetFileName(path).StartsWith("player-single-horde-sycophant-attack24-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-single-horde-sycophant-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-single-horde-sycophant-replay-calibration.mt2f"));
    SingleHordeSycophantChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lava-fightclub-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-lava-fightclub-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lava-fightclub-preview-replay-calibration.mt2f"));
    LavaFightClubPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lava-sycophant-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-lava-sycophant-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lava-sycophant-preview-replay-calibration.mt2f"));
    LavaSycophantPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-wounded-horde-steward-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-wounded-horde-steward-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-wounded-horde-steward-preview-replay-calibration.mt2f"));
    WoundedHordeStewardPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-wounded-horde-preview-identity-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-wounded-horde-preview-identity-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-wounded-horde-preview-identity-replay-calibration.mt2f"));
    WoundedHordePreviewIdentityChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-fightclub-retired-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-third-troop-fightclub-retired-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-fightclub-retired-preview-replay-calibration.mt2f"));
    ThirdTroopFightClubRetiredPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-two-retired-mixed-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-two-retired-mixed-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-two-retired-mixed-preview-replay-calibration.mt2f"));
    ThirdTroopTwoRetiredMixedPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-six-horde-short-owner-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-six-horde-short-owner-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-six-horde-short-owner-replay-calibration.mt2f"));
    SixHordeShortOwnerChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-twin-sycophant-seven-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-twin-sycophant-seven-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-twin-sycophant-seven-preview-replay-calibration.mt2f"));
    TwinSycophantPreviewChecks.Native(fixture.RootElement, replay.RootElement, sevenWrites: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-twin-sycophant-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-twin-sycophant-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-twin-sycophant-preview-replay-calibration.mt2f"));
    TwinSycophantPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-steward-whelp-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-steward-whelp-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-steward-whelp-preview-replay-calibration.mt2f"));
    ArmorChampionPreviewChecks.Native(fixture.RootElement, replay.RootElement, stewardWhelp: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-armor-champion-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-armor-champion-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-armor-champion-preview-replay-calibration.mt2f"));
    ArmorChampionPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-club-wounded-companions-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-club-wounded-companions-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-club-wounded-companions-preview-replay-calibration.mt2f"));
    ClubStewardPreviewChecks.Native(fixture.RootElement, replay.RootElement, woundedCompanions: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-club-upgraded-steward-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-club-upgraded-steward-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-club-upgraded-steward-preview-replay-calibration.mt2f"));
    ClubStewardPreviewChecks.Native(fixture.RootElement, replay.RootElement, upgradedChampion: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-club-steward-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-club-steward-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-club-steward-preview-replay-calibration.mt2f"));
    ClubStewardPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-club-nine-horde-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-club-nine-horde-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-club-nine-horde-replay-calibration.mt2f"));
    ClubNineHordeChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lava-fan-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-lava-fan-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lava-fan-preview-replay-calibration.mt2f"));
    LavaFanPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lava-six-writes-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-lava-six-writes-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lava-six-writes-replay-calibration.mt2f"));
    LavaSixWritesChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lava-retired-recruits-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-lava-retired-recruits-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lava-retired-recruits-preview-replay-calibration.mt2f"));
    LavaRetiredRecruitsPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lava-steward-live-horde-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-lava-steward-live-horde-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lava-steward-live-horde-replay-calibration.mt2f"));
    LavaStewardPreviewChecks.Native(fixture.RootElement, replay.RootElement, liveLava: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lava-steward-horde-birth-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-lava-steward-horde-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lava-steward-horde-birth-replay-calibration.mt2f"));
    LavaStewardPreviewChecks.Native(fixture.RootElement, replay.RootElement, realHorde: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lava-steward-five-writes-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-lava-steward-five-writes-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lava-steward-five-writes-replay-calibration.mt2f"));
    LavaStewardPreviewChecks.Native(fixture.RootElement, replay.RootElement, fiveWrites: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-lava-steward-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-lava-steward-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lava-steward-preview-replay-calibration.mt2f"));
    LavaStewardPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-horde-eight-writes-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-triple-horde-eight-writes-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-eight-writes-replay-calibration.mt2f"));
    TripleHordeRetiredCompanionsChecks.Native(fixture.RootElement, replay.RootElement, eightWrites: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-horde-retired-companions-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-triple-horde-retired-companions-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-retired-companions-replay-calibration.mt2f"));
    TripleHordeRetiredCompanionsChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-four-horde-retired-companions-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-four-horde-retired-companions-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-four-horde-retired-companions-replay-calibration.mt2f"));
    FourHordeRetiredCompanionsChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-whelp-death-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-fight-club-whelp-death-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-whelp-death-replay-calibration.mt2f"));
    FightClubWhelpDeathChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-horde-lava-target-death-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-triple-horde-lava-target-death-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-horde-lava-target-death-replay-calibration.mt2f"));
    TripleHordeTargetDeathChecks.Native(fixture.RootElement, replay.RootElement, lava: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-bone-dog-preview-leak-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-bone-dog-preview-leak-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-bone-dog-preview-leak-replay-calibration.mt2f"));
    BoneDogPreviewLeakChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-four-horde-two-writes-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-four-horde-two-writes-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-four-horde-two-writes-replay-calibration.mt2f"));
    FourHordeTwoWritesChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-four-horde-goldy-preview-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-four-horde-goldy-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-four-horde-goldy-preview-replay-calibration.mt2f"));
    FourHordeGoldyPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-four-horde-combat-birth-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-four-horde-combat-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-four-horde-combat-birth-replay-calibration.mt2f"));
    FourHordeCombatBirthChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-four-horde-retired-enchanter-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-four-horde-retired-enchanter-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-four-horde-retired-enchanter-replay-calibration.mt2f"));
    FourHordeEightWritesChecks.Native(fixture.RootElement, replay.RootElement, retiredEnchanter: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-four-horde-eight-writes-", StringComparison.OrdinalIgnoreCase)).Select(path => ModelJson.RelatedFixture(path, "player-four-horde-eight-writes-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-four-horde-eight-writes-replay-calibration.mt2f"));
    FourHordeEightWritesChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-four-horde-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-four-horde-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-four-horde-preview-replay-calibration.mt2f"));
    ThirdTroopFourHordePreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-whelp-combat-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-whelp-combat-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-whelp-combat-replay-calibration.mt2f"));
    ThirdTroopWhelpCombatChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-recruit-combat-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-recruit-combat-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-recruit-combat-replay-calibration.mt2f"));
    ThirdTroopRecruitCombatChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-sycophant-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-sycophant-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-sycophant-preview-replay-calibration.mt2f"));
    ThirdTroopSycophantPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-triple-two-live-combat-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-triple-two-live-combat-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-triple-two-live-combat-replay-calibration.mt2f"));
    ThirdTroopTripleTwoLiveCombatChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-original-mixed-combat-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-original-mixed-combat-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-original-mixed-combat-replay-calibration.mt2f"));
    ThirdTroopOriginalMixedCombatChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-fightclub-mixed-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-fightclub-mixed-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-fightclub-mixed-replay-calibration.mt2f"));
    ThirdTroopFightClubMixedChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-sycophant-two-live-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-sycophant-two-live-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-sycophant-two-live-replay-calibration.mt2f"));
    ThirdTroopSycophantTwoLiveChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-preview-existing-horde-identity-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-preview-existing-horde-identity-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-preview-existing-horde-identity-replay-calibration.mt2f"));
    PreviewExistingHordeIdentityChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-preview-two-live-identity-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-preview-two-live-identity-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-preview-two-live-identity-replay-calibration.mt2f"));
    PreviewTwoLiveIdentityChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-fragile-two-live-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-fragile-two-live-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-fragile-two-live-replay-calibration.mt2f"));
    ThirdTroopFragileTwoLiveChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-heavy-inferno-new-moon-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-heavy-inferno-new-moon-entry-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-heavy-inferno-new-moon-entry-replay-calibration.mt2f"));
    InactiveHeavyInfernoNewMoonEntryChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-heavy-inferno-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-heavy-inferno-entry-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-heavy-inferno-entry-replay-calibration.mt2f"));
    InactiveHeavyInfernoEntryChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-fragile-mixed-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-fragile-mixed-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-fragile-mixed-preview-replay-calibration.mt2f"));
    ThirdTroopFragileMixedPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-fragile-upper-combat-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-fragile-upper-combat-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-fragile-upper-combat-replay-calibration.mt2f"));
    ThirdTroopFragileUpperCombatChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-fragile-upper-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-fragile-upper-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-fragile-upper-preview-replay-calibration.mt2f"));
    ThirdTroopFragileUpperPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-fragile-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-fragile-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var rng = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-fragile-preview-rng-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-fragile-preview-replay-calibration.mt2f"));
    ThirdTroopFragilePreviewChecks.Native(source.RootElement, rng.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-third-troop-fragile-buff-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-third-troop-fragile-buff-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-third-troop-fragile-buff-replay-calibration.mt2f"));
    ThirdTroopFragileBuffChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-retired-titanskin-troop-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-retired-titanskin-troop-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-retired-titanskin-troop-replay-calibration.mt2f"));
    RetiredTitanskinTroopChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-pending-physical-harvest-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-pending-physical-harvest-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pending-physical-harvest-replay-calibration.mt2f"));
    PendingPhysicalHarvestChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).Equals("player-inactive-once-buffed-multistrike-zealot-alternative-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    InactiveOnceBuffedMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, alternative: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-small-steward-missing-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-fight-club-small-steward-missing-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-small-steward-missing-preview-replay-calibration.mt2f"));
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay.RootElement, missingTarget: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-two-plain-companions-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-two-plain-companions-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-two-plain-companions-preview-replay-calibration.mt2f"));
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay.RootElement, threeHorde: true, twoPlainCompanions: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-steward-companion-seven-writes-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-steward-companion-seven-writes-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-steward-companion-seven-writes-preview-replay-calibration.mt2f"));
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay.RootElement, sevenWrites: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-three-companions-missing-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-three-companions-missing-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-three-companions-missing-preview-replay-calibration.mt2f"));
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay.RootElement, threeHorde: true, threeCompanionsMissing: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-steward-companion-three-horde-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-steward-companion-three-horde-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-steward-companion-three-horde-preview-replay-calibration.mt2f"));
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay.RootElement, threeHorde: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-steward-companion-six-horde-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-steward-companion-six-horde-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-steward-companion-six-horde-preview-replay-calibration.mt2f"));
    StewardCompanionSixHordePreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-fight-club-wounded-steward-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-fight-club-wounded-steward-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fight-club-wounded-steward-preview-replay-calibration.mt2f"));
    FightClubWoundedStewardPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-steward-fan-five-triple-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-steward-fan-five-triple-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-steward-fan-five-triple-preview-replay-calibration.mt2f"));
    StewardFanSixHordePreviewChecks.Native(fixture.RootElement, replay.RootElement, fiveTripleWrites: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-steward-fan-six-horde-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-steward-fan-six-horde-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-steward-fan-six-horde-preview-replay-calibration.mt2f"));
    StewardFanSixHordePreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-steward-whelp-preview-id-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-steward-whelp-preview-id-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-steward-whelp-preview-id-replay-calibration.mt2f"));
    StewardWhelpPreviewIdChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-retired-six-horde-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-retired-six-horde-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-retired-six-horde-preview-replay-calibration.mt2f"));
    RetiredSixHordePreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-twelve-buffed-multistrike-zealot-inferno-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-twelve-buffed-multistrike-zealot-inferno-exit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-twelve-buffed-multistrike-zealot-inferno-exit-replay-calibration.mt2f"));
    InactiveThriceBuffedMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, replay.RootElement, twelveBuffs: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-thrice-buffed-multistrike-zealot-inferno-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-thrice-buffed-multistrike-zealot-inferno-exit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-thrice-buffed-multistrike-zealot-inferno-exit-replay-calibration.mt2f"));
    InactiveThriceBuffedMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-once-buffed-multistrike-zealot-inferno-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-once-buffed-multistrike-zealot-inferno-exit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-once-buffed-multistrike-zealot-inferno-exit-replay-calibration.mt2f"));
    InactiveOnceBuffedMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-multistrike-zealot-inferno-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-multistrike-zealot-inferno-exit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-multistrike-zealot-inferno-exit-replay-calibration.mt2f"));
    InactiveMultistrikeZealotInfernoExitChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-buffed-zealot-inferno-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-buffed-zealot-inferno-exit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-buffed-zealot-inferno-exit-replay-calibration.mt2f"));
    InactiveBuffedZealotInfernoExitChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inactive-pyre-damage-inferno-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inactive-pyre-damage-inferno-exit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inactive-pyre-damage-inferno-exit-replay-calibration.mt2f"));
    InactivePyreDamageInfernoExitChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("parallel-lower-opening-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "parallel-lower-opening-model-counterexample.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var previous = ModelJson.ReadFixture(path);
    using var route = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "parallel-lower-opening-route-model-calibration.mt2f"));
    ParallelOpeningPortfolioChecks.Lower(previous.RootElement, route.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-underlegion-third-troop-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-underlegion-third-troop-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    UnderlegionThirdTroopPreviewChecks.Native(path, ModelJson.RelatedFixture(path, "player-underlegion-third-troop-preview-replay-calibration.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-generated-moon-first-transition-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-generated-moon-first-transition-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-generated-moon-first-transition-replay-calibration.mt2f"));
    GeneratedMoonTrackingChecks.FirstTransition(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-generated-moon-mixed-retired-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-generated-moon-mixed-retired-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-generated-moon-mixed-retired-replay-calibration.mt2f"));
    GeneratedMoonRetiredEnemiesChecks.Native(fixture.RootElement, replay.RootElement, mixedRetired: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-generated-moon-ten-retired-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-generated-moon-ten-retired-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-generated-moon-ten-retired-replay-calibration.mt2f"));
    GeneratedMoonRetiredEnemiesChecks.Native(fixture.RootElement, replay.RootElement, tenRetired: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-generated-moon-retired-enemies-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-generated-moon-retired-enemies-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-generated-moon-retired-enemies-replay-calibration.mt2f"));
    GeneratedMoonRetiredEnemiesChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-generated-moon-tracking-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-generated-moon-tracking-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-generated-moon-tracking-replay-calibration.mt2f"));
    GeneratedMoonTrackingChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-inactive-moon-room-attachment-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    GeneratedMoonTrackingChecks.InactiveRoomAttachment(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-inherent-juice-spike-refusal-calibration.mt2f"))
{
    using var refusal = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inherent-juice-spike-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inherent-juice-spike-replay-calibration.mt2f"));
    InherentJuiceSpikeChecks.Native(refusal.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-inherent-juice-curse-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-inherent-juice-curse-replay-calibration.mt2f"));
    InherentJuiceCurseChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-combat-victory-statistics-counterexample-calibration.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-combat-victory-statistics-calibration.mt2f"));
    using var retention = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-combat-victory-cache-retention-counterexample-calibration.mt2f"));
    CombatVictoryStatisticsChecks.Native(fixture.RootElement, replay.RootElement, retention.RootElement);
    RoomCombatChecks.NativeRoomOnly(path);
    RoomCombatChecks.NativeRoomOnly(ModelJson.RelatedFixture(path, "player-combat-victory-cache-retention-counterexample-calibration.mt2f"));
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-lazarus-juice-conduit-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lazarus-juice-conduit-replay-calibration.mt2f"));
    LazarusJuiceConduitChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-summon-capacity-rejection-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-summon-capacity-rejection-replay-calibration.mt2f"));
    SummonCapacityRejectionChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-unit-ability-mix-choices-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unit-ability-mix-choices-replay-calibration.mt2f"));
    UnitAbilityMixChoicesChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-echo-juice-middle-preview-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-juice-middle-preview-replay-calibration.mt2f"));
    EchoJuiceLowerPreviewChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-echo-just-cause-copy-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var endTurn = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-just-cause-endturn-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-just-cause-endturn-replay-calibration.mt2f"));
    EchoJustCauseChecks.Native(source.RootElement, endTurn.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-lazarus-juice-spike-deployment-refusal-calibration.mt2f"))
{
    using var refusal = ModelJson.ReadFixture(path);
    using var cast = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lazarus-juice-spike-cast-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-lazarus-juice-spike-cast-replay-calibration.mt2f"));
    LazarusJuiceSpikeChecks.Native(refusal.RootElement, cast.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-echo-juice-spike-copy-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var endTurn = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-juice-spike-endturn-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-juice-spike-endturn-replay-calibration.mt2f"));
    EchoJuiceSpikeChecks.Native(source.RootElement, endTurn.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-ascend-deferred-destruction-counterexample-calibration.mt2f"))
{
    using var original = ModelJson.ReadFixture(path);
    using var settled = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-random-campaign-20-ring3-release215-budget10000-search.mt2f"));
    AscendDestructionBoundaryChecks.Native(original.RootElement, settled.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-rank-three-room-slay-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-rank-three-room-slay-replay-calibration.mt2f"));
    RankThreeRoomSlayChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-relentless-outer-bump-counterexample-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    RelentlessOuterBossBumpChecks.Counterexample(source.RootElement);
    BurnoutHealTargetChecks.Native(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-burnout-heal-target-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    BurnoutHealTargetChecks.Alternative(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-champion-aura-preview-retirement-calibration.mt2f"))
    ChampionAuraPreviewRetirementChecks.Native(path);
foreach (var path in args.Where(path => Path.GetFileName(path) is "player-troop-birth-world-calibration.mt2f" or
    "player-troop-birth-world-replay-calibration.mt2f" or "player-athane-summon-calibration.mt2f" or "player-athane-summon-replay-calibration.mt2f")
    .Select(path => (Path: ModelJson.RelatedFixture(path, Path.GetFileName(path).StartsWith("player-athane-", StringComparison.Ordinal) ?
        "player-athane-summon-calibration.mt2f" : "player-troop-birth-world-calibration.mt2f"), Athane: Path.GetFileName(path).StartsWith("player-athane-", StringComparison.Ordinal)))
    .Distinct())
{
    using var source = ModelJson.ReadFixture(path.Path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path.Path, path.Athane ?
        "player-athane-summon-replay-calibration.mt2f" : "player-troop-birth-world-replay-calibration.mt2f"));
    if (path.Athane) AthaneSummonChecks.Native(source.RootElement, replay.RootElement);
    else TroopAuraBirthWorldChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-pyregel-juice-calibration.mt2f" or
    "player-pyregel-juice-replay-calibration.mt2f" or "player-pyregel-juice-cast-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-pyregel-juice-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pyregel-juice-replay-calibration.mt2f"));
    using var cast = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pyregel-juice-cast-calibration.mt2f"));
    PyregelJuiceChecks.Native(source.RootElement, replay.RootElement, cast.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-random-campaign-22-ring6-release235-budget10000-loss.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    TargetedDamageChecks.Native(source.RootElement);
}
if (args.FirstOrDefault(path => Path.GetFileName(path) is "player-targeted-damage-calibration.mt2f" or
    "player-targeted-damage-replay-calibration.mt2f") is string damagePath)
{
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(damagePath, "player-targeted-damage-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(damagePath, "player-targeted-damage-replay-calibration.mt2f"));
    TargetedDamageChecks.Alternative(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-triple-juice-consume-cleanse-calibration.mt2f" or "player-triple-juice-consume-cleanse-replay-calibration.mt2f" or
    "player-triple-juice-consume-cleanse-cast-calibration.mt2f" or "player-triple-juice-consume-cleanse-cast-replay-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-triple-juice-consume-cleanse-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-consume-cleanse-replay-calibration.mt2f"));
    TripleJuiceConsumeCleanseChecks.Native(source.RootElement, replay.RootElement);
    using var cast = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-consume-cleanse-cast-calibration.mt2f"));
    using var castReplay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-consume-cleanse-cast-replay-calibration.mt2f"));
    TripleJuiceConsumeCleanseChecks.Cast(cast.RootElement, castReplay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-moon-burnout-relic-calibration.mt2f" or "player-moon-burnout-relic-replay-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-moon-burnout-relic-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moon-burnout-relic-replay-calibration.mt2f"));
    MoonBurnoutRelicChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-duplicate-retain-order-calibration.mt2f" or "player-duplicate-retain-order-replay-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-duplicate-retain-order-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-duplicate-retain-order-replay-calibration.mt2f"));
    DuplicateRetainOrderChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-relentless-outer-bump-calibration.mt2f" or "player-relentless-outer-bump-replay-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-relentless-outer-bump-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-relentless-outer-bump-replay-calibration.mt2f"));
    RelentlessOuterBossBumpChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-rank-three-room-slay-execution-calibration.mt2f"))
    RankThreeRoomSlayExecutionChecks.Native(path, ModelJson.RelatedFixture(path, "player-rank-three-room-slay-execution-replay-calibration.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-green-recruit-preview-identity-counterexample-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    GreenRecruitPreviewIdentityChecks.Counterexample(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-green-recruit-endturn-identity-counterexample-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    GreenRecruitPreviewIdentityChecks.EndTurnCounterexample(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-ephemeral-equipment-counterexample-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    EphemeralEquipmentRoutingChecks.Counterexample(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-preview-death-spawn-shift-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-preview-death-spawn-shift-replay-calibration.mt2f"));
    PreviewDeathSpawnShiftChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-relentless-companion-bump-counterexample-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    RelentlessCompanionBumpChecks.Counterexample(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-multistrike-equipment-target-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var counterexample = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-random-campaign-20-ring6-release223-budget10000-loss.mt2f"));
    MultistrikeEquipmentTargetChecks.Native(counterexample.RootElement);
    MultistrikeEquipmentTargetChecks.Alternative(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-relentless-companion-bump-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-relentless-companion-bump-replay-calibration.mt2f"));
    RelentlessCompanionBumpChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-ephemeral-equipment-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-ephemeral-equipment-replay-calibration.mt2f"));
    EphemeralEquipmentRoutingChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-green-recruit-endturn-identity-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-green-recruit-endturn-identity-replay-calibration.mt2f"));
    GreenRecruitPreviewIdentityChecks.EndTurnNative(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-green-recruit-preview-identity-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-green-recruit-preview-identity-replay-calibration.mt2f"));
    GreenRecruitPreviewIdentityChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-harvest-angel-moon-birth-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "harvest-angel-moon-creation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-harvest-angel-moon-birth-replay-calibration.mt2f"));
    using var replayBirth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "harvest-angel-moon-creation-replay-calibration.mt2f"));
    HarvestAngelMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay.RootElement, replayBirth.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-echo-remnant-pact-copy-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var endTurn = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-remnant-pact-endturn-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-remnant-pact-endturn-replay-calibration.mt2f"));
    EchoRemnantPactChecks.Native(source.RootElement, endTurn.RootElement, replay.RootElement);
    EndlessUpgradeTargetChecks.Native(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-echo-waxen-relics-copy-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var endTurn = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-waxen-relics-endturn-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-waxen-relics-endturn-replay-calibration.mt2f"));
    EchoWaxenRelicsChecks.Native(source.RootElement, endTurn.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-echo-waxen-spike-copy-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var endTurn = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-waxen-spike-endturn-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-echo-waxen-spike-endturn-replay-calibration.mt2f"));
    EchoWaxenSpikeChecks.Native(source.RootElement, endTurn.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-unplaced-moremass-moon-counterexample-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unplaced-moremass-moon-replay-calibration.mt2f"));
    UnplacedMoreMassMoonChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-moremass-moon-birth-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moremass-moon-birth-replay-calibration.mt2f"));
    MoreMassMoonBirthChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-room-upgrade-provenance-counterexample-calibration.mt2f"))
{
    using var counterexample = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-room-upgrade-provenance-calibration.mt2f"));
    RoomUpgradeProvenanceChecks.Native(counterexample.RootElement, repaired.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-fragile-moon-birth-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "fragile-moon-creation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fragile-moon-birth-replay-calibration.mt2f"));
    using var replayBirth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "fragile-moon-creation-replay-calibration.mt2f"));
    FragileMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay.RootElement, replayBirth.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-stasis-shatter-counterexample-calibration.mt2f"))
{
    using var battle = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-stasis-shatter-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-stasis-shatter-replay-calibration.mt2f"));
    StasisShatterChecks.Native(battle.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-untouchable-front-relic-counterexample-calibration.mt2f"))
{
    using var battle = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-untouchable-front-relic-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-untouchable-front-relic-replay-calibration.mt2f"));
    UntouchableFrontRelicChecks.Native(battle.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-untouchable-room-counterexample-calibration.mt2f"))
{
    using var battle = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-untouchable-room-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-untouchable-room-replay-calibration.mt2f"));
    UntouchableRoomAttachmentChecks.Native(battle.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-moon-silence-reset-counterexample-calibration.mt2f"))
{
    using var battle = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moon-silence-reset-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moon-silence-reset-replay-calibration.mt2f"));
    MoonSilenceResetChecks.Native(battle.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-cael-lifesteal-moon-birth-calibration.mt2f" or "cael-lifesteal-moon-creation-calibration.mt2f" or
    "player-cael-lifesteal-moon-birth-replay-calibration.mt2f" or "cael-lifesteal-moon-creation-replay-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-cael-lifesteal-moon-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "cael-lifesteal-moon-creation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-cael-lifesteal-moon-birth-replay-calibration.mt2f"));
    using var replayBirth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "cael-lifesteal-moon-creation-replay-calibration.mt2f"));
    CaelMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay.RootElement, replayBirth.RootElement, lifesteal: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-cael-moon-birth-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "cael-moon-creation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-cael-moon-birth-replay-calibration.mt2f"));
    using var replayBirth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "cael-moon-creation-replay-calibration.mt2f"));
    CaelMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay.RootElement, replayBirth.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-fleshweaver-merchant-birth-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "fleshweaver-merchant-creation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-fleshweaver-merchant-birth-replay-calibration.mt2f"));
    using var replayBirth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "fleshweaver-merchant-creation-replay-calibration.mt2f"));
    FleshweaverMerchantBirthChecks.Native(source.RootElement, birth.RootElement, replay.RootElement, replayBirth.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-prepared-selection-publication-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    PreparedSelectionPublicationChecks.Native(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-unsupported-card-ranking-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    UnsupportedCardRankingChecks.Run(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-outer-boss-attachment-birth-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-outer-boss-attachment-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-outer-boss-attachment-birth-replay-calibration.mt2f"));
    OuterBossAttachmentBirthChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-sweep-boss-preview-stop-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-sweep-boss-preview-stop-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-sweep-boss-preview-stop-replay-calibration.mt2f"));
    SweepBossPreviewStopChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-troop-dead-cache-birth-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-troop-dead-cache-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-troop-dead-cache-birth-replay-calibration.mt2f"));
    TroopDeadCacheBirthChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-troop-write-world-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-troop-write-world-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-troop-write-world-replay-calibration.mt2f"));
    TroopWriteWorldChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-troop-last-haste-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-troop-last-haste-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-troop-last-haste-replay-calibration.mt2f"));
    TroopLastHasteChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-troop-combat-birth-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-troop-combat-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-troop-combat-birth-replay-calibration.mt2f"));
    TroopCombatBirthChecks.Native(source.RootElement, ModelJson.RelatedFixture(path, "player-troop-combat-birth-counterexample-calibration.mt2f"), replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-troop-retired-source-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-troop-retired-source-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-troop-retired-source-replay-calibration.mt2f"));
    TroopRetiredSourceChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-troop-birth-addition-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-troop-birth-addition-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-troop-birth-addition-replay-calibration.mt2f"));
    TroopBirthAdditionChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-troop-preview-addition-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-troop-preview-addition-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-troop-preview-addition-replay-calibration.mt2f"));
    TroopPreviewAdditionChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-conduit-retirement-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-conduit-retirement-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var counterexample = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-conduit-retirement-counterexample-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-conduit-retirement-replay-calibration.mt2f"));
    ConduitRetirementChecks.Native(source.RootElement, counterexample.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-generated-conduit-copy-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-generated-conduit-copy-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var counterexample = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-generated-conduit-copy-counterexample-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-generated-conduit-copy-replay-calibration.mt2f"));
    GeneratedConduitCopyChecks.Native(source.RootElement, counterexample.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-retired-actor-frame-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-retired-actor-frame-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var ownerDeath = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-original-isolated-squad-leader-owner-death.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-retired-actor-frame-replay-calibration.mt2f"));
    RetiredActorFrameChecks.Native(source.RootElement, ownerDeath.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-retained-player-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-retained-player-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-retained-player-preview-replay-calibration.mt2f"));
    RetainedPlayerPreviewChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-troop-cache-only-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-troop-cache-only-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-troop-cache-only-replay-calibration.mt2f"));
    TroopCacheOnlyChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-troop-enchantment-noop-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-troop-enchantment-noop-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-troop-enchantment-noop-replay-calibration.mt2f"));
    TroopEnchantmentNoOpChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-angel-duo-moon-birth-", StringComparison.OrdinalIgnoreCase) ||
    Path.GetFileName(path).StartsWith("angel-duo-moon-creation-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-angel-duo-moon-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "angel-duo-moon-creation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-angel-duo-moon-birth-replay-calibration.mt2f"));
    using var replayBirth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "angel-duo-moon-creation-replay-calibration.mt2f"));
    AngelDuoMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay.RootElement, replayBirth.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-outer-boss-moon-", StringComparison.OrdinalIgnoreCase) ||
    Path.GetFileName(path).StartsWith("outer-boss-moon-creation-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-outer-boss-moon-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "outer-boss-moon-creation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-outer-boss-moon-replay-calibration.mt2f"));
    using var replayBirth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "outer-boss-moon-creation-replay-calibration.mt2f"));
    OuterBossMoonBirthChecks.Native(source.RootElement, birth.RootElement, replay.RootElement, replayBirth.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-moon-conduit-birth-order-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-moon-conduit-birth-order-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moon-conduit-birth-order-replay-calibration.mt2f"));
    MoonConduitBirthOrderChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-discard-equipment-turn-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-discard-equipment-turn-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-discard-equipment-turn-replay-calibration.mt2f"));
    DiscardEquipmentTurnChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-titanskin-hit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-titanskin-hit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-titanskin-hit-replay-calibration.mt2f"));
    TitanSkinHitChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-treasure-despawn-movement-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-treasure-despawn-movement-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    TreasureDespawnMovementChecks.Native(path, ModelJson.RelatedFixture(path, "player-treasure-despawn-movement-replay-calibration.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-champion-enemy-death-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-champion-enemy-death-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-champion-enemy-death-preview-replay-calibration.mt2f"));
    ChampionEnemyDeathPreviewChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-mirrored-meddler-moon-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-mirrored-meddler-moon-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-mirrored-meddler-moon-replay-calibration.mt2f"));
    using var raw = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-mirrored-meddler-moon-coherent-calibration.mt2f"));
    MirroredMeddlerMoonChecks.Native(source.RootElement, replay.RootElement, raw.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-starstruck-retired-target-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-starstruck-retired-target-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-starstruck-retired-target-replay-calibration.mt2f"));
    StarstruckRetiredTargetChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-mirrored-existing-horde-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-mirrored-existing-horde-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-mirrored-existing-horde-replay-calibration.mt2f"));
    MirroredExistingHordeChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-mirrored-troop-aura-birth-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-mirrored-troop-aura-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-mirrored-troop-aura-birth-replay-calibration.mt2f"));
    MirroredTroopAuraBirthChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-mirrored-horde-birth-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-mirrored-horde-birth-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-mirrored-horde-birth-replay-calibration.mt2f"));
    MirroredHordeBirthChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-cael-moon-null-relic-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-cael-moon-null-relic-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-cael-moon-null-relic-replay-calibration.mt2f"));
    CaelMoonNullRelicChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-moon-null-boss-relic-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-moon-null-boss-relic-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moon-null-boss-relic-replay-calibration.mt2f"));
    MoonNullBossRelicChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-titan-curse-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-titan-curse-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-titan-curse-preview-replay-calibration.mt2f"));
    TitanCursePreviewChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-room-slay-status-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-room-slay-status-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-room-slay-status-replay-calibration.mt2f"));
    RoomSlayStatusChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-room-death-retained-cleanup-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-room-death-retained-cleanup-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-room-death-retained-cleanup-replay-calibration.mt2f"));
    RoomDeathRetainedCleanupChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-egg-catalog-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-egg-catalog-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var missing = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-egg-catalog-missing-observation.mt2f"));
    using var complete = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-egg-catalog-replay-calibration.mt2f"));
    PlayerEggCatalogChecks.Native(missing.RootElement, complete.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-spent-monster-spell-relic-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-spent-monster-spell-relic-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-spent-monster-spell-relic-replay-calibration.mt2f"));
    SpentMonsterSpellRelicChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-wurmkin-spike-copy-calibration.mt2f" or "player-wurmkin-spike-copy-replay-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-wurmkin-spike-copy-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-wurmkin-spike-copy-replay-calibration.mt2f"));
    WurmkinSpikeCopyChecks.Copy(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-wurmkin-spike-copy-deployment-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-wurmkin-spike-copy-deployment-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-wurmkin-spike-copy-deployment-replay-calibration.mt2f"));
    WurmkinSpikeCopyChecks.Deployment(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-echoes-past-recast-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, Path.GetFileName(path).Contains("-zero-", StringComparison.OrdinalIgnoreCase)
        ? "player-echoes-past-recast-zero-calibration.mt2f" : "player-echoes-past-recast-calibration.mt2f"))
    .Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        Path.GetFileName(path).Replace("-calibration.mt2f", "-replay-calibration.mt2f")));
    EchoesPastRecastChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-challenge-recast-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-challenge-recast-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-challenge-recast-replay-calibration.mt2f"));
    ChallengeRecastChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-intrinsic-infusion-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, Path.GetFileName(path).Contains("-zero-", StringComparison.OrdinalIgnoreCase)
        ? "player-intrinsic-infusion-zero-calibration.mt2f" : "player-intrinsic-infusion-calibration.mt2f"))
    .Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        Path.GetFileName(path).Replace("-calibration.mt2f", "-replay-calibration.mt2f")));
    IntrinsicInfusionChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-justcause-consume-copy-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-justcause-consume-copy-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-justcause-consume-copy-replay-calibration.mt2f"));
    JustCauseConsumeCopyChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-justcause-retain-copy-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-justcause-retain-copy-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-justcause-retain-copy-replay-calibration.mt2f"));
    JustCauseRetainCopyChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-unowned-relic-copy-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-unowned-relic-copy-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unowned-relic-copy-replay-calibration.mt2f"));
    UnownedRelicCopyChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-revived-sacrifice-attribution-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-revived-sacrifice-attribution-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-revived-sacrifice-attribution-replay-calibration.mt2f"));
    RevivedSacrificeAttributionChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-retaliation-revival-calibration.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    RetaliationRevivalChecks.Original(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triggered-corruption-relic-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-triggered-corruption-relic-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triggered-corruption-relic-replay-calibration.mt2f"));
    TriggeredCorruptionRelicChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triggered-corruption-", StringComparison.OrdinalIgnoreCase) &&
    !Path.GetFileName(path).StartsWith("player-triggered-corruption-relic-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-triggered-corruption-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triggered-corruption-replay-calibration.mt2f"));
    TriggeredCorruptionChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-spell-harvest-tower-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-spell-harvest-tower-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-spell-harvest-tower-replay-calibration.mt2f"));
    SpellHarvestTowerChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-native-covenant-03-ring6-refined-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "full-battle-native-covenant-03-ring6-refined-search.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-native-covenant-03-ring6-refined-replay.mt2f"));
    RandomCampaignChecks.RefinedPair(source.RootElement, replay.RootElement, 424242, 3, 5, "Banished", "Pyreborne", 35);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-native-covenant-03-ring7-release110-budget10000-loss.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    RandomCampaignChecks.Source(source.RootElement, 424242, 3, 6, "Banished", "Pyreborne", 10000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is
    "player-effect-test-rng-counterexample.mt2f" or "player-effect-test-rng-observed.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-effect-test-rng-counterexample.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    HandHighlightRngChecks.EffectCounterexample(path, ModelJson.RelatedFixture(path, "player-effect-test-rng-observed.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path) is
    "player-hand-highlight-test-rng-counterexample.mt2f" or "player-hand-highlight-test-rng-observed.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-hand-highlight-test-rng-counterexample.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    HandHighlightRngChecks.Counterexample(path, ModelJson.RelatedFixture(path, "player-hand-highlight-test-rng-observed.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path) is
    "player-hand-highlight-test-rng-calibration.mt2f" or "player-hand-highlight-test-rng-replay-calibration.mt2f" or
    "player-effect-test-rng-calibration.mt2f" or "player-effect-test-rng-replay-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, Path.GetFileName(path).StartsWith("player-effect-", StringComparison.Ordinal)
        ? "player-effect-test-rng-calibration.mt2f" : "player-hand-highlight-test-rng-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, Path.GetFileName(path).Replace("-calibration.mt2f", "-replay-calibration.mt2f")));
    HandHighlightRngChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-unit-ability-duality-counterexample.mt2f"))
    UnitAbilityDualityChecks.Counterexample(path);
foreach (string path in args.Where(path => Path.GetFileName(path) is
    "player-unit-ability-duality-calibration.mt2f" or "player-unit-ability-duality-replay-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-unit-ability-duality-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unit-ability-duality-replay-calibration.mt2f"));
    UnitAbilityDualityChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-terminal-companion-roster-counterexample.mt2f"))
    TerminalCompanionRosterChecks.Native(path);
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-terminal-companion-slot-counterexample.mt2f"))
    TerminalCompanionSlotChecks.Pair(path, ModelJson.RelatedFixture(path, "player-terminal-companion-slot-replay.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-terminal-companion-slot-observation.mt2f"))
{
    using var observation = ModelJson.ReadFixture(path);
    TerminalCompanionSlotChecks.Observation(observation.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-relic-damage-tower-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-relic-damage-tower-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-relic-damage-tower-replay-calibration.mt2f"));
    RelicDamageTowerRosterChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-last-attack-statistic-refresh-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-last-attack-statistic-refresh-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-last-attack-statistic-refresh-replay-calibration.mt2f"));
    LastAttackStatisticRefreshChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-spell-angel-death-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-spell-angel-death-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-spell-angel-death-replay-calibration.mt2f"));
    SpellAngelDeathChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-equipment-preview-owner-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-equipment-preview-owner-failure.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var failure = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-equipment-preview-owner-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-equipment-preview-owner-replay-calibration.mt2f"));
    EquipmentPreviewOwnerChecks.Native(failure.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-stronger-corruption-copy-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-stronger-corruption-copy-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-stronger-corruption-copy-replay-calibration.mt2f"));
    StrongerCorruptionCopyChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-pre-discard-spell-rng-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-pre-discard-spell-rng-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pre-discard-spell-rng-replay-calibration.mt2f"));
    PreDiscardSpellRngChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-poison-combat-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-poison-combat-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-poison-combat-replay-calibration.mt2f"));
    CorruptPoisonCombatChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-outer-boss-death-statistics-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-outer-boss-death-statistics-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-outer-boss-death-statistics-replay-calibration.mt2f"));
    OuterBossDeathStatisticsChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-spell-shield-target-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-spell-shield-target-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-spell-shield-target-replay-calibration.mt2f"));
    SpellShieldTargetChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-boxed-copy-trait-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-boxed-copy-trait-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-boxed-copy-trait-replay-calibration.mt2f"));
    BoxedCopyTraitChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-bloodsuit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-bloodsuit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-bloodsuit-replay-calibration.mt2f"));
    CorruptBloodsuitChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-diadem-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-diadem-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-diadem-replay-calibration.mt2f"));
    CorruptDiademChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-slay-enchantment-order-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-slay-enchantment-order-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-slay-enchantment-order-replay-calibration.mt2f"));
    SlayEnchantmentOrderChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-retained-sentry-target-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-retained-sentry-target-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-retained-sentry-target-replay-calibration.mt2f"));
    RetainedSentryTargetChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corruption-attack-upgrade-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corruption-attack-upgrade-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corruption-attack-upgrade-replay-calibration.mt2f"));
    CardCorruptionAttackUpgradeChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-terminal-pyre-capture-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-terminal-pyre-capture-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    TerminalPyreCaptureChecks.Native(path, ModelJson.RelatedFixture(path, "player-terminal-pyre-capture-replay-calibration.mt2f"));
    using var infernoSource = ModelJson.ReadFixture(path);
    InfernoPlacementPolicyChecks.Native(infernoSource.RootElement);
    using var fixture = ModelJson.ReadFixture(path);
    InfernoPreCombatPositionsChecks.Native(fixture.RootElement);
    string rawPath = ModelJson.RelatedFixture(path, "player-terminal-pyre-capture-raw-replay-calibration.mt2f");
    RoomCombatChecks.NativeObservedRooms(rawPath);
    using var raw = ModelJson.ReadFixture(rawPath);
    TrainCombatChecks.Native(raw.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-underlegion-third-troop-upgrade-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-underlegion-third-troop-upgrade-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-underlegion-third-troop-upgrade-replay-calibration.mt2f"));
    UnderlegionThirdTroopUpgradeChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-underlegion-second-troop-upgrade-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-underlegion-second-troop-upgrade-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-underlegion-second-troop-upgrade-replay-calibration.mt2f"));
    UnderlegionSecondTroopUpgradeChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-underlegion-troop-upgrade-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-underlegion-troop-upgrade-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-underlegion-troop-upgrade-replay-calibration.mt2f"));
    UnderlegionTroopUpgradeChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-moon-trial-gold-relic-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-moon-trial-gold-relic-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moon-trial-gold-relic-replay-calibration.mt2f"));
    MoonTrialGoldRelicChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-unit-copy-birth-catalog-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-unit-copy-birth-catalog-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unit-copy-birth-catalog-replay-calibration.mt2f"));
    UnitCopyBirthCatalogChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).Equals("player-green-recruit-preview-retirement-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var source = ModelJson.ReadFixture(path);
    GreenRecruitPreviewRetirementChecks.Native(source.RootElement, path);
}
foreach (string path in args.Where(path => Path.GetFileName(path).Equals("player-reanimate-terminal-point-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var source = ModelJson.ReadFixture(path);
    ReanimateTerminalPointChecks.Native(source.RootElement, path);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-moon-advance-consume-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-moon-advance-consume-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-moon-advance-consume-replay-calibration.mt2f"));
    MoonAdvanceConsumeChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-starstruck-conduit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-starstruck-conduit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-starstruck-conduit-replay-calibration.mt2f"));
    StarstruckConduitChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-starstruck-reduce-cost-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-starstruck-reduce-cost-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-starstruck-reduce-cost-replay-calibration.mt2f"));
    StarstruckReduceCostChecks.Native(source.RootElement, replay.RootElement);
    using var cast = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-starstruck-reduce-cost-cast-calibration.mt2f"));
    using var castReplay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-starstruck-reduce-cost-cast-replay-calibration.mt2f"));
    StarstruckReduceCostChecks.Cast(cast.RootElement, castReplay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-triple-juice-starstruck-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-triple-juice-starstruck-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-starstruck-replay-calibration.mt2f"));
    TripleJuiceStarstruckChecks.Native(source.RootElement, replay.RootElement);
    using var cast = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-starstruck-cast-calibration.mt2f"));
    using var castReplay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-starstruck-cast-replay-calibration.mt2f"));
    using var curse = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-starstruck-curse-calibration.mt2f"));
    using var curseReplay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-triple-juice-starstruck-curse-replay-calibration.mt2f"));
    TripleJuiceStarstruckChecks.Cast(cast.RootElement, castReplay.RootElement);
    TripleJuiceStarstruckChecks.Curse(curse.RootElement, curseReplay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-consumed-curse-cleanse-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-consumed-curse-cleanse-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-consumed-curse-cleanse-replay-calibration.mt2f"));
    using var terminal = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-consumed-curse-cleanse-terminal-calibration.mt2f"));
    ConsumedCurseCleanseChecks.Native(source.RootElement, replay.RootElement);
    ConsumedCurseCleanseChecks.Native(terminal.RootElement, terminal: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-unbox-relic-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-unbox-relic-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unbox-relic-replay-calibration.mt2f"));
    UnboxRelicChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-unbox-conduit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-unbox-conduit-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-unbox-conduit-replay-calibration.mt2f"));
    UnboxConduitChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-removed-ability-self-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-removed-ability-self-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-removed-ability-self-replay-calibration.mt2f"));
    RemovedAbilitySelfChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-card-type-sequence-reset-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-card-type-sequence-reset-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-card-type-sequence-reset-replay-calibration.mt2f"));
    CardTypeSequenceResetChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-pyre-max-health-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-pyre-max-health-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pyre-max-health-replay-calibration.mt2f"));
    PyreMaxHealthChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-sacrifice-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-sacrifice-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-sacrifice-preview-replay-calibration.mt2f"));
    SacrificePreviewChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-consume-kill-copy-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-consume-kill-copy-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-consume-kill-copy-replay-calibration.mt2f"));
    using var observation = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-consume-kill-copy-observation-calibration.mt2f"));
    ConsumeKillCopyChecks.Pair(source.RootElement, replay.RootElement, observation.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-recursion-permafrost-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-recursion-permafrost-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-recursion-permafrost-replay-calibration.mt2f"));
    RecursionDrawCallbacksChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-companion-world-roster-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-companion-world-roster-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    CompanionWorldRosterChecks.Native(path, ModelJson.RelatedFixture(path, "player-companion-world-roster-replay-calibration.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-pyre-attachment-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-pyre-attachment-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pyre-attachment-replay-calibration.mt2f"));
    OuterBossPyreAttachmentChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-preview-birth-stage-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-preview-birth-stage-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    PreviewBirthStageChecks.Native(path, ModelJson.RelatedFixture(path, "player-preview-birth-stage-replay-calibration.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-preview-birth-binding-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-preview-birth-binding-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-preview-birth-binding-replay-calibration.mt2f"));
    PreviewBirthBindingChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string family in new[] { "player-standby-etch-paired-boss", "player-standby-etch-final-boss" })
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith(family + "-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, family + "-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, family + "-replay-calibration.mt2f"));
    FirstOfKinExhaustChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-rage-room-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-rage-room-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-rage-room-replay-calibration.mt2f"));
    CorruptRoomAttachmentChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-pyre-ascension-queue-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-pyre-ascension-queue-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-pyre-ascension-queue-replay-calibration.mt2f"));
    PyreAscensionQueueChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-consume-equipment-order-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-consume-equipment-order-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-consume-equipment-order-replay-calibration.mt2f"));
    ConsumeEquipmentOrderChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-champion-troop-titanskin-calibration.mt2f" or "player-champion-troop-titanskin-replay-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-champion-troop-titanskin-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-champion-troop-titanskin-replay-calibration.mt2f"));
    ChampionTroopTitanskinChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-champion-troop-titanskin-many-sources-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-champion-troop-titanskin-many-sources-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-champion-troop-titanskin-many-sources-replay-calibration.mt2f"));
    ChampionTroopTitanskinChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-enemy-statistics-listeners-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-enemy-statistics-listeners-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-enemy-statistics-listeners-replay-calibration.mt2f"));
    EnemyStatisticsListenerChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-rank2-427-refined-loss.mt2f" or "player-random27-ring7-rank2-427-refined-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-427-refined-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-427-refined-loss-replay.mt2f"));
    RandomCampaignChecks.RefinedDefeatPair(source.RootElement, replay.RootElement, 51, 343);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-rank2-428-loss.mt2f" or "player-random27-ring7-rank2-428-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-428-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-428-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1761031144, 0, 6, "Pyreborne", "Underlegion", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-rank2-427-loss.mt2f" or "player-random27-ring7-rank2-427-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-427-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-427-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1761031144, 0, 6, "Pyreborne", "Underlegion", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-rank2-424-loss.mt2f" or "player-random27-ring7-rank2-424-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-424-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-424-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1761031144, 0, 6, "Pyreborne", "Underlegion", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-hellfurnace-rax-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-rax-exit-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-rax-exit-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-rax-exit-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-rax-exit-original2.mt2f"));
    HellfurnaceRaxExitChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-hellfurnace-rax-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-rax-entry-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-rax-entry-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-rax-entry-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-rax-entry-original2.mt2f"));
    HellfurnaceRaxEntryChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach ((string sourceName, string replayName, int distance) in new[] {
    ("player-random28-ring1-428-win.mt2f", "player-random28-ring1-428-win-replay.mt2f", 0),
    ("player-random28-ring2-429-win.mt2f", "player-random28-ring2-429-win-replay.mt2f", 1),
    ("player-random28-ring3-429-win.mt2f", "player-random28-ring3-429-win-replay.mt2f", 2),
    ("player-random28-ring4-429-win.mt2f", "player-random28-ring4-429-win-replay.mt2f", 3),
    ("player-random28-ring5-429-win.mt2f", "player-random28-ring5-429-win-replay.mt2f", 4) })
foreach (string path in args.Where(path => Path.GetFileName(path) == sourceName || Path.GetFileName(path) == replayName)
    .Select(path => ModelJson.RelatedFixture(path, sourceName)).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, replayName));
    RandomCampaignChecks.Pair(source.RootElement, replay.RootElement, 1632497512, 0, distance, "Hellhorned", "Awoken", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random28-ring7-437-loss.mt2f" or "player-random28-ring7-437-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring7-437-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-437-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1632497512, 0, 6, "Hellhorned", "Awoken", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random28-ring7-433-loss.mt2f" or "player-random28-ring7-433-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring7-433-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-433-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1632497512, 0, 6, "Hellhorned", "Awoken", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random28-ring6-433-refined-win.mt2f" or "player-random28-ring6-433-refined-win-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring6-433-refined-win.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-433-refined-win-replay.mt2f"));
    RandomCampaignChecks.RefinedPair(source.RootElement, replay.RootElement, 1632497512, 0, 5, "Hellhorned", "Awoken", 46);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random28-ring7-newmoon-horde-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring7-newmoon-horde-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-newmoon-horde-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-newmoon-horde-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-newmoon-horde-original2.mt2f"));
    InactiveNewMoonHordeChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random28-ring7-fullmoon-fresh-basher-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring7-fullmoon-fresh-basher-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-fullmoon-fresh-basher-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-fullmoon-fresh-basher-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-fullmoon-fresh-basher-original2.mt2f"));
    InactiveFullMoonFreshBasherChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random28-ring7-unit-purge-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring7-unit-purge-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-unit-purge-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-unit-purge-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-unit-purge-original2.mt2f"));
    UnitPurgeRelicChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random28-ring7-fullmoon-basher-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring7-fullmoon-basher-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-fullmoon-basher-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-fullmoon-basher-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring7-fullmoon-basher-original2.mt2f"));
    InactiveFullMoonBasherBumpChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random28-ring6-newmoon-boss-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-boss-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-boss-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-boss-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-boss-original2.mt2f"));
    InactiveNewMoonBossBumpChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random28-ring6-newmoon-zealot-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-zealot-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-zealot-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-zealot-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-zealot-original2.mt2f"));
    InactiveNewMoonZealotBumpChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random28-ring6-newmoon-bump-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-bump-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-bump-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-bump-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-newmoon-bump-original2.mt2f"));
    InactiveNewMoonBumpChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random28-ring6-430-loss.mt2f" or "player-random28-ring6-430-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring6-430-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-430-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1632497512, 0, 5, "Hellhorned", "Awoken", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random28-ring6-copy-imp-cache-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring6-copy-imp-cache-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-copy-imp-cache-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-copy-imp-cache-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring6-copy-imp-cache-original2.mt2f"));
    CopyImpTextCacheChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random28-ring2-inactive-bump-moon-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random28-ring2-inactive-bump-moon-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring2-inactive-bump-moon-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring2-inactive-bump-moon-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random28-ring2-inactive-bump-moon-original2.mt2f"));
    InactiveBumpMoonChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-hellfurnace-dark-sweep-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-dark-sweep-entry-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-dark-sweep-entry-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-dark-sweep-entry-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-dark-sweep-entry-original2.mt2f"));
    HellfurnaceDarkSweepEntryChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-hellfurnace-light-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-light-entry-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-light-entry-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-light-entry-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-light-entry-original2.mt2f"));
    HellfurnaceLightEntryChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-hellfurnace-heavy-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-heavy-entry-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-heavy-entry-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-heavy-entry-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-heavy-entry-original2.mt2f"));
    HellfurnaceHeavyEntryChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-hellfurnace-pyre-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-pyre-entry-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-pyre-entry-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-pyre-entry-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-pyre-entry-original2.mt2f"));
    HellfurnacePyreEntryChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-hellfurnace-dark-sweep-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-dark-sweep-exit-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-dark-sweep-exit-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-dark-sweep-exit-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-dark-sweep-exit-original2.mt2f"));
    HellfurnaceDarkSweepExitChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-hellfurnace-light-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-light-exit-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-light-exit-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-light-exit-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-light-exit-original2.mt2f"));
    HellfurnaceLightExitChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-hellfurnace-heavy-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-heavy-exit-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-heavy-exit-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-heavy-exit-repaired2.mt2f"));
    using var original2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-hellfurnace-heavy-exit-original2.mt2f"));
    HellfurnaceHeavyExitChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement, original2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-rank2-419-refined-loss.mt2f" or "player-random27-ring7-rank2-419-refined-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-419-refined-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-419-refined-loss-replay.mt2f"));
    RandomCampaignChecks.RefinedDefeatPair(source.RootElement, replay.RootElement, 54, 499);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-rank1-419-loss.mt2f" or "player-random27-ring7-rank1-419-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-rank1-419-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-rank1-419-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1761031144, 0, 6, "Pyreborne", "Underlegion", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-rank2-419-loss.mt2f" or "player-random27-ring7-rank2-419-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-419-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-rank2-419-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1761031144, 0, 6, "Pyreborne", "Underlegion", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-419-refined-loss.mt2f" or "player-random27-ring7-419-refined-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-419-refined-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-419-refined-loss-replay.mt2f"));
    RandomCampaignChecks.RefinedDefeatPair(source.RootElement, replay.RootElement, 52, 471);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-418-refined-loss.mt2f" or "player-random27-ring7-418-refined-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-418-refined-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-418-refined-loss-replay.mt2f"));
    RandomCampaignChecks.RefinedDefeatPair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-418-budget30000-loss.mt2f" or "player-random27-ring7-418-budget30000-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-418-budget30000-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-418-budget30000-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1761031144, 0, 6, "Pyreborne", "Underlegion", 30000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-418-budget10000-loss.mt2f" or "player-random27-ring7-418-budget10000-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-418-budget10000-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-418-budget10000-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1761031144, 0, 6, "Pyreborne", "Underlegion", 10000);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random27-ring7-416-loss.mt2f" or "player-random27-ring7-416-loss-replay.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-416-loss.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-416-loss-replay.mt2f"));
    RandomCampaignChecks.DefeatPair(source.RootElement, replay.RootElement, 1761031144, 0, 6, "Pyreborne", "Underlegion", 3000);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-mushy-rax-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-rax-entry-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-rax-entry-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-rax-entry-repaired2.mt2f"));
    MushyRaxEntryChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-mushy-dark-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-dark-entry-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-dark-entry-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-dark-entry-repaired2.mt2f"));
    MushyDarkEntryChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-mushy-heavy-t3-exit-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-heavy-t3-exit-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-heavy-t3-exit-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-heavy-t3-exit-repaired2.mt2f"));
    MushyHeavyT3ExitChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-mushy-rax-", StringComparison.OrdinalIgnoreCase) &&
    !Path.GetFileName(path).StartsWith("player-random27-ring7-mushy-rax-entry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-rax-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-rax-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-mushy-rax-repaired2.mt2f"));
    MushyRaxMovementChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring7-occupied-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring7-occupied-preview-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-occupied-preview-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring7-occupied-preview-repaired2.mt2f"));
    OccupiedPreviewBirthChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring6-mushy-feeder-health-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-feeder-health-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-feeder-health-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-feeder-health-repaired2.mt2f"));
    MushyFeederHealthChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring6-mushy-heavy-health-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-heavy-health-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-heavy-health-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-heavy-health-repaired2.mt2f"));
    MushyHeavyHealthChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring6-mushy-pyre-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-pyre-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-pyre-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-pyre-repaired2.mt2f"));
    MushyPyreMovementChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring6-mushy-moon-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-moon-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-moon-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-mushy-moon-repaired2.mt2f"));
    MushyMoonMovementChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring6-recruit-souls-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring6-recruit-souls-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-recruit-souls-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-recruit-souls-repaired2.mt2f"));
    GreenRecruitSoulsPreviewChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring6-recruit-blade-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring6-recruit-blade-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var original = ModelJson.ReadFixture(path);
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-recruit-blade-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring6-recruit-blade-repaired2.mt2f"));
    GreenRecruitBladePreviewChecks.Pair(original.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-random27-ring5-preview-id-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-random27-ring5-preview-id-original.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var first = ModelJson.ReadFixture(path);
    using var second = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring5-preview-id-original2.mt2f"));
    using var repaired = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring5-preview-id-repaired.mt2f"));
    using var repaired2 = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-random27-ring5-preview-id-repaired2.mt2f"));
    UnreferencedPreviewBirthChecks.Native(first.RootElement, second.RootElement, repaired.RootElement, repaired2.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-green-recruit-boss-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-green-recruit-boss-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    GreenRecruitBossPreviewChecks.Native(path,
        ModelJson.RelatedFixture(path, "player-green-recruit-boss-preview-replay-calibration.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-inferno-removal-queue-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-inferno-removal-queue-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    InfernoRemovalQueueChecks.Native(fixture.RootElement,
        ModelJson.RelatedFixture(path, "player-inferno-removal-queue-replay-calibration.mt2f"));
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-room-pre-combat-world-root.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    RoomPreCombatWorldChecks.NativeRoot(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-champion-meat-shield-boss-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-champion-meat-shield-boss-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-champion-meat-shield-boss-preview-replay-calibration.mt2f"));
    ChampionMeatShieldBossPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-champion-meat-shield-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-champion-meat-shield-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var fixture = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-champion-meat-shield-preview-replay-calibration.mt2f"));
    ChampionMeatShieldPreviewChecks.Native(fixture.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-player-harvest-listener-snapshot-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "full-battle-player-harvest-listener-snapshot-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
    HarvestListenerSnapshotChecks.Native(path, ModelJson.RelatedFixture(path, "full-battle-player-harvest-listener-snapshot-replay-calibration.mt2f"));
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-boss-aura-preview-pending-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-boss-aura-preview-pending-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-boss-aura-preview-pending-replay-calibration.mt2f"));
    EnchantmentBossPreviewChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-deathwish-enchantment-registry-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-deathwish-enchantment-registry-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-deathwish-enchantment-registry-replay-calibration.mt2f"));
    EnchantmentPreviewDeathChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-floor-transition-piercing-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-floor-transition-piercing-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-floor-transition-piercing-replay-calibration.mt2f"));
    FloorTransitionPiercingChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-equipment-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-equipment-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-equipment-replay-calibration.mt2f"));
    CorruptEquipmentChecks.Native(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-juice-magic-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-juice-magic-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var refused = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-magic-observation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-magic-replay-calibration.mt2f"));
    JuiceMagicChecks.Pair(refused.RootElement, source.RootElement, replay.RootElement);
    RoomStatusPolicyChecks.Native(source.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-juice-tome-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-juice-tome-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var refused = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-tome-observation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-tome-replay-calibration.mt2f"));
    JuiceTomeChecks.Pair(refused.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-juice-justcause-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-juice-justcause-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var refused = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-justcause-observation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-justcause-replay-calibration.mt2f"));
    JuiceJustCauseChecks.Pair(refused.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-juice-fracture-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-juice-fracture-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var refused = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-fracture-observation-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-fracture-replay-calibration.mt2f"));
    JuiceFractureChecks.Pair(refused.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-juice-ritual-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-juice-ritual-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-ritual-replay-calibration.mt2f"));
    using var observation = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-juice-ritual-observation-calibration.mt2f"));
    JuiceRitualChecks.Pair(source.RootElement, replay.RootElement, observation.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-infusion-trigger-merge-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-infusion-trigger-merge-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-infusion-trigger-merge-replay-calibration.mt2f"));
    InfusionTriggerMergeChecks.Pair(source.RootElement, replay.RootElement);
}
// Equipment catalogs are required independently of triggered unit summoning.
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-natural-hydra-graft-equipment-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-natural-hydra-graft-equipment-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-natural-hydra-graft-equipment-replay-calibration.mt2f"));
    NaturalHydraCatalogChecks.GeneratedPair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-natural-hydra-catalog-deployment-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-natural-hydra-catalog-deployment-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-natural-hydra-catalog-deployment-replay-calibration.mt2f"));
    NaturalHydraCatalogChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string stem in new[] { "player-undying-copy", "player-undying-permafrost-copy" })
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith(stem + "-deployment-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, stem + "-deployment-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, stem + "-deployment-replay-calibration.mt2f"));
    UndyingCopyOnPlayChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string stem in new[] { "player-undying-copy-effects", "player-undying-permafrost-copy-effects", "player-undying-permafrost-copy-discard" })
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith(stem + "-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, stem + "-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, stem + "-replay-calibration.mt2f"));
    UndyingCopyOnPlayChecks.EffectsPair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-slay-corruption-callback-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-slay-corruption-callback-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-slay-corruption-callback-replay-calibration.mt2f"));
    SlayCorruptionCallbackChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-discard-holdover-return-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-discard-holdover-return-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-discard-holdover-return-replay-calibration.mt2f"));
    DiscardHoldoverReturnChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-guaranteed-status-test-rng-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-guaranteed-status-test-rng-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-guaranteed-status-test-rng-replay-calibration.mt2f"));
    GuaranteedStatusTestRngChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-guaranteed-status-preview-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-guaranteed-status-preview-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-guaranteed-status-preview-replay-calibration.mt2f"));
    GuaranteedStatusPreviewChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-source-alignment-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-source-alignment-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-source-alignment-replay-calibration.mt2f"));
    CorruptSourceAlignmentChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-relic-attachment-replacement-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-relic-attachment-replacement-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-relic-attachment-replacement-replay-calibration.mt2f"));
    RelicAttachmentReplacementChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-enemy-command-attack-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-enemy-command-attack-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-enemy-command-attack-replay-calibration.mt2f"));
    EnemyCommandAttackChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-before-play-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-before-play-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-before-play-replay-calibration.mt2f"));
    CorruptBeforePlayChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-corrupt-copyability-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-corrupt-copyability-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-corrupt-copyability-replay-calibration.mt2f"));
    CorruptCopyabilityChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-destroyed-feeder-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-destroyed-feeder-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-destroyed-feeder-replay-calibration.mt2f"));
    using var raw = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-destroyed-feeder-observation-calibration.mt2f"));
    DestroyedFeederChecks.Pair(source.RootElement, replay.RootElement, raw.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-despawn-frame-removal-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-despawn-frame-removal-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-despawn-frame-removal-replay-calibration.mt2f"));
    using var observation = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-despawn-frame-removal-observation-calibration.mt2f"));
    CombatRemovalTimingChecks.DespawnFramePair(source.RootElement, replay.RootElement, observation.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-despawn-listeners-calibration.mt2f" or
    "player-despawn-listeners-replay-calibration.mt2f").Select(path => ModelJson.RelatedFixture(path,
        "player-despawn-listeners-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-despawn-listeners-replay-calibration.mt2f"));
    CombatRemovalTimingChecks.DespawnPair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("player-heal-combat-removal-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "player-heal-combat-removal-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-heal-combat-removal-replay-calibration.mt2f"));
    using var observation = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-heal-combat-removal-observation-calibration.mt2f"));
    CombatRemovalTimingChecks.HealPair(source.RootElement, replay.RootElement, observation.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-overcharge-cleanup-calibration.mt2f" or
    "player-overcharge-cleanup-replay-calibration.mt2f").Select(path => ModelJson.RelatedFixture(path,
        "player-overcharge-cleanup-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "player-overcharge-cleanup-replay-calibration.mt2f"));
    OverchargeCleanupChecks.Pair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-harvester-birth-calibration.mt2f"))
{
    using var observation = ModelJson.ReadFixture(path);
    using var fixture = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        "full-battle-harvester-birth-calibration.mt2f"));
    HarvesterBirthChecks.Component(observation.RootElement, fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "parallel-opening-portfolio-model-calibration.mt2f"))
{
    using var openingRoot = ModelJson.ReadFixture(path);
    using var route = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "parallel-horizon-route-model-calibration.mt2f"));
    ParallelOpeningPortfolioChecks.Run(openingRoot.RootElement, route.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "parallel-horizon-shallow-model-calibration.mt2f" or "parallel-horizon-route-model-calibration.mt2f")
    .Select(path => ModelJson.RelatedFixture(path, "parallel-horizon-shallow-model-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    using var shallow = ModelJson.ReadFixture(path);
    using var route = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "parallel-horizon-route-model-calibration.mt2f"));
    ParallelHorizonChecks.Run(shallow.RootElement, route.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "parallel-planner-merge-model-calibration.mt2f"))
{
    using var preferred = ModelJson.ReadFixture(path);
    using var alternative = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "parallel-planner-merge-model-counterexample.mt2f"));
    ParallelPlannerChecks.Merge(preferred.RootElement, alternative.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "pending-boss-loss-order-model-calibration.mt2f"))
{
    using var early = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-random-campaign-13-ring7-release137-budget10000-loss.mt2f"));
    using var late = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-random-campaign-13-ring7-release137-refined-loss.mt2f"));
    using var prediction = ModelJson.ReadFixture(path);
    PendingBossLossOrderChecks.Run(early.RootElement, late.RootElement, prediction.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "uninjured-pending-boss-model-counterexample-calibration.mt2f"))
{
    using var early = ModelJson.ReadFixture(path);
    using var late = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "uninjured-pending-boss-model-calibration.mt2f"));
    UninjuredPendingBossChecks.Run(early.RootElement, late.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) ==
    "full-battle-random-campaign-12-ring6-release112-budget10000-loss.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    TacticalSelectionChecks.Native(fixture.RootElement);
    TacticalSelectionChecks.CostRejections(fixture.RootElement);
}
RoomCombatChecks.Run(args.Where(path => !path.Contains("calibration", StringComparison.OrdinalIgnoreCase) &&
    !path.Contains("parallel-planner-merge-model-", StringComparison.Ordinal) &&
    !path.EndsWith("player-resumed-moon-capture-counterexample.mt2f", StringComparison.Ordinal) &&
    !path.EndsWith("player-room-attachment-birth-observed.mt2f", StringComparison.OrdinalIgnoreCase)).ToArray());
foreach (string path in args.Where(path => (Path.GetFileName(path).StartsWith("full-battle-random-campaign-", StringComparison.Ordinal) ||
    Path.GetFileName(path).StartsWith("full-battle-metagame-campaign-", StringComparison.Ordinal)) &&
    (path.EndsWith("-search.mt2f", StringComparison.Ordinal) || path.EndsWith("-loss.mt2f", StringComparison.Ordinal))))
    RandomCampaignChecks.Curated(path);
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-terminal-coroutine-planes-counterexample-calibration.mt2f"))
{
    using var counterexample = ModelJson.ReadFixture(path);
    string sourcePath = ModelJson.RelatedFixture(path, "full-battle-random-campaign-14-ring2-release143-budget10000-search.mt2f");
    string replayPath = ModelJson.RelatedFixture(path, "full-battle-random-campaign-14-ring2-release143-budget10000-replay.mt2f");
    using var source = ModelJson.ReadFixture(sourcePath);
    using var replay = ModelJson.ReadFixture(replayPath);
    TerminalCoroutinePlaneChecks.Pair(counterexample.RootElement, source.RootElement, replay.RootElement);
    TerminalEnemySlotChecks.Stages(sourcePath);
    TerminalEnemySlotChecks.Stages(replayPath);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "player-resumed-moon-capture-counterexample.mt2f"))
{
    using var counterexample = ModelJson.ReadFixture(path);
    using var source = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-random-campaign-14-ring1-release138-budget10000-search.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-random-campaign-14-ring1-release138-budget10000-replay.mt2f"));
    ResumedMoonCaptureChecks.Pair(counterexample.RootElement, source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "player-random-campaign-02-ring3-upgrade-observed-prefix.mt2f" or
    "player-random-campaign-02-ring3-permafrost-copy-observed-prefix.mt2f" or
    "player-random-campaign-02-ring3-fixed-policy-native-win.mt2f" or
    "player-random-campaign-02-ring3-relentless-preview-observed.mt2f"))
    RandomCampaignChecks.Curated(path);

foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-native-covenant-campaign-03-ring6-default-loss.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    NativeCovenantCampaignChecks.DefaultLoss(fixture.RootElement, 3, 5);
}
foreach (int ring in new[] { 2, 3, 4, 5 })
foreach (string path in args.Where(path => Path.GetFileName(path) == $"full-battle-player-native-covenant-campaign-03-ring{ring}-default-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        $"full-battle-player-native-covenant-campaign-03-ring{ring}-default-replay.mt2f"));
    NativeCovenantCampaignChecks.DefaultPair(source.RootElement, replay.RootElement, 3, ring - 1);
}
CorruptPoisonChecks.Run();
foreach (string variant in new[] { "AllyBuffer", "Fragile", "Corrupter" })
{
    string stem = variant.ToLowerInvariant();
    foreach (string path in args.Where(path => Path.GetFileName(path) == $"full-battle-outer-boss-trial-{stem}-casting.mt2f"))
    {
        using var battle = ModelJson.ReadFixture(path);
        using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, $"outer-boss-trial-{stem}-birth-calibration.mt2f"));
        using var phases = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, $"outer-boss-trial-{stem}-phase-calibration.mt2f"));
        using var controller = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, $"boss-action-trial-{stem}-controller-calibration.mt2f"));
        using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, $"full-battle-outer-boss-trial-{stem}-replay.mt2f"));
        using var relentless = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, $"outer-boss-trial-{stem}-relentless-turn-calibration.mt2f"));
        using var relentlessPhases = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, $"outer-boss-trial-{stem}-relentless-phase-calibration.mt2f"));
        OuterBossTrialChecks.Native(variant, battle.RootElement, birth.RootElement, phases.RootElement, controller.RootElement);
        OuterBossTrialChecks.Pair(variant, battle.RootElement, replay.RootElement);
        OuterBossCorrupterChecks.Relentless(relentless.RootElement, relentlessPhases.RootElement,
            OuterBossTrialChecks.Boss(variant), variant == "AllyBuffer" ? 7105 : variant == "Fragile" ? 7961 : 8745);
    }
}
foreach (string path in args.Where(path => Path.GetFileName(path).Contains("corrupter", StringComparison.OrdinalIgnoreCase))
    .GroupBy(path => Path.GetDirectoryName(Path.GetFullPath(path))).Select(group => group.First()))
{
    using var battle = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-outer-boss-corrupter-casting.mt2f"));
    using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "outer-boss-corrupter-birth-calibration.mt2f"));
    using var phases = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "outer-boss-corrupter-phase-calibration.mt2f"));
    using var controller = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "boss-action-corrupter-controller-calibration.mt2f"));
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-outer-boss-corrupter-casting-replay.mt2f"));
    using var relentless = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "outer-boss-corrupter-relentless-turn-calibration.mt2f"));
    using var relentlessPhases = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "outer-boss-corrupter-relentless-phase-calibration.mt2f"));
    OuterBossCorrupterChecks.Native(battle.RootElement, birth.RootElement, phases.RootElement, controller.RootElement);
    OuterBossCorrupterChecks.Pair(battle.RootElement, replay.RootElement);
    OuterBossCorrupterChecks.Relentless(relentless.RootElement, relentlessPhases.RootElement);
}
foreach (string path in args.Where(path => path.Contains("full-battle-outer-boss-fragile-no-cards", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossVariantChecks.Battle(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("outer-boss-fragile-birth-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossBirthChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("outer-boss-fragile-phase-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    bool partial = !fixture.RootElement.GetProperty("ForcedSpawnQueueEmpty").GetBoolean();
    OuterBossPhaseChecks.Native(fixture.RootElement, "Boss_Level8_Fragile", earlyDefeat: partial);
}
foreach (string path in args.Where(path => path.Contains("outer-boss-fragile-relentless-phase-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossPhaseChecks.Native(fixture.RootElement, "Boss_Level8_Fragile");
}
foreach (string path in args.Where(path => path.Contains("outer-boss-fragile-pyre-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossPyreChecks.Native(fixture.RootElement, "Boss_Level8_Fragile", pyreHealthControl: true);
}
foreach (string path in args.Where(path => path.Contains("outer-boss-fragile-pyre-turn-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossPyreChecks.Turns(fixture.RootElement, "Boss_Level8_Fragile", pyreHealthControl: true);
}
foreach (string path in args.Where(path => path.Contains("boss-action-fragile-controller-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    BossActionControllerChecks.Native(fixture.RootElement, "Boss_Level8_Fragile", minimumOperations: 6);
}
foreach (string path in args.Where(path => path.Contains("outer-boss-pyre-turn-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("outer-boss-pyre-victory-turn-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossPyreChecks.Turns(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("outer-boss-pyre-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("outer-boss-pyre-victory-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossPyreChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("outer-boss-birth-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("outer-boss-instantiation-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("outer-boss-occupied-birth-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    if (Path.GetFileName(path) == "outer-boss-birth-calibration-angel-duo.mt2f")
        AngelDuoBirthChecks.Native(fixture.RootElement);
    else if (Path.GetFileName(path) == "outer-boss-birth-calibration-angel-duo-natural-covenant03.mt2f")
        AngelDuoBirthChecks.Native(fixture.RootElement, natural: true);
    else OuterBossBirthChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-native-covenant-02-angel-duo.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoBirthChecks.Battle(fixture.RootElement, path);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-angel-duo-natural-covenant03.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoBirthChecks.Battle(fixture.RootElement, path, natural: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "angel-duo-relentless-entry-calibration.mt2f" or
    "angel-duo-paired-phase-calibration.mt2f" or "angel-duo-paired-pyre-calibration.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    if (Path.GetFileName(path) == "angel-duo-relentless-entry-calibration.mt2f") AngelDuoRelentlessChecks.Entry(fixture.RootElement);
    else if (Path.GetFileName(path) == "angel-duo-paired-phase-calibration.mt2f") AngelDuoRelentlessChecks.Phases(fixture.RootElement);
    else AngelDuoRelentlessChecks.Pyre(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "angel-duo-inner-death-calibration.mt2f" or "angel-duo-outer-death-calibration.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoDeathChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "angel-duo-companion-phase-calibration.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoCompanionPhaseChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-natural-angel-pair-cache-", StringComparison.OrdinalIgnoreCase))
    .Select(path => ModelJson.RelatedFixture(path, "full-battle-natural-angel-pair-cache-calibration.mt2f")).Distinct(StringComparer.OrdinalIgnoreCase))
{
    NaturalAngelPairCacheChecks.Pair(path, ModelJson.RelatedFixture(path, "full-battle-natural-angel-pair-cache-replay-calibration.mt2f"));
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "angel-duo-forced-relentless-calibration.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoForcedRelentlessChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-angel-duo-incant.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoIncantChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-pyrebane-targets-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    PyreBaneChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-controller-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossPhaseChecks.Controllers(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-phase-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("true-final-boss-exhausted-phase-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossPhaseChecks.Phases(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-spawn-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossSpawnChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-scheduled-spawn-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossScheduledChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-continuation-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossCombatFlowChecks.Continuation(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-passive-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossCombatFlowChecks.Passive(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-unit-turn-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossUnitTurnChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-dormant", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossDormantChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-relentless-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossRelentlessChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("true-final-boss-ordinary-ally-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossOrdinaryAllyChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("true-final-boss-ally-upgrade-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossAllyUpgradeChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("true-final-boss-paid-spell-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossPaidSpellChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("true-final-boss-allied-paid-spell-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossPaidSpellChecks.Native(fixture.RootElement, allied: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("true-final-boss-triggered-paid-spell-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossPaidSpellChecks.Native(fixture.RootElement, allied: true, triggeredAlly: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).Equals("true-final-boss-triggered-command.mt2f", StringComparison.OrdinalIgnoreCase) ||
    Path.GetFileName(path).Equals("true-final-boss-triggered-pyre-command.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossCommandedAttackChecks.Native(fixture.RootElement,
        pyreCommand: Path.GetFileName(path).Contains("pyre", StringComparison.OrdinalIgnoreCase), triggeredAlly: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).Equals("true-final-boss-pyre-command.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossCommandedAttackChecks.Native(fixture.RootElement, pyreCommand: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path).Equals("true-final-boss-commanded-attack.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossCommandedAttackChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("true-final-boss-protected-spell-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossProtectedSpellChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).Equals("true-final-boss-triggered-ordinary-pyre.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossAlliedLethalChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-lethal-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("true-final-boss-lethal-preview-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossLethalChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-multi-allied-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossAlliedChecks.Native(fixture.RootElement, multi: true);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-allied-battle-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossAlliedChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-full-battle-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossBattleChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-covenant-outer-boss-", StringComparison.OrdinalIgnoreCase)))
    CovenantOuterBossChecks.CuratedNative(path);

foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-chosen-incant-attack.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    StartingCovenantChecks.ChosenNative(fixture.RootElement, path);
}

foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-native-covenant-outer-boss-", StringComparison.OrdinalIgnoreCase) ||
    Path.GetFileName(path).StartsWith("full-battle-player-native-covenant-outer-boss-", StringComparison.OrdinalIgnoreCase) &&
    Path.GetFileName(path).EndsWith("-search.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    StartingCovenantChecks.CuratedOuter(fixture.RootElement, path, Path.GetFileName(path).StartsWith("full-battle-player-", StringComparison.OrdinalIgnoreCase));
}

foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-native-covenant-final-boss-", StringComparison.OrdinalIgnoreCase) ||
    Path.GetFileName(path).StartsWith("full-battle-player-native-covenant-final-boss-", StringComparison.OrdinalIgnoreCase) &&
    Path.GetFileName(path).EndsWith("-search.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    StartingCovenantChecks.CuratedFinal(fixture.RootElement, path, Path.GetFileName(path).StartsWith("full-battle-player-", StringComparison.OrdinalIgnoreCase));
}

foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-native-covenant-startup-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    StartingCovenantChecks.Native(fixture.RootElement, path);
}

foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-player-native-covenant-startup", StringComparison.Ordinal) &&
    Path.GetFileName(path).EndsWith("-search.mt2f", StringComparison.Ordinal)))
{
    using var source = ModelJson.ReadFixture(path);
    string suffix = Path.GetFileNameWithoutExtension(path)["full-battle-player-native-covenant-startup".Length..^"-search".Length];
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-native-covenant-startup" + suffix + "-replay.mt2f"));
    StartingCovenantChecks.Pair(source.RootElement, replay.RootElement, suffix.Length > 0 ? int.Parse(suffix[1..]) : 1);
}

foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-player-covenant-outer-boss-", StringComparison.OrdinalIgnoreCase) &&
    path.EndsWith("-search.mt2f", StringComparison.OrdinalIgnoreCase)))
    CovenantOuterBossChecks.CuratedPair(path);

foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-covenant-enemy-stats-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    CovenantEnemyStatsChecks.Native(fixture.RootElement, path);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-covenant-battle-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossBattleChecks.Covenant(fixture.RootElement, path);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-preview-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossPreviewChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-post-combat-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossPostCombatChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-birth-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossChecks.Birth(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-linked-health-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    LinkedHealthChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-life-link-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    LifeLinkChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-health-updates-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossHealthChecks.Native(fixture.RootElement);
    LinkedBossHealthChecks.Bridge(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-live-world-observation", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    LinkedBossHealthChecks.Capture(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("true-final-boss-damage-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("true-final-boss-all-target-damage-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("true-final-boss-spell-damage-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossDamageChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("true-final-boss-death-", StringComparison.OrdinalIgnoreCase) ||
    Path.GetFileName(path).StartsWith("true-final-boss-terminal-damage-", StringComparison.OrdinalIgnoreCase) ||
    Path.GetFileName(path).StartsWith("true-final-boss-terminal-spell-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    TrueFinalBossDeathChecks.Native(fixture.RootElement, Path.GetFileName(path).StartsWith("true-final-boss-terminal-", StringComparison.OrdinalIgnoreCase));
}
foreach (string path in args.Where(path => path.Contains("outer-boss-turn-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossTurnChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("full-battle-progressed-ring8-", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossTurnChecks.Deployment(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("outer-boss-phase-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("outer-boss-relentless-phase-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("outer-boss-occupied-phase-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("outer-boss-natural-relentless-phase-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OuterBossPhaseChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("boss-action-controller-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    BossActionControllerChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("boss-action-target-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    BossActionTargetChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("retired-unit-destruction-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    RetiredUnitDestructionChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("corruption-status-calibration", StringComparison.OrdinalIgnoreCase)))
    CorruptionStatusChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("undying-boss-preview-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    UndyingBossPreviewChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("intrinsic-opening-draw-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    IntrinsicOpeningDrawChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("planner-deployment-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    PlannerDeploymentChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("planner-score-plateau-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    PlannerPlateauChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.Contains("card-modifier-calibration", StringComparison.OrdinalIgnoreCase)))
    CardModifierChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("mageblade", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    MagebladeChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-card-play-magic-power", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    RelicCardPlayMagicPowerChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-two-charges-on-card-consumed", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    RelicCardPlayCorruptionChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-balatro-event-yorick", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OriginalBalatroEventYorickChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-balatro-event-cavendish", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OriginalBalatroEventCavendishChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-card-draw-on-card-play", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    RelicCardDrawOnCardPlayChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-carriage-jack", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    RelicCardPlayRoomCapacityChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-first-room-attachment", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OriginalFirstRoomAttachmentChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-start-room-attachment", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OriginalStartRoomAttachmentChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-room-entry-status-relics", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OriginalRoomEntryStatusRelicChecks.Native(document.RootElement, required: true);
}
foreach (string path in args.Where(path => path.Contains("original-moon-phase-energy-relic", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OriginalMoonPhaseEnergyRelicChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-moon-phase-heal-relic", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OriginalMoonPhaseHealRelicChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("original-moon-phase-status-relic", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OriginalMoonPhaseStatusChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("card-upgrade-mask-calibration", StringComparison.OrdinalIgnoreCase)))
    CardUpgradeMaskChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("card-modifier-overflow-calibration", StringComparison.OrdinalIgnoreCase)))
    CardModifierOverflowChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("card-trait-composition-calibration", StringComparison.OrdinalIgnoreCase)))
    CardTraitCompositionChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("conduit-movement-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("conduit-enemy-movement-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    ConduitMovementChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("room-moon-callback-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("room-moon-movement-calibration", StringComparison.OrdinalIgnoreCase) ||
    path.Contains("room-moon-enemy-movement-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    RoomMoonCallbackChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-refresh-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveMoonRefreshChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-movement-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveMoonMovementChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-inferno-movement-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveInfernoMovementChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-inferno-exit-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveInfernoExitChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-mushy-movement-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveMushyMovementChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-mushy-turn-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveMushyTurnChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-inferno-turn-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveInfernoTurnChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-mushy-two-turns-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveMushyTwoTurnChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-hellfurnace-movement-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveHellfurnaceMovementChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-room-batch-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveRoomBatchChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-inactive-trigger-rooms-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveRoomBatchChecks.TriggerRooms(document.RootElement);
}
foreach (string path in args.Where(path =>
    path.EndsWith("room-moon-inactive-original-boilerroom-turn-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-inactive-original-sacrificialchamber-turn-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    InactiveOriginalRoomTurnChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-eclipse-chamber-movement.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    EclipseChamberChecks.Movement(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-eclipse-chamber-enemy-movement.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-eclipse-chamber-enemy-movement-replay.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-eclipse-chamber-enemy-callbacks.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-eclipse-chamber-enemy-callbacks-replay.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    EclipseChamberChecks.EnemyMovement(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-eclipse-chamber-enemy-conduit.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-eclipse-chamber-enemy-conduit-replay.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    EclipseChamberChecks.EnemyConduit(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-eclipse-chamber-mixed-conduit.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-eclipse-chamber-mixed-conduit-replay.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    MixedConduitChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("room-moon-spell-upgrade-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-spell-threshold-relic-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    Path.GetFileName(path).StartsWith("room-moon-spell-covenant-", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-spell-status-relic-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-spell-hand-power-relic-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-spell-phase-heal-relic-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-spell-phase-energy-relic-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-spell-healing-relic-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-spell-cost-relic-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-spell-attack-relic-calibration.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("room-moon-spell-advance-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    if (Path.GetFileName(path) == "room-moon-spell-threshold-relic-calibration.mt2f")
        MoonSpellThresholdCompositionChecks.Component(document.RootElement);
    else RoomMoonSpellUpgradeChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("player-moon-room-turn-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    PlayerMoonRoomSpellChecks.TurnBoundary(document.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-moon-room-phase-energy-relic-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        "full-battle-player-moon-room-phase-energy-relic-replay.mt2f"));
    PlayerMoonRoomSpellChecks.Pair(source.RootElement, replay.RootElement, requirePhaseEnergyRelic: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-moon-room-threshold-relic-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        "full-battle-player-moon-room-threshold-relic-replay.mt2f"));
    MoonSpellThresholdCompositionChecks.PlayerPair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-moon-room-status-relic-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        "full-battle-player-moon-room-status-relic-replay.mt2f"));
    PlayerMoonRoomSpellChecks.Pair(source.RootElement, replay.RootElement, requireStatusRelic: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-moon-room-covenant03-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        "full-battle-player-moon-room-covenant03-replay.mt2f"));
    PlayerMoonRoomSpellChecks.Pair(source.RootElement, replay.RootElement, requireCovenant03: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is "heavenfall-focus-native-prefix.mt2f" or "heavenfall-death-focus-native-prefix.mt2f"))
{
    using var document = ModelJson.ReadFixture(path);
    HeavenfallFocusChecks.Prefix(document.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-moon-room-hand-power-relic-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        "full-battle-player-moon-room-hand-power-relic-replay.mt2f"));
    PlayerMoonRoomSpellChecks.Pair(source.RootElement, replay.RootElement, requireHandPowerRelic: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-moon-room-phase-heal-relic-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        "full-battle-player-moon-room-phase-heal-relic-replay.mt2f"));
    PlayerMoonRoomSpellChecks.Pair(source.RootElement, replay.RootElement, requirePhaseHealRelic: true);
}
foreach (string path in args.Where(path => path.EndsWith("player-fragile-budget-boundary.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    ShorterAdviceBudgetChecks.Run(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("advisor-atomic-budget-failure.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    AtomicAdviceBudgetChecks.Run(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("advisor-ordinary-budget-failure.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OrdinaryAdviceBudgetChecks.Run(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-original-moon-card-upgrades-room-mask.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-threshold-relic.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-status-relic.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-covenant03.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-hand-power-relic.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-phase-heal-relic.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-phase-energy-relic.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-healing-relic.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-healing-relic-replay.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-cost-relic.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-cost-relic-replay.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-attack-relic.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-attack-relic-replay.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-lunacy.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-lunacy-replay.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-room-mask-replay.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-original-moon-card-upgrades-replay.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    OriginalMoonCardUpgradesChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("holdover-variants-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    HoldoverVariantChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("full-battle-retired-aura-card-kill", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    RetiredAuraChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-train-heal-per-ember.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    EmberTrainHealChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-train-heal-per-ember-x.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    EmberTrainHealChecks.XCost(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("player-terminal-copy-target-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    PlayerTerminalCopyChecks.TargetBoundary(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("full-battle-terminal-purge-copy", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    TerminalPurgeCopyChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("full-battle-terminal-copy-on-play", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    TerminalCopyOnPlayChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("full-battle-copy-on-play", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    CopyOnPlayChecks.Native(document.RootElement);
}
foreach (string prefix in new[] { "ordinary-continuation", "cross-turn-scroll" })
{
    string? sourcePath = args.FirstOrDefault(path => path.EndsWith($"full-battle-player-{prefix}-search.mt2f", StringComparison.OrdinalIgnoreCase));
    string? replayPath = args.FirstOrDefault(path => path.EndsWith($"full-battle-player-{prefix}-replay.mt2f", StringComparison.OrdinalIgnoreCase));
    if (sourcePath != null && replayPath != null)
    {
        using var source = ModelJson.ReadFixture(sourcePath);
        using var replay = ModelJson.ReadFixture(replayPath);
        OrdinaryAdviceChecks.Run(source.RootElement);
        OrdinaryAdviceChecks.NativePair(source.RootElement, replay.RootElement);
        FloorBrowseAdviceChecks.NativePair(source.RootElement, replay.RootElement);
    }
}
foreach (string path in args.Where(path => path.EndsWith("player-live-conduit-floor-scroll.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    FloorBrowseAdviceChecks.LiveScroll(fixture.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("player-live-moon-continuation.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    LiveMoonContinuationChecks.Run(fixture.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("player-live-arkion-pyre-unavailable.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var live = ModelJson.ReadFixture(path);
    using var native = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-live-arkion-pyre.mt2f"));
    LiveArkionPyreChecks.Run(live.RootElement, native.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-player-live-arkion-pyre.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var native = ModelJson.ReadFixture(path);
    using var birth = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "outer-boss-birth-live-arkion-pyre.mt2f"));
    LiveArkionPyreChecks.Native(native.RootElement, birth.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("player-live-arkion-pyre-observed-prefix.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    RollingAdviceChecks.ObservedSuccessors(fixture.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("player-live-empty-deployment-advice.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    DeploymentAdviceBudgetChecks.Run(fixture.RootElement);
}

foreach (string path in args.Where(path => path.EndsWith("player-live-forsaken-trial.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OpeningForsakenTrialChecks.Live(fixture.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-original-opening-forsaken-covenant10.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    OpeningForsakenTrialChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-original-moon-card-upgrades-live-relics-covenant10.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    LiveMoonContinuationChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("player-room-attachment-birth-observed.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    RoomAttachmentBirthChecks.Observed(document.RootElement);
    RollingAdviceChecks.ObservedSuccessors(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-stewards-quarters-birth-order.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    StewardsQuartersChecks.Native(document.RootElement);
}
{
    string? sourcePath = args.FirstOrDefault(path => path.EndsWith("full-battle-player-natural-ring7-ordinary-search.mt2f", StringComparison.OrdinalIgnoreCase));
    string? replayPath = args.FirstOrDefault(path => path.EndsWith("full-battle-player-natural-ring7-ordinary-replay.mt2f", StringComparison.OrdinalIgnoreCase));
    if (sourcePath != null && replayPath != null)
    {
        using var source = ModelJson.ReadFixture(sourcePath);
        using var replay = ModelJson.ReadFixture(replayPath);
        BattleStateKeyChecks.Run(source.RootElement);
        NaturalRing7TacticsChecks.RestartPair(source.RootElement, replay.RootElement, defaults: true);
        OrdinaryAdviceChecks.NativePair(source.RootElement, replay.RootElement);
    }
}
foreach (string prefix in new[] { "natural-ring7-short-budget", "state-key", "boss-fragile-short-budget" })
{
    string? sourcePath = args.FirstOrDefault(path => path.EndsWith($"full-battle-player-{prefix}-search.mt2f", StringComparison.OrdinalIgnoreCase));
    string? replayPath = args.FirstOrDefault(path => path.EndsWith($"full-battle-player-{prefix}-replay.mt2f", StringComparison.OrdinalIgnoreCase));
    if (sourcePath == null || replayPath == null) continue;
    using var source = ModelJson.ReadFixture(sourcePath);
    using var replay = ModelJson.ReadFixture(replayPath);
    if (prefix == "state-key") BattleStateKeyChecks.NativePair(source.RootElement, replay.RootElement);
    else if (prefix == "boss-fragile-short-budget")
    {
        PlayerOuterBossChecks.FragileShortBudgetPair(source.RootElement, replay.RootElement);
        string? failurePath = args.FirstOrDefault(path => path.EndsWith("advisor-ordinary-budget-failure.mt2f", StringComparison.OrdinalIgnoreCase));
        if (failurePath != null)
        {
            using var failure = ModelJson.ReadFixture(failurePath);
            OrdinaryAdviceBudgetChecks.NativeRecovery(failure.RootElement, source.RootElement);
        }
    }
    else NaturalRing7TacticsChecks.DefaultWinningPair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => path.Contains("full-battle-natural-ring7-copy-on-play", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    CopyOnPlayChecks.Native(document.RootElement, natural: true);
    NaturalMovementCaptureChecks.Native(document.RootElement);
    BattlePlannerChecks.TacticalSeed(document.RootElement, naturalRing7: true);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-natural-ring7-tactical-win.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    NaturalRing7TacticsChecks.Native(document.RootElement);
}
{
    string? sourcePath = args.FirstOrDefault(path => path.EndsWith("full-battle-player-natural-ring7-search.mt2f", StringComparison.OrdinalIgnoreCase));
    string? replayPath = args.FirstOrDefault(path => path.EndsWith("full-battle-player-natural-ring7-replay.mt2f", StringComparison.OrdinalIgnoreCase));
    if (sourcePath != null && replayPath != null)
    {
        using var source = ModelJson.ReadFixture(sourcePath);
        using var replay = ModelJson.ReadFixture(replayPath);
        NaturalRing7TacticsChecks.PlayerPair(source.RootElement, replay.RootElement);
    }
}
{
    foreach (string preset in new[] { "clean", "default" })
    {
        string? source = args.FirstOrDefault(path => path.EndsWith($"full-battle-player-natural-ring7-{preset}-search.mt2f", StringComparison.OrdinalIgnoreCase));
        string? replay = args.FirstOrDefault(path => path.EndsWith($"full-battle-player-natural-ring7-{preset}-replay.mt2f", StringComparison.OrdinalIgnoreCase));
        if (source != null && replay != null)
        {
            using var first = ModelJson.ReadFixture(source);
            using var second = ModelJson.ReadFixture(replay);
            NaturalRing7TacticsChecks.RestartPair(first.RootElement, second.RootElement, defaults: preset == "default");
        }
    }
}
{
    string? sourcePath = args.FirstOrDefault(path => path.EndsWith("full-battle-player-campaign-trial-gold-search.mt2f", StringComparison.OrdinalIgnoreCase));
    string? replayPath = args.FirstOrDefault(path => path.EndsWith("full-battle-player-campaign-trial-gold-replay.mt2f", StringComparison.OrdinalIgnoreCase));
    if (sourcePath != null && replayPath != null)
    {
        using var source = ModelJson.ReadFixture(sourcePath);
        using var replay = ModelJson.ReadFixture(replayPath);
        CampaignTrialGoldBattleChecks.PlayerPair(source.RootElement, replay.RootElement);
    }
}
{
    string? sourcePath = args.FirstOrDefault(path => path.EndsWith("full-battle-player-boss-corrupter-search.mt2f", StringComparison.OrdinalIgnoreCase));
    string? replayPath = args.FirstOrDefault(path => path.EndsWith("full-battle-player-boss-corrupter-replay.mt2f", StringComparison.OrdinalIgnoreCase));
    if (sourcePath != null && replayPath != null)
    {
        using var source = ModelJson.ReadFixture(sourcePath);
        using var replay = ModelJson.ReadFixture(replayPath);
        PlayerOuterBossChecks.CorrupterWinningPair(source.RootElement, replay.RootElement);
    }
}
foreach (var variant in new[] { (Name: "mass", Native: "Mass"), (Name: "corruption", Native: "Corruption"),
    (Name: "spikes", Native: "Spikes") })
{
    foreach (string path in args.Where(path => Path.GetFileName(path) == "outer-boss-birth-calibration-fleshweaver-" + variant.Name + ".mt2f"))
    {
        using var fixture = ModelJson.ReadFixture(path);
        FleshweaverChecks.Birth(fixture.RootElement, variant.Native);
    }
    foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-fleshweaver-" + variant.Name + "-baseline.mt2f" ||
        Path.GetFileName(path) == "full-battle-fleshweaver-" + variant.Name + "-native-spells.mt2f"))
    {
        using var fixture = ModelJson.ReadFixture(path);
        FleshweaverChecks.Battle(fixture.RootElement, path, variant.Native, Path.GetFileName(path).Contains("native-spells"));
    }
    foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-fleshweaver-" + variant.Name + "-search.mt2f"))
    {
        using var source = ModelJson.ReadFixture(path);
        using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-fleshweaver-" + variant.Name + "-replay.mt2f"));
        NativeCovenantCampaignChecks.FleshweaverPair(source.RootElement, replay.RootElement, variant.Native);
    }
}
foreach (string path in args.Where(path => Path.GetFileName(path) is
    "full-battle-arkion-rage-baseline.mt2f" or "full-battle-arkion-rage-native-spells.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    ArkionRageChecks.Battle(fixture.RootElement, path, Path.GetFileName(path).Contains("native-spells"));
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-arkion-rage-natural-covenant03.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    ArkionRageChecks.Battle(fixture.RootElement, path, requireGrowth: false, natural: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "outer-boss-birth-calibration-arkion-rage-natural-covenant03.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    ArkionRageChecks.Birth(fixture.RootElement, natural: true);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-arkion-rage-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-arkion-rage-replay.mt2f"));
    NativeCovenantCampaignChecks.ArkionRagePair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "outer-boss-birth-calibration-arkion-rage.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    ArkionRageChecks.Birth(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is
    "full-battle-arkion-push-baseline.mt2f" or "full-battle-arkion-push-native-spells.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    ArkionPushChecks.Battle(fixture.RootElement, path, Path.GetFileName(path).Contains("native-spells"));
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "outer-boss-birth-calibration-arkion-push.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    ArkionPushChecks.Birth(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-arkion-push-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-arkion-push-replay.mt2f"));
    NativeCovenantCampaignChecks.ArkionPushPair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-arkion-pyre.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    ArkionPyreChecks.Battle(fixture.RootElement, path);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "outer-boss-birth-calibration-arkion-pyre.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    ArkionPyreChecks.Birth(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-arkion-pyre-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-arkion-pyre-replay.mt2f"));
    NativeCovenantCampaignChecks.ArkionPyrePair(source.RootElement, replay.RootElement);
}
foreach (var variant in new[] { (Name: "atkhp", Native: "AtkHP"), (Name: "damage-shield", Native: "DamageShield"),
    (Name: "lifesteal", Native: "Lifesteal") })
{
    foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-cael-" + variant.Name + "-search.mt2f"))
    {
        using var source = ModelJson.ReadFixture(path);
        using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-cael-" + variant.Name + "-replay.mt2f"));
        NativeCovenantCampaignChecks.CaelPair(source.RootElement, replay.RootElement, variant.Native);
    }
    foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-cael-" + variant.Name + ".mt2f"))
    {
        using var fixture = ModelJson.ReadFixture(path);
        CaelChecks.Battle(fixture.RootElement, path, variant.Native);
    }
    foreach (string path in args.Where(path => Path.GetFileName(path) == "outer-boss-birth-calibration-cael-" + variant.Name + ".mt2f"))
    {
        using var fixture = ModelJson.ReadFixture(path);
        CaelChecks.Birth(fixture.RootElement, variant.Native);
    }
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-angel-duo-loop-resolve.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoVariantChecks.Battle(fixture.RootElement, path);
}
foreach (string path in args.Where(path => Path.GetFileName(path) is
    "full-battle-angel-duo-revenge-baseline.mt2f" or "full-battle-angel-duo-revenge-harvest.mt2f" or
    "full-battle-angel-duo-revenge-native-spells.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoVariantChecks.RevengeHarvest(fixture.RootElement, path,
        Path.GetFileName(path) != "full-battle-angel-duo-revenge-baseline.mt2f",
        Path.GetFileName(path) != "full-battle-angel-duo-revenge-native-spells.mt2f");
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "angel-duo-harvest-calibration.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoHarvestChecks.Native(fixture.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-angel-duo-loop-resolve-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-angel-duo-loop-resolve-replay.mt2f"));
    NativeCovenantCampaignChecks.AngelDuoVariantPair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "full-battle-player-angel-duo-revenge-harvest-search.mt2f"))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-angel-duo-revenge-harvest-replay.mt2f"));
    NativeCovenantCampaignChecks.AngelDuoVariantPair(source.RootElement, replay.RootElement, "RevengeHarvest");
}
foreach (string path in args.Where(path => Path.GetFileName(path) == "outer-boss-birth-calibration-angel-duo-revenge-harvest.mt2f"))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoVariantChecks.Birth(fixture.RootElement, "RevengeHarvest");
}
foreach (string path in args.Where(path => path.EndsWith("outer-boss-birth-calibration-angel-duo-loop-resolve.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    AngelDuoVariantChecks.Birth(fixture.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-player-advisor-capture-search.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-advisor-capture-replay.mt2f"));
    Check(source.RootElement.GetProperty("PlayerAdvisor").GetProperty("Overlay")
        .GetProperty("PublicationRootChecks").GetInt32() > 0, "Missing mandatory fresh-publication observations.");
    StartingCovenantChecks.Pair(source.RootElement, replay.RootElement, 2);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-player-angel-duo-search.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path, "full-battle-player-angel-duo-replay.mt2f"));
    NativeCovenantCampaignChecks.AngelDuoPair(source.RootElement, replay.RootElement);
}
foreach (string path in args.Where(path => Path.GetFileName(path).StartsWith("full-battle-player-native-covenant-campaign-", StringComparison.Ordinal) &&
    path.EndsWith("-search.mt2f", StringComparison.Ordinal)))
{
    var name = System.Text.RegularExpressions.Regex.Match(Path.GetFileName(path),
        @"^full-battle-player-native-covenant-campaign-(?<rank>\d{2})-ring(?<ring>[2-8])-search\.mt2f$");
    Check(name.Success, "Invalid curated cumulative campaign fixture name.");
    using var source = ModelJson.ReadFixture(path);
    using var replay = ModelJson.ReadFixture(ModelJson.RelatedFixture(path,
        Path.GetFileName(path).Replace("-search.mt2f", "-replay.mt2f", StringComparison.Ordinal)));
    NativeCovenantCampaignChecks.Pair(source.RootElement, replay.RootElement,
        int.Parse(name.Groups["rank"].Value), int.Parse(name.Groups["ring"].Value) - 1);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-natural-fragile-no-cards.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-natural-fragile-status.mt2f", StringComparison.OrdinalIgnoreCase) ||
    path.EndsWith("full-battle-natural-fragile-titanite.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    NaturalFragileChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("full-battle-event-grafted-equipment", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    EventGraftChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.EndsWith("full-battle-conditional-pyre-lethal.mt2f", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    ConditionalPyreDamageChecks.Lethal(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("titanite-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    TitaniteChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("status-trigger-order-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var fixture = ModelJson.ReadFixture(path);
    StatusTriggerOrderChecks.Native(fixture.RootElement, damage: true);
}
foreach (string path in args.Where(path => path.Contains("titanite-combinations-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    TitaniteCombinationChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("titanite-weakness-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    TitaniteWeaknessChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("boss-preview-sweep-calibration", StringComparison.OrdinalIgnoreCase)))
    BossPreviewSweepChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("permanent-trait-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var document = ModelJson.ReadFixture(path);
    PermanentTraitChecks.Native(document.RootElement);
}
foreach (string path in args.Where(path => path.Contains("card-status-composition-calibration", StringComparison.OrdinalIgnoreCase)))
    CardStatusCompositionChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("card-owned-mask-calibration", StringComparison.OrdinalIgnoreCase)))
    CardOwnedMaskChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("card-upgrade-lifecycle-calibration", StringComparison.OrdinalIgnoreCase)))
    CardUpgradeLifecycleChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("moon-card-upgrade-calibration", StringComparison.OrdinalIgnoreCase)))
{
    using var moonUpgradeDocument = ModelJson.ReadFixture(path);
    MoonCardUpgradeChecks.Native(moonUpgradeDocument.RootElement);
}
foreach (string path in args.Where(path => path.Contains("relic-card-upgrade-calibration", StringComparison.OrdinalIgnoreCase)))
    RelicCardUpgradeChecks.Native(path);
foreach (string path in args.Where(path => Path.GetFileName(path).Equals("rng-calibration.mt2f", StringComparison.OrdinalIgnoreCase)))
    RngChecks.Run(path);
foreach (string path in args.Where(path => path.Contains("gold-reward-calibration", StringComparison.OrdinalIgnoreCase)))
    GoldRewardChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("campaign-relic-calibration", StringComparison.OrdinalIgnoreCase)))
    CampaignRelicChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("campaign-draft-calibration", StringComparison.OrdinalIgnoreCase)))
    CampaignDraftChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("campaign-post-battle-calibration", StringComparison.OrdinalIgnoreCase)))
    CampaignPostBattleChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("campaign-battle-resource-calibration", StringComparison.OrdinalIgnoreCase)))
    CampaignBattleResourceChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("campaign-purge-gold-calibration", StringComparison.OrdinalIgnoreCase)))
    CampaignPurgeGoldChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("campaign-deck-copy-calibration", StringComparison.OrdinalIgnoreCase)))
    CampaignDeckCopyChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("campaign-draft-enhancer-count-calibration", StringComparison.OrdinalIgnoreCase)))
    CampaignDraftEnhancerCountChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("null-relic-equivalence-calibration", StringComparison.OrdinalIgnoreCase)))
    OriginalNullRelicChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("standby-routing-calibration", StringComparison.OrdinalIgnoreCase)))
    StandbyPileChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("ui-rng-isolation-calibration", StringComparison.OrdinalIgnoreCase)))
    UiRngIsolationChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("statistic-query-calibration", StringComparison.OrdinalIgnoreCase)))
    StatisticQueryChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("statistic-overflow-calibration", StringComparison.OrdinalIgnoreCase)))
    StatisticOverflowChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("statistic-zero-increment-calibration", StringComparison.OrdinalIgnoreCase)))
    StatisticZeroIncrementChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("horde-stat-calibration", StringComparison.OrdinalIgnoreCase)))
    HordeStatChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("enchantment-lifecycle-calibration", StringComparison.OrdinalIgnoreCase)))
    EnchantmentLifecycleChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("enchantment-combat-calibration", StringComparison.OrdinalIgnoreCase)))
    EnchantmentCombatChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("enchantment-world-calibration", StringComparison.OrdinalIgnoreCase)))
    EnchantmentWorldChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("enchantment-source-order-calibration", StringComparison.OrdinalIgnoreCase)))
    EnchantmentSourceOrderChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("character-removal-calibration", StringComparison.OrdinalIgnoreCase)))
    CharacterRemovalChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("enchantment-summon-", StringComparison.OrdinalIgnoreCase) &&
    path.Contains("calibration", StringComparison.OrdinalIgnoreCase)))
    EnchantmentSummonChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("preview-reference-calibration", StringComparison.OrdinalIgnoreCase)))
    PreviewReferenceChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("preview-birth-", StringComparison.OrdinalIgnoreCase) &&
    path.Contains("calibration", StringComparison.OrdinalIgnoreCase)))
    PreviewBirthChecks.Native(path);
foreach (string path in args.Where(path => path.Contains("physical-plane-calibration", StringComparison.OrdinalIgnoreCase)))
    PhysicalPlaneChecks.Native(path);

static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}
