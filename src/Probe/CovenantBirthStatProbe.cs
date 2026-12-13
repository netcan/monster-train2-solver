using System;
using System.Linq;
using MonsterTrain2Poju.Model;
using Newtonsoft.Json;

namespace MonsterTrain2Poju.Probe
{
    // Read-only stat projection shared by the actual player assembly and the
    // controlled native observations. This never activates a Covenant.
    internal static class CovenantBirthStatProbe
    {
        internal static bool Calibrated(SaveManager save)
        {
            string[] ids = save.GetCovenants().Select(covenant => covenant.GetRelicDataID()).ToArray();
            string[] known = { "3cc0272d-c0d7-46dc-9c7a-be9633572f70", "d3b53481-f26b-4344-ae8e-ec80b28d6004",
                "80cfbaca-da9a-4aa8-ac0d-a6563f26fcb8", "ad5c826a-e716-43cc-9c13-df0dd138de71" };
            return ids.Length > 0 && ids.Distinct().Count() == ids.Length && ids.All(known.Contains);
        }

        internal static bool WavesCalibrated(SaveManager save)
        {
            if (Calibrated(save) && PlayerTrueFinalBossProbe.Enabled) return true;
            return OrdinaryWavesCalibrated(save);
        }

        internal static bool FinalBossCalibrated(SaveManager save) =>
            save.GetCovenantsForSpawnPattern().Select(owner => owner.GetRelicDataID()).SequenceEqual(
                save.GetCovenants().Select(owner => owner.GetRelicDataID())) &&
            (Calibrated(save) || OrdinaryWavesCalibrated(save));

        internal static bool CaelShieldTrialCalibrated(SaveManager save)
        {
            var owners = save.GetCovenants();
            int rank = save.GetAscensionLevel();
            return rank is 2 or 10 && owners.Count == rank &&
                save.GetCovenantsForSpawnPattern().Select(owner => owner.GetRelicDataID()).SequenceEqual(
                    owners.Select(owner => owner.GetRelicDataID())) &&
                (rank == 2
                    ? TrueFinalBossCovenantModel.CalibratedCaelShieldTrialOwners(owners.Select(CaptureOwner).ToArray())
                    : TrueFinalBossCovenantModel.CalibratedRankTenCaelShieldTrialOwners(owners.Select(CaptureOwner).ToArray()));
        }

        private static bool OrdinaryWavesCalibrated(SaveManager save)
        {
            var owners = save.GetCovenants();
            return owners.Any(owner => owner.GetRelicDataID() == "d3b53481-f26b-4344-ae8e-ec80b28d6004") &&
                owners.Select(owner => owner.GetRelicDataID()).Distinct().Count() == owners.Count &&
                owners.All(owner => owner.GetRelicDataID() is "3cc0272d-c0d7-46dc-9c7a-be9633572f70" or "d3b53481-f26b-4344-ae8e-ec80b28d6004" ||
                    owner.GetRelicDataID() == "92c18b99-e4c0-4953-ba2c-4815f570a66e" &&
                    owner.GetSourceRelicData().name == "Covenant02_BattlesNewEnemies" && owner.GetEffects().Count == 0 ||
                    owner.GetRelicDataID() == "dcb31cd7-4293-4b07-b396-5456a0ce0b6e" &&
                    owner.GetSourceRelicData().name == "Covenant03_MerchantCostsIncrease" &&
                    owner.GetEffects().Select(effect => effect.GetType().Name).SequenceEqual(new[] {
                        "RelicEffectModifyMerchantRerollCosts", "RelicEffectModifyMerchantPurgeCosts" }) ||
                    AdditionalWaveOwner(owner));
        }

        private static bool AdditionalWaveOwner(CovenantState owner) =>
            TrueFinalBossCovenantModel.OrdinaryWaveExtensionOwner(CaptureOwner(owner));

        private static CombatRelicState CaptureOwner(CovenantState owner) =>
            new CombatRelicState(owner.GetRelicDataID(), owner.GetSourceRelicData().name,
                owner.GetEffects().Select(effect => effect.GetType().Name).ToArray(), isCovenant: true);

        internal static EnemyBirthStatAdjustment? Capture(CharacterData data)
        {
            SaveManager save = AllGameManagers.Instance.GetSaveManager();
            if (!WavesCalibrated(save)) return null;
            EnemyBirthStatAdjustment result = Query(data, out object evidence);
#if DEVELOPMENT_PROBE
            CovenantEnemyStatsScenario.Observe(data, evidence);
            StartingCovenantScenario.ObserveStats(data, evidence);
#endif
            return result;
        }

        internal static bool OuterBossStatsCalibrated(SaveManager save)
        {
            if (save.GetCovenantsForSpawnPattern().Count == 0) return true;
            // Capture the already calibrated, read-only Covenant stat query.
            // Creation and placement separately reject uncalibrated boss/owner
            // combinations in the model; retain the native stats for their
            // isolated calibration rather than dropping this evidence.
            return save.GetCovenantsForSpawnPattern().Select(owner => owner.GetRelicDataID()).SequenceEqual(
                save.GetCovenants().Select(owner => owner.GetRelicDataID())) &&
                WavesCalibrated(save);
        }

        internal static EnemyBirthStatAdjustment Query(CharacterData data, out object evidence)
        {
            int frame = UnityEngine.Time.frameCount;
            object before = Rng();
            CharacterStatAdjustment adjustment = AllGameManagers.Instance.GetRelicManager().GetEnemyStatAdjustmentsFromAllRelics(data);
            if (OuterBossDefinitions.IsArkionPyre(data.GetAssetKey()))
            {
                // The all-relic preview includes the Titan Trial's later
                // OnSpawn upgrade. Birth stats cover Covenant callbacks only;
                // the ordinary trigger engine applies that trial upgrade.
                AllGameManagers managers = AllGameManagers.Instance;
                adjustment = new CharacterStatAdjustment();
                foreach (CovenantState owner in managers.GetSaveManager().GetCovenants())
                    adjustment.Add(owner.GetCharacterStatAdjustmentsForPreview(data,
                        managers.GetCardStatistics(), Team.Type.Heroes, managers.GetRelicManager()));
            }
            object after = Rng();
            if (frame != UnityEngine.Time.frameCount || JsonConvert.SerializeObject(before) != JsonConvert.SerializeObject(after))
                throw new InvalidOperationException("Covenant stat preview changed native RNG or frame.");
            evidence = new { AssetKey = data.name, RawAttack = data.GetAttackDamage(), RawHealth = data.GetHealth(),
                Attack = adjustment.attackAdjustment, Health = adjustment.healthAdjustment,
                FrameBefore = frame, FrameAfter = UnityEngine.Time.frameCount, RngBefore = before, RngAfter = after };
            return new EnemyBirthStatAdjustment(adjustment.attackAdjustment, adjustment.healthAdjustment,
                AllGameManagers.Instance.GetSaveManager().GetCovenants().Select(covenant => covenant.GetRelicDataID()).ToArray());
        }

        private static object Rng() => Enum.GetValues(typeof(RngId)).Cast<RngId>().Select(id =>
            new { Id = id.ToString(), Words = RngCalibration.Words(RandomManager.GetState(id)) }).ToArray();
    }
}
