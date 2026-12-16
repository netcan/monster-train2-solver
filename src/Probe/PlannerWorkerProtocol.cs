using System;
using System.IO;
using System.Linq;
using System.Text;
using MonsterTrain2Poju.Model;
using Newtonsoft.Json;

namespace MonsterTrain2Poju.Probe
{
    // Shared wire protocol between Unity Mono (Advisor/Probe) and the persistent
    // out-of-process .NET 8 PojuPlannerWorker daemon. Pure immutable snapshots and
    // SHA-256 verification proofs cross the pipe; Unity owns all native game state.
    internal static class PlannerWorkerProtocol
    {
        internal const int SchemaVersion = 1;
        internal const int MaxFrameBytes = 64 * 1024 * 1024;

        internal static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.None,
            PreserveReferencesHandling = PreserveReferencesHandling.Objects,
            NullValueHandling = NullValueHandling.Include
        };

        internal sealed class WireObservation
        {
            public int Room { get; set; } = -1;
            public bool IsActualRoot { get; set; }
            public BattleTurnState? Root { get; set; }
        }

        internal sealed class RequestMessage
        {
            public string Type { get; set; } = "";
            public long RequestId { get; set; }
            public string? RootKey { get; set; }
            public string? CandidateRootKey { get; set; }
            public int CandidateSteps { get; set; }
            public double? CandidateScore { get; set; }
            public string? CandidateRouteKey { get; set; }
            public string? CoreLibAssemblyName { get; set; }
            public BattleTurnState? Root { get; set; }
            public WireObservation[]? Observations { get; set; }
            public int MaxNodes { get; set; }
            public int MaxTurns { get; set; }
            public int BeamWidth { get; set; }
            public int MaxActionsPerTurn { get; set; }
            public int TimeLimitMs { get; set; }
            public int PreferredDeploymentRoom { get; set; }
            public bool UseTacticalSeed { get; set; }
            public bool AllowShorterHorizon { get; set; }
            public bool SearchToBattleEnd { get; set; }
            public int MaxSteps { get; set; }
            public bool StopAtBestPyreHealth { get; set; }
            public int SearchWorkers { get; set; }
            public bool StreamProgressive { get; set; }
            public bool RetainPlans { get; set; }
        }

        internal sealed class ResponseMessage
        {
            public int Schema { get; set; } = SchemaVersion;
            public string Type { get; set; } = "";
            public long RequestId { get; set; }
            public string? Runtime { get; set; }
            public int Pid { get; set; }
            public bool Verified { get; set; }
            public double VerifyElapsedMs { get; set; }
            public string? FinalStateKey { get; set; }
            public string? Error { get; set; }
            public bool PlannerFault { get; set; }
            public bool ReusedSelection { get; set; }
            public bool SamePosition { get; set; }
            public string? ReuseMissReason { get; set; }
            public WirePlan? Plan { get; set; }
            public WireContinuation? Continuation { get; set; }
        }

        internal sealed class WireStep
        {
            public PlayCardAction? Action { get; set; }
            public bool IsEndTurn { get; set; }
            public RelentlessDecision[]? RelentlessDecisions { get; set; }
        }

        internal sealed class WireUnsupportedAttempt
        {
            public PlayCardAction? Action { get; set; }
            public string Reason { get; set; } = "";
        }

        internal sealed class WireMetrics
        {
            public int CandidateRequests { get; set; }
            public int SimulatedCandidates { get; set; }
            public int CachedCandidates { get; set; }
            public int PrefilteredCandidates { get; set; }
            public int EndTurnRequests { get; set; }
            public int SimulatedEndTurns { get; set; }
            public int CachedEndTurns { get; set; }
            public int CachedPolicies { get; set; }
            public int TrainValidations { get; set; }
        }

