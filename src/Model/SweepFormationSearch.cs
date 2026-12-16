using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonsterTrain2Poju.Model
{
    // Explore whole turns from deployment or an existing sweep formation.
    internal static class SweepFormationSearch
    {
        private sealed class Route
        {
            internal BattleTurnState State;
            internal List<BattleSearchStep> Steps;
            internal RoomOutcome Outcome = RoomOutcome.Exchanged;
            internal Route(BattleTurnState state, List<BattleSearchStep> steps) { State = state; Steps = steps; }
            internal int Hp, Threat;
            internal double Power;
            internal void Measure()
            {
                foreach (var room in State.Spawn.Train.Rooms)
                foreach (var unit in room.Units)
                {
                    if (unit.IsPyre) Hp = unit.Health;
                    else if (unit.Team == CombatTeam.Player)
                        Power += (double)unit.Attack * unit.Attacks * (unit.Status("sweep") != null ? 2.6 : 1)
                            * (unit.Status("ambush") != null ? 1.4 : 1) + unit.Health * .7
                            + 45 * (unit.Status("undying")?.Stacks ?? 0)
                            + (unit.EquipmentCards?.Any(id => Growth(State.Spawn.Train.Context!, State.PlayRules!, id)) == true ? 150 : 0);
                    else if (unit.IsBoss != true)
                        Threat += (room.RoomIndex + 1) * (unit.Health + unit.Attack * 5 + (unit.Status("sweep") != null ? 250 : 0));
                }
            }
        }

        private static bool Growth(CombatContext context, BattlePlayRules rules, int id) =>
            rules.Cards.FirstOrDefault(c => c.DataId == context.FindCard(id)?.DataId)?.Equipment?.Upgrades
                .Any(u => u.TriggerUpgrades?.Any(t => t.Kind == "OnHeal" &&
                    t.Effects.Any(e => e.Type == "CardEffectAdjustMaxHealth" && e.Value > 0)) == true) == true;

        internal static BattlePlanResult? TryPlan(BattleTurnState root, BattlePlannerOptions options,
            int workers, Stopwatch watch, CancellationToken cancellation, out int spent)
        {
            spent = 0;
            var context = root.Spawn.Train.Context;
            var rules = root.PlayRules;
            bool deployment = root.Spawn.Turn == 0;
            if (context == null || rules == null || options.MaxNodes < 8192 || options.TimeLimit.TotalSeconds < 20 ||
                cancellation.IsCancellationRequested ||
                !(root.Spawn.Waves.Take(2).SelectMany(w => w.Candidates).SelectMany(g => g.Units)
                    .Any(enemy => enemy.Unit.Status("sweep") != null) ||
                    !deployment && root.Spawn.Train.Rooms.SelectMany(r => r.Units)
                        .Any(u => u.Team == CombatTeam.Enemy && u.Status("sweep") != null)) ||
                deployment && !context.Cards.Draw.Any(token => rules.Cards.Any(c => c.DataId == token.DataId &&
                    c.Effects.Any(e => e.Type == "ScheduleNextDrawUpgrade") && c.Effects.Any(e => e.Type == "DrawType"))))
                return null;
            var floors = rules.Rooms.Where(r => r.Enabled && !r.IsPyre && !r.SummonBlocked).Select(r => r.RoomIndex).OrderBy(x => x).ToArray();
            var units = context.Cards.Hand.Select(token => (token.InstanceId,
                Unit: rules.Cards.FirstOrDefault(c => c.DataId == token.DataId)?.SpawnUnit))
                .Where(x => x.Unit != null).Select(x => (x.InstanceId, Unit: x.Unit!));
            if (floors.Length < 3) return null;
            if (deployment ? !units.Any(x => x.Unit.Status("sweep") != null) :
                !root.Spawn.Train.Rooms.SelectMany(r => r.Units).Any(u => u.Team == CombatTeam.Player &&
                    !u.IsPyre && u.Health > 0 && u.Status("sweep") != null)) return null;
            int middle = floors[floors.Length / 2];
            var deadline = TimeSpan.FromTicks(options.TimeLimit.Ticks * 4 / 5);
            int nodes = 0, limit = options.MaxNodes / 2;
            bool Stop() => cancellation.IsCancellationRequested || watch.Elapsed >= deadline || Volatile.Read(ref nodes) >= limit;
            bool Charge() => !Stop() && Interlocked.Increment(ref nodes) <= limit;
            var start = new Route(root, new List<BattleSearchStep>());
            // Put retaliation behind the champion, multi-hit damage below, and blockers above.
            if (deployment)
            {
                foreach (var item in units.Where(x => x.Unit.Status("sweep") == null).Select(x =>
                {
                    bool spikes = x.Unit.Triggers.Any(t => t.Kind == "OnHeal" && t.Effects.Any(e =>
                        e.Action?.Statuses.Any(s => s.Id == "spikes") == true));
                    bool champion = x.Unit.Modifiers?.IsChampion == true;
                    int order = spikes ? 0 : champion ? 3 : x.Unit.Attacks > 1 ? 1 : x.Unit.Health >= 25 ? 2 : 4;
                    return (x.InstanceId, order, floor: spikes || champion ? middle : order == 1 ? floors[0] : floors.Last());
                }).OrderBy(x => x.order))
                {
                    if (!Charge() || start.Steps.Count >= options.MaxActionsPerTurn || start.Steps.Count >= options.MaxSteps) break;
                    var action = new PlayCardAction(item.InstanceId, item.floor, 0);
                    var play = BattleActionModel.PlayCard(start.State, action);
                    if (play.State == null) continue;
                    start.Steps.Add(new BattleSearchStep(action, false));
                    start.State = play.State;
                    if (play.Outcome != RoomOutcome.Exchanged) { spent = nodes; return null; }
                }
            }
            var pool = new[] { start };
            var parallel = new ParallelOptions { MaxDegreeOfParallelism = workers };
            for (int depth = 0; depth < options.MaxSteps && !Stop(); depth++)
            {
                int turn = root.Spawn.Turn + depth;
                // A live formation has already committed its opening. Spread samples
                // over subsequent waves instead of repeating the opening draw budget.
                int samples = !deployment ? 32 : turn == 0 ? 1 : turn == 1 ? 64 : turn == 2 ? 96 : 24;
                var routes = new Route?[samples];
                Parallel.For(0, samples, parallel, i =>
                {
                    if (Stop()) return;
                    var parent = pool[i % pool.Length];
                    var route = new Route(parent.State, new List<BattleSearchStep>(parent.Steps));
                    var rng = new Random(55001 + 1000 * turn + i);
                    int floor = floors[rng.Next(floors.Length)];
                    if (turn > 0) PlayTurn(route, floor, rng, i, options, Stop, Charge);
                    if (route.Outcome == RoomOutcome.Exchanged)
                    {
                        if (route.Steps.Count >= options.MaxSteps || !Charge()) return;
                        var end = BattleTurnModel.EndTurn(route.State);
                        if (end.State == null) return;
                        route.Steps.Add(new BattleSearchStep(null, true));
                        route.State = end.State;
                        route.Outcome = end.Outcome;
                    }
                    if (route.Outcome is not (RoomOutcome.Exchanged or RoomOutcome.BattleWon)) return;
                    route.Measure();
                    routes[i] = route;
                });
                spent = Math.Min(nodes, limit);
                var live = routes.OfType<Route>().ToArray();
                var win = live.Where(r => r.Outcome == RoomOutcome.BattleWon).OrderByDescending(r => r.Hp).FirstOrDefault();
                if (win != null)
                    return new BattlePlanResult(win.State, win.Outcome, win.Steps, BattlePlanner.Evaluate(win.State, win.Outcome),
                        win.Steps.Count(s => s.IsEndTurn), spent, 0, 0, watch.Elapsed, false, false, false, false, true,
                        Array.Empty<UnsupportedActionAttempt>(), null, requestedTurns: options.MaxSteps + 1,
                        searchedToBattleEnd: true, maxSteps: options.MaxSteps);
                var ranked = live.OrderByDescending(r => r.Power + r.Hp * 16 - r.Threat * .45)
                    .GroupBy(r => (r.Hp, r.Threat, (int)r.Power)).Select(g => g.First()).ToArray();
                pool = ranked.Take(5).Concat(ranked.OrderBy(r => r.Threat - 20 * r.Hp).Take(1))
                    .Concat(ranked.OrderByDescending(r => r.Power).Take(1)).Distinct().ToArray();
                if (pool.Length == 0) break;
            }
            spent = Math.Min(nodes, limit);
            return null;
        }

        private static void PlayTurn(Route route, int floor, Random rng, int sample, BattlePlannerOptions options,
            Func<bool> stop, Func<bool> charge)
        {
            var focus = route.State.Spawn.Train.Rooms.SelectMany(r => r.Units)
                .Where(u => u.Team == CombatTeam.Player && !u.IsPyre)
                .OrderByDescending(u => rng.Next(120) + u.Attacks * 20 + (u.Status("sweep") != null ? 40 : 0)).FirstOrDefault();
            int initial = route.Steps.Count;
            bool CanPlay() => route.Outcome == RoomOutcome.Exchanged && route.Steps.Count < options.MaxSteps &&
                route.Steps.Count - initial < options.MaxActionsPerTurn && !stop();
            bool TryPlay(PlayCardAction action)
            {
                if (!CanPlay() || !charge()) return false;
                var result = BattleActionModel.PlayCard(route.State, action);
                if (result.State == null) return false;
                route.State = result.State;
                route.Outcome = result.Outcome;
                route.Steps.Add(new BattleSearchStep(action, false));
                return true;
            }
            while (CanPlay())
            {
                var train = route.State.Spawn.Train;
                var rules = route.State.PlayRules!;
                var context = train.Context!;
                var hand = context.Cards.Hand;
                var sweep = train.Rooms.SelectMany(r => r.Units).FirstOrDefault(u => u.Team == CombatTeam.Player && u.Status("sweep") != null);
                if (sweep != null && sweep.Status("ambush") == null)
                {
                    var quick = hand.FirstOrDefault(token => rules.Cards.Any(c => c.DataId == token.DataId &&
                        c.Effects.Any(e => e.Statuses.Any(s => s.Id == "ambush"))));
                    if (quick != null && TryPlay(new PlayCardAction(quick.InstanceId,
                        train.Rooms.First(r => r.Units.Contains(sweep)).RoomIndex, -1, sweep.Id))) continue;
                }
                if (route.Steps.Count == initial && sample % 2 == 0 &&
                    hand.Any(token => Growth(context, rules, token.InstanceId)))
                {
                    var front = train.Rooms.SelectMany(r => r.Units).FirstOrDefault(u => u.Team == CombatTeam.Player &&
                        u.Modifiers?.IsChampion == true);
                    if (front != null)
                    {
                        int room = train.Rooms.First(r => r.Units.Contains(front)).RoomIndex;
                        foreach (var token in hand.Where(token => rules.Cards.Any(c => c.DataId == token.DataId && c.Equipment != null))
                            .OrderBy(token => Growth(context, rules, token.InstanceId)))
                            TryPlay(new PlayCardAction(token.InstanceId, room, -1, front.Id));
                    }
                }
                if (!CanPlay() || !charge()) break;
                var choice = BattleTacticalPolicy.Choose(route.State, out _, floor, null, stop, sample % 2 == 0,
                    sample % 5 == 0 ? null : rng);
                if (choice == null) break;
                var action = choice.Action;
                if (focus != null && action.TargetUnitId > 0 && rng.Next(4) != 0 && action.ActivatorUnitId == 0 &&
                    action.Operation == null && action.MixSelections.Count == 0 && action.RecursionSelections.Count == 0 &&
                    action.SummonSelections.Count == 0)
                {
                    var rooms = route.State.Spawn.Train.Rooms;
                    var room = rooms.FirstOrDefault(r => r.Units.Any(u => u.Id == focus.Id));
                    if (room != null && rooms.SelectMany(r => r.Units).Any(u => u.Id == action.TargetUnitId && u.Team == CombatTeam.Player) &&
                        TryPlay(new PlayCardAction(action.CardInstanceId, room.RoomIndex, -1, focus.Id))) continue;
                }
                route.Steps.Add(new BattleSearchStep(action, false));
                route.State = choice.Result.State!;
                route.Outcome = choice.Result.Outcome;
            }
        }
    }
}
