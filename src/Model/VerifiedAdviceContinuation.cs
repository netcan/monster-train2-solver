using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonsterTrain2Poju.Model
{
    // Created only after replaying the complete available forecast. Every plan
    // can continue across turns while its full state/RNG matches, including an
    // unchanged root after a cosmetic busy boundary. Only the unused preview
    // allocator is normalized; an exhausted or backward prefix cannot match.
    internal sealed class VerifiedAdviceContinuation
    {
        private readonly BattlePlanResult original;
        private readonly string[] roots;
        private readonly string[] fullRoots;
        private readonly (string? Actor, string? Target)[] unitKeys;
        private readonly int offset;

        internal bool IsWinning => original.Outcome == RoomOutcome.BattleWon;
        internal int ReusedVerifiedSteps { get; }
        internal int RemainingSteps => fullRoots.Length - offset;
        internal string[] ExportRoots() => roots.Skip(offset).ToArray();
        internal string[] ExportFullRoots() => fullRoots.Skip(offset).ToArray();
        internal (string? Actor, string? Target)[] ExportUnitKeys() => unitKeys.Skip(offset).ToArray();
        internal bool SamePosition(VerifiedAdviceContinuation other) =>
            ReferenceEquals(original, other.original) && offset == other.offset;
        internal bool MatchesFullRoot(string key) => fullRoots[offset] == key;
        internal int FindExactFullRootIndex(string fullKey)
        {
            for (int index = offset; index < fullRoots.Length; index++)
                if (fullRoots[index] == fullKey) return index - offset;
            return -1;
        }
        internal VerifiedAdviceContinuation AdvanceBy(int delta)
        {
            if (delta < 0 || offset + delta >= fullRoots.Length)
                throw new ArgumentOutOfRangeException(nameof(delta));
            return new VerifiedAdviceContinuation(original, roots, fullRoots, unitKeys, offset + delta);
        }
        internal VerifiedAdviceContinuation? TryMatchExactFullRoot(BattleTurnState state, string fullKey,
            IReadOnlyList<SelectionAdviceReuse.Observation> observations)
        {
            for (int i = 0; i < observations.Count; i++)
            {
                BattleTurnState? obsRoot = observations[i].Root;
                if (obsRoot != null && !ReferenceEquals(obsRoot, state)) return null;
            }
            int delta = FindExactFullRootIndex(fullKey);
            return delta >= 0 ? AdvanceBy(delta) : null;
        }
        internal static bool CanRetain(BattlePlanResult plan) => plan.Steps.Count > 0 &&
            plan.Outcome is RoomOutcome.Exchanged or RoomOutcome.BattleWon or RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate;

        internal VerifiedAdviceContinuation(BattlePlanResult original, string[] roots, string[] fullRoots,
            (string? Actor, string? Target)[] unitKeys)
            : this(original, roots, fullRoots, unitKeys, 0) { }

        private VerifiedAdviceContinuation(BattlePlanResult original, string[] roots, string[] fullRoots,
            (string? Actor, string? Target)[] unitKeys, int offset,
            int reusedVerifiedSteps = 0)
        {
            this.original = original; this.roots = roots; this.fullRoots = fullRoots; this.unitKeys = unitKeys; this.offset = offset;
            ReusedVerifiedSteps = reusedVerifiedSteps;
        }

        internal (string? Actor, string? Target) UnitKeys(int stepIndex) => unitKeys[offset + stepIndex];

        internal static (string? Actor, string? Target) CaptureUnitKeys(BattleTurnState state, BattleSearchStep step)
        {
            PlayCardAction? action = step.Action;
            if (action == null) return default;
            return (Key(action.ActivatorUnitId), Key(action.TargetUnitId));

            string? Key(int id) => id <= 0 ? null : state.Spawn.Train.Rooms.SelectMany(room => room.Units)
                .FirstOrDefault(unit => unit.Id == id)?.AssetKey;
        }

        internal VerifiedAdviceContinuation? ForReplay(BattlePlanResult plan)
        {
            int start = original.Steps.Count - plan.Steps.Count;
            if (start < offset || !ReferenceEquals(original.State, plan.State) || original.Outcome != plan.Outcome ||
                original.Score != plan.Score ||
                original.CompletedHorizon != plan.CompletedHorizon || original.UsedShorterHorizon != plan.UsedShorterHorizon ||
                original.SearchedToBattleEnd != plan.SearchedToBattleEnd || original.MaxSteps != plan.MaxSteps ||
                Math.Max(0, original.RequestedTurns - original.Steps.Take(start).Count(step => step.IsEndTurn)) != plan.RequestedTurns)
                return null;
            for (int i = 0; i < plan.Steps.Count; i++)
                if (!ReferenceEquals(original.Steps[start + i], plan.Steps[i])) return null;
            return new VerifiedAdviceContinuation(original, roots, fullRoots, unitKeys, start);
        }

        // The prefix has already been replayed from the actual root. Joining
        // the verified suffix requires the complete state at the same action.
        internal VerifiedAdviceContinuation? JoinAt(BattlePlanResult plan, string fullKey,
            List<string> prefix, List<string> fullPrefix, List<(string? Actor, string? Target)> unitPrefix)
        {
            int index = offset + prefix.Count;
            if (fullRoots[index] != fullKey) return null;
            int reused = fullRoots.Length - index;
            string[] joined = new string[plan.Steps.Count], fullJoined = new string[plan.Steps.Count];
            var unitJoined = new (string? Actor, string? Target)[plan.Steps.Count];
            prefix.CopyTo(joined);
            fullPrefix.CopyTo(fullJoined);
            unitPrefix.CopyTo(unitJoined);
            Array.Copy(roots, index, joined, prefix.Count, reused);
            Array.Copy(fullRoots, index, fullJoined, fullPrefix.Count, reused);
            Array.Copy(unitKeys, index, unitJoined, unitPrefix.Count, reused);
            return new VerifiedAdviceContinuation(plan, joined, fullJoined, unitJoined, 0, reused);
        }

        internal VerifiedAdviceContinuation? Match(BattleTurnState state)
        {
            using var keys = new BattleStateKeys(ignorePreviewCopyAllocator: true);
            return MatchKey(keys.Key(state));
        }

        // Exact settled checkpoints already prove the forward gameplay path.
        // Do not let recorded view callbacks replace that stronger proof, but
        // reject any observed intermediate state outside the verified suffix.
        internal VerifiedAdviceContinuation? MatchObserved(BattleTurnState state,
            IReadOnlyList<SelectionAdviceReuse.Observation> observations, string? targetCoreLib = null)
        {
            using var keys = new BattleStateKeys(ignorePreviewCopyAllocator: true, ignoreRoomSelection: false,
                targetCoreLib: targetCoreLib);
            VerifiedAdviceContinuation? matched = this;
            foreach (var observation in observations)
            {
                if (observation.Root == null) continue;
                matched = matched.MatchKey(keys.Key(observation.Root));
                if (matched == null) return null;
            }
            return matched.MatchKey(keys.Key(state));
        }

        private VerifiedAdviceContinuation? MatchKey(string key)
        {
            for (int index = offset; index < roots.Length; index++)
                if (roots[index] == key) return new VerifiedAdviceContinuation(original, roots, fullRoots, unitKeys, index);
            return null;
        }

        internal BattlePlanResult Remaining() => Remaining(original, offset);

        internal static BattlePlanResult Remaining(BattlePlanResult original, int offset)
        {
            BattleSearchStep[] steps = original.Steps.Skip(offset).ToArray();
            return new BattlePlanResult(original.State, original.Outcome, steps, original.Score,
                steps.Count(step => step.IsEndTurn), 0, 0, 0, TimeSpan.Zero,
                original.TimedOut, false, original.ReachedNodeLimit, original.ReachedActionLimit,
                original.CompletedHorizon, original.Outcome == RoomOutcome.BattleWon ? Array.Empty<UnsupportedActionAttempt>() : original.UnsupportedAttempts,
                null, Math.Max(0, original.RequestedTurns - original.Steps.Take(offset).Count(step => step.IsEndTurn)),
                original.UsedShorterHorizon, original.SearchedToBattleEnd, original.ReachedStepLimit,
                original.MaxSteps, original.WorkerThreadIds, stoppedEarly: original.StoppedEarly,
                pyreHealthUpperBound: original.PyreHealthUpperBound);
        }
    }

    // Overlaps continuation-key and full-key SHA-256 hashing with sequential model
    // replay on .NET (non-Mono) runtimes using two dedicated BattleStateKeys workers.
    // Falls back to inline sequential hashing on Mono or short plans.
    internal sealed class PipelinedKeyHasher : IDisposable
    {
        private static readonly bool IsMonoRuntime = Type.GetType("Mono.Runtime") != null;
        private readonly string[] roots;
        private readonly string[] fullRoots;
        private readonly string? targetCoreLib;
        private readonly bool parallel;
        private readonly BlockingCollection<(int Index, BattleTurnState State)>? contQueue;
        private readonly BlockingCollection<(int Index, BattleTurnState State)>? fullQueue;
        private readonly Task? contTask;
        private readonly Task? fullTask;
        private readonly CancellationTokenSource? internalCts;
        private BattleStateKeys? continuationKeys;
        private BattleStateKeys? fullKeys;
        private bool completed;
        private bool disposed;

        internal string[] Roots => roots;
        internal string[] FullRoots => fullRoots;

        internal PipelinedKeyHasher(int count, string? targetCoreLib, CancellationToken token)
        {
            roots = new string[count];
            fullRoots = new string[count];
            this.targetCoreLib = targetCoreLib;
            parallel = !IsMonoRuntime && count >= 4;
            if (!parallel)
            {
                continuationKeys = new BattleStateKeys(true, false, targetCoreLib: targetCoreLib);
                fullKeys = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
                return;
            }
            internalCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            CancellationToken workerToken = internalCts.Token;
            contQueue = new BlockingCollection<(int, BattleTurnState)>();
            fullQueue = new BlockingCollection<(int, BattleTurnState)>();
            contTask = Task.Run(() =>
            {
                using var keys = new BattleStateKeys(true, false, targetCoreLib: targetCoreLib);
                foreach (var item in contQueue.GetConsumingEnumerable(workerToken))
                    roots[item.Index] = keys.Key(item.State);
            });
            fullTask = Task.Run(() =>
            {
                var keys = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
                try
                {
                    foreach (var item in fullQueue.GetConsumingEnumerable(workerToken))
                        fullRoots[item.Index] = keys.Key(item.State);
                    Volatile.Write(ref fullKeys, keys);
                }
                catch
                {
                    keys.Dispose();
                    throw;
                }
            });
        }

        internal void Enqueue(int index, BattleTurnState state, string? knownFullKey = null)
        {
            if (!parallel)
            {
                roots[index] = continuationKeys!.Key(state);
                fullRoots[index] = knownFullKey ?? fullKeys!.Key(state);
                return;
            }
            contQueue!.Add((index, state));
            if (knownFullKey != null) fullRoots[index] = knownFullKey;
            else fullQueue!.Add((index, state));
        }

        internal void Complete()
        {
            if (completed) return;
            completed = true;
            if (!parallel) return;
            contQueue!.CompleteAdding();
            fullQueue!.CompleteAdding();
            try
            {
                Task.WaitAll(contTask!, fullTask!);
            }
            catch (AggregateException ex)
            {
                AggregateException flat = ex.Flatten();
                if (flat.InnerExceptions.Count > 0 && flat.InnerExceptions[0] is OperationCanceledException oce)
                    throw oce;
                throw;
            }
        }

        internal string HashFull(BattleTurnState state)
        {
            if (!completed) Complete();
            BattleStateKeys? keys = Volatile.Read(ref fullKeys);
            if (keys == null)
            {
                keys = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
                Volatile.Write(ref fullKeys, keys);
            }
            return keys.Key(state);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (parallel)
            {
                if (!completed)
                {
                    try { internalCts!.Cancel(); } catch { }
                    try { contQueue!.CompleteAdding(); } catch { }
                    try { fullQueue!.CompleteAdding(); } catch { }
                    try { Task.WaitAll(new[] { contTask!, fullTask! }, TimeSpan.FromSeconds(2)); } catch { }
                }
                contQueue?.Dispose();
                fullQueue?.Dispose();
                internalCts?.Dispose();
            }
            Interlocked.Exchange(ref continuationKeys, null)?.Dispose();
            Interlocked.Exchange(ref fullKeys, null)?.Dispose();
        }
    }
}