        internal sealed class WirePlan
        {
            public BattleTurnState State { get; set; } = null!;
            public RoomOutcome Outcome { get; set; }
            public WireStep[] Steps { get; set; } = Array.Empty<WireStep>();
            public double Score { get; set; }
            public int TurnsCompleted { get; set; }
            public int ExpandedNodes { get; set; }
            public int DuplicateStates { get; set; }
            public int BeamPruned { get; set; }
            public int BeamExpandedNodes { get; set; }
            public double ElapsedMs { get; set; }
            public bool TimedOut { get; set; }
            public bool Cancelled { get; set; }
            public bool ReachedNodeLimit { get; set; }
            public bool ReachedActionLimit { get; set; }
            public bool CompletedHorizon { get; set; }
            public int RequestedTurns { get; set; }
            public bool UsedShorterHorizon { get; set; }
            public bool SearchedToBattleEnd { get; set; }
            public bool ReachedStepLimit { get; set; }
            public int MaxSteps { get; set; }
            public int[] WorkerThreadIds { get; set; } = Array.Empty<int>();
            public double? PolicyBaselineScore { get; set; }
            public WireUnsupportedAttempt[] UnsupportedAttempts { get; set; } = Array.Empty<WireUnsupportedAttempt>();
            public WireMetrics? SearchMetrics { get; set; }
            public bool StoppedEarly { get; set; }
            public int? PyreHealthUpperBound { get; set; }
            public int DefeatedWitnesses { get; set; }
        }

        internal sealed class WireContinuation
        {
            public string[] Roots { get; set; } = Array.Empty<string>();
            public string[] FullRoots { get; set; } = Array.Empty<string>();
            public string?[] ActorUnitKeys { get; set; } = Array.Empty<string?>();
            public string?[] TargetUnitKeys { get; set; } = Array.Empty<string?>();
        }

        internal static WirePlan ToWire(BattlePlanResult plan) => new WirePlan
        {
            State = plan.State,
            Outcome = plan.Outcome,
            Steps = plan.Steps.Select(step => new WireStep
            {
                Action = step.Action,
                IsEndTurn = step.IsEndTurn,
                RelentlessDecisions = step.RelentlessDecisions?.ToArray()
            }).ToArray(),
            Score = plan.Score,
            TurnsCompleted = plan.TurnsCompleted,
            ExpandedNodes = plan.ExpandedNodes,
            DuplicateStates = plan.DuplicateStates,
            BeamPruned = plan.BeamPruned,
            BeamExpandedNodes = plan.BeamExpandedNodes,
            ElapsedMs = plan.Elapsed.TotalMilliseconds,
            TimedOut = plan.TimedOut,
            Cancelled = plan.Cancelled,
            ReachedNodeLimit = plan.ReachedNodeLimit,
            ReachedActionLimit = plan.ReachedActionLimit,
            CompletedHorizon = plan.CompletedHorizon,
            RequestedTurns = plan.RequestedTurns,
            UsedShorterHorizon = plan.UsedShorterHorizon,
            SearchedToBattleEnd = plan.SearchedToBattleEnd,
            ReachedStepLimit = plan.ReachedStepLimit,
            MaxSteps = plan.MaxSteps,
            WorkerThreadIds = plan.WorkerThreadIds.ToArray(),
            PolicyBaselineScore = plan.PolicyBaselineScore,
            UnsupportedAttempts = plan.UnsupportedAttempts.Select(attempt => new WireUnsupportedAttempt
            {
                Action = attempt.Action,
                Reason = attempt.Reason
            }).ToArray(),
            SearchMetrics = new WireMetrics
            {
                CandidateRequests = plan.SearchMetrics.CandidateRequests,
                SimulatedCandidates = plan.SearchMetrics.SimulatedCandidates,
                CachedCandidates = plan.SearchMetrics.CachedCandidates,
                PrefilteredCandidates = plan.SearchMetrics.PrefilteredCandidates,
                EndTurnRequests = plan.SearchMetrics.EndTurnRequests,
                SimulatedEndTurns = plan.SearchMetrics.SimulatedEndTurns,
                CachedEndTurns = plan.SearchMetrics.CachedEndTurns,
                CachedPolicies = plan.SearchMetrics.CachedPolicies,
                TrainValidations = plan.SearchMetrics.TrainValidations
            },
            StoppedEarly = plan.StoppedEarly,
            PyreHealthUpperBound = plan.PyreHealthUpperBound,
            DefeatedWitnesses = plan.DefeatedWitnesses
        };

