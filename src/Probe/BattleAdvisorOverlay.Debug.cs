using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MonsterTrain2Poju.Model;
using Newtonsoft.Json;
using UnityEngine;

namespace MonsterTrain2Poju.Probe
{
    internal sealed partial class BattleAdvisorOverlay
    {
        private static int PyreHealth(BattleTurnState state) =>
            state.Spawn.Train.Rooms.SelectMany(room => room.Units)
                .Where(unit => unit.IsPyre).Select(unit => unit.Health).FirstOrDefault();

        // Automatic evidence for the terminal anomaly where the model returns
        // BattleWon after the Pyre has already reached zero. The fixed model
        // should not produce this, but keep the capture for native debugging.
        private void MaybeWriteDebugSnapshot()
        {
            if (!debugSnapshots || displayed == null) return;
            BattlePlanResult plan = displayed.Plan;
            if (plan.Outcome != RoomOutcome.BattleWon || PyreHealth(plan.State) > 0 ||
                ReferenceEquals(debugSnapshotAdvice, displayed)) return;
            debugSnapshotAdvice = displayed;
            WriteDebugSnapshot("zero-pyre-win");
        }

        // Read-only debug export. It serializes only already captured snapshots
        // and display state; it never captures native state, changes selection,
        // plays cards or redirects saves.
        internal void WriteDebugSnapshot(string reason)
        {
            if (!debugSnapshots) return;
            try
            {
                AllGameManagers? managers = AllGameManagers.Instance;
                BattleAdvice? advice = displayed;
                BattleTurnState? root = advice?.Root ?? lastCapture;
                if (root == null)
                {
                    log.LogWarning("POJU-DEBUG-SNAPSHOT unavailable: no captured battle state.");
                    return;
                }
                BattlePlanResult? plan = advice?.Plan;
                FullBattleTrace? trace = FullBattleTrace.Active;
                List<object>? cards = null, units = null;
                if (trace != null)
                {
                    cards = new List<object>();
                    foreach (CardState card in trace.KnownCards)
                        if (card != null && trace.TryGetCardId(card, out int id))
                            cards.Add(new { Id = id, Title = card.GetTitle(), DataId = card.GetCardDataID() });
                    units = new List<object>();
                    foreach (CharacterState unit in trace.KnownUnits)
                        if (unit != null && trace.TryGetUnitId(unit, out int id))
                            units.Add(new { Id = id, Name = unit.GetName(), Room = unit.GetCurrentRoomIndex(), Health = unit.GetHP() });
                }
                var payload = new
                {
                    Schema = 1,
                    TimestampUtc = DateTime.UtcNow.ToString("O"),
                    Reason = reason,
                    PluginVersion = typeof(BattleAdvisorOverlay).Assembly.GetName().Version?.ToString(),
                    GameVersion = Application.version,
                    GameMvid = typeof(CardState).Module.ModuleVersionId.ToString(),
                    Scenario = managers?.GetSaveManager()?.GetCurrentScenarioData()?.name,
                    BattleDistance = managers?.GetSaveManager()?.GetCurrentDistance(),
                    Live = managers == null ? null : new
                    {
                        Turn = managers.GetCombatManager()?.GetTurnCount(),
                        Phase = managers.GetCombatManager()?.GetCombatPhase().ToString(),
                        SelectedRoom = managers.GetRoomManager()?.GetSelectedRoom(),
                        PyreHp = managers.GetSaveManager()?.GetTowerHP(),
                        Energy = managers.GetPlayerManager()?.GetEnergy()
                    },
                    RootTurn = root.Spawn.Turn,
                    CurrentPyreHp = PyreHealth(root),
                    ForecastPyreHp = plan == null ? (int?)null : PyreHealth(plan.State),
                    Outcome = plan?.Outcome.ToString(),
                    Terminal = plan != null && (plan.Outcome is RoomOutcome.BattleWon or RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate),
                    TurnsCompleted = plan?.TurnsCompleted,
                    SearchedToBattleEnd = plan?.SearchedToBattleEnd,
                    TimedOut = plan?.TimedOut,
                    CurrentActionOnly = advice?.CurrentActionOnly,
                    TentativeSteps = tentativeSteps,
                    Paused = paused,
                    PanelVisible = panelVisible,
                    Pending = !ReferenceEquals(displayed, session.Current) || captureNeeded || selectionPending || preparation != null,
                    DisplayText = body?.text,
                    StatusText = statusLabel?.text,
                    SearchCount = session.SearchCount,
                    Generation = session.Generation,
                    Relics = plan?.State.Spawn.Train.Context?.Relics.Select(relic => new
                    { relic.DataId, relic.AssetKey, Effects = relic.EffectTypes }).ToArray(),
                    UnsupportedAttempts = plan?.UnsupportedAttempts,
                    KnownCards = cards?.ToArray(),
                    KnownUnits = units?.ToArray(),
                    Root = root,
                    Plan = plan,
                    LastCapture = lastCapture
                };
                string json = JsonConvert.SerializeObject(payload, Formatting.Indented, new JsonSerializerSettings
                { ReferenceLoopHandling = ReferenceLoopHandling.Ignore, NullValueHandling = NullValueHandling.Ignore });
                string baseDir = Environment.GetEnvironmentVariable("MT2_PROBE_DATA_DIR");
                if (string.IsNullOrEmpty(baseDir)) baseDir = BepInEx.Paths.BepInExRootPath;
                string directory = Path.Combine(baseDir, "PojuAdvisor", "debug");
                Directory.CreateDirectory(directory);
                string file = Path.Combine(directory, "snapshot-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" +
                    reason + "-g" + session.Generation + ".json");
                File.WriteAllText(file, json);
                log.LogInfo("POJU-DEBUG-SNAPSHOT " + file);
            }
            catch (Exception error)
            {
                log.LogWarning("POJU-DEBUG-SNAPSHOT-FAIL " + error);
            }
        }
    }
}