        internal static BattlePlanResult FromWire(WirePlan wire)
        {
            BattleSearchStep[] steps = (wire.Steps ?? Array.Empty<WireStep>())
                .Select(step => new BattleSearchStep(step.Action, step.IsEndTurn, step.RelentlessDecisions))
                .ToArray();
            UnsupportedActionAttempt[] unsupported = (wire.UnsupportedAttempts ?? Array.Empty<WireUnsupportedAttempt>())
                .Select(attempt => new UnsupportedActionAttempt(attempt.Action, attempt.Reason))
                .ToArray();
            WireMetrics? m = wire.SearchMetrics;
            BattleSearchMetrics metrics = m == null
                ? new BattleSearchMetrics()
                : new BattleSearchMetrics(m.CandidateRequests, m.SimulatedCandidates, m.CachedCandidates,
                    m.PrefilteredCandidates, m.EndTurnRequests, m.SimulatedEndTurns, m.CachedEndTurns,
                    m.CachedPolicies, m.TrainValidations);
            return new BattlePlanResult(wire.State, wire.Outcome, steps, wire.Score, wire.TurnsCompleted,
                wire.ExpandedNodes, wire.DuplicateStates, wire.BeamPruned, TimeSpan.FromMilliseconds(wire.ElapsedMs),
                wire.TimedOut, wire.Cancelled, wire.ReachedNodeLimit, wire.ReachedActionLimit, wire.CompletedHorizon,
                unsupported, wire.PolicyBaselineScore, wire.RequestedTurns, wire.UsedShorterHorizon,
                wire.SearchedToBattleEnd, wire.ReachedStepLimit, wire.MaxSteps,
                wire.WorkerThreadIds?.Length > 0 ? wire.WorkerThreadIds : null,
                metrics, wire.StoppedEarly, wire.PyreHealthUpperBound, wire.BeamExpandedNodes, wire.DefeatedWitnesses);
        }

        internal static WireContinuation? ToWire(VerifiedAdviceContinuation? continuation)
        {
            if (continuation == null) return null;
            var keys = continuation.ExportUnitKeys();
            return new WireContinuation
            {
                Roots = continuation.ExportRoots(),
                FullRoots = continuation.ExportFullRoots(),
                ActorUnitKeys = keys.Select(pair => pair.Actor).ToArray(),
                TargetUnitKeys = keys.Select(pair => pair.Target).ToArray()
            };
        }

        internal static VerifiedAdviceContinuation? FromWire(BattlePlanResult plan, WireContinuation? wire)
        {
            if (wire == null || wire.Roots.Length != plan.Steps.Count || wire.FullRoots.Length != plan.Steps.Count ||
                wire.ActorUnitKeys.Length != plan.Steps.Count || wire.TargetUnitKeys.Length != plan.Steps.Count)
                return null;
            var unitKeys = new (string? Actor, string? Target)[plan.Steps.Count];
            for (int i = 0; i < unitKeys.Length; i++)
                unitKeys[i] = (wire.ActorUnitKeys[i], wire.TargetUnitKeys[i]);
            return new VerifiedAdviceContinuation(plan, wire.Roots, wire.FullRoots, unitKeys);
        }

        internal static void WriteFrame(Stream stream, object payload)
        {
            string json = JsonConvert.SerializeObject(payload, JsonSettings);
            byte[] data = Encoding.UTF8.GetBytes(json);
            if (data.Length > MaxFrameBytes)
                throw new InvalidOperationException("IPC frame exceeds maximum size: " + data.Length);
            byte[] header = new byte[4];
            header[0] = (byte)(data.Length & 0xFF);
            header[1] = (byte)((data.Length >> 8) & 0xFF);
            header[2] = (byte)((data.Length >> 16) & 0xFF);
            header[3] = (byte)((data.Length >> 24) & 0xFF);
            stream.Write(header, 0, 4);
            stream.Write(data, 0, data.Length);
            stream.Flush();
        }

        internal static T? ReadFrame<T>(Stream stream) where T : class
        {
            byte[] header = new byte[4];
            if (!ReadExact(stream, header, 0, 4)) return null;
            int length = header[0] | (header[1] << 8) | (header[2] << 16) | (header[3] << 24);
            if (length <= 0 || length > MaxFrameBytes)
                throw new InvalidOperationException("Invalid IPC frame length: " + length);
            byte[] data = new byte[length];
            if (!ReadExact(stream, data, 0, length)) return null;
            string json = Encoding.UTF8.GetString(data);
            return JsonConvert.DeserializeObject<T>(json, JsonSettings);
        }

        private static bool ReadExact(Stream stream, byte[] buffer, int offset, int count)
        {
            int total = 0;
            while (total < count)
            {
                int read = stream.Read(buffer, offset + total, count - total);
                if (read <= 0) return false;
                total += read;
            }
            return true;
        }
    }
}
