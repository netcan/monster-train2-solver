#requires -Version 7.4
[CmdletBinding()]
param(
    [ValidateSet('no-cards', 'steward-once', 'units-and-junk', 'units-spells-and-junk')]
    [string] $Policy = 'steward-once',
    [ValidateSet('Normal', 'Fast', 'Ultra', 'SuperUltra', 'Instant')]
    [string] $GameSpeed = 'Instant',
    [ValidateRange(1, 4)]
    [int] $NativeWorker = 1,
    [switch] $Planner,
    [switch] $PlannerTacticalSeed,
    [switch] $DotNetPlanner,
    [switch] $Advisor,
    [switch] $PlayerAdvisor,
    [switch] $AdvisorDevoteObservation,
    [switch] $CapturePlayerDeploymentOnly,
    [switch] $ProfileCapture,
    [switch] $AdvisorFloorBrowse,
    [switch] $AdvisorPresentation,
    [switch] $AdvisorDeckChoiceDisplay,
    [switch] $AdvisorOffRoute,
    [switch] $AdvisorRapidContinuation,
    [switch] $AdvisorRestart,
    [switch] $AdvisorUndo,
    [switch] $AdvisorEndTurnConfirmation,
    [switch] $AdvisorRejectedDeployment,
    [switch] $AdvisorMixPrompt,
    [switch] $AdvisorUnitMixPrompt,
    [switch] $AdvisorSummonPrompt,
    [switch] $RollingAdvice,
    [switch] $ContinueToNextRing,
    [switch] $PreviewAttackTrace,
    [switch] $HoldoverCalibration,
    [switch] $HoldoverVariants,
    [switch] $PermanentTraits,
    [switch] $TitaniteCalibration,
    [switch] $TitaniteCombinations,
    [switch] $StatusTriggerOrder,
    [switch] $TitaniteWeakness,
    [switch] $BossPreviewEnchantments,
    [switch] $ConduitMovement,
    [switch] $ConduitEnemyMovement,
    [switch] $RoomMoonCallbacks,
    [switch] $RoomMoonInactiveRefresh,
    [switch] $RoomMoonInactiveMovement,
    [switch] $RoomMoonInactiveInfernoMovement,
    [switch] $RoomMoonInactiveInfernoExit,
    [switch] $RoomMoonInactiveMushyMovement,
    [switch] $RoomMoonInactiveHellfurnaceMovement,
    [switch] $RoomMoonInactiveRoomBatch,
    [switch] $RoomMoonInactiveTriggerRooms,
    [switch] $RoomMoonInactiveMushyTurn,
    [ValidateSet('BoilerRoom', 'SacrificialChamber')] [string] $RoomMoonInactiveOriginalTurnRoom,
    [ValidateSet('BoilerRoom', 'SacrificialChamber')] [string] $RoomMoonInactiveOriginalDeathRoom,
    [switch] $RoomMoonInactiveInfernoTurn,
    [switch] $RoomMoonInactiveMushyTwoTurns,
    [switch] $RoomMoonCallbacksShade,
    [switch] $RoomMoonMovement,
    [switch] $RoomMoonEnemyMovement,
    [switch] $RoomMoonSpellUpgrades,
    [switch] $RoomMoonSpellAdvance,
    [switch] $RoomMoonSpellCostRelic,
    [switch] $RoomMoonSpellAttackRelic,
    [switch] $RoomMoonSpellHealingRelic,
    [switch] $RoomMoonSpellThresholdRelic,
    [switch] $RoomMoonSpellPhaseHealRelic,
    [switch] $RoomMoonSpellPhaseEnergyRelic,
    [switch] $RoomMoonSpellHandPowerRelic,
    [switch] $RoomMoonSpellStatusRelic,
    [switch] $BossActionTargets,
    [switch] $BossActionControllers,
    [switch] $OuterBossPhases,
    [switch] $OuterBossRelentless,
    [ValidateRange(0, 100000)] [int] $OuterBossRelentlessHealth = 0,
    [ValidateRange(0, 99999)] [int] $OuterBossRelentlessPyreHealth = 0,
    [switch] $OuterBossTurns,
    [ValidateSet('', 'AllyBuffer', 'Fragile', 'Corrupter')][string] $OriginalOuterBossVariant = '',
    [switch] $OriginalOuterBossTrial,
    [switch] $OriginalEarlyOuterBossTrialBattle,
    [switch] $OriginalCaelTrialBirthDiagnostic,
    [ValidateSet(0, 2)][int] $OriginalCaelTrialCovenant = 0,
    [switch] $OriginalCaelShieldTrialIsolateRng,
    [switch] $OriginalCaelShieldTrialIsolateTestQueries,
    [switch] $OriginalTrueFinalBoss,
    [switch] $TrueFinalBossSpellSlotRelic,
    [ValidateSet('', 'Health', 'Damage')][string] $TrueFinalBossAllyUpgrade = '',
    [ValidateSet('', 'Steward', 'Warrior', 'Animus', 'Avenger')][string] $TrueFinalBossOrdinaryAlly = '',
    [ValidateSet('', 'Health', 'Damage', 'Both')][string] $TrueFinalBossOrdinaryAllyUpgrade = '',
    [switch] $TrueFinalBossDormantSavagery,
    [switch] $TrueFinalBossRelentless,
    [switch] $TrueFinalBossLethal,
    [switch] $TrueFinalBossLethalPreview,
    [ValidateSet('', 'Dominion', 'Savagery', 'EntropyBot', 'EntropyMid', 'EntropyTop')][string] $TrueFinalBossLethalSpellTarget = '',
    [ValidateSet('', 'Dominion', 'Savagery', 'EntropyBot', 'EntropyMid', 'EntropyTop')][string] $TrueFinalBossProtectedSpellTarget = '',
    [switch] $TrueFinalBossLethalAlly,
    [switch] $TrueFinalBossCommandedAttack,
    [switch] $TrueFinalBossPyreCommand,
    [switch] $TrueFinalBossLethalCombat,
    [ValidateRange(0, 25)][int] $TrueFinalBossFrontHealth = 0,
    [switch] $TrueFinalBossBirth,
    [ValidateSet('', 'Covenant00_FTUE', 'Covenant01_StrongerEnemiesMoreCards', 'Covenant04_StrongerBosses', 'Covenant08_StrongerEnemies')]
    [string[]] $TrueFinalBossCovenant = @(),
    [switch] $TrueFinalBossSpawn,
    [switch] $TrueFinalBossScheduledSpawn,
    [switch] $TrueFinalBossHealth,
    [switch] $TrueFinalBossLifeLink,
    [switch] $TrueFinalBossHealthUpdates,
    [switch] $TrueFinalBossMaximumHealth,
    [switch] $TrueFinalBossMaximumPreview,
    [switch] $TrueFinalBossMaximumCardPreview,
    [switch] $TrueFinalBossMaximumBattle,
    [ValidateSet('', 'Bottom', 'Middle', 'Top')]
    [string] $TrueFinalBossMaximumEarlyEntropy = '',
    [ValidateSet('', 'Dominion', 'Savagery', 'EntropyBot', 'EntropyMid', 'EntropyTop')]
    [string] $TrueFinalBossMaximumSacrifice = '',
    [switch] $TrueFinalBossMaximumSacrificeRetainMax,
    [switch] $TrueFinalBossMaximumTerminalCommand,
    [switch] $TrueFinalBossDamage,
    [switch] $TrueFinalBossDamageAllTargets,
    [switch] $TrueFinalBossSpellDamage,
    [switch] $TrueFinalBossPyreBaneTargets,
    [ValidateSet('', 'Dominion', 'Savagery', 'EntropyBot', 'EntropyMid', 'EntropyTop')][string] $TrueFinalBossDeath = '',
    [switch] $TrueFinalBossDeathSpellSource,
    [switch] $OuterBossBirth,
    [switch] $ChosenIncantSpell,
    [switch] $AngelDuoIncant,
    [switch] $AngelDuoHarvestDeath,
    [ValidateSet('', 'LoopResolve', 'SlayIncant', 'RevengeHarvest')][string] $AngelDuoVariant = '',
    [ValidateSet('', 'ArkionPush', 'ArkionPyre', 'ArkionRage', 'FleshweaverCorruption', 'FleshweaverMass',
        'FleshweaverSpikes', 'CaelAtkHP', 'CaelDamageShield', 'CaelLifesteal')][string] $OriginalEarlyOuterBossVariant = '',
    [switch] $AngelDuoForceRelentless,
    [switch] $AngelDuoRelentless,
    [ValidateSet('', 'Inner', 'Outer')][string] $AngelDuoDeath = '',
    [switch] $OuterBossPyre,
    [string] $RollingInput = '',
    [switch] $ResumeRollingAdvice,
    [switch] $PreserveRollingPrefixOnTimeout,
    [string] $UnsupportedBranchInput = '',
    [string] $UnsupportedBranchSource = '',
    [switch] $ObserveRedCrownEquipment,
    [string] $InputProfile = '',
    [switch] $RegionRunInput,

    [switch] $OriginalSilverPostBattle,
    [ValidateRange(1, 3)] [int] $OriginalSilverTier = 1,
    [string] $RegionAlternateSource = '',
    [string] $RegionAlternate = '',
    [switch] $RegionAlternateEndTurn,
    [ValidateRange(1, 3)][int] $RegionAlternateEndTurnCount,
    [switch] $OriginalEquilibriusDrawWitness,
    [switch] $OriginalSproutWitness,
    [ValidateRange(1, 3)] [int] $OriginalSproutTier = 1,
    [switch] $CampaignBattlePolicy,
    [switch] $ObserveRegionPreviewScheduling,
    [string] $PrimaryClan = '',
    [string] $SecondaryClan = '',
    [ValidateRange(0, 20)] [int] $BattleDistance = 0,
    [switch] $ShowWindow,
    [ValidateRange(1, 2147483647)]
    [int] $Seed = 424242,
    [ValidateRange(0, 20)]
    [int] $PlannerTurn = 2,
    [ValidateRange(2, 16)]
    [int] $PlannerHorizon = 3,
    [switch] $PlannerWholeBattle,
    [ValidateRange(1, 4096)] [int] $PlannerMaxSteps = 256,
    [ValidateRange(1, 2)] [int] $PlannerSearchWorkers = 1,
    [ValidateRange(0, 2)] [int] $PlannerDeploymentRoom = 2,
    [ValidateRange(100, 30000)] [int] $PlannerTimeLimitMs = 3000,
    [string] $PlannerInput = '',
    [ValidateRange(60, 3600)]
    [int] $TimeoutSeconds = 600,
    [switch] $SpawnPoints,
    [switch] $PhysicalSpawnPoints,
    [switch] $Revival,
    [switch] $TriggeredSummons,
    [switch] $TriggeredSummonsFresh,
    [switch] $TriggeredSummonsDeath,
    [switch] $TriggeredSummonsEquipment,
    [switch] $TriggeredSummonsEquipmentOwned,
    [switch] $TriggeredSummonsRevival,
    [switch] $NumericUpgrades,
    [switch] $DynamicUpgrades,
    [switch] $SacrificeUpgrades,
    [switch] $SacrificeEffects,
    [switch] $SetHealth,
    [switch] $SoldierOfFortune,
    [switch] $RestorationDetonation,
    [switch] $RunCardGeneration,
    [switch] $ArmamentDrive,
    [switch] $Preserve,
    [switch] $CardDuplicate,
    [switch] $StardustInvocation,
    [switch] $AdaptiveMutation,
    [switch] $Mixalot,
    [switch] $SmallBox,
    [switch] $MagneticRelay,
    [switch] $TranscendImp,
    [switch] $FusedWeaponry,
    [switch] $EclipseChamber,
    [switch] $EclipseChamberCallbacks,
    [switch] $EclipseChamberShadeCallbacks,
    [switch] $EclipseChamberMovement,
    [switch] $EclipseChamberEnemyMovement,
    [switch] $EclipseChamberEnemyCallbacks,
    [switch] $EclipseChamberEnemyConduit,
    [switch] $EclipseChamberMixedConduit,
    [switch] $OriginalRoomCards,
    [switch] $OriginalForgeCards,
    [switch] $OriginalStatusCards,
    [switch] $OriginalDeckSpell,
    [switch] $OriginalDeepOffering,
    [switch] $OriginalMolded,
    [switch] $OriginalBrokenMemories,
    [switch] $OriginalWickedBlaze,
    [switch] $OriginalOfferingToken,
    [switch] $OriginalOfferingTokenDiscardDrawn,
    [switch] $OriginalMoonRitual,
    [switch] $OriginalSelfPurgeEnergyGain,
    [switch] $OriginalSmeltedTreasure,
    [switch] $OriginalPyreGro,
    [switch] $OriginalDeadlyVariant,
    [switch] $OriginalDrain,
    [switch] $OriginalStarterFrostbiteDiscard,
    [switch] $OriginalFeedingFrenzy,
    [switch] $OriginalTitansGratitude,
    [switch] $OriginalPerfectInsanity,
    [switch] $OriginalStarterReform,
    [switch] $OriginalRapidRaise,
    [switch] $Goldmance,
    [switch] $EngineUpgrade,
    [switch] $StewardsQuarters,
    [switch] $ZoneOfSilence,
    [switch] $Memorial,
    [switch] $Planetarium,
    [switch] $GrowRoom,
    [switch] $MushyRoom,
    [switch] $OriginalPiercingCards,
    [switch] $InfernoRoom,
    [switch] $OriginalConsumeCards,
    [switch] $OriginalStrongMagicCards,
    [switch] $OriginalXDamageCards,
    [switch] $OriginalUnpurgableCards,
    [switch] $OriginalHandCosts,
    [switch] $OriginalLimitedRange,
    [switch] $OriginalMonsterHandCosts,
    [switch] $OriginalUnplayableCards,
    [switch] $OriginalPermafrostCards,
    [switch] $OriginalOverflowCards,
    [switch] $OriginalCorruptRestricted,
    [switch] $OriginalStatusStackDamage,
    [switch] $OriginalSpecificCardDamage,
    [switch] $OriginalScaledEnergy,
    [switch] $OriginalStatusRemovalScaling,
    [switch] $OriginalEffectApplications,
    [switch] $OriginalPileDraw,
    [switch] $OriginalCardDrawPotion,
    [switch] $OriginalAcceleratedIncubation,
    [switch] $OriginalEagerConscript,
    [switch] $OriginalSpawningPods,
    [switch] $OriginalMindsOfTheirOwn,
    [switch] $OriginalMetallurgy,
    [switch] $OriginalGrowRoomSmeltObservation,
    [switch] $OriginalFertileGround,
    [switch] $OriginalCoverOfNight,
    [switch] $OriginalWaxenSpike,
    [switch] $OriginalImpPressive,
    [switch] $OriginalTomeOfEvergrowth,
    [switch] $OriginalTomeOfTheLostPath,
    [switch] $OriginalMakeItRain,
    [switch] $OriginalDeathroar,
    [switch] $OriginalGreenRecruit,
    [switch] $OriginalPrimordium,
    [switch] $OriginalCheeryDeathcap,
    [switch] $OriginalEnthusiasticFan,
    [switch] $OriginalCopyMorselTwice,
    [switch] $OriginalLazarusLeagueSpike,
    [switch] $OriginalTomeOfContracts,
    [switch] $OriginalPileRecursion,
    [switch] $OriginalScaledBuff,
    [switch] $OriginalPileStatus,
    [switch] $OriginalDrawUpgradeScaling,
    [switch] $OriginalConsumedUpgrade,
    [switch] $OriginalStatusCompositions,
    [switch] $OriginalGraftedEquipment,
    [switch] $OriginalHallGraftedBirth,
    [switch] $OriginalHallExtraSpawn,
    [switch] $OriginalDoubleUnitsOrdinary,

    [switch] $OriginalDoubleUnitsFirstShield,

    [switch] $OriginalDoubleUnitsSpawnArmor,
    [switch] $OriginalDoubleUnitsSpawnOrStatus,
    [switch] $OriginalDoubleUnitsTriggeredSpawn,
    [switch] $OriginalSelfAttack,
    [switch] $OriginalHealingCleanse,
    [switch] $OriginalOnKill,
    [switch] $OriginalOnKillGeneration,
    [switch] $OriginalMorselEaten,
    [switch] $OriginalUnitBuffs,
    [switch] $OriginalKillCopy,
    [ValidateSet('', 'Greed', 'GoldenTouch', 'Bonk')][string] $OriginalKillResource = '',
    [switch] $OriginalFriendlyStatuses,
    [switch] $OriginalBasicDamage,
    [switch] $OriginalResourceSpells,
    [switch] $OriginalHostileStatuses,
    [switch] $OriginalScaledDamage,
    [switch] $OriginalMovementSpells,
    [switch] $OriginalRearrangeSpells,
    [switch] $OriginalSupportSpells,
    [switch] $OriginalEchoVaultSilver,
    [switch] $OriginalHallowedHallsDraftRelic,
    [string[]] $OriginalIsolatedSpellIds = @(),
    [string[]] $OriginalIsolatedSpellRelicIds = @(),
    [string[]] $OriginalIsolatedSpellUpgrades = @(),
    [string] $OriginalUnitAbilityId = '',
    [switch] $OriginalEquipmentCards,
    [string[]] $OriginalIsolatedEquipmentIds = @(),
    [switch] $OriginalStatusUnits,
    [switch] $OriginalBaseChampions,
    [switch] $RankThreeRoomSlayExecution,
    [switch] $OriginalReactiveUnits,
    [switch] $OriginalAttackOverrides,
    [switch] $OriginalSupportUnits,
    [switch] $OriginalDivineDancer,
    [switch] $OriginalIsolatedUnitBatch,
    [switch] $OriginalIsolatedColdstrikeSiren,
    [string] $OriginalIsolatedUnitId = '',
    [string[]] $OriginalIsolatedUnitIds = @(),
    [switch] $IsolatedUnitConduit,
    [switch] $FailFastOnIsolatedUnitReject,
    [switch] $OriginalFuel,
    [switch] $OriginalScaledMoonPhase,
    [switch] $OriginalPositiveStatus,
    [switch] $OriginalSpellCompositions,
    [switch] $OnCastGroupsBattle,
    [switch] $OriginalArbitraryVerdict,
    [switch] $OriginalWickedFervor,
    [switch] $OriginalJuiceUpgrades,
    [switch] $OriginalDragThemDown,
    [switch] $OriginalSpare,
    [switch] $OriginalCloister,
    [switch] $OriginalPenitent,
    [switch] $OriginalHalo,
    [switch] $OriginalPunishedUnits,
    [switch] $OriginalMissingHealthStatus,
    [switch] $OriginalPunishedSpells,
    [switch] $OriginalPunishedSpike,
    [switch] $OriginalSummonChoice,
    [switch] $OriginalRoomHealthAttack,
    [switch] $RoomHealthCardHover,
    [switch] $OriginalPunishedSkills,
    [switch] $OriginalSpiteEquipment,
    [ValidateSet('', 'Sweep', 'Single', 'Sustain')][string] $PyreSpikesMode = '',
    [switch] $OriginalExaltation,
    [switch] $OriginalUpgradeEnchantment,
    [switch] $OriginalFriendlyDamageStatus,
    [switch] $OriginalMissingHealthUpgrade,
    [switch] $OriginalDevotionUpgrade,
    [switch] $OriginalDevoteTreasure,
    [switch] $OriginalDiscardDraw,
    [switch] $OriginalMoonCardUpgrades,
    [switch] $OriginalMoonCardUpgradesLiveRelics,
    [switch] $OriginalMoonCardUpgradesRoomMask,
    [switch] $OriginalMoonCardUpgradesLunacy,
    [switch] $OriginalMoonCardUpgradesCostRelic,
    [switch] $OriginalMoonCardUpgradesAttackRelic,
    [switch] $OriginalMoonCardUpgradesHealingRelic,
    [switch] $OriginalMoonCardUpgradesThresholdRelic,
    [switch] $OriginalMoonCardUpgradesPhaseHealRelic,
    [switch] $OriginalMoonCardUpgradesPhaseEnergyRelic,
    [switch] $OriginalMoonCardUpgradesHandPowerRelic,
    [switch] $OriginalMoonCardUpgradesStatusRelic,
    [switch] $OriginalRoomStatusDamage,
    [switch] $OriginalCorruptionDamage,
    [switch] $OriginalXStatusCards,
    [switch] $OriginalXBanishedSpike,
    [switch] $OriginalXLunaSpike,
    [switch] $OriginalXStygianSpike,
    [switch] $OriginalXWurmkinSpike,
    [switch] $OriginalMineCollapse,
    [switch] $OriginalImpOlate,
    [switch] $OriginalPyreshot,
    [switch] $OriginalRetch,
    [switch] $DamageByUnitsKilled,
    [switch] $DamageByUnitsKilledHigherRanks,
    [switch] $TransferAttack,
    [switch] $BrainTransfer,
    [switch] $FrostChanneling,
    [switch] $TransferAttackAbility,
    [switch] $CardEffectKill,
    [switch] $CardEffectKillSubtype,
    [switch] $NullForwarding,
    [switch] $NullTriggers,
    [switch] $NullTargetless,
    [switch] $OriginalNullScourges,
    [switch] $OriginalTrample,
    [switch] $OriginalSpellShield,
    [switch] $ChooseDiscard,
    [switch] $ChooseDiscardOthers,
    [switch] $ChooseDiscardOthersPolicy,
    [switch] $ChooseDiscardRefine,
    [switch] $ChooseDiscardPersistent,
    [switch] $OriginalSmeltEmberRelic,
    [switch] $OriginalSmeltEmberRelicZero,
    [switch] $OriginalSmeltEmberRelicBulk,
    [switch] $RemoveAllStatusEffects,
    [switch] $DragonHoard,
    [switch] $TrainHeal,
    [switch] $TrainHealPerEmber,
    [switch] $TrainHealPerEmberX,
    [switch] $CopyOnPlay,
    [switch] $CopyOnPlayTerminal,
    [switch] $CopyOnPlayTerminalConsume,
    [switch] $CopyOnPlayTerminalPurge,
    [switch] $CopyOnPlayTerminalThreat,
    [switch] $Overheal,
    [switch] $Corruption,
    [switch] $CorruptionUnitTrigger,
    [switch] $CorruptionCarverTrigger,
    [switch] $CorruptionKeeperTrigger,
    [switch] $TowerCorruptionCallbacks,
    [switch] $CorruptionRelicTrigger,
    [switch] $PermanentCorruption,
    [switch] $MoonPhaseCard,
    [switch] $MoonPhaseAdvance,
    [switch] $MoonPhaseCallbacks,
    [switch] $ConditionalNoPlayerStatus,
    [switch] $SelfAttackStatus,
    [switch] $ConditionalPyreDamage,
    [switch] $ConditionalPyreLethal,
    [switch] $SoulSiphon,
    [switch] $StatusUpgrade,
    [switch] $CardRecursion,
    [switch] $CardRecursionDiscard,
    [switch] $CardRecursionChoose,
    [switch] $CardRecursionChooseToHand,
    [switch] $CardRecursionChooseFilter,
    [switch] $CardRecursionUpgrade,
    [switch] $CardRecursionUpgradeToHand,
    [switch] $CardRecursionUpgradeChoose,
    [switch] $CardRecursionUpgradeFilterChoose,
    [switch] $CardRecursionUpgradeReplacementChoose,
    [switch] $Mix,
    [switch] $OriginalSecretIngredient,
    [switch] $OriginalTinkermasterMix,
    [switch] $OriginalProgressPacemakerMix,
    [switch] $OriginalCardTypeCostRelic,
    [switch] $OriginalConserveEmber,
    [ValidateSet('DiscountFirst', 'UpgradeFirst')]
    [string] $CardTypeCostUpgradeOrder,
    [switch] $MixAlternate,
    [switch] $MixUnstableExplosion,
    [ValidateSet('00', '01', '10', '11')]
    [string] $MixChoices,
    [switch] $HandUpgrades,
    [switch] $TargetedHandUpgrades,
    [switch] $PermanentConsumeHandUpgrades,
    [switch] $PermanentConsumeOverTemporary,
    [switch] $Healing,
    [switch] $HealingTriggers,
    [switch] $RoomSpells,
    [switch] $DamagePerHp,
    [switch] $DamagePerHpArmor,
    [switch] $DamagePerHpLastAttacker,
    [switch] $DamagePerHpAbility,
    [switch] $DamageOverflow,
    [switch] $TerminalSpells,
    [switch] $PostKillSpells,
    [switch] $RandomSpells,
    [switch] $RandomStatus,
    [switch] $CrossRoomSpells,
    [switch] $CrossRoomTargets,
    [switch] $AttackBuffs,
    [switch] $MaxHealthSpells,
    [switch] $MaxHealthLethal,
    [switch] $NumericRanges,
    [switch] $NumericRangesLethal,
    [switch] $TargetFilters,
    [switch] $Drawing,
    [switch] $HandRemoval,
    [switch] $HandRemovalLethal,
    [switch] $RandomDiscard,
    [switch] $Generation,
    [switch] $GenerationPermanentConsume,
    [switch] $GenerationLethal,
    [switch] $StatisticQueries,
    [switch] $StatisticOverflow,
    [switch] $MonsterDamageStatistics,
    [switch] $DamageScaling,
    [switch] $DynamicStatistics,
    [switch] $StatusScaling,
    [switch] $UnitUpgradeScaling,
    [switch] $RemovedStatusScaling,
    [switch] $UnitTriggerUpgrades,
    [switch] $SpawnTriggers,
    [switch] $SpawnTriggersLethal,
    [switch] $UnitTurnBegin,
    [switch] $TeamTurnBegin,
    [switch] $PreHandDiscard,
    [switch] $PreHandDiscardLethal,
    [switch] $CloneUpgradeRefresh,
    [switch] $PreCombat,
    [switch] $PreCombatLethal,
    [switch] $TriggeredHealing,
    [switch] $PostCombatHealing,
    [switch] $TriggeredDamage,
    [switch] $DamageDeathQueue,
    [switch] $TerminalDeathDamage,
    [switch] $HitKill,
    [switch] $DyingUpgrades,
    [switch] $AttackTriggers,
    [switch] $TriggeredStatus,
    [switch] $StatusCallbacks,
    [switch] $StatusCallbackActions,
    [switch] $EnergyEffects,
    [switch] $EnergyEffectsLethal,
    [switch] $ForgePointsEffects,
    [switch] $XCost,
    [switch] $XCostLethal,
    [switch] $RoomCapacity,
    [switch] $RoomCapacityLethal,
    [switch] $RoomCapacityAttachment,
    [switch] $DirectUnitUpgrades,
    [switch] $Equipment,
    [switch] $EquipmentBuff,
    [switch] $EquipmentExhausted,
    [switch] $EquipmentOverflow,
    [switch] $EquipmentTriggers,
    [switch] $TriggerMutation,
    [switch] $DetachedBonusDraw,
    [switch] $ConditionalTriggers,
    [switch] $TriggerRepeats,
    [switch] $CompanionBoss,
    [switch] $AbilityEffects,
    [switch] $EquipmentAbilities,
    [switch] $HordeStats,
    [switch] $EnchantmentLifecycle,
    [switch] $EnchantmentCombat,
    [switch] $EnchantmentCombatOnly,
    [switch] $HalfHealthDeathwishOnly,
    [switch] $HalfHealthLifecycleOnly,
    [switch] $MaximumHealthLethalPreviewOnly,
    [switch] $DamageCardPreviewOnly,
    [switch] $DamageCardPreviewExtended,
    [switch] $DamageCardPreviewRandom,
    [switch] $DamageCardPreviewCompositions,
    [switch] $DamageCardPreviewBoundaries,
    [switch] $DamageCardPreviewHealing,
    [switch] $DamageCardPreviewGroups,
    [Alias('DamageCardPreviewTeam')]
    [ValidateSet('Player', 'Enemy')]
    [string] $MaximumHealthLethalPreviewTeam = 'Player',
    [switch] $ZealStatusOnly,
    [switch] $ZealHordeOnly,
    [switch] $HordeMaximumOnly,
    [switch] $ZealHordeBattle,
    [switch] $HordeMaximumBattle,
    [ValidateSet('plain', 'undying', 'horde', 'horde-undying', 'plain-zero', 'undying-zero', 'horde-zero', 'horde-undying-zero')]
    [string] $LethalMaximumBattle,
    [switch] $DevotionOnly,
    [switch] $RelentlessOnly,
    [switch] $HalfHealthMaximumOnly,
    [switch] $HalfHealthUpgradeOnly,
    [switch] $HalfHealthUpgradeEffectsOnly,
    [switch] $DamageReactionsOnly,
    [switch] $DamageReactionRevivalOnly,
    [switch] $DamageReactionFinalDeathOnly,
    [switch] $HalfHealthBattle,
    [switch] $DamageReactionBattle,
    [switch] $DamageThresholdDrawBattle,
    [switch] $DevotionDamageBattle,
    [switch] $DevotionSpawnBattle,
    [switch] $DevoteBattle,
    [switch] $FloorDamageBattle,
    [ValidateSet('Abandon', 'Continue')][string] $RelentlessBattle = '',
    [switch] $TenaciousBattle,
    [switch] $ChainedStatusCalibration,
    [switch] $ChainedBattle,
    [switch] $ChainedRemoteQueue,
    [switch] $CelebrateHealthBattle,
    [switch] $DamagedFloorEnergyBattle,
    [switch] $DevotionLateSpawnBattle,
    [switch] $OriginalDeathwishAttack,
    [switch] $EnchantmentWorld,
    [switch] $HordeStatuses,
    [switch] $HordeMerge,
    [switch] $Bump,
    [switch] $OriginalDamageOnFloorTransition,
    [switch] $OriginalPyregelOnAscend,
    [switch] $UnitClone,
    [switch] $UnitCopy,
    [switch] $HeroCopy,
    [switch] $SpawnEnchant,
    [switch] $Purify,
    [switch] $PurifyQueues,
    [switch] $Incant,
    [switch] $IncantThresholds,
    [switch] $AbilityIncant,
    [switch] $PersistentEnchantments,
    [switch] $PersistentEnchantmentDeaths,
    [switch] $PersistentEnchantmentRevivals,
    [switch] $PersistentEnchantmentRandomPools,
    [switch] $PersistentEnchantmentUpgrades,
    [switch] $PersistentEnchantmentSummons,
    [switch] $PersistentEnchantmentSummonsFresh,
    [switch] $TraceEnchanterRemoval,
    [switch] $CharacterRemoval,
    [switch] $PreviewReferences,
    [switch] $RelicCatalog,
    [switch] $CardCatalog,
    [ValidatePattern('^[A-Za-z_][A-Za-z0-9_.]{0,127}(?:,[A-Za-z_][A-Za-z0-9_.]{0,127}){0,7}$')]
    [string] $EffectOwnerType,
    [switch] $OriginalPreventMonsterDamageWitness,
    [switch] $OriginalLoseMoneyOnHitWitness,
    [switch] $OriginalLoseMoneyOnHitBattle,
    [switch] $OriginalAllSubtypesWitness,
    [switch] $OriginalAllSubtypesBattle,
    [switch] $OriginalSurgicalStrikeSubtypesWitness,
    [switch] $OriginalDoubleStatusEffectsWitness,
    [switch] $OriginalDoubleStatusEffectsBattle,
    [switch] $OriginalLonelyRoomsBattle,
    [switch] $OriginalShuffleUnitsWitness,
    [switch] $OriginalShuffleUnitsBattle,
    [switch] $ShuffleUnitsThreeHosts,
    [switch] $OriginalDoubleFriendlyHealthWitness,
    [switch] $OriginalDoubleFriendlyHealthBattle,
    [switch] $OriginalBothSidesUnitsWitness,
    [switch] $OriginalBothSidesUnitsBattle,
    [switch] $BothSidesUnitsCardless,
    [switch] $OriginalPreventMonsterDamageBattle,
    [switch] $OriginalSecondFloorEnemyOpening,
    [switch] $SecondFloorEnemyOpeningFullBattle,
    [switch] $OriginalHealOnAscendWitness,
    [ValidateSet('Tier2', 'Tier3')] [string] $OriginalFrontReanimationWitness = '',
    [switch] $FrontReanimationFullBattle,
    [switch] $OriginalRandomizedWavesBattle,
    [switch] $OriginalDisabledRoomPreviewBattle,
    [switch] $OriginalMoreTreasureUnitsBattle,
    [switch] $OriginalSkullCollectorsWitness,
    [switch] $SkullCollectorsFullBattle,
    [ValidateRange(1, 3)] [int] $SkullCollectorsTier = 1,
    [ValidateSet('Combined', 'Stock', 'Ephemeral', 'EphemeralScourge')]
    [string] $OriginalHandAndEmberWitness = '',

    [ValidateSet('Stock', 'Modified')]
    [string] $OriginalBattleSetupWitness = '',
    [switch] $OriginalPlacementMutatorsWitness,
    [switch] $OriginalBigMonstersCreationWitness,
    [switch] $OriginalSpellDamageMoveWitness,
    [switch] $PlacementSummonBlockOnly,
    [ValidateSet('WithOwner', 'WithoutOwner', 'WithOwnerReuse', 'WithoutOwnerReuse')]
    [string] $OriginalPyreAbilityCooldownWitness = '',
    [switch] $OriginalPyreStewardDamageWitness,
    [switch] $OriginalZarielPainWitness,
    [ValidateRange(1, 3)] [int] $OriginalZarielPainTier = 1,
    [switch] $OriginalZarielDevotionWitness,
    [switch] $OriginalEmbeddedRoomWitness,
    [switch] $OriginalEndlessEnemyScalingWitness,
    [switch] $EndlessEnemyScalingFactorBatch,
    [switch] $EndlessEnemyScalingAllWaves,
    [switch] $EndlessEnemyScalingWholeBattle,
    [switch] $EndlessEnemyScalingControlledNextRing,
    [switch] $EndlessEnemyScalingControlledSecondWave,
    [switch] $EndlessEnemyScalingRing2LateBoss,
    [switch] $EndlessEnemyScalingRing2PaidBoss,
    [switch] $EndlessEnemyScalingControlledLoop2,
    [switch] $EndlessLoop2AdvisorObservation,
    [switch] $EndlessLoop2AdvisorHandoff,
    [switch] $EndlessLoop2AdvisorFirstEndTurn,
    [string] $EndlessEnemyScalingLoop2CorruptionPlan = '',
    [switch] $EndlessEnemyScalingLoop2CorruptionTerminal,
    [ValidateRange(1, 2)] [int] $EndlessEnemyScalingControlledDistance = 1,
    [switch] $OriginalPactDrawWitness,
    [switch] $OriginalEntropyDrawWitness,
    [switch] $OriginalPactDrawBattle,
    [switch] $OriginalFhyraGoldWitness,
    [switch] $OriginalFhyraGoldBattle,
    [switch] $OriginalRandomSpellTargetsWitness,
    [switch] $OriginalRandomSpellTargetsBattle,
    [switch] $OriginalRandomJustCauseWitness,
    [switch] $OriginalPersistentMonsterHpWitness,
    [switch] $PersistentMonsterHpAboveMaxAndDeath,
    [switch] $OriginalPersistentMonsterHpBattle,
    [switch] $PersistentMonsterHpCampaignContinuation,
    [switch] $OriginalPersistentMonsterHpReload,
    [ValidateSet(2, 3)][int] $OriginalSaviorChampionRank,
    [ValidateSet(1, 2, 3)][int] $OriginalLazarusDevourRank,
    [switch] $OriginalGluttonOnFeedWitness,
    [switch] $OriginalBlightedTotemWitness,
    [switch] $OriginalStardustHealDrawWitness,
    [switch] $OriginalLittleFadeCostWitness,
    [switch] $OriginalLittleFadeBuffFriendlyWitness,
    [switch] $OriginalLittleFadePermanentSpikesWitness,
    [switch] $SummonChoiceCalibration,
    [switch] $RoomHealthMechanismBatch,
    [switch] $JuiceMechanismBatch,
    [switch] $JuiceUpgradeMechanism,

    [switch] $PercentageStatsMechanism,
    [switch] $LateAttackMechanism,
    [switch] $PyreDamageTakenMechanism,
    [switch] $PileSpawnUpgradeMechanism,
    [switch] $SpawnStatusScalingMechanism,
    [switch] $TurnEnergyMechanism,
    [switch] $OccupiedFloorDrawMechanism,
    [switch] $RelentlessDrawMechanism,
    [switch] $BeforeDrawOrdering,
    [ValidateSet('energy-first', 'heal-first')][string] $BeforeDrawOrder = 'energy-first',
    [ValidateSet(2, 3)][int] $RelentlessDrawTier = 2,
    [switch] $CampaignRelicCalibration,

    [ValidateSet('Double', 'Half')]
    [string] $OriginalGoldRewardMultiplier = '',

    [switch] $OriginalSavageryDeckUpgrade,
    [switch] $OriginalSavageryChampionCombat,
    [switch] $CampaignDraftCalibration,
    [switch] $CampaignPostBattleCalibration,
    [switch] $CampaignBattleResourceCalibration,
    [switch] $CampaignPurgeGoldCalibration,
    [switch] $CampaignDeckCopyCalibration,
    [switch] $CampaignDraftEnhancerCountCalibration,
    [switch] $FullRuleCatalog,
    [switch] $UpgradeMasks,
    [switch] $ModifierOverflow,
    [switch] $TraitComposition,
    [switch] $CardStatusComposition,
    [switch] $OwnedCardMasks,
    [switch] $CardUpgradeLifecycle,
    [switch] $BranchCardMasks,
    [switch] $RelicCardUpgrades,
    [switch] $BattleRelicUpgrades,
    [switch] $ConditionalBattleRelicUpgrades,
    [switch] $RelicCardStatusUpgrades,
    [switch] $RelicCardPiercingUpgrades,
    [switch] $RelicCardSelfPurgeUpgrades,
    [switch] $RelicCardExhaustUpgrades,
    [switch] $RelicCardEphemeralUpgrades,
    [switch] $RelicCardHealthUpgrades,
    [switch] $RelicCardUnhealedHealthUpgrades,
    [switch] $RelicCardAbilityUpgrades,
    [switch] $RelicCardTriggerUpgrades,
    [switch] $RelicCardCastTriggerUpgrades,
    [switch] $RelicCardCastTriggerUnitUpgrades,
    [switch] $RelicCardReplacementUpgrades,
    [switch] $OriginalRelicBatch,
    [switch] $OriginalDeployableRelic,
    [switch] $OriginalStingRelicBatch,
    [switch] $OriginalUnitRelicBatch,
    [switch] $OriginalEndlessReturn,
    [switch] $OriginalTriggerRelicBatch,
    [switch] $OriginalTriggerRelicBatchStationary,
    [switch] $OriginalTriggerRelicBatchStationaryReserve,
    [switch] $OriginalFusedPyreshard,
    [switch] $CovenantCharacterFilter,
    [ValidateSet('Covenant00_FTUE', 'Covenant01_StrongerEnemiesMoreCards')]
    [string[]] $EnemyStatCovenant = @(),
    [ValidateRange(0, 10)][int] $StartingCovenantLevel = 0,
    [switch] $TitanSkinCombat,
    [switch] $AllUnitsMultistrikeMutator,
    [switch] $OriginalStatusRelicBatch,
    [switch] $OriginalStatusRelicBatchBurnout,
    [switch] $OriginalMagnitudeRelicBatch,
    [switch] $OriginalStatusMagnitudeWitness,
    [switch] $OriginalStatusMagnitudeMoonWitness,
    [switch] $OriginalRoomStatusSpells,
    [switch] $OriginalRoomStatusSpellsFullBattle,
    [switch] $OriginalTargetedStatusSpells,
    [switch] $WithOriginalStatusMagnitudeRelics,
    [string[]] $OriginalOpeningSpellIds = @(),
    [string[]] $OriginalOpeningUnitIds = @(),
    [switch] $UseOpeningUnitAbilities,
    [ValidateRange(0, 99)] [int] $OpeningUnitRoomCorruption = 0,
    [string[]] $OriginalOpeningRelicIds = @(),
    [switch] $OriginalOpeningPhaseRelics,
    [string[]] $OriginalOpeningRelicRosterIds = @(),
    [switch] $OriginalOpeningRelicRosterNativeRng,
    [switch] $OriginalOpeningPassiveRelics,
    [switch] $OriginalOpeningPassiveRelicsFullBattle,
    [switch] $OriginalLifecycleRelicBatch,
    [switch] $OriginalDecayRelicBatch,
    [switch] $OriginalResourceRelicBatch,
    [switch] $PyreResourceRefresh,
    [switch] $OriginalFloorCapacityRelics,
    [switch] $Mageblade,
    [switch] $OriginalMagebladeMagnitudeRelic,
    [switch] $OriginalCardPlayMagicPower,
    [switch] $OriginalTwoChargesOnCardConsumed,
    [switch] $OriginalChanceForSpellWeakness,
    [switch] $OriginalChanceToCleanse,
    [switch] $OriginalExtraFeedTrigger,
    [switch] $OriginalSummonWithAvarice,
    [switch] $OriginalCardDrawOnCardPlay,
    [switch] $OriginalCarriageJack,
    [switch] $OriginalFirstRoomAttachment,
    [switch] $OriginalStartRoomAttachment,
    [switch] $OriginalStartRoomAttachmentFloor2,
    [switch] $OriginalStartRoomAttachmentFloor3,
    [switch] $OriginalInstalledInfernoRooms,
    [switch] $UnplayedCardTrigger,
    [switch] $UnplayedCardEffects,
    [switch] $OriginalRoomEntryStatusRelics,
    [switch] $OriginalMoonPhaseEnergyRelic,
    [switch] $OriginalMoonPhaseHealRelic,
    [switch] $MoonHealCallbacks,
    [switch] $OriginalMoonPhaseStatusRelic,
    [switch] $OriginalCardAttackRelic,
    [switch] $OriginalPurgeToExhaustRelic,
    [switch] $OriginalUpgradeCountRelics,
    [switch] $OriginalHealingPowerRelic,
    [switch] $OriginalStartCombatEnergyRelic,
    [switch] $OriginalStartCombatHoardRelic,
    [switch] $OriginalForgeConservationRelic,
    [switch] $OriginalOpeningCorruptionRelics,
    [switch] $OriginalSpellPlayThresholdRelics,
    [switch] $OriginalCombatTriggerRelics,
    [switch] $OriginalConduitRelics,
    [switch] $OriginalEquipmentGrowthRelics,
    [switch] $OriginalHealthChoiceRelic,
    [switch] $OriginalAfterDrawGenerationRelics,
    [switch] $OriginalAddSnackOnKill,
    [switch] $OriginalFinalEndingArtifact,
    [switch] $OriginalBalatroEventYorick,
    [switch] $OriginalBalatroEventCavendish,
    [switch] $OriginalGarfieldBoxRandomCard,
    [switch] $OriginalPartFactory,
    [switch] $OriginalPerkeoRelic,
    [switch] $OriginalThikDeckChange,
    [switch] $OriginalThikBattle,
    [ValidateRange(1, 3)][int] $OriginalThikTier = 3,
    [ValidateSet('Morsels', 'CultLeader', 'CultLeaderLonelyRooms', 'CultLeaderMorsels')][string] $OriginalAfterDrawSpawn,
    [switch] $OriginalHoldoverGrant,
    [switch] $OriginalCorruptedAngelsRelic,
    [ValidateSet('cost-first', 'cost-last')]
    [string] $CorruptedAngelsCostOrder,
    [switch] $OriginalBigDamageFromManyMorsels,
    [switch] $OriginalEarlyDiscardEnergy,
    [switch] $OriginalCheaperSpellCost,
    [switch] $OriginalFirstCardCost,
    [switch] $OriginalDiscountedFlicker,
    [switch] $OriginalDiscountedInferno,
    [switch] $OriginalArmoredUnitRecall,
    [switch] $OriginalRebalanceValor,
    [switch] $OriginalNefariousOverflow,
    [switch] $OriginalUncontrolledGroup,
    [switch] $OriginalCopyFirstSpellPlayed,
    [switch] $OriginalCopyFirstConsumePlayed,
    [switch] $OriginalCopyConsumedCard,
    [switch] $OriginalMothersRemnant3Relic,

    [switch] $OriginalDominionMothersRemnantWitness,
    [switch] $OriginalTribouletRelic,
    [switch] $OriginalCooldownOnDamageRelic,
    [switch] $OriginalDeckTurnDrawRelic,
    [switch] $OriginalCardPlayDamageRelic,
    [switch] $OriginalConsumeDamageRelic,
    [switch] $OriginalEatenDamageRelic,
    [switch] $OriginalMoreCapacityRelic,
    [switch] $OriginalRandomRoomCapacityMutator,
    [ValidateSet('Bogwurm', 'Life')][string] $OriginalPyreCapacityCarryover,
    [switch] $OriginalMagicPowerPerGold,
    [ValidateRange(1, 3)][int] $OriginalShowtimeTier,
    [ValidateSet('Gravity', 'RaceYaThere')][string] $OriginalTurnEndBump,
    [ValidateSet('Threshold30', 'Threshold15')][string] $OriginalSmallDeckDamage,
    [ValidateRange(1, 3)][int] $OriginalBeeziebubTier,
    [ValidateRange(1, 3)][int] $OriginalGoldieTier,
    [switch] $OriginalMollisCycleOfLife,
    [switch] $OriginalMollisShelterObservation,
    [switch] $OriginalFullCostReduction,
    [switch] $OriginalFecundityOnCast,
    [ValidateRange(1, 3)][int] $OriginalElleTier,
    [switch] $OriginalBurnoutDamageRelic,
    [switch] $OriginalHealDamageRelic,
    [switch] $OriginalKillAttackRelic,
    [switch] $OriginalChanceToSilenceRelic,
    [switch] $OriginalFreezeReduceCostRelic,
    [switch] $OriginalRandomFreezeRelic,
    [switch] $OriginalRandomHandUpgradeRelic,
    [switch] $OriginalStartTurnPropagationRelic,
    [switch] $OriginalMooncycleFaeRelic,
    [switch] $OriginalRandomDrawCostRelic,
    [switch] $OriginalSuppressExhaustRelic,
    [switch] $OriginalExpensiveCardUpgradeRelic,
    [switch] $OriginalWolosBloodletterRelic,
    [switch] $OriginalCardTypeSequenceRelic,
    [switch] $OriginalWhelpCooldownRelic,
    [switch] $OriginalSpawnRetreatRelic,
    [switch] $OriginalGrosMichelRelic,
    [switch] $OriginalBoneDogRelic,
    [switch] $OriginalDecayDeathRelic,
    [switch] $OriginalOpeningMorselsRelic,
    [switch] $OriginalOpeningForsakenTrial,
    [switch] $OriginalOpeningSpikeRocksTrial,
    [switch] $CardBackedFeeding,
    [switch] $ForcedFeeding,
    [switch] $OriginalSourceBackedFeeding,
    [switch] $SourceBackedExtraFeedTrigger,
    [switch] $ShroudSpikeFeeding,
    [switch] $OriginalOpeningDeckSpawnRelic,
    [switch] $OriginalMonsterSpellTargeting,
    [switch] $OriginalFunguyDeckScaling,

    [switch] $OriginalFunguyDeckScalingDoubleUnits,
    [switch] $OriginalCardDrawOnHeal,
    [switch] $OriginalBrokenRailRelic,
    [switch] $OriginalHephsBlueprints,
    [switch] $OriginalHephsEquipmentPool,
    [switch] $OriginalChangedTempUpgradeRelics,
    [switch] $OriginalPriorityRelicBattle,
    [switch] $OriginalAffordableNonPlayable,
    [switch] $OriginalSpurned,
    [switch] $OriginalSpurnedBattle,
    [switch] $OriginalUnrulyWitness,
    [switch] $OriginalUnrulyBattle,
    [switch] $OriginalDutifulBurstBattle,
    [ValidateSet('AscendDescend', 'Armor')][string] $OriginalDutifulVariant,
    [switch] $OriginalIndulgentTitanskinBattle,
    [switch] $OriginalIndulgentCapacityBattle,
    [switch] $OriginalIndulgentGorgeOnSlay,
    [switch] $IndulgentTrampleCasting,
    [switch] $IndulgentTrampleWholeBattle,
    [switch] $OriginalLifemotherReanimateBattle,
    [switch] $OriginalLifemotherInfestedObservation,
    [switch] $LifemotherInfestedWholeBattle,
    [switch] $LifemotherInfestedChamberBattle,
    [switch] $OriginalLifemotherDebuffs,
    [switch] $LifemotherDebuffsWholeBattle,
    [ValidateSet('DuplicateEnemy', 'Scourge', 'SniperAdvance')][string] $OriginalUnrulyVariant = 'DuplicateEnemy',
    [ValidateRange(1, 3)][int] $OriginalSpurnedChallenge = 2,
    [switch] $OriginalSpurnedRetainPiles,
    [switch] $OriginalRageOnBurnoutStackLoss,
    [switch] $OriginalPyreRevenge,
    [switch] $OriginalExtractForEmberAndEchos,
    [switch] $OriginalUnitResourceRelics,
    [switch] $OriginalOpeningDrawRelics,
    [switch] $OriginalTurnDrawRelics,
    [switch] $OriginalUnitPhaseUpgradeRelics,
    [switch] $OriginalSoloUnitUpgradeRelic,
    [switch] $OriginalFrontRoomHealthUpgradeRelic,
    [switch] $OriginalChampionStartTurnHealRelic,
    [switch] $OriginalNimsOathRelic,
    [switch] $OriginalJudgesScalesRelic,
    [switch] $OriginalFirstImpBonusRelic,
    [switch] $OriginalMoonPhaseRoomsGainMagicPowerRelic,
    [switch] $OriginalPropagateOnStatusEffectAppliedRelic,
    [switch] $OriginalNoUpgradeCardCostRelic,
    [switch] $OriginalPyreHealthCardCostRelic,
    [switch] $OriginalNullRelic,
    [switch] $OriginalNullRelicBaseline,
    [switch] $OriginalRelicCountAttack,
    [switch] $OriginalMoreSpikes,
    [switch] $OriginalStealthSlay,
    [switch] $OriginalUnitUpgradeTriggerRelic,
    [switch] $TypedDraw,
    [switch] $IncantRelic,
    [switch] $IncantRelics,
    [switch] $SpawnStatusRelics,
    [switch] $OriginalTunedGearRelic,
    [switch] $OriginalEggHatchRelic,
    [switch] $OriginalEggTransformation,
    [switch] $OriginalEggCard,
    [switch] $OriginalEggCardDelayed,
    [switch] $OriginalChicotRelic,
    [switch] $OriginalSpawnCombatRelics,
    [switch] $OriginalStealthWaxersRelic,
    [switch] $OriginalTeamSpawnStatusRelic,
    [switch] $SpawnStatusRelicsClones,
    [switch] $MixedCardlessRelicOrder,
    [switch] $SettleDeathDissolves,
    [switch] $SettleCardAnimations,
    [switch] $HarvestTriggers,
    [switch] $HordeRemoval,
    [switch] $HordeDeath,
    [switch] $HordeUpgrades,
    [switch] $DyingHordeUpgrades,
    [switch] $RallyTriggers,
    [switch] $LethalRally,
    [switch] $MultiSummon,
    [switch] $MultiSummonZero,
    [switch] $MultiSummonUpgrade,
    [switch] $MultiSummonUpgradeUnique,
    [switch] $MultiSummonUpgradeRestricted,
    [switch] $MultiSummonFresh,
    [switch] $MultiSummonFreshDeaths,
    [switch] $MultiSummonAdditional,
    [switch] $MultiSummonAdditionalFresh,
    [switch] $MultiSummonPool,
    [switch] $MultiSummonPoolAdditional,
    [switch] $MultiSummonPoolAdditionalFresh,
    [switch] $MultiSummonPoolSingletonAdditional,
    [switch] $MultiSummonPoolNoPrimary,
    [switch] $MultiSummonPoolMissingFresh,
    [switch] $MultiSummonPoolAdditionalMissingFresh,
    [switch] $MultiSummonPoolNoPrimaryMissingFresh,
    [switch] $MultiSummonPoolNoPrimaryMissingFreshDeaths,
    [switch] $AbilityLifecycle,
    [switch] $AbilityCooldown,
    [switch] $AbilityCache,
    [switch] $AbilityActivation,
    [switch] $NullAbility,
    [switch] $AbilityActivationX,
    [switch] $AbilityActivationLethal,
    [switch] $AbilityTeleport,
    [switch] $SpawnOrStatus,
    [switch] $Sentry,
    [switch] $SentryLethal,
    [switch] $BonusDraw,
    [switch] $BonusDrawLethal,
    [switch] $BinaryCapture = $true,
    [switch] $CaptureJson,
    [string] $NativeBuildRoot = '',
    [switch] $SkipBuild
)

$ErrorActionPreference = 'Stop'
if ($NativeBuildRoot -and -not $SkipBuild) {
    throw 'NativeBuildRoot requires prebuilt native binaries with SkipBuild.'
}
if ($OriginalGoldRewardMultiplier) {
    $allowed = @('OriginalGoldRewardMultiplier', 'BinaryCapture', 'NativeWorker', 'NativeBuildRoot',
        'SkipBuild', 'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'Original gold reward multiplier requires an isolated stock opening and binary capture.'
    }
    $Policy = 'units-spells-and-junk'
}
if ($OriginalSavageryChampionCombat -and !$OriginalSavageryDeckUpgrade) {
    throw 'OriginalSavageryChampionCombat requires OriginalSavageryDeckUpgrade.'
}
if ($OriginalSavageryDeckUpgrade) {
    $BranchCardMasks = $true
    $allowed = @('OriginalSavageryDeckUpgrade', 'OriginalSavageryChampionCombat', 'BinaryCapture', 'NativeWorker', 'NativeBuildRoot',
        'SkipBuild', 'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'Original Savagery deck upgrade requires an isolated stock opening and binary capture.'
    }
    if ($OriginalSavageryChampionCombat) { $PhysicalSpawnPoints = $true }
    $Policy = 'units-spells-and-junk'
}
if ($OriginalEntropyDrawWitness) {
    $entropyArguments = @('OriginalEntropyDrawWitness', 'InputProfile', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not ($BinaryCapture -and $InputProfile) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $entropyArguments }).Count) {
        throw 'Original Entropy draw requires an isolated first-battle InputProfile and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalPactDrawWitness -or $OriginalPactDrawBattle) {
    $pactArguments = @('OriginalPactDrawWitness', 'OriginalPactDrawBattle', 'InputProfile', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not ($BinaryCapture -and $InputProfile) -or ($OriginalPactDrawWitness -and $OriginalPactDrawBattle) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $pactArguments }).Count) {
        throw 'Original Pact draw requires an isolated first-battle InputProfile and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalFhyraGoldWitness -or $OriginalFhyraGoldBattle) {
    $witnessArguments = @('OriginalFhyraGoldWitness', 'OriginalFhyraGoldBattle', 'InputProfile', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not ($BinaryCapture -and $InputProfile) -or ($OriginalFhyraGoldWitness -and $OriginalFhyraGoldBattle) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count) {
        throw 'Original Fhyra gold requires an isolated first-battle InputProfile and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = if ($OriginalFhyraGoldBattle) { 'no-cards' } else { 'units-spells-and-junk' }
}
if ($OriginalHandAndEmberWitness) {
    $witnessArguments = @('OriginalHandAndEmberWitness', 'Seed', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count) {
        throw 'Original hand and Ember witness requires a fresh isolated first battle with binary capture.'
    }
    $PrimaryClan = 'Hellhorned'
    $SecondaryClan = 'Awoken'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalBattleSetupWitness) {
    $witnessArguments = @('OriginalBattleSetupWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'BinaryCapture',
        'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count) {
        throw 'Original battle setup witness requires the paired isolated first battle with binary capture.'
    }
    $Seed = 424242
    $PrimaryClan = 'Hellhorned'
    $SecondaryClan = 'Awoken'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalPyreAbilityCooldownWitness) {
    $witnessArguments = @('OriginalPyreAbilityCooldownWitness', 'InputProfile', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not ($BinaryCapture -and $InputProfile) -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count) {
        throw 'Original Pyre ability cooldown birth requires an isolated first-battle InputProfile and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalPyreStewardDamageWitness) {
    $witnessArguments = @('OriginalPyreStewardDamageWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Original Pyre Steward damage requires a stock opening battle and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($PSBoundParameters.ContainsKey('OriginalZarielPainTier') -and !$OriginalZarielPainWitness) {
    throw 'OriginalZarielPainTier requires OriginalZarielPainWitness.'
}
if ($OriginalZarielPainWitness) {
    $witnessArguments = @('OriginalZarielPainWitness', 'OriginalZarielPainTier', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Original Zariel pain damage requires an isolated opening battle and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalZarielDevotionWitness) {
    $witnessArguments = @('OriginalZarielDevotionWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Original Zariel Devotion damage requires an isolated opening battle and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalEmbeddedRoomWitness) {
    $witnessArguments = @('OriginalEmbeddedRoomWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Original embedded rooms require an isolated opening battle and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($EndlessEnemyScalingFactorBatch) {
    $factorArguments = @('EndlessEnemyScalingFactorBatch', 'BinaryCapture', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (!$BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $factorArguments }).Count -gt 0) {
        throw 'EndlessEnemyScalingFactorBatch requires isolated main-menu binary capture and no campaign inputs.'
    }
}
$controlledEndlessRing2WholeBattle = $EndlessEnemyScalingWholeBattle -and $EndlessEnemyScalingControlledNextRing -and
    $EndlessEnemyScalingControlledDistance -eq 1 -and !$OuterBossBirth -and !$OuterBossTurns
$controlledEndlessWholeBattle = $EndlessEnemyScalingWholeBattle -and $EndlessEnemyScalingControlledNextRing -and
    $EndlessEnemyScalingControlledDistance -eq 2 -and $OuterBossBirth -and $OuterBossTurns
if ($EndlessEnemyScalingWholeBattle -and !$EndlessEnemyScalingAllWaves -and !$controlledEndlessWholeBattle -and !$controlledEndlessRing2WholeBattle) {
    throw 'EndlessEnemyScalingWholeBattle requires all waves, controlled Ring 2, or controlled Ring 3 with the outer-boss witnesses.'
}
if ($PSBoundParameters.ContainsKey('EndlessEnemyScalingControlledDistance') -and !$EndlessEnemyScalingControlledNextRing) {
    throw 'EndlessEnemyScalingControlledDistance requires EndlessEnemyScalingControlledNextRing.'
}
if ($EndlessEnemyScalingControlledSecondWave -and
    (!$EndlessEnemyScalingControlledNextRing -or $EndlessEnemyScalingControlledDistance -ne 1 -or $EndlessEnemyScalingWholeBattle)) {
    throw 'EndlessEnemyScalingControlledSecondWave requires the controlled Ring 2 opening and a single subsequent EndTurn.'
}
if ($EndlessEnemyScalingRing2LateBoss -and
    (!$EndlessEnemyScalingControlledNextRing -or $EndlessEnemyScalingControlledDistance -ne 1 -or
        $EndlessEnemyScalingWholeBattle -or $EndlessEnemyScalingControlledSecondWave)) {
    throw 'EndlessEnemyScalingRing2LateBoss requires only the controlled Ring 2 opening.'
}
if ($EndlessEnemyScalingRing2PaidBoss -and !$EndlessEnemyScalingRing2LateBoss) {
    throw 'EndlessEnemyScalingRing2PaidBoss requires the original controlled late-boss witness.'
}
if ($EndlessEnemyScalingControlledNextRing -and
    (!$OriginalEndlessEnemyScalingWitness -or $EndlessEnemyScalingAllWaves -or !$InputProfile -or $BattleDistance -ne 0)) {
    throw 'EndlessEnemyScalingControlledNextRing requires OriginalEndlessEnemyScalingWitness and the original post-victory InputProfile at BattleDistance 0.'
}
if ($EndlessEnemyScalingControlledLoop2 -and (!$OriginalEndlessEnemyScalingWitness -or !$InputProfile -or $BattleDistance -ne 0 -or
    $EndlessEnemyScalingAllWaves -or $EndlessEnemyScalingWholeBattle -or $EndlessEnemyScalingControlledNextRing)) {
    throw 'EndlessEnemyScalingControlledLoop2 requires the original post-victory InputProfile and the single-wave Endless witness at BattleDistance 0.'
}
if ($EndlessLoop2AdvisorFirstEndTurn) { $EndlessLoop2AdvisorHandoff = $true }
if ($EndlessLoop2AdvisorHandoff) { $EndlessLoop2AdvisorObservation = $true }
if ($EndlessLoop2AdvisorObservation) {
    if (!$EndlessEnemyScalingControlledLoop2 -or $EndlessEnemyScalingLoop2CorruptionPlan) {
        throw 'EndlessLoop2AdvisorObservation requires the controlled Loop 2 opening without a paid replay.'
    }
    $PlayerAdvisor = $true
}
if ($EndlessEnemyScalingLoop2CorruptionPlan) {
    if (!$EndlessEnemyScalingControlledLoop2) {
        throw 'EndlessEnemyScalingLoop2CorruptionPlan requires EndlessEnemyScalingControlledLoop2.'
    }
    $EndlessEnemyScalingLoop2CorruptionPlan = (Resolve-Path -LiteralPath $EndlessEnemyScalingLoop2CorruptionPlan -ErrorAction Stop).ProviderPath
    $loop2PlanHash = (Get-FileHash -LiteralPath $EndlessEnemyScalingLoop2CorruptionPlan -Algorithm SHA256 -ErrorAction Stop).Hash
    if ($loop2PlanHash -notin @(
        '163D132985A1934E1CC0FA6E7759F9FF9AFFDE358235A25F00C117D12BEC55C0',
        '1A1913655B8714B3480B7955B172C51EAFDD08726D59AC86A6DA4F0718E4119E')) {
        throw 'Use the original Loop 2 frozen plan or the checked-in 2.3.1 Horde death receipt.'
    }
}
if ($EndlessEnemyScalingLoop2CorruptionTerminal -and !$EndlessEnemyScalingLoop2CorruptionPlan) {
    throw 'EndlessEnemyScalingLoop2CorruptionTerminal requires EndlessEnemyScalingLoop2CorruptionPlan.'
}
if ($EndlessEnemyScalingAllWaves -and (!$OriginalEndlessEnemyScalingWitness -or !$InputProfile -or $BattleDistance -ne 0)) {
    throw 'The Endless waves witness requires OriginalEndlessEnemyScalingWitness and the original post-victory InputProfile at BattleDistance 0.'
}
if ($OriginalEndlessEnemyScalingWitness) {
    $witnessArguments = @('OriginalEndlessEnemyScalingWitness', 'EndlessEnemyScalingAllWaves', 'EndlessEnemyScalingWholeBattle',
        'EndlessEnemyScalingControlledNextRing', 'EndlessEnemyScalingControlledLoop2', 'EndlessEnemyScalingControlledDistance',
        'EndlessEnemyScalingControlledSecondWave', 'EndlessEnemyScalingRing2LateBoss', 'EndlessEnemyScalingRing2PaidBoss',
        'EndlessEnemyScalingLoop2CorruptionPlan', 'EndlessEnemyScalingLoop2CorruptionTerminal',
        'EndlessLoop2AdvisorObservation', 'EndlessLoop2AdvisorHandoff', 'EndlessLoop2AdvisorFirstEndTurn',
        'InputProfile', 'BattleDistance', 'Seed',
        'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'BinaryCapture', 'NativeBuildRoot', 'SkipBuild',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if ($EndlessEnemyScalingControlledNextRing -and $EndlessEnemyScalingControlledDistance -eq 2 -and $OuterBossBirth -and $OuterBossTurns) {
        $witnessArguments += @('OuterBossBirth', 'OuterBossTurns')
    }
    if (-not $BinaryCapture -or (!$InputProfile -and $BattleDistance -ne 0) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Original Endless scaling requires a first-loop opening or an original Endless BattleIntro checkpoint.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
    if ($EndlessEnemyScalingRing2LateBoss) {
        $SettleCardAnimations = $true
        $SettleDeathDissolves = $true
    }
}
if ($OriginalRandomSpellTargetsWitness -or $OriginalRandomSpellTargetsBattle -or $OriginalRandomJustCauseWitness) {
    $witnessArguments = @('OriginalRandomSpellTargetsWitness', 'OriginalRandomSpellTargetsBattle', 'OriginalRandomJustCauseWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($OriginalRandomSpellTargetsWitness, $OriginalRandomSpellTargetsBattle, $OriginalRandomJustCauseWitness |
        Where-Object { $_ }).Count -ne 1 -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select one original random spell targets test with binary capture.'
    }
    if ($OriginalRandomSpellTargetsBattle) { $PrimaryClan = 'Banished'; $SecondaryClan = 'Hellhorned' }
    if ($OriginalRandomJustCauseWitness) { $SecondaryClan = 'Hellhorned' }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($PersistentMonsterHpAboveMaxAndDeath -and -not $OriginalPersistentMonsterHpWitness) {
    throw 'PersistentMonsterHpAboveMaxAndDeath requires OriginalPersistentMonsterHpWitness.'
}
if ($OriginalSaviorChampionRank) {
    $witnessArguments = @('OriginalSaviorChampionRank', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select one original Savior champion rank with binary capture.'
    }
    $PrimaryClan = 'Banished'
    $SecondaryClan = 'Hellhorned'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalLazarusDevourRank) {
    $witnessArguments = @('OriginalLazarusDevourRank', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select one original Lazarus Devour rank with binary capture.'
    }
    $PrimaryClan = 'LazarusLeague'
    $SecondaryClan = 'Hellhorned'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalGluttonOnFeedWitness) {
    $witnessArguments = @('OriginalGluttonOnFeedWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select only the original Glutton OnFeed witness with binary capture.'
    }
    $PrimaryClan = 'Umbra'
    $SecondaryClan = 'Hellhorned'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalBlightedTotemWitness) {
    $witnessArguments = @('OriginalBlightedTotemWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select only the original Blighted Totem witness with binary capture.'
    }
    $PrimaryClan = 'Stygian'
    $SecondaryClan = 'Hellhorned'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalStardustHealDrawWitness) {
    $witnessArguments = @('OriginalStardustHealDrawWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select only the original Stardust heal-draw witness with binary capture.'
    }
    $PrimaryClan = 'LunaCoven'
    $SecondaryClan = 'Awoken'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalLittleFadeCostWitness -or $OriginalLittleFadeBuffFriendlyWitness -or $OriginalLittleFadePermanentSpikesWitness) {
    $witnessArgument = if ($OriginalLittleFadeBuffFriendlyWitness) { 'OriginalLittleFadeBuffFriendlyWitness' }
        elseif ($OriginalLittleFadePermanentSpikesWitness) { 'OriginalLittleFadePermanentSpikesWitness' }
        else { 'OriginalLittleFadeCostWitness' }
    $witnessArguments = @($witnessArgument, 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select one original Little Fade witness with binary capture.'
    }
    $PrimaryClan = 'Remnant'
    $SecondaryClan = 'Hellhorned'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalPersistentMonsterHpWitness -or $OriginalPersistentMonsterHpBattle) {
    $witnessArguments = @('OriginalPersistentMonsterHpWitness', 'OriginalPersistentMonsterHpBattle', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'PersistentMonsterHpAboveMaxAndDeath', 'PersistentMonsterHpCampaignContinuation', 'BinaryCapture', 'NativeBuildRoot', 'SkipBuild',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or ($OriginalPersistentMonsterHpWitness -and $OriginalPersistentMonsterHpBattle) -or
        ($PersistentMonsterHpCampaignContinuation -and -not $OriginalPersistentMonsterHpBattle) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select one stock persistent monster health test with binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($PersistentMonsterHpCampaignContinuation -and -not $OriginalPersistentMonsterHpBattle) {
    throw 'PersistentMonsterHpCampaignContinuation requires OriginalPersistentMonsterHpBattle.'
}
if ($OriginalPersistentMonsterHpReload) {
    $allowed = @('OriginalPersistentMonsterHpReload', 'InputProfile', 'BattleDistance', 'GameSpeed', 'NativeWorker',
        'TimeoutSeconds', 'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not ($InputProfile -and $BinaryCapture) -or $BattleDistance -ne 1 -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count -gt 0) {
        throw 'OriginalPersistentMonsterHpReload requires only a Ring 2 InputProfile and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($PSBoundParameters.ContainsKey('SkullCollectorsTier') -and -not $OriginalSkullCollectorsWitness) {
    throw 'SkullCollectorsTier requires OriginalSkullCollectorsWitness.'
}
if ($SkullCollectorsFullBattle -and -not $OriginalSkullCollectorsWitness) {
    throw 'SkullCollectorsFullBattle requires the original collector witness.'
}
if ($OriginalMoreTreasureUnitsBattle -or $OriginalSkullCollectorsWitness) {
    $treasureArguments = @('OriginalMoreTreasureUnitsBattle', 'OriginalSkullCollectorsWitness', 'InputProfile', 'BattleDistance',
        'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'BinaryCapture', 'NativeBuildRoot', 'SkipBuild',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if ($OriginalSkullCollectorsWitness) { $treasureArguments += @('SkullCollectorsTier', 'SkullCollectorsFullBattle') }
    $treasureDistance = if ($OriginalSkullCollectorsWitness) { @(1, 3, 6)[$SkullCollectorsTier - 1] } else { 1 }
    if (-not ($BinaryCapture -and $InputProfile) -or $BattleDistance -ne $treasureDistance -or
        ($OriginalMoreTreasureUnitsBattle -and $OriginalSkullCollectorsWitness) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $treasureArguments }).Count) {
        throw "Select one original treasure test with a Ring $($treasureDistance + 1) checkpoint and binary capture."
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
    if ($SkullCollectorsFullBattle -and $SkullCollectorsTier -eq 3) {
        $SettleCardAnimations = $true
        $SettleDeathDissolves = $true
    }
}
if ($SecondFloorEnemyOpeningFullBattle -and -not $OriginalSecondFloorEnemyOpening) {
    throw 'SecondFloorEnemyOpeningFullBattle requires OriginalSecondFloorEnemyOpening.'
}
if ($OriginalSecondFloorEnemyOpening) {
    $openingArguments = @('OriginalSecondFloorEnemyOpening', 'SecondFloorEnemyOpeningFullBattle', 'InputProfile', 'BattleDistance',
        'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'BinaryCapture', 'NativeBuildRoot', 'SkipBuild',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not ($BinaryCapture -and $InputProfile) -or $BattleDistance -ne 1 -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $openingArguments }).Count) {
        throw 'Original second-floor enemy opening requires a stock Ring 2 checkpoint and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($FrontReanimationFullBattle -and -not $OriginalFrontReanimationWitness) {
    throw 'FrontReanimationFullBattle requires an original first-spawn reanimation tier.'
}
if ($OriginalHealOnAscendWitness -or $OriginalFrontReanimationWitness) {
    $healArguments = @('OriginalHealOnAscendWitness', 'OriginalFrontReanimationWitness', 'FrontReanimationFullBattle', 'InputProfile', 'BattleDistance',
        'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'BinaryCapture', 'NativeBuildRoot', 'SkipBuild',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not ($BinaryCapture -and $InputProfile) -or $BattleDistance -ne 1 -or
        ($OriginalHealOnAscendWitness -and $OriginalFrontReanimationWitness) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $healArguments }).Count) {
        throw 'Select one original Sin witness with a stock Ring 2 checkpoint and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalDisabledRoomPreviewBattle) {
    $witnessArguments = @('OriginalDisabledRoomPreviewBattle', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count) {
        throw 'Original NoCombatPreviews requires a stock opening battle and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalPlacementMutatorsWitness) {
    $witnessArguments = @('OriginalPlacementMutatorsWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'PlacementSummonBlockOnly', 'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count) {
        throw 'Original deployment floor and unit size mutators require a stock opening battle and binary capture.'
    }
    $Policy = 'units-spells-and-junk'
    if ($PlacementSummonBlockOnly) {
        $BranchCardMasks = $true
        $PhysicalSpawnPoints = $true
    }
}
if ($OriginalBigMonstersCreationWitness) {
    $witnessArguments = @('OriginalBigMonstersCreationWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count) {
        throw 'Original BigMonsters card generation requires a stock opening battle and binary capture.'
    }
    $Policy = 'units-spells-and-junk'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
}
if ($OriginalSpellDamageMoveWitness) {
    $witnessArguments = @('OriginalSpellDamageMoveWitness', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count) {
        throw 'Original spell-damage movement requires a stock opening battle and binary capture.'
    }
    $Policy = 'units-spells-and-junk'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
}
if ($PlacementSummonBlockOnly -and -not $OriginalPlacementMutatorsWitness) {
    throw 'PlacementSummonBlockOnly requires OriginalPlacementMutatorsWitness.'
}
$originalMutatorArguments = @('OriginalLoseMoneyOnHitWitness', 'OriginalLoseMoneyOnHitBattle', 'OriginalAllSubtypesWitness', 'OriginalAllSubtypesBattle', 'OriginalSurgicalStrikeSubtypesWitness', 'OriginalDoubleStatusEffectsWitness',
    'OriginalDoubleStatusEffectsBattle', 'OriginalLonelyRoomsBattle', 'OriginalShuffleUnitsWitness',
    'OriginalShuffleUnitsBattle', 'OriginalDoubleFriendlyHealthWitness', 'OriginalDoubleFriendlyHealthBattle',
    'OriginalBothSidesUnitsWitness', 'OriginalBothSidesUnitsBattle')
if ($ShuffleUnitsThreeHosts -and -not $OriginalShuffleUnitsWitness) {
    throw 'ShuffleUnitsThreeHosts requires OriginalShuffleUnitsWitness.'
}
if ($BothSidesUnitsCardless -and -not $OriginalBothSidesUnitsWitness) {
    throw 'BothSidesUnitsCardless requires OriginalBothSidesUnitsWitness.'
}
$selectedOriginalMutatorTests = @($OriginalLoseMoneyOnHitWitness, $OriginalLoseMoneyOnHitBattle, $OriginalAllSubtypesWitness, $OriginalAllSubtypesBattle, $OriginalSurgicalStrikeSubtypesWitness, $OriginalDoubleStatusEffectsWitness,
    $OriginalDoubleStatusEffectsBattle, $OriginalLonelyRoomsBattle, $OriginalShuffleUnitsWitness,
    $OriginalShuffleUnitsBattle, $OriginalDoubleFriendlyHealthWitness, $OriginalDoubleFriendlyHealthBattle,
    $OriginalBothSidesUnitsWitness, $OriginalBothSidesUnitsBattle).Where({ $_ })
if ($selectedOriginalMutatorTests.Count -gt 0) {
    $witnessArguments = $originalMutatorArguments + @('GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if ($OriginalShuffleUnitsWitness) { $witnessArguments += 'ShuffleUnitsThreeHosts' }
    if ($OriginalBothSidesUnitsWitness) { $witnessArguments += 'BothSidesUnitsCardless' }
    if ($OriginalAllSubtypesBattle) { $witnessArguments += @('OriginalIsolatedSpellIds', 'OriginalKillCopy', 'DamageByUnitsKilled') }
    if (-not $BinaryCapture -or $selectedOriginalMutatorTests.Count -ne 1 -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select one original mutator test with isolated binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
    if ($ShuffleUnitsThreeHosts) {
        $PrimaryClan = 'LunaCoven'
        $SecondaryClan = 'Remnant'
    }
}
if ($OriginalPreventMonsterDamageWitness -or $OriginalPreventMonsterDamageBattle) {
    $witnessArguments = @('OriginalPreventMonsterDamageWitness', 'OriginalPreventMonsterDamageBattle', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or ($OriginalPreventMonsterDamageWitness -and $OriginalPreventMonsterDamageBattle) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count -gt 0) {
        throw 'Select one stock monster damage prevention test with binary capture.'
    }
    if ($OriginalPreventMonsterDamageBattle) {
        $BranchCardMasks = $true
        $PhysicalSpawnPoints = $true
    }
    $Policy = 'units-spells-and-junk'
}
if ($EffectOwnerType) {
    $effectOwnerArguments = @('EffectOwnerType', 'Policy', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'InputProfile', 'BattleDistance',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction',
        'InformationAction', 'ProgressAction', 'ErrorVariable', 'WarningVariable', 'InformationVariable',
        'OutVariable', 'OutBuffer', 'PipelineVariable')
    if ($Policy -ne 'no-cards' -or -not $BinaryCapture -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $effectOwnerArguments }).Count -gt 0) {
        throw 'EffectOwnerType uses the no-cards definition profile and binary capture.'
    }
    $effectOwnerTypes = $EffectOwnerType -split ','
    if (@($effectOwnerTypes | Sort-Object -CaseSensitive -Unique).Count -ne $effectOwnerTypes.Count) {
        throw 'EffectOwnerType requires distinct class names.'
    }
}
if ($OriginalRandomizedWavesBattle) {
    $waveArguments = @('OriginalRandomizedWavesBattle', 'Seed', 'InputProfile', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or ($InputProfile -and $PSBoundParameters.ContainsKey('Seed')) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $waveArguments }).Count) {
        throw 'OriginalRandomizedWavesBattle requires binary capture and either a fresh run or a native opening checkpoint.'
    }
    if (!$InputProfile) { $PrimaryClan = 'Hellhorned'; $SecondaryClan = 'Awoken' }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($ProfileCapture -and -not $PlayerAdvisor) { throw 'ProfileCapture requires the separately loaded PlayerAdvisor.' }
if ($AdvisorFloorBrowse -and (-not $PlayerAdvisor -or -not $RollingAdvice)) {
    throw 'AdvisorFloorBrowse requires the real PlayerAdvisor and RollingAdvice driver.'
}
if ($AdvisorPresentation -and (-not $PlayerAdvisor -or -not $RollingAdvice)) {
    throw 'AdvisorPresentation requires the real PlayerAdvisor and RollingAdvice driver.'
}
if ($AdvisorDeckChoiceDisplay -and (-not $PlayerAdvisor -or -not $RollingAdvice -or -not $BinaryCapture)) {
    throw 'AdvisorDeckChoiceDisplay requires PlayerAdvisor, RollingAdvice and binary capture.'
}
if ($AdvisorOffRoute -or $AdvisorRapidContinuation) {
    $allowed = @('AdvisorOffRoute', 'AdvisorRapidContinuation', 'PlayerAdvisor', 'RollingAdvice', 'AdvisorPresentation', 'BinaryCapture',
        'Seed', 'PlannerWholeBattle', 'PlannerSearchWorkers', 'PlannerTimeLimitMs', 'GameSpeed',
        'NativeWorker', 'NativeBuildRoot', 'SkipBuild', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (-not ($PlayerAdvisor -and $RollingAdvice -and $BinaryCapture) -or ($AdvisorOffRoute -and $AdvisorRapidContinuation) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'AdvisorOffRoute and AdvisorRapidContinuation each need a fresh binary PlayerAdvisor rolling test without scenario controls.'
    }
}
if ($AdvisorRestart -or $AdvisorUndo -or $AdvisorEndTurnConfirmation -or $AdvisorRejectedDeployment) {
    $allowed = @('AdvisorRestart', 'AdvisorUndo', 'AdvisorEndTurnConfirmation', 'AdvisorRejectedDeployment', 'PlayerAdvisor', 'RollingAdvice', 'BinaryCapture', 'InputProfile',
        'PlannerWholeBattle', 'PlannerSearchWorkers', 'PlannerTimeLimitMs', 'GameSpeed',
        'NativeWorker', 'NativeBuildRoot', 'SkipBuild', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (@($AdvisorRestart, $AdvisorUndo, $AdvisorEndTurnConfirmation, $AdvisorRejectedDeployment | Where-Object { $_ }).Count -ne 1 -or
        -not ($PlayerAdvisor -and $RollingAdvice -and $BinaryCapture -and $InputProfile) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'Select one of AdvisorRestart, AdvisorUndo, AdvisorEndTurnConfirmation or AdvisorRejectedDeployment with a stock Ring 1 InputProfile and binary PlayerAdvisor rolling mode.'
    }
    $Policy = 'units-spells-and-junk'
}
if ($AdvisorMixPrompt) {
    $allowed = @('AdvisorMixPrompt', 'PlayerAdvisor', 'RollingAdvice', 'BinaryCapture', 'PrimaryClan', 'SecondaryClan',
        'Seed', 'PlannerWholeBattle', 'PlannerSearchWorkers', 'PlannerTimeLimitMs', 'GameSpeed', 'NativeWorker',
        'NativeBuildRoot', 'SkipBuild', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (-not ($PlayerAdvisor -and $RollingAdvice -and $BinaryCapture) -or
        'LazarusLeague' -notin @($PrimaryClan, $SecondaryClan) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'AdvisorMixPrompt requires fresh stock Lazarus League cards and binary PlayerAdvisor rolling mode.'
    }
}
if ($AdvisorUnitMixPrompt) {
    $allowed = @('AdvisorUnitMixPrompt', 'PlayerAdvisor', 'RollingAdvice', 'BinaryCapture',
        'PlannerWholeBattle', 'PlannerSearchWorkers', 'PlannerTimeLimitMs', 'GameSpeed', 'NativeWorker',
        'NativeBuildRoot', 'SkipBuild', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (-not ($PlayerAdvisor -and $RollingAdvice -and $BinaryCapture) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'AdvisorUnitMixPrompt requires fresh binary PlayerAdvisor rolling mode with the original Spikedriver Factory.'
    }
    $PrimaryClan = 'Banished'
    $SecondaryClan = 'Pyreborne'
    $Seed = 424242
    $Policy = 'units-spells-and-junk'
}
if ($AdvisorSummonPrompt) {
    $allowed = @('AdvisorSummonPrompt', 'PlayerAdvisor', 'RollingAdvice', 'BinaryCapture', 'InputProfile', 'BattleDistance',
        'PlannerWholeBattle', 'PlannerSearchWorkers', 'PlannerTimeLimitMs', 'GameSpeed', 'NativeWorker',
        'NativeBuildRoot', 'SkipBuild', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (-not ($PlayerAdvisor -and $RollingAdvice -and $BinaryCapture -and $InputProfile) -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'AdvisorSummonPrompt requires a licensed original GrimFlight BattleIntro checkpoint and binary PlayerAdvisor rolling mode.'
    }
    $summonCheckpoint = & (Join-Path $PSScriptRoot 'Check-Game231SummonChoiceBattle.ps1') -AdvisorCheckpoint $InputProfile | ConvertFrom-Json
    if ($PSBoundParameters.ContainsKey('BattleDistance') -and $BattleDistance -ne $summonCheckpoint.BattleDistance) {
        throw 'AdvisorSummonPrompt BattleDistance differs from the original GrimFlight checkpoint.'
    }
    $BattleDistance = $summonCheckpoint.BattleDistance
    $InputProfile = $summonCheckpoint.InputProfile
    $Policy = 'units-spells-and-junk'
}
if ($RoomMoonSpellThresholdRelic) {
    if ($RoomMoonSpellCostRelic -or $RoomMoonSpellAttackRelic -or $RoomMoonSpellHealingRelic -or
        $RoomMoonSpellPhaseHealRelic -or $RoomMoonSpellPhaseEnergyRelic -or $RoomMoonSpellHandPowerRelic -or $RoomMoonSpellStatusRelic) {
        throw 'Use separate isolated relic controls.'
    }
    $RoomMoonSpellAdvance = $true
}
if ($RoomMoonSpellHealingRelic) { $RoomMoonSpellAdvance = $true }
if ($RoomMoonSpellStatusRelic) {
    if ($RoomMoonSpellHandPowerRelic -or $RoomMoonSpellPhaseEnergyRelic -or $RoomMoonSpellPhaseHealRelic -or $RoomMoonSpellHealingRelic -or $RoomMoonSpellAttackRelic -or $RoomMoonSpellCostRelic) { throw 'Use separate isolated relic controls.' }
    $RoomMoonSpellAdvance = $true
}
if ($RoomMoonSpellHandPowerRelic) {
    if ($RoomMoonSpellPhaseEnergyRelic -or $RoomMoonSpellPhaseHealRelic -or $RoomMoonSpellHealingRelic -or $RoomMoonSpellAttackRelic -or $RoomMoonSpellCostRelic) { throw 'Use separate isolated relic controls.' }
    $RoomMoonSpellAdvance = $true
}
if ($RoomMoonSpellPhaseEnergyRelic) {
    if ($RoomMoonSpellPhaseHealRelic -or $RoomMoonSpellHealingRelic -or $RoomMoonSpellAttackRelic -or $RoomMoonSpellCostRelic) { throw 'Use separate isolated relic controls.' }
    $RoomMoonSpellAdvance = $true
}
if ($RoomMoonSpellPhaseHealRelic) {
    if ($RoomMoonSpellHealingRelic -or $RoomMoonSpellAttackRelic -or $RoomMoonSpellCostRelic) { throw 'Use separate isolated relic controls.' }
    $RoomMoonSpellAdvance = $true
}
if ($RoomMoonSpellHealingRelic -and ($RoomMoonSpellAttackRelic -or $RoomMoonSpellCostRelic)) { throw 'Use separate isolated relic controls.' }
if ($RoomMoonSpellAttackRelic) { $RoomMoonSpellAdvance = $true }
if ($RoomMoonSpellAttackRelic -and $RoomMoonSpellCostRelic) { throw 'Use separate isolated relic controls.' }
if ($RoomMoonSpellCostRelic) { $RoomMoonSpellAdvance = $true }
if ($RoomMoonSpellAdvance) { $RoomMoonSpellUpgrades = $true }
if ($RoomMoonSpellUpgrades) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveRefresh) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveMovement) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveInfernoMovement) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveInfernoExit) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveMushyMovement) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveHellfurnaceMovement) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveRoomBatch) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveTriggerRooms) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveMushyTurn) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveOriginalTurnRoom) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveOriginalDeathRoom) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveInfernoTurn) { $RoomMoonCallbacks = $true }
if ($RoomMoonInactiveMushyTwoTurns) { $RoomMoonCallbacks = $true }
if ($RoomMoonEnemyMovement) { $RoomMoonMovement = $true }
if ($RoomMoonMovement) { $RoomMoonCallbacksShade = $true }
if ($RoomMoonCallbacksShade) { $RoomMoonCallbacks = $true }
if ($RoomMoonCallbacks) {
    $allowed = @('RoomMoonCallbacks', 'RoomMoonInactiveRefresh', 'RoomMoonInactiveMovement', 'RoomMoonInactiveInfernoMovement', 'RoomMoonInactiveInfernoExit', 'RoomMoonInactiveMushyMovement', 'RoomMoonInactiveHellfurnaceMovement', 'RoomMoonInactiveRoomBatch', 'RoomMoonInactiveTriggerRooms', 'RoomMoonInactiveMushyTurn', 'RoomMoonInactiveOriginalTurnRoom', 'RoomMoonInactiveInfernoTurn', 'RoomMoonInactiveMushyTwoTurns', 'RoomMoonCallbacksShade', 'RoomMoonMovement', 'RoomMoonEnemyMovement', 'RoomMoonSpellUpgrades', 'RoomMoonSpellAdvance', 'RoomMoonSpellCostRelic', 'RoomMoonSpellAttackRelic', 'RoomMoonSpellHealingRelic', 'RoomMoonSpellPhaseHealRelic', 'NativeWorker', 'GameSpeed', 'SkipBuild', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    $allowed += 'RoomMoonSpellPhaseEnergyRelic'
    $allowed += 'RoomMoonSpellHandPowerRelic'
    $allowed += 'RoomMoonSpellStatusRelic'
    $allowed += 'RoomMoonSpellThresholdRelic'
    $allowed += 'RoomMoonInactiveOriginalDeathRoom'
    $allowed += 'StartingCovenantLevel'
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) { throw 'RoomMoonCallbacks is an isolated component calibration.' }
    if ($StartingCovenantLevel -gt 0 -and (-not $RoomMoonSpellAdvance -or $StartingCovenantLevel -gt 3 -or
        $RoomMoonSpellCostRelic -or $RoomMoonSpellAttackRelic -or $RoomMoonSpellHealingRelic -or
        $RoomMoonSpellPhaseHealRelic -or $RoomMoonSpellPhaseEnergyRelic -or $RoomMoonSpellHandPowerRelic -or $RoomMoonSpellStatusRelic -or $RoomMoonSpellThresholdRelic)) {
        throw 'Moon Covenant controls require separate original spell/Lunacy components at native ranks 1 through 3.'
    }
    if ($RoomMoonSpellUpgrades -and ($RoomMoonCallbacksShade -or $RoomMoonMovement -or $RoomMoonEnemyMovement)) { throw 'Spell upgrade controls are a separate isolated component.' }
    if ($RoomMoonInactiveRefresh -and ($RoomMoonCallbacksShade -or $RoomMoonSpellUpgrades -or $StartingCovenantLevel -gt 0)) { throw 'Inactive moon refresh is a separate isolated component.' }
    if (($RoomMoonInactiveMovement -or $RoomMoonInactiveInfernoMovement -or $RoomMoonInactiveInfernoExit -or $RoomMoonInactiveMushyMovement -or $RoomMoonInactiveHellfurnaceMovement -or $RoomMoonInactiveRoomBatch -or $RoomMoonInactiveTriggerRooms -or $RoomMoonInactiveMushyTurn -or $RoomMoonInactiveOriginalTurnRoom -or $RoomMoonInactiveOriginalDeathRoom -or $RoomMoonInactiveInfernoTurn -or $RoomMoonInactiveMushyTwoTurns) -and ($RoomMoonInactiveRefresh -or $RoomMoonCallbacksShade -or $RoomMoonSpellUpgrades -or $StartingCovenantLevel -gt 0 -or @($RoomMoonInactiveMovement, $RoomMoonInactiveInfernoMovement, $RoomMoonInactiveInfernoExit, $RoomMoonInactiveMushyMovement, $RoomMoonInactiveHellfurnaceMovement, $RoomMoonInactiveRoomBatch, $RoomMoonInactiveTriggerRooms, $RoomMoonInactiveMushyTurn, $RoomMoonInactiveOriginalTurnRoom, $RoomMoonInactiveOriginalDeathRoom, $RoomMoonInactiveInfernoTurn, $RoomMoonInactiveMushyTwoTurns).Where({ $_ }).Count -ne 1)) { throw 'Inactive moon movement requires one separate isolated component.' }
    $Policy = 'no-cards'; $PhysicalSpawnPoints = $true; $BranchCardMasks = $true
}
if ($ConduitEnemyMovement) { $ConduitMovement = $true }
if ($ConduitMovement) {
    $allowed = @('ConduitMovement', 'ConduitEnemyMovement', 'NativeWorker', 'GameSpeed', 'SkipBuild', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) { throw 'ConduitMovement is an isolated component calibration; do not combine battle scenarios.' }
    $Policy = 'no-cards'; $PhysicalSpawnPoints = $true; $BranchCardMasks = $true
}
if ($CapturePlayerDeploymentOnly) {
    $allowed = @('CapturePlayerDeploymentOnly', 'PlayerAdvisor', 'RollingAdvice', 'InputProfile', 'BattleDistance',
        'BinaryCapture', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild', 'GameSpeed', 'TimeoutSeconds',
        'SettleCardAnimations', 'SettleDeathDissolves', 'Verbose', 'Debug', 'ErrorAction')
    if (!$InputProfile -or !$BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'CapturePlayerDeploymentOnly requires a native InputProfile and binary capture without scenario controls.'
    }
    $PlayerAdvisor = $true
    $RollingAdvice = $true
}
if ($PlayerAdvisor) {
    if ($Advisor -or $DotNetPlanner) {
        throw 'PlayerAdvisor uses the real in-process player overlay without a development advisor.'
    }
    $Planner = !$RollingAdvice -and !$EndlessLoop2AdvisorObservation -and !$AdvisorDevoteObservation
    # Observe the same native mechanisms in the independent development trace.
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
}
if ($AdvisorDevoteObservation) {
    $allowed = @('AdvisorDevoteObservation', 'DevoteBattle', 'PlayerAdvisor', 'BinaryCapture',
        'NativeWorker', 'GameSpeed', 'TimeoutSeconds', 'NativeBuildRoot', 'SkipBuild',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not ($DevoteBattle -and $PlayerAdvisor -and $BinaryCapture) -or $RollingAdvice -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'AdvisorDevoteObservation requires an isolated binary DevoteBattle with the production PlayerAdvisor.'
    }
}
if ($OuterBossRelentless -and -not $OuterBossPhases) { throw '-OuterBossRelentless requires -OuterBossPhases.' }
if ($OuterBossRelentlessHealth -and -not $OuterBossRelentless) { throw '-OuterBossRelentlessHealth requires -OuterBossRelentless.' }
if ($OuterBossRelentlessPyreHealth -and -not $OuterBossRelentless) { throw '-OuterBossRelentlessPyreHealth requires -OuterBossRelentless.' }
if ($ChosenIncantSpell -and ($StartingCovenantLevel -ne 10 -or $BattleDistance -ne 7 -or
    $OriginalOuterBossVariant -ne 'AllyBuffer' -or -not $OuterBossBirth -or $Policy -ne 'units-spells-and-junk' -or
    $PlayerAdvisor -or $RollingAdvice -or $Planner -or $RollingInput -or $InputProfile)) {
    throw 'Chosen Incant control requires the original native rank-ten AllyBuffer battle and fixed native spell policy.'
}
if ($OriginalEarlyOuterBossTrialBattle) {
    $PhysicalSpawnPoints = $true
    $OuterBossBirth = $true
    $OuterBossTurns = $true
}
if ($OuterBossTurns -and -not $PhysicalSpawnPoints) { throw '-OuterBossTurns requires -PhysicalSpawnPoints.' }
if ($AngelDuoVariant -and (-not $InputProfile -or $BattleDistance -ne 5 -or -not $OuterBossBirth -or
    -not $OuterBossTurns -or $OriginalOuterBossVariant -or $OriginalTrueFinalBoss)) {
    throw 'AngelDuoVariant requires a Ring6 checkpoint and explicit outer-boss birth/turn capture.'
}
if ($AngelDuoVariant) { $SettleCardAnimations = $true; $SettleDeathDissolves = $true }
if ($OriginalEarlyOuterBossVariant) {
    $expectedDistance = if ($OriginalEarlyOuterBossVariant.StartsWith('Cael')) { 5 } else { 2 }
    if (-not $InputProfile -or $BattleDistance -ne $expectedDistance -or -not $OuterBossBirth -or
        -not $OuterBossTurns -or $AngelDuoVariant -or $OriginalOuterBossVariant -or $OriginalTrueFinalBoss) {
        throw 'Original early-boss selection requires its native Ring3/Ring6 checkpoint and separate birth/turn capture.'
    }
    $SettleCardAnimations = $true; $SettleDeathDissolves = $true
}
if ($AngelDuoIncant -and (-not $InputProfile -or $BattleDistance -ne 5 -or -not $OuterBossBirth -or
    -not $OuterBossTurns -or $Policy -ne 'units-spells-and-junk' -or $PlayerAdvisor -or $RollingAdvice -or $Planner -or $RollingInput)) {
    throw 'Angel Duo Incant control requires an original Ring6 checkpoint and fixed native spell policy.'
}
if ($AngelDuoHarvestDeath -and ($AngelDuoVariant -ne 'RevengeHarvest' -or $Policy -ne 'no-cards' -or
    $PlayerAdvisor -or $RollingAdvice -or $Planner -or $RollingInput)) {
    throw 'Controlled native Harvest death requires the original RevengeHarvest variant and a separate no-card calibration.'
}
if ($AngelDuoForceRelentless -and (-not $InputProfile -or $BattleDistance -ne 5 -or -not $OuterBossBirth -or
    -not $OuterBossTurns -or $Policy -ne 'no-cards' -or $PlayerAdvisor -or $RollingAdvice -or $Planner -or $RollingInput)) {
    throw 'Angel Duo forced Relentless calibration requires an original Ring6 checkpoint and no-card restore control.'
}
if ($AngelDuoDeath -and (-not $InputProfile -or $BattleDistance -ne 5 -or -not $OuterBossBirth -or
    -not $OuterBossTurns -or $Policy -ne 'no-cards' -or $PlayerAdvisor -or $RollingAdvice -or $Planner -or $RollingInput -or $AngelDuoForceRelentless)) {
    throw 'Angel Duo death control requires an original Ring6 checkpoint, no-card policy and separate death target.'
}
if ($AngelDuoRelentless -and (-not $InputProfile -or $BattleDistance -ne 5 -or -not $OuterBossBirth -or
    -not $OuterBossTurns -or $Policy -ne 'no-cards' -or $PlayerAdvisor -or $RollingAdvice -or $Planner -or $RollingInput -or $AngelDuoForceRelentless -or $AngelDuoDeath)) {
    throw 'Angel Duo paired Relentless requires an original Ring6 checkpoint, both original live bosses and no-card policy.'
}
if ($OriginalOuterBossVariant -and ($InputProfile -or $BattleDistance -ne 7 -or -not $OuterBossTurns)) {
    throw 'OriginalOuterBossVariant requires a fresh isolated Ring8 route with OuterBossTurns.'
}
$earlyTrialVariant = switch ($OriginalEarlyOuterBossVariant) {
    'FleshweaverCorruption' { @{ Scenario='Level3ImmortalMass_Corruption'; Owner='Enemy_Boss_Level3_ImmortalMass_Corruption_TitanTrial'; OwnerId='52dc060c-bd51-4b7b-865a-6d70f9806e53'; Source='Boss_Level3_MiniFleshweaver_Corruption' } }
    'FleshweaverMass' { @{ Scenario='Level3ImmortalMass_MoreMass'; Owner='Enemy_Boss_Level3_ImmortalMass_MoreMass_TitanTrial'; OwnerId='28c0e907-d882-4052-93f4-0a07d88496af'; Source='Boss_Level3_MiniFleshweaver_MoreMass' } }
    'FleshweaverSpikes' { @{ Scenario='Level3ImmortalMass_Spikes'; Owner='Enemy_Boss_Level3_ImmortalMass_Spike_TitanTrial'; OwnerId='c4abfdc2-a89c-43cf-9e35-59f6ea3b39f7'; Source='Boss_Level3_MiniFleshweaver_Spike' } }
    'CaelDamageShield' { @{ Scenario='Level6BattleEaterDamageShield'; Owner='Enemy_SpawnHeroEaterFeedDamageShield_TitanTrial'; OwnerId='12f05d0b-df25-4cad-b7f3-9c52eac46e04'
        Source='Boss_Level6_Cael_DamageShield'; SourceId='168b33b6-361b-4691-bc64-aa58c66eb5db'; ReplacementId='3794c878-797d-4e81-8f0b-644869661970' } }
    'CaelAtkHP' { @{ Scenario='Level6BattleEaterAtkHP'; Owner='Enemy_SpawnHeroEaterFeedAtkHP_TitanTrial'; OwnerId='7e1b3da5-e6c6-408f-8d2b-055e4b286657'
        Source='Boss_Level6_Cael_AtkHP'; SourceId='e88fbe2c-a90d-457d-9d87-3246547a72ac'; ReplacementId='7545c2d9-53ba-49d7-b937-a5018ef32e27' } }
    'CaelLifesteal' { @{ Scenario='Level6BattleEaterLifesteal'; Owner='Enemy_SpawnHeroEaterFeedLifesteal_TitanTrial'; OwnerId='4501ae73-0ec3-489c-b78c-3d1155af0bd4'
        Source='Boss_Level6_Cael_Lifesteal'; SourceId='dee70287-3dd8-4b9b-8d4d-0a20344b92ea'; ReplacementId='a7f04f71-f121-4471-85d7-2c7860e1ca50' } }
}
$earlyTrialSubstitution = $OriginalOuterBossTrial -and $null -ne $earlyTrialVariant
$caelTrial = $earlyTrialSubstitution -and $null -ne $earlyTrialVariant.SourceId
if ($OriginalCaelTrialCovenant -eq 2 -and ((-not $OriginalCaelTrialBirthDiagnostic -and -not $OriginalEarlyOuterBossTrialBattle) -or
    -not $caelTrial -or $OriginalEarlyOuterBossVariant -cne 'CaelDamageShield')) {
    throw 'OriginalCaelTrialCovenant 2 requires an original Cael shield trial capture.'
}
if ($OriginalCaelTrialBirthDiagnostic -and (-not $caelTrial -or $OriginalEarlyOuterBossTrialBattle -or
    ($OriginalEarlyOuterBossVariant -ceq 'CaelDamageShield' -and $OriginalCaelTrialCovenant -eq 0))) {
    throw 'OriginalCaelTrialBirthDiagnostic requires a short original AtkHP, Lifesteal, or rank-two Cael shield Titan Trial.'
}
if ($OriginalEarlyOuterBossTrialBattle -and -not $earlyTrialSubstitution) {
    throw 'OriginalEarlyOuterBossTrialBattle requires an original Fleshweaver or Cael Titan Trial variant.'
}
if ($OriginalCaelShieldTrialIsolateRng -and (-not $caelTrial -or -not $OriginalEarlyOuterBossTrialBattle)) {
    throw 'OriginalCaelShieldTrialIsolateRng requires a full original Cael Titan Trial.'
}
if ($OriginalCaelShieldTrialIsolateTestQueries -and -not $OriginalCaelShieldTrialIsolateRng) {
    throw 'OriginalCaelShieldTrialIsolateTestQueries requires OriginalCaelShieldTrialIsolateRng.'
}
if ($OriginalOuterBossTrial -and -not $OriginalOuterBossVariant -and -not $earlyTrialSubstitution) {
    throw 'OriginalOuterBossTrial requires an explicit original outer-boss trial variant.'
}
if ($earlyTrialSubstitution -and (-not $BinaryCapture -or $Policy -ne 'units-spells-and-junk' -or $PlayerAdvisor -or $Advisor -or $Planner -or $RollingInput -or $RollingAdvice)) {
    throw 'The original Titan Trial substitution component requires binary capture and the isolated units-spells-and-junk policy.'
}
if ($earlyTrialSubstitution) { $BranchCardMasks = $true }
if ($TrueFinalBossMaximumSacrificeRetainMax -and -not $TrueFinalBossMaximumSacrifice) { throw 'Retained maximum-health sacrifice requires an explicit original boss target.' }
if ($TrueFinalBossMaximumTerminalCommand -and -not $TrueFinalBossMaximumSacrifice) { throw 'Terminal command control requires the original maximum-health battle prefix.' }
if ($TrueFinalBossMaximumSacrifice) { $TrueFinalBossMaximumBattle = $true }
if ($TrueFinalBossMaximumEarlyEntropy) {
    if ($TrueFinalBossMaximumSacrifice) { throw 'Choose a single native maximum-health sacrifice boundary.' }
    $TrueFinalBossMaximumBattle = $true
}
if ($TrueFinalBossMaximumBattle) {
    if (-not $OriginalTrueFinalBoss -or -not $OuterBossTurns -or $TrueFinalBossLethal -or $TrueFinalBossLethalSpellTarget -or
        $TrueFinalBossProtectedSpellTarget -or $TrueFinalBossOrdinaryAlly -or $TrueFinalBossAllyUpgrade -or $TrueFinalBossDormantSavagery -or
        $TrueFinalBossRelentless -or $TrueFinalBossMaximumHealth -or $TrueFinalBossCovenant) {
        throw 'Maximum-health paid controls require the separate original TFB route and original boss definitions.'
    }
    $Policy = 'units-spells-and-junk'; $PhysicalSpawnPoints = $true; $BranchCardMasks = $true
}
if ($OriginalTrueFinalBoss -and ($InputProfile -or $BattleDistance -ne 8 -or $OriginalOuterBossVariant -or
    $TrueFinalBossBirth -or $TrueFinalBossSpawn -or $TrueFinalBossScheduledSpawn -or $TrueFinalBossHealth -or $TrueFinalBossLifeLink -or $TrueFinalBossHealthUpdates -or $TrueFinalBossMaximumHealth -or $TrueFinalBossDamage -or $TrueFinalBossDamageAllTargets -or $TrueFinalBossSpellDamage -or $TrueFinalBossPyreBaneTargets -or $TrueFinalBossDeath)) {
    throw 'OriginalTrueFinalBoss requires a fresh isolated Ring9 route, separate from component-only captures.'
}
if ($OriginalTrueFinalBoss -and $OuterBossBirth) {
    throw 'OriginalTrueFinalBoss captures its five-body birth automatically; OuterBossBirth observes ordinary single-boss creation.'
}
if ($TrueFinalBossSpellSlotRelic -and (!$OriginalTrueFinalBoss -or !$BinaryCapture)) {
    throw 'The original True Final Boss spell-slot relic witness requires binary capture on the original Ring 9 route.'
}
if ($TrueFinalBossLethalCombat) {
    if (-not $OriginalTrueFinalBoss -or $TrueFinalBossLethal -or $TrueFinalBossLethalAlly -or
        $TrueFinalBossLethalSpellTarget -or $TrueFinalBossProtectedSpellTarget -or $TrueFinalBossLethalPreview -or
        $TrueFinalBossCommandedAttack -or $TrueFinalBossPyreCommand -or $TrueFinalBossAllyUpgrade -or
        $TrueFinalBossOrdinaryAllyUpgrade -or $TrueFinalBossDormantSavagery -or $TrueFinalBossRelentless -or
        ($TrueFinalBossOrdinaryAlly -and $TrueFinalBossOrdinaryAlly -notin @('Steward', 'Avenger'))) {
        throw 'Ordinary terminal combat requires a separate original ally and explicit three-owner HP control.'
    }
    if (-not $TrueFinalBossOrdinaryAlly) { $TrueFinalBossOrdinaryAlly = 'Avenger' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
}
if ($TrueFinalBossCommandedAttack -or $TrueFinalBossPyreCommand) {
    if ($TrueFinalBossCommandedAttack -and $TrueFinalBossPyreCommand) { throw 'Select one original command card.' }
    if ($TrueFinalBossLethalAlly -or $TrueFinalBossLethalSpellTarget -or $TrueFinalBossProtectedSpellTarget) {
        throw 'Commanded attack requires its separate original ally and three-owner control.'
    }
    $TrueFinalBossLethalAlly = $true; $TrueFinalBossLethalSpellTarget = 'Savagery'
}
if ($TrueFinalBossLethalAlly) {
    if (-not $TrueFinalBossLethalSpellTarget -or $TrueFinalBossProtectedSpellTarget -or $TrueFinalBossAllyUpgrade -or
        $TrueFinalBossOrdinaryAllyUpgrade -or ($TrueFinalBossOrdinaryAlly -and $TrueFinalBossOrdinaryAlly -notin @('Steward', 'Avenger'))) {
        throw 'Allied paid victory requires its original spell target and separate ally preparation.'
    }
    if (-not $TrueFinalBossOrdinaryAlly) { $TrueFinalBossOrdinaryAlly = 'Steward' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
}
if ($TrueFinalBossOrdinaryAlly -and $TrueFinalBossAllyUpgrade) { throw 'Ordinary ally and upgraded ally require separate captures.' }
if ($TrueFinalBossOrdinaryAllyUpgrade -and -not $TrueFinalBossOrdinaryAlly) { throw 'Ordinary ally upgrades require an explicit ordinary ally.' }
if ($TrueFinalBossOrdinaryAllyUpgrade) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true }
if ($TrueFinalBossAllyUpgrade -or $TrueFinalBossOrdinaryAlly) {
    if (-not $OriginalTrueFinalBoss -or $TrueFinalBossLethal -or ($TrueFinalBossLethalSpellTarget -and -not $TrueFinalBossLethalAlly) -or $TrueFinalBossDormantSavagery -or $TrueFinalBossRelentless -or $OuterBossRelentless) {
        throw 'Ally upgrade requires the original TFB route without health/phase controls.'
    }
    $Policy = 'units-and-junk'
}
if ($TrueFinalBossSpawn) { $TrueFinalBossBirth = $true }
if (($TrueFinalBossDormantSavagery -or $TrueFinalBossFrontHealth) -and -not $OriginalTrueFinalBoss) {
    throw 'Dormant Savagery controls require the isolated original true-final-boss route.'
}
if ($TrueFinalBossFrontHealth -and -not $TrueFinalBossDormantSavagery) { throw 'Front health control requires Dormant Savagery.' }
if ($TrueFinalBossRelentless) {
    if (-not $OriginalTrueFinalBoss -or $TrueFinalBossDormantSavagery -or $OuterBossRelentless) {
        throw 'Hellforged phase control requires the original TFB route without other phase/health controls.'
    }
    $OuterBossPhases = $true
}
if ($TrueFinalBossProtectedSpellTarget) {
    if ($TrueFinalBossLethalSpellTarget -or $TrueFinalBossLethalPreview -or $TrueFinalBossOrdinaryAlly -or $TrueFinalBossAllyUpgrade) {
        throw 'Protected spell calibration requires separate original owner HP controls.'
    }
    $TrueFinalBossLethalSpellTarget = $TrueFinalBossProtectedSpellTarget
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
}
if ($TrueFinalBossLethalSpellTarget) { $TrueFinalBossLethal = $true; $Policy = 'units-spells-and-junk' }
if ($TrueFinalBossLethalSpellTarget -and $TrueFinalBossLethalPreview) { throw 'Paid spell and lethal preview require separate native captures.' }
if ($TrueFinalBossLethal -and (-not $OriginalTrueFinalBoss -or $TrueFinalBossDormantSavagery -or $TrueFinalBossRelentless -or $OuterBossRelentless)) {
    throw 'Lethal TFB control requires the original route without other health/phase controls.'
}
if ($TrueFinalBossLethalPreview -and -not $TrueFinalBossLethal) { throw 'Lethal preview requires the explicit lethal health control.' }
if ($TrueFinalBossScheduledSpawn) { $TrueFinalBossBirth = $true }
if ($TrueFinalBossPyreBaneTargets) { $TrueFinalBossBirth = $true }
if ($TrueFinalBossHealth) { $TrueFinalBossBirth = $true }
if ($TrueFinalBossLifeLink) { $TrueFinalBossBirth = $true }
if ($TrueFinalBossHealthUpdates) { $TrueFinalBossBirth = $true }
if ($TrueFinalBossMaximumHealth -or $TrueFinalBossMaximumPreview -or $TrueFinalBossMaximumCardPreview) {
    if (@($TrueFinalBossMaximumHealth, $TrueFinalBossMaximumPreview, $TrueFinalBossMaximumCardPreview).Where({ $_ }).Count -gt 1) { throw 'Live, temporary-copy and card-hover maximum-health controls require separate captures.' }
    if ($TrueFinalBossDamage -or $TrueFinalBossDamageAllTargets -or $TrueFinalBossSpellDamage -or $TrueFinalBossDeath) {
        throw 'Maximum-health controls require their own original-birth coroutine chain.'
    }
    $TrueFinalBossBirth = $true
}
if ($TrueFinalBossDamageAllTargets) { $TrueFinalBossDamage = $true }
if ($TrueFinalBossSpellDamage) {
    if ($TrueFinalBossDamageAllTargets) { throw 'Spell-source and source-free damage are separate native captures.' }
    $TrueFinalBossDamage = $true
}
if ($TrueFinalBossDamage) { $TrueFinalBossBirth = $true }
if ($TrueFinalBossDeathSpellSource -and -not $TrueFinalBossDeath) { throw 'TrueFinalBossDeathSpellSource requires an explicit death target.' }
if ($TrueFinalBossDeath) {
    if ($TrueFinalBossDamage) { throw 'Controlled terminal capture is separate from original nonterminal damage/healing.' }
    $TrueFinalBossBirth = $true
}
if ($StartingCovenantLevel -gt 0 -and ($InputProfile -or ($BattleDistance -ne 0 -and
    ($BattleDistance -ne 7 -or -not $OriginalOuterBossVariant) -and ($BattleDistance -ne 8 -or -not $OriginalTrueFinalBoss)) -or
    $EnemyStatCovenant.Count -gt 0 -or $TrueFinalBossCovenant.Count -gt 0 -or $CovenantCharacterFilter)) {
    throw 'StartingCovenantLevel requires fresh native run setup and the original first, explicit Ring8 or original TFB route, without post-startup Covenant controls.'
}
if ($EnemyStatCovenant.Count -gt 0 -and ($InputProfile -or ($BattleDistance -ne 0 -and
    ($BattleDistance -ne 7 -or -not $OriginalOuterBossVariant)) -or $OriginalTrueFinalBoss -or
    $CovenantCharacterFilter -or $EnemyStatCovenant -notcontains 'Covenant01_StrongerEnemiesMoreCards' -or
    @($EnemyStatCovenant | Select-Object -Unique).Count -ne $EnemyStatCovenant.Count)) {
    throw 'EnemyStatCovenant requires a fresh original first or explicitly selected Ring8 battle and distinct definitions including Covenant01.'
}
if (@($TrueFinalBossCovenant | Select-Object -Unique).Count -ne $TrueFinalBossCovenant.Count -or
    ($TrueFinalBossCovenant.Count -gt 1 -and $TrueFinalBossCovenant -contains '')) {
    throw 'TrueFinalBossCovenant requires distinct nonempty original definitions.'
}
if ($TrueFinalBossCovenant -and -not ($OriginalTrueFinalBoss -or ($TrueFinalBossBirth -and $TrueFinalBossSpawn))) {
    throw 'TrueFinalBossCovenant requires an isolated original route or complete spawn observation.'
}
if ($TrueFinalBossBirth) {
    $allowed = @('TrueFinalBossBirth', 'TrueFinalBossCovenant', 'TrueFinalBossSpawn', 'TrueFinalBossScheduledSpawn', 'TrueFinalBossHealth', 'TrueFinalBossLifeLink', 'TrueFinalBossHealthUpdates', 'TrueFinalBossMaximumHealth', 'TrueFinalBossMaximumPreview', 'TrueFinalBossMaximumCardPreview', 'TrueFinalBossDamage', 'TrueFinalBossDamageAllTargets', 'TrueFinalBossSpellDamage', 'TrueFinalBossPyreBaneTargets', 'TrueFinalBossDeath', 'TrueFinalBossDeathSpellSource', 'NativeWorker', 'GameSpeed', 'SkipBuild', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) { throw 'TrueFinalBossBirth is an isolated original birth observation.' }
    $Policy = 'no-cards'; $BattleDistance = 8; $PhysicalSpawnPoints = $true; $BranchCardMasks = $true
}
if ($OuterBossBirth -and -not $OuterBossTurns) { throw '-OuterBossBirth requires -OuterBossTurns.' }
if ($OuterBossPyre -and -not $OuterBossTurns) { throw '-OuterBossPyre requires -OuterBossTurns.' }
if ($ContinueToNextRing) {
    $allowed = @('ContinueToNextRing', 'InputProfile', 'BattleDistance', 'Policy', 'Seed', 'PlayerAdvisor', 'RollingAdvice',
        'RollingInput', 'ResumeRollingAdvice', 'PreserveRollingPrefixOnTimeout',
        'PlannerWholeBattle', 'PlannerTacticalSeed', 'PlannerHorizon', 'PlannerMaxSteps', 'PlannerSearchWorkers',
        'PlannerDeploymentRoom', 'PlannerTimeLimitMs', 'OuterBossTurns', 'OuterBossBirth', 'OuterBossPyre',
        'PhysicalSpawnPoints', 'BranchCardMasks', 'SettleDeathDissolves', 'SettleCardAnimations', 'BinaryCapture',
        'GameSpeed', 'ShowWindow', 'TimeoutSeconds', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction')
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count -or
        -not ($InputProfile -and $PlayerAdvisor -and $RollingAdvice -and $BinaryCapture)) {
        throw 'ContinueToNextRing requires PlayerAdvisor and RollingAdvice, binary capture and a native InputProfile without scenario controls.'
    }
}
if ($ObserveRedCrownEquipment -and -not $UnsupportedBranchInput) { throw 'ObserveRedCrownEquipment requires an original branch request.' }
if ($UnsupportedBranchSource -and (-not $UnsupportedBranchInput -or -not $OriginalTrueFinalBoss)) {
    throw 'UnsupportedBranchSource requires UnsupportedBranchInput and OriginalTrueFinalBoss.'
}
$lifemotherBranchObservation = $UnsupportedBranchInput -and $OriginalLifemotherDebuffs -and $LifemotherDebuffsWholeBattle
$infestedBranchObservation = $UnsupportedBranchInput -and $OriginalLifemotherInfestedObservation -and $LifemotherInfestedWholeBattle
$controlledLifemotherBranch = $lifemotherBranchObservation -or $infestedBranchObservation
if ($UnsupportedBranchInput) {
    $allowed = @('UnsupportedBranchInput', 'ObserveRedCrownEquipment', 'InputProfile', 'BattleDistance', 'OuterBossTurns', 'OuterBossBirth', 'PhysicalSpawnPoints',
        'BranchCardMasks', 'SettleDeathDissolves', 'SettleCardAnimations', 'GameSpeed', 'TimeoutSeconds', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction')
    if ($lifemotherBranchObservation) {
        $allowed += @('OriginalLifemotherDebuffs', 'LifemotherDebuffsWholeBattle', 'BinaryCapture')
    }
    if ($infestedBranchObservation) {
        $allowed += @('OriginalLifemotherInfestedObservation', 'LifemotherInfestedWholeBattle', 'BinaryCapture')
    }
    if ($OriginalTrueFinalBoss) {
        $allowed = @($allowed | Where-Object { $_ -notin @('InputProfile', 'OuterBossBirth', 'ObserveRedCrownEquipment') }) +
            @('OriginalTrueFinalBoss', 'UnsupportedBranchSource', 'Seed', 'BinaryCapture')
        if (!$UnsupportedBranchSource -or !$OuterBossTurns -or !$PhysicalSpawnPoints -or !$BranchCardMasks) {
            throw 'Fresh Ring9 branch observation requires UnsupportedBranchSource, OuterBossTurns, PhysicalSpawnPoints and BranchCardMasks.'
        }
        $UnsupportedBranchSource = (Resolve-Path -LiteralPath $UnsupportedBranchSource).Path
    }
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) { throw 'UnsupportedBranchInput observes an original checkpoint without scenario controls.' }
    if ($RollingInput -or $Planner -or (-not $OriginalTrueFinalBoss -and -not $InputProfile)) { throw 'UnsupportedBranchInput requires an immutable native InputProfile and its own observation mode.' }
    $UnsupportedBranchInput = (Resolve-Path -LiteralPath $UnsupportedBranchInput).Path
    if (-not $controlledLifemotherBranch) {
        $RollingAdvice = $true; $PlayerAdvisor = $true
    }
}
if ($RollingInput -and -not $RollingAdvice) { throw 'RollingInput requires RollingAdvice.' }
if ($PreserveRollingPrefixOnTimeout -and (-not $PlayerAdvisor -or -not $RollingAdvice -or -not $BinaryCapture -or $UnsupportedBranchInput)) {
    throw 'PreserveRollingPrefixOnTimeout requires binary PlayerAdvisor rolling advice.'
}
if ($ResumeRollingAdvice -and (-not $RollingInput -or -not $PlayerAdvisor -or -not $InputProfile -or
    -not $BinaryCapture -or $UnsupportedBranchInput)) {
    throw 'ResumeRollingAdvice requires a native InputProfile, binary capture, and a RollingInput for the player advisor.'
}
if (($PlannerWholeBattle -or $PlannerSearchWorkers -gt 1) -and ($DotNetPlanner -or -not ($PlayerAdvisor -or $Advisor))) {
    throw 'Whole-battle/parallel search requires an in-process player or development advisor.'
}
if (($PrimaryClan -or $SecondaryClan) -and $InputProfile) { throw 'Clan selection requires a fresh native run and cannot be combined with InputProfile.' }
if ($PrimaryClan -and $SecondaryClan -and $PrimaryClan -ieq $SecondaryClan) { throw 'PrimaryClan and SecondaryClan must be different.' }
if ($RollingAdvice) {
    if ($Planner) { throw 'RollingAdvice and a frozen-window Planner run are separate test modes.' }
    $Policy = 'units-spells-and-junk'; $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
    $PlannerTurn = 0; $Advisor = -not [bool]$RollingInput -and -not [bool]$PlayerAdvisor
}
if (($OriginalStartRoomAttachment -and $OriginalStartRoomAttachmentFloor2) -or
    ($OriginalStartRoomAttachment -and $OriginalStartRoomAttachmentFloor3) -or
    ($OriginalStartRoomAttachmentFloor2 -and $OriginalStartRoomAttachmentFloor3)) {
    throw 'Select one original start-room attachment relic owner.'
}
if ($OriginalTunedGearRelic -and ($OriginalStealthWaxersRelic -or $OriginalTeamSpawnStatusRelic -or $SpawnStatusRelicsClones -or $MixedCardlessRelicOrder)) {
    throw 'OriginalTunedGearRelic is an isolated spawn-status scenario.'
}
if ($OriginalChicotRelic -and ($OriginalTunedGearRelic -or $OriginalStealthWaxersRelic -or $OriginalTeamSpawnStatusRelic -or $SpawnStatusRelicsClones -or $MixedCardlessRelicOrder)) {
    throw 'OriginalChicotRelic is an isolated spawn-status scenario.'
}
if ($OriginalSpawnCombatRelics -and ($OriginalChicotRelic -or $OriginalTunedGearRelic -or $OriginalStealthWaxersRelic -or $OriginalTeamSpawnStatusRelic -or $SpawnStatusRelicsClones -or $MixedCardlessRelicOrder)) {
    throw 'OriginalSpawnCombatRelics is an isolated spawn-status scenario.'
}
if ($OriginalEggHatchRelic -and ($OriginalSpawnCombatRelics -or $OriginalChicotRelic -or $OriginalTunedGearRelic -or $OriginalStealthWaxersRelic -or $OriginalTeamSpawnStatusRelic -or $SpawnStatusRelicsClones -or $MixedCardlessRelicOrder)) {
    throw 'OriginalEggHatchRelic is an isolated spawn-status scenario.'
}
if ($OriginalEggTransformation -and ($OriginalEggHatchRelic -or $OriginalSpawnCombatRelics -or $OriginalChicotRelic -or $OriginalTunedGearRelic -or $OriginalStealthWaxersRelic -or $OriginalTeamSpawnStatusRelic -or $SpawnStatusRelicsClones -or $MixedCardlessRelicOrder)) {
    throw 'OriginalEggTransformation is an isolated spawn-status scenario.'
}
if ($OriginalDoubleUnitsTriggeredSpawn) {
    if (-not $BinaryCapture -or $OriginalEggCardDelayed) { throw 'OriginalDoubleUnitsTriggeredSpawn requires its own immediate original egg binary capture.' }
    $OriginalEggCard = $true
    $BranchCardMasks = $true
}
if (($OriginalEggCard -or $OriginalEggCardDelayed) -and
    ($OriginalEggTransformation -or $SpawnStatusRelics -or $OriginalEggHatchRelic -or ($OriginalEggCard -and $OriginalEggCardDelayed))) {
    throw 'OriginalEggCard is an isolated original-card scenario.'
}
if ($RestorationDetonation) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($RunCardGeneration) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($ArmamentDrive) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($Preserve) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($CardDuplicate) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($StardustInvocation) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($AdaptiveMutation) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($Mixalot) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($SmallBox) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($MagneticRelay) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($TranscendImp) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($FusedWeaponry) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($EclipseChamberMixedConduit) { $EclipseChamberEnemyConduit = $true }
if ($EclipseChamberEnemyConduit) { $EclipseChamberEnemyCallbacks = $true }
if ($EclipseChamberEnemyCallbacks) { $EclipseChamberEnemyMovement = $true }
if ($EclipseChamberEnemyMovement) { $EclipseChamberMovement = $true }
if ($EclipseChamberMovement) { $EclipseChamberShadeCallbacks = $true; $PhysicalSpawnPoints = $true }
if ($EclipseChamberShadeCallbacks) { $EclipseChamberCallbacks = $true }
if ($EclipseChamberCallbacks) { $EclipseChamber = $true }
if ($EclipseChamber) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalRoomCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalForgeCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStatusCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDeckSpell) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDeepOffering) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMolded) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalBrokenMemories) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalWickedBlaze) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalOfferingTokenDiscardDrawn -and -not ($OriginalOfferingToken -and $BinaryCapture)) {
    throw 'OriginalOfferingTokenDiscardDrawn requires OriginalOfferingToken with binary capture.'
}
if ($OriginalOfferingToken) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMoonRitual) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSelfPurgeEnergyGain) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSmeltedTreasure) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPyreGro) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDeadlyVariant) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDrain) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStarterFrostbiteDiscard) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalFeedingFrenzy) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalTitansGratitude) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPerfectInsanity) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStarterReform) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalRapidRaise) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($Goldmance) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($EngineUpgrade) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($StewardsQuarters) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($ZoneOfSilence) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($Memorial) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($Planetarium) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($GrowRoom) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($MushyRoom) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPiercingCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($InfernoRoom) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalConsumeCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStrongMagicCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalXDamageCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalUnpurgableCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalHandCosts) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalLimitedRange) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMonsterHandCosts) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalUnplayableCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPermafrostCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($HoldoverCalibration -or $HoldoverVariants -or $PermanentTraits) { $BranchCardMasks = $true }
if ($OriginalOverflowCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalCorruptRestricted) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStatusStackDamage) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSpecificCardDamage) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalScaledEnergy) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStatusRemovalScaling) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalEffectApplications) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPileDraw) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalCardDrawPotion) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalAcceleratedIncubation) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalEagerConscript) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSpawningPods) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMindsOfTheirOwn) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalGrowRoomSmeltObservation) {
    $allowed = @('OriginalGrowRoomSmeltObservation', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild', 'BinaryCapture',
        'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'OriginalGrowRoomSmeltObservation requires the isolated binary scenario.'
    }
    $OriginalMetallurgy = $true
}
if ($OriginalMetallurgy) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalFertileGround) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalCoverOfNight) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalWaxenSpike) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalImpPressive) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalTomeOfEvergrowth) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalTomeOfTheLostPath) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMakeItRain) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDeathroar) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalGreenRecruit) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPrimordium) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalCheeryDeathcap) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalEnthusiasticFan) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalCopyMorselTwice) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalLazarusLeagueSpike) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalTomeOfContracts) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPileRecursion) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalScaledBuff) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPileStatus) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDrawUpgradeScaling) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalConsumedUpgrade) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStatusCompositions) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalGraftedEquipment) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSelfAttack) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalHealingCleanse) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalOnKill) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalOnKillGeneration) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMorselEaten) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($SourceBackedExtraFeedTrigger -and -not $OriginalSourceBackedFeeding) {
    throw 'SourceBackedExtraFeedTrigger requires OriginalSourceBackedFeeding.'
}
if ($OriginalSourceBackedFeeding) {
    $feedingArguments = @('OriginalSourceBackedFeeding', 'SourceBackedExtraFeedTrigger', 'NativeWorker', 'NativeBuildRoot', 'TimeoutSeconds',
        'GameSpeed', 'ShowWindow', 'BinaryCapture', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $feedingArguments }).Count) {
        throw 'Original source-backed feeding requires a separate binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalUnitBuffs) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalKillCopy) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalKillResource) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalFriendlyStatuses) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalBasicDamage) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalResourceSpells) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalHostileStatuses) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalFuel) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSupportUnits) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDivineDancer) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalIsolatedUnitBatch) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalIsolatedColdstrikeSiren) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
$isolatedUnitIds = @()
if ($OriginalIsolatedUnitId -and $OriginalIsolatedUnitIds.Count -gt 0) { throw 'Use either OriginalIsolatedUnitId or OriginalIsolatedUnitIds, not both.' }
if ($OriginalIsolatedUnitIds.Count -gt 0) { $isolatedUnitIds = @($OriginalIsolatedUnitIds | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
elseif ($OriginalIsolatedUnitId) { $isolatedUnitIds = @($OriginalIsolatedUnitId) }
if ($isolatedUnitIds.Count -gt 0) {
    foreach ($index in 0..($isolatedUnitIds.Count - 1)) {
        if ($isolatedUnitIds[$index] -notmatch '^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$') { throw 'Isolated unit IDs must be card UUIDs.' }
        $isolatedUnitIds[$index] = $isolatedUnitIds[$index].ToLowerInvariant()
    }
    if (@($isolatedUnitIds | Select-Object -Unique).Count -ne $isolatedUnitIds.Count) { throw 'Isolated unit ID list contains duplicates.' }
    if ($OriginalIsolatedUnitIds.Count -gt 0) { $OriginalIsolatedUnitIds = $isolatedUnitIds }
    else { $OriginalIsolatedUnitId = $isolatedUnitIds[0] }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk'
}
if ($IsolatedUnitConduit) {
    if ($isolatedUnitIds.Count -eq 0) { throw 'IsolatedUnitConduit requires original isolated unit IDs.' }
    $PhysicalSpawnPoints = $false
}
if ($OriginalAttackOverrides) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalReactiveUnits) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalBaseChampions) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($RankThreeRoomSlayExecution) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStatusUnits) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalEquipmentCards) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalIsolatedEquipmentIds.Count -gt 0) {
    $OriginalIsolatedEquipmentIds = @($OriginalIsolatedEquipmentIds | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
    if ($OriginalIsolatedEquipmentIds.Count -eq 0 -or $OriginalIsolatedEquipmentIds.Count -gt 30 -or
        @($OriginalIsolatedEquipmentIds | Where-Object { $_ -notmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' }).Count -gt 0 -or
        @($OriginalIsolatedEquipmentIds | Select-Object -Unique).Count -ne $OriginalIsolatedEquipmentIds.Count) { throw 'Isolated equipment IDs must be one to thirty distinct native card UUIDs.' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk'
}
if ($OriginalSupportSpells) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalHallowedHallsDraftRelic) {
    if (!$BinaryCapture -or $BattleDistance -ne 0 -or $OriginalIsolatedSpellIds.Count -or $OriginalOpeningRelicRosterIds.Count) {
        throw 'Hallowed Halls/AlliedClassRelic requires its own binary Ring 1 spell batch.'
    }
    $OriginalIsolatedSpellIds = @('c6484604-b077-43ce-84a4-0179d2f36352')
    $PhysicalSpawnPoints = $true
}
if ($OriginalEchoVaultSilver) {
    if ($OriginalIsolatedSpellIds.Count -gt 0) { throw 'Echo Vault/Silver selects its own pinned original spell batch.' }
    $OriginalIsolatedSpellIds = @('d74c257e-d38b-44da-b3d4-0a67934803a7',
        '64beabe3-0260-44e2-a47a-b07192b52f25', 'f1dbd7d5-74fc-4507-aba1-dc1a8ec9393b',
        'f9f20326-dccb-44af-894b-467534afab4a')
    $PhysicalSpawnPoints = $true
}
if ($OriginalDoubleUnitsFirstShield -and $OriginalDoubleUnitsSpawnArmor) { throw 'Select one original DoubleUnits relic observation.' }
if ($OriginalDoubleUnitsFirstShield -or $OriginalDoubleUnitsSpawnArmor) { $OriginalDoubleUnitsOrdinary = $true }
if ($OriginalDoubleUnitsOrdinary -and $OriginalDoubleUnitsSpawnOrStatus) {
    throw 'Select one original DoubleUnits observation.'
}
if ($OriginalDoubleUnitsOrdinary -or $OriginalDoubleUnitsSpawnOrStatus) { $OriginalHallExtraSpawn = $true }
if ($OriginalHallExtraSpawn) { $OriginalHallGraftedBirth = $true }
if ($OriginalHallGraftedBirth) {
    $allowed = @('OriginalHallGraftedBirth', 'OriginalHallExtraSpawn', 'OriginalDoubleUnitsOrdinary', 'OriginalDoubleUnitsFirstShield', 'OriginalDoubleUnitsSpawnArmor', 'OriginalDoubleUnitsSpawnOrStatus', 'BinaryCapture', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild',
        'GameSpeed', 'TimeoutSeconds', 'InputProfile', 'Verbose', 'Debug', 'ErrorAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'OriginalHallGraftedBirth requires the isolated binary first-battle observation.'
    }
    $OriginalIsolatedSpellIds = @('83734ffd-cbaa-47f1-9809-cc4c4dac568d', '3a8240bd-8b96-4d6e-b2d1-49ff8b5d8022')
    $PhysicalSpawnPoints = $true
}
if ($OriginalIsolatedSpellIds.Count -gt 0) {
    $OriginalIsolatedSpellIds = @($OriginalIsolatedSpellIds | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
    if ($OriginalIsolatedSpellIds.Count -eq 0 -or $OriginalIsolatedSpellIds.Count -gt 30 -or
        @($OriginalIsolatedSpellIds | Where-Object { $_ -notmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' }).Count -gt 0 -or
        @($OriginalIsolatedSpellIds | Select-Object -Unique).Count -ne $OriginalIsolatedSpellIds.Count) { throw 'Isolated spell IDs must be one to thirty distinct native card UUIDs.' }
    $BranchCardMasks = $true; $Policy = 'units-spells-and-junk'
}
if ($PSBoundParameters.ContainsKey('OriginalIsolatedSpellRelicIds')) {
    $OriginalIsolatedSpellRelicIds = @($OriginalIsolatedSpellRelicIds | ForEach-Object { $_ -split ',' } |
        ForEach-Object { $_.Trim().ToLowerInvariant() })
    if (!$PSBoundParameters.ContainsKey('OriginalIsolatedSpellIds') -or !$OriginalIsolatedSpellIds.Count -or !$BinaryCapture -or
        $BattleDistance -ne 0 -or !$OriginalIsolatedSpellRelicIds.Count -or
        @($OriginalIsolatedSpellRelicIds | Where-Object { $_ -notmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' }).Count -or
        @($OriginalIsolatedSpellRelicIds | Select-Object -Unique).Count -ne $OriginalIsolatedSpellRelicIds.Count) {
        throw 'An isolated spell and relic composition requires original spell and relic UUIDs in a binary Ring 1 capture.'
    }
}
if ($OriginalRearrangeSpells) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMovementSpells) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalScaledDamage) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalScaledMoonPhase) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPositiveStatus) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSpellCompositions) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($PyreSpikesMode) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $SettleDeathDissolves = $true; $Policy = 'no-cards' }
if ($RoomHealthMechanismBatch -and $PlayerAdvisor) { throw 'Mechanism batch queries require an isolated probe instance.' }
if ($LateAttackMechanism) { $PercentageStatsMechanism = $true }
if ($PercentageStatsMechanism) {
    if ($PlayerAdvisor) { throw 'Percentage mechanisms require an isolated worker.' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true; $SettleDeathDissolves = $true
    $Policy = 'steward-once'
}
if ($JuiceMechanismBatch) {
    if ($PlayerAdvisor) { throw 'Juice callback batches require an isolated probe instance.' }
    $BranchCardMasks = $true
}
if ($JuiceUpgradeMechanism) {
    if ($PlayerAdvisor) { throw 'Juice upgrade callbacks require an isolated worker.' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true; $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($PyreDamageTakenMechanism) {
    if ($PlayerAdvisor) { throw 'Pyre damage mechanisms require an isolated worker.' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true; $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($PileSpawnUpgradeMechanism) {
    if ($PlayerAdvisor) { throw 'Pile birth-upgrade mechanisms require an isolated worker.' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true; $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($SpawnStatusScalingMechanism) {
    if ($PlayerAdvisor) { throw 'Birth status-scaling mechanisms require an isolated worker.' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true; $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($BeforeDrawOrdering) {
    if ($PlayerAdvisor -and ($PlannerTurn -ne 1 -or $RollingAdvice -or $PlannerInput -or -not $BinaryCapture)) {
        throw 'Before-draw player advice requires a binary frozen plan beginning on turn 1.'
    }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true; $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($OccupiedFloorDrawMechanism -or $RelentlessDrawMechanism) {
    if ($PlayerAdvisor) { throw 'Occupied-floor draw requires an isolated worker.' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true; $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($TurnEnergyMechanism) {
    if ($PlayerAdvisor) { throw 'Dynamic turn-energy mechanisms require an isolated worker.' }
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true; $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($SummonChoiceCalibration -and (-not $OriginalUpgradeEnchantment -or $PlayerAdvisor)) {
    throw 'SummonChoiceCalibration requires the isolated OriginalUpgradeEnchantment control scenario.'
}
if ($RoomHealthCardHover) { $OriginalRoomHealthAttack = $true }
if ($OriginalRoomHealthAttack -and $PlayerAdvisor) { throw 'OriginalRoomHealthAttack requires an isolated worker.' }
if ($OriginalRoomHealthAttack) { $SettleCardAnimations = $true; $SettleDeathDissolves = $true; $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalJuiceUpgrades -and $PlayerAdvisor) { throw 'OriginalJuiceUpgrades requires an isolated worker.' }
if ($OriginalJuiceUpgrades) { $SettleCardAnimations = $true; $SettleDeathDissolves = $true; $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSummonChoice -and ($PlayerAdvisor -or $SummonChoiceCalibration)) {
    throw 'OriginalSummonChoice requires its own isolated worker scenario and installed-control platform input.'
}
if ($SummonChoiceCalibration) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true }
if ($OriginalSummonChoice -or $OriginalPunishedSkills -or $OriginalSpiteEquipment -or $OriginalPunishedSpike -or $OriginalPunishedSpells -or $OriginalMissingHealthStatus -or $OriginalPunishedUnits -or $OriginalHalo -or $OriginalPenitent -or $OriginalCloister -or $OriginalSpare -or $OriginalExaltation -or $OriginalUpgradeEnchantment) { $SettleCardAnimations = $true; $SettleDeathDissolves = $true }
if ($OnCastGroupsBattle -or $OriginalArbitraryVerdict -or $OriginalWickedFervor -or $OriginalDevoteTreasure -or $OriginalSummonChoice -or $OriginalPunishedSkills -or $OriginalSpiteEquipment -or $OriginalPunishedSpike -or $OriginalPunishedSpells -or $OriginalMissingHealthStatus -or $OriginalPunishedUnits -or $OriginalHalo -or $OriginalPenitent -or $OriginalCloister -or $OriginalSpare -or $OriginalExaltation -or $OriginalUpgradeEnchantment -or $OriginalFriendlyDamageStatus -or $OriginalMissingHealthUpgrade -or $OriginalDevotionUpgrade -or $OriginalDragThemDown) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDiscardDraw) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMoonCardUpgradesThresholdRelic) {
    if ($OriginalMoonCardUpgradesCostRelic -or $OriginalMoonCardUpgradesAttackRelic -or $OriginalMoonCardUpgradesHealingRelic -or
        $OriginalMoonCardUpgradesPhaseHealRelic -or $OriginalMoonCardUpgradesPhaseEnergyRelic -or
        $OriginalMoonCardUpgradesHandPowerRelic -or $OriginalMoonCardUpgradesStatusRelic -or $OriginalMoonCardUpgradesLiveRelics) {
        throw 'Use separate paid relic composition controls.'
    }
    $OriginalMoonCardUpgradesLunacy = $true
}
if ($OriginalMoonCardUpgradesHealingRelic -and ($OriginalMoonCardUpgradesAttackRelic -or $OriginalMoonCardUpgradesCostRelic)) { throw 'Use separate paid relic composition controls.' }
if ($OriginalMoonCardUpgradesPhaseEnergyRelic) {
    if ($OriginalMoonCardUpgradesPhaseHealRelic -or $OriginalMoonCardUpgradesHealingRelic -or $OriginalMoonCardUpgradesAttackRelic -or $OriginalMoonCardUpgradesCostRelic) { throw 'Use separate paid relic composition controls.' }
    $OriginalMoonCardUpgradesLunacy = $true
}
if ($OriginalMoonCardUpgradesHandPowerRelic) {
    if ($OriginalMoonCardUpgradesPhaseEnergyRelic -or $OriginalMoonCardUpgradesPhaseHealRelic -or $OriginalMoonCardUpgradesHealingRelic -or $OriginalMoonCardUpgradesAttackRelic -or $OriginalMoonCardUpgradesCostRelic) { throw 'Use separate paid relic composition controls.' }
    $OriginalMoonCardUpgradesLunacy = $true
}
if ($OriginalMoonCardUpgradesStatusRelic) {
    if ($OriginalMoonCardUpgradesHandPowerRelic -or $OriginalMoonCardUpgradesPhaseEnergyRelic -or $OriginalMoonCardUpgradesPhaseHealRelic -or $OriginalMoonCardUpgradesHealingRelic -or $OriginalMoonCardUpgradesAttackRelic -or $OriginalMoonCardUpgradesCostRelic) { throw 'Use separate paid relic composition controls.' }
    $OriginalMoonCardUpgradesLunacy = $true
}
if ($OriginalMoonCardUpgradesHealingRelic) { $OriginalMoonCardUpgradesLunacy = $true }
if ($OriginalMoonCardUpgradesPhaseHealRelic) {
    if ($OriginalMoonCardUpgradesHealingRelic -or $OriginalMoonCardUpgradesAttackRelic -or $OriginalMoonCardUpgradesCostRelic) { throw 'Use separate paid relic composition controls.' }
    $OriginalMoonCardUpgradesLunacy = $true
}
if ($OriginalMoonCardUpgradesAttackRelic -and $OriginalMoonCardUpgradesCostRelic) { throw 'Use separate paid relic composition controls.' }
if ($OriginalMoonCardUpgradesAttackRelic -or $OriginalMoonCardUpgradesCostRelic) { $OriginalMoonCardUpgradesLunacy = $true }
if ($OriginalMoonCardUpgradesLunacy) { $OriginalMoonCardUpgradesRoomMask = $true }
if ($OriginalMoonCardUpgradesRoomMask) { $OriginalMoonCardUpgrades = $true }
if ($OriginalMoonCardUpgradesLiveRelics) { $OriginalMoonCardUpgrades = $true }
if ($OriginalMoonCardUpgrades) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalRoomStatusDamage) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalCorruptionDamage) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalXStatusCards) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalXBanishedSpike) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalXLunaSpike) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalXStygianSpike) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalXWurmkinSpike) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMineCollapse) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalImpOlate) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPyreshot) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalRetch) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalTunedGearRelic) { $SpawnStatusRelics = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalEggHatchRelic) { $SpawnStatusRelics = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalEggTransformation) { $SpawnStatusRelics = $true; $Policy = 'units-spells-and-junk'; $PhysicalSpawnPoints = $true }
if ($OriginalEggCard -or $OriginalEggCardDelayed) { $Policy = 'units-spells-and-junk'; $PhysicalSpawnPoints = $true }
if ($OriginalChicotRelic) { $SpawnStatusRelics = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSpawnCombatRelics) { $SpawnStatusRelics = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStealthWaxersRelic) { $SpawnStatusRelics = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalTeamSpawnStatusRelic) { $SpawnStatusRelics = $true; $SpawnStatusRelicsClones = $true; $Policy = 'units-spells-and-junk' }
if ($RoomCapacityAttachment) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($PermanentConsumeHandUpgrades -or $PermanentConsumeOverTemporary) { $HandUpgrades = $true; $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($GenerationPermanentConsume) { $Generation = $true; $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($TypedDraw) { $BranchCardMasks = $true; $BattleRelicUpgrades = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalUnitRelicBatch -or $OriginalEndlessReturn) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($AllUnitsMultistrikeMutator) { $BattleRelicUpgrades = $true; $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStingRelicBatch -or $OriginalDeployableRelic) { $BattleRelicUpgrades = $true; $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStatusRelicBatch -or $OriginalStatusRelicBatchBurnout) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMagnitudeRelicBatch) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalRoomStatusSpellsFullBattle -and -not $OriginalRoomStatusSpells) {
    throw 'OriginalRoomStatusSpellsFullBattle requires OriginalRoomStatusSpells.'
}
if ($WithOriginalStatusMagnitudeRelics -and -not $OriginalTargetedStatusSpells) {
    throw 'WithOriginalStatusMagnitudeRelics requires OriginalTargetedStatusSpells.'
}
if ($PSBoundParameters.ContainsKey('OriginalOpeningSpellIds')) {
    $OriginalOpeningSpellIds = @($OriginalOpeningSpellIds | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() })
    if ($OriginalOpeningSpellIds.Count -lt 1 -or $OriginalOpeningSpellIds.Count -gt 5 -or
        @($OriginalOpeningSpellIds | Where-Object { $_ -notmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' }).Count -ne 0 -or
        @($OriginalOpeningSpellIds | Select-Object -Unique).Count -ne $OriginalOpeningSpellIds.Count) {
        throw 'OriginalOpeningSpellIds requires one to five distinct native card UUIDs.'
    }
}
if ($PSBoundParameters.ContainsKey('OriginalOpeningUnitIds')) {
    $OriginalOpeningUnitIds = @($OriginalOpeningUnitIds | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() })
    if ($OriginalOpeningUnitIds.Count -lt 1 -or $OriginalOpeningUnitIds.Count -gt 4 -or
        @($OriginalOpeningUnitIds | Where-Object { $_ -notmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' }).Count -ne 0 -or
        @($OriginalOpeningUnitIds | Select-Object -Unique).Count -ne $OriginalOpeningUnitIds.Count) {
        throw 'OriginalOpeningUnitIds requires one to four distinct native card UUIDs.'
    }
}
if ($UseOpeningUnitAbilities -and !$OriginalOpeningUnitIds.Count) {
    throw 'UseOpeningUnitAbilities requires OriginalOpeningUnitIds.'
}
if ($OpeningUnitRoomCorruption -and !$UseOpeningUnitAbilities) {
    throw 'OpeningUnitRoomCorruption requires UseOpeningUnitAbilities.'
}
if ($PSBoundParameters.ContainsKey('OriginalOpeningRelicIds')) {
    $OriginalOpeningRelicIds = @($OriginalOpeningRelicIds | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() })
    if (!$OriginalOpeningRelicIds.Count -or @($OriginalOpeningRelicIds | Where-Object { $_ -notmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' }).Count -ne 0 -or
        @($OriginalOpeningRelicIds | Select-Object -Unique).Count -ne $OriginalOpeningRelicIds.Count) {
        throw 'OriginalOpeningRelicIds requires distinct native collectible relic UUIDs.'
    }
}
if ($PSBoundParameters.ContainsKey('OriginalOpeningRelicRosterIds')) {
    $OriginalOpeningRelicRosterIds = @($OriginalOpeningRelicRosterIds | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() })
    if (!$OriginalOpeningRelicRosterIds.Count -or @($OriginalOpeningRelicRosterIds | Where-Object { $_ -notmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' }).Count -or
        @($OriginalOpeningRelicRosterIds | Select-Object -Unique).Count -ne $OriginalOpeningRelicRosterIds.Count) {
        throw 'OriginalOpeningRelicRosterIds requires distinct native collectible relic UUIDs.'
    }
}
if ($OriginalOpeningPassiveRelicsFullBattle -and !$OriginalOpeningPassiveRelics) {
    throw 'OriginalOpeningPassiveRelicsFullBattle requires OriginalOpeningPassiveRelics.'
}
if ($OriginalOpeningRelicRosterNativeRng -and !$OriginalOpeningRelicRosterIds.Count) {
    throw 'OriginalOpeningRelicRosterNativeRng requires OriginalOpeningRelicRosterIds.'
}
if ($OriginalStatusMagnitudeWitness -or $OriginalStatusMagnitudeMoonWitness -or $OriginalRoomStatusSpells -or $OriginalTargetedStatusSpells -or $OriginalOpeningSpellIds.Count -or $OriginalOpeningUnitIds.Count -or $OriginalOpeningRelicIds.Count -or $OriginalOpeningPhaseRelics -or $OriginalOpeningRelicRosterIds.Count -or $OriginalOpeningPassiveRelics) {
    $allowed = @('OriginalStatusMagnitudeWitness', 'OriginalStatusMagnitudeMoonWitness', 'OriginalRoomStatusSpells', 'OriginalTargetedStatusSpells', 'OriginalOpeningSpellIds', 'OriginalOpeningUnitIds', 'OriginalOpeningRelicIds', 'OriginalOpeningPhaseRelics', 'OriginalOpeningRelicRosterIds', 'OriginalOpeningPassiveRelics', 'BinaryCapture', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild',
        'OriginalRoomStatusSpellsFullBattle', 'WithOriginalStatusMagnitudeRelics', 'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if ($OriginalOpeningSpellIds.Count -or $OriginalOpeningUnitIds.Count) { $allowed += 'InputProfile' }
    if ($OriginalOpeningUnitIds.Count) { $allowed += 'UseOpeningUnitAbilities', 'OpeningUnitRoomCorruption' }
    if ($OriginalOpeningPassiveRelics) { $allowed += 'OriginalOpeningPassiveRelicsFullBattle' }
    if ($OriginalOpeningRelicRosterIds.Count) { $allowed += 'OriginalOpeningRelicRosterNativeRng' }
    $modes = @($OriginalStatusMagnitudeWitness, $OriginalStatusMagnitudeMoonWitness, $OriginalRoomStatusSpells, $OriginalTargetedStatusSpells, ($OriginalOpeningSpellIds.Count -gt 0), ($OriginalOpeningUnitIds.Count -gt 0), ($OriginalOpeningRelicIds.Count -gt 0), $OriginalOpeningPhaseRelics, ($OriginalOpeningRelicRosterIds.Count -gt 0), $OriginalOpeningPassiveRelics) | Where-Object { $_ }
    if (!$BinaryCapture -or @($modes).Count -ne 1 -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'Original opening and status witness modes require separate first-battle binary captures.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalDecayRelicBatch) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalResourceRelicBatch) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($PyreResourceRefresh) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalFloorCapacityRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($Mageblade -or $OriginalMagebladeMagnitudeRelic) { $BranchCardMasks = $true; $BattleRelicUpgrades = $true; $Policy = 'units-and-junk' }
if ($OriginalCardPlayMagicPower) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalTwoChargesOnCardConsumed) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalChanceForSpellWeakness) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalChanceToCleanse) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalExtraFeedTrigger) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalSummonWithAvarice) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalCheaperSpellCost) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalFirstCardCost) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalDiscountedFlicker -or $OriginalDiscountedInferno) {
    $discountedSpell = if ($OriginalDiscountedInferno) { 'Inferno' } else { 'Flicker' }
    $allowed = @("OriginalDiscounted$discountedSpell", 'BinaryCapture', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild',
        'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (!$BinaryCapture -or $NativeWorker -lt 2 -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'Original discounted spell copy requires a separate isolated first-battle binary capture.'
    }
    $PrimaryClan = 'Hellhorned'; $SecondaryClan = 'Awoken'
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $SettleCardAnimations = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalArmoredUnitRecall) {
    $allowed = @('OriginalArmoredUnitRecall', 'BinaryCapture', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild',
        'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (!$BinaryCapture -or $NativeWorker -lt 2 -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'Original armored unit recall requires a separate isolated first-battle binary capture.'
    }
    $PrimaryClan = 'Hellhorned'; $SecondaryClan = 'Awoken'
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $SettleCardAnimations = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalRebalanceValor) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalCardDrawOnCardPlay) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDominionMothersRemnantWitness) {
    $witnessArguments = @('OriginalDominionMothersRemnantWitness', 'BinaryCapture', 'NativeWorker',
        'NativeBuildRoot', 'SkipBuild', 'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $witnessArguments }).Count) {
        throw 'Original Dominion paid-copy witness requires an isolated stock opening and binary capture.'
    }
    $OriginalMothersRemnant3Relic = $true
    $PhysicalSpawnPoints = $true
}
if ($OriginalCopyFirstSpellPlayed -or $OriginalCopyFirstConsumePlayed -or $OriginalCopyConsumedCard -or $OriginalMothersRemnant3Relic -or $OriginalTribouletRelic -or $OriginalCooldownOnDamageRelic -or $OriginalMonsterSpellTargeting) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalFunguyDeckScalingDoubleUnits) {
    if (-not $BinaryCapture -or $InputProfile) { throw 'Original Funguy deck scaling with DoubleUnits requires a fresh binary capture.' }
    $OriginalFunguyDeckScaling = $true
}
if ($OriginalFunguyDeckScaling) { $PhysicalSpawnPoints = $true; $Policy = 'no-cards' }
if ($OriginalCardDrawOnHeal) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalBrokenRailRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalHephsBlueprints -or $OriginalHephsEquipmentPool) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalHephsEquipmentPool -and ($OriginalHephsBlueprints -or $InputProfile -or -not $BinaryCapture)) {
    throw 'OriginalHephsEquipmentPool requires a fresh battle and binary capture.'
}
if ($OriginalChangedTempUpgradeRelics) {
    if (-not $BinaryCapture) { throw 'OriginalChangedTempUpgradeRelics requires binary capture.' }
    $BranchCardMasks = $true
}
if ($OriginalPriorityRelicBattle) {
    $priorityRelicArguments = @('OriginalPriorityRelicBattle', 'NativeWorker', 'NativeBuildRoot', 'GameSpeed',
        'TimeoutSeconds', 'SkipBuild', 'BinaryCapture', 'Verbose', 'Debug', 'ErrorAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $priorityRelicArguments }).Count) {
        throw 'OriginalPriorityRelicBattle requires a fresh isolated battle and binary capture.'
    }
    $Policy = 'units-and-junk'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true
}
if ($OriginalAffordableNonPlayable) {
    if (-not $BinaryCapture) { throw 'OriginalAffordableNonPlayable requires binary capture.' }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $Policy = 'units-and-junk'
}
if ($LifemotherDebuffsWholeBattle -and -not $OriginalLifemotherDebuffs) {
    throw 'LifemotherDebuffsWholeBattle requires OriginalLifemotherDebuffs.'
}
if ($LifemotherInfestedWholeBattle -and -not $OriginalLifemotherInfestedObservation) {
    throw 'LifemotherInfestedWholeBattle requires OriginalLifemotherInfestedObservation.'
}
if ($LifemotherInfestedChamberBattle -and -not $LifemotherInfestedWholeBattle) {
    throw 'LifemotherInfestedChamberBattle requires LifemotherInfestedWholeBattle.'
}
if ($IndulgentTrampleWholeBattle) { $IndulgentTrampleCasting = $true }
if ($IndulgentTrampleCasting -and -not ($OriginalIndulgentCapacityBattle -or $OriginalIndulgentGorgeOnSlay)) {
    throw 'IndulgentTrampleCasting requires an original Indulgent variant with Trample.'
}
if ($PSBoundParameters.ContainsKey('OriginalUnrulyVariant') -and -not $OriginalUnrulyBattle) {
    throw 'OriginalUnrulyVariant requires OriginalUnrulyBattle.'
}
if ($OriginalDutifulBurstBattle -and $OriginalDutifulVariant) {
    throw 'Choose a single Dutiful variant.'
}
$originalDutifulBattle = $OriginalDutifulBurstBattle -or $OriginalDutifulVariant
$originalSoulSaviorVariant = $OriginalUnrulyVariant
$additionalSoulSaviorCases = @($originalDutifulBattle, $OriginalIndulgentTitanskinBattle, $OriginalIndulgentCapacityBattle, $OriginalIndulgentGorgeOnSlay,
    $OriginalLifemotherReanimateBattle, $OriginalLifemotherInfestedObservation, $OriginalLifemotherDebuffs) |
    Where-Object { $_ }
if (@($additionalSoulSaviorCases).Count) {
    if ($OriginalUnrulyBattle -or $OriginalUnrulyWitness -or @($additionalSoulSaviorCases).Count -gt 1) {
        throw 'Choose a single Soul Savior battle or component.'
    }
    $OriginalUnrulyBattle = $true
    $originalSoulSaviorVariant = if ($OriginalDutifulBurstBattle) { 'DutifulBurst' }
        elseif ($OriginalDutifulVariant -eq 'Armor') { 'DutifulArmor' }
        elseif ($OriginalIndulgentTitanskinBattle) { 'IndulgentTitanskin' }
        elseif ($OriginalIndulgentCapacityBattle) { 'IndulgentCapacity' }
        elseif ($OriginalIndulgentGorgeOnSlay) { 'IndulgentGorgeOnSlay' }
        elseif ($OriginalLifemotherReanimateBattle) { 'LifemotherReanimate' }
        elseif ($OriginalLifemotherInfestedObservation) { 'LifemotherInfested' }
        elseif ($OriginalLifemotherDebuffs) { 'LifemotherDebuffs' }
        else { 'DutifulAscendDescend' }
    if ($OriginalDutifulVariant -eq 'Armor') {
        $SettleCardAnimations = $true
        $SettleDeathDissolves = $true
    }
}
if ($OriginalUnrulyWitness -or $OriginalUnrulyBattle) {
    $unrulyMode = if ($OriginalDutifulBurstBattle) { 'OriginalDutifulBurstBattle' }
        elseif ($originalDutifulBattle) { 'OriginalDutifulVariant' }
        elseif ($OriginalIndulgentTitanskinBattle) { 'OriginalIndulgentTitanskinBattle' }
        elseif ($OriginalIndulgentCapacityBattle) { 'OriginalIndulgentCapacityBattle' }
        elseif ($OriginalIndulgentGorgeOnSlay) { 'OriginalIndulgentGorgeOnSlay' }
        elseif ($OriginalLifemotherReanimateBattle) { 'OriginalLifemotherReanimateBattle' }
        elseif ($OriginalLifemotherInfestedObservation) { 'OriginalLifemotherInfestedObservation' }
        elseif ($OriginalLifemotherDebuffs) { 'OriginalLifemotherDebuffs' }
        elseif ($OriginalUnrulyBattle) { 'OriginalUnrulyBattle' } else { 'OriginalUnrulyWitness' }
    $soulSaviorDistance = if ($originalDutifulBattle) { 0 }
        elseif ($OriginalIndulgentTitanskinBattle -or $OriginalIndulgentCapacityBattle -or $OriginalIndulgentGorgeOnSlay) { 1 }
        elseif ($OriginalLifemotherReanimateBattle -or $OriginalLifemotherInfestedObservation -or $OriginalLifemotherDebuffs) { 4 } else { 2 }
    $unrulyArguments = @($unrulyMode, 'InputProfile', 'BattleDistance', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds',
        'BinaryCapture', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction', 'OriginalUnrulyVariant')
    if ($OriginalLifemotherDebuffs) { $unrulyArguments += 'LifemotherDebuffsWholeBattle' }
    if ($OriginalLifemotherInfestedObservation) { $unrulyArguments += @('LifemotherInfestedWholeBattle', 'LifemotherInfestedChamberBattle') }
    if ($controlledLifemotherBranch) { $unrulyArguments += 'UnsupportedBranchInput' }
    if ($IndulgentTrampleCasting) { $unrulyArguments += 'IndulgentTrampleCasting' }
    if ($IndulgentTrampleWholeBattle) { $unrulyArguments += 'IndulgentTrampleWholeBattle' }
    if (-not ($BinaryCapture -and $InputProfile) -or $BattleDistance -ne $soulSaviorDistance -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $unrulyArguments }).Count) {
        throw 'Original Soul Savior battle requires an isolated matching BattleIntro and binary capture.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    if ($IndulgentTrampleCasting) { $OuterBossPhases = $true }
    if ($OriginalUnrulyBattle) {
        $OuterBossTurns = -not $OriginalLifemotherDebuffs -or $LifemotherDebuffsWholeBattle
        $OuterBossBirth = $OuterBossTurns
        $Policy = 'units-spells-and-junk'
    } else {
        $Policy = 'no-cards'
    }
}
if ($OriginalSpurned -and (-not $BinaryCapture -or -not $InputProfile -or $BattleDistance -ne 3 -or $PlayerAdvisor -or $Planner -or $OriginalSpurnedChallenge -eq 3)) {
    throw 'OriginalSpurned requires an isolated Ring 4 BattleIntro checkpoint and binary capture.'
}
if ($OriginalSpurnedBattle) {
    if (-not $BinaryCapture -or -not $InputProfile -or $BattleDistance -ne 3 -or
        $PlayerAdvisor -or $Planner -or $Advisor -or $RollingAdvice -or $RollingInput -or $OriginalSpurned) {
        throw 'OriginalSpurnedBattle requires an isolated Ring 4 BattleIntro checkpoint and binary capture without other play or component modes.'
    }
    $PhysicalSpawnPoints = $true
    $OuterBossTurns = $true
    $OuterBossBirth = $true
    $BranchCardMasks = $true
    $Policy = 'units-spells-and-junk'
} elseif (-not $OriginalSpurned -and $PSBoundParameters.ContainsKey('OriginalSpurnedChallenge')) {
    throw 'OriginalSpurnedChallenge requires OriginalSpurned or OriginalSpurnedBattle.'
}
if ($OriginalSpurnedRetainPiles -and (-not $OriginalSpurnedBattle -or $OriginalSpurnedChallenge -ne 3)) {
    throw 'OriginalSpurnedRetainPiles requires OriginalSpurnedBattle with OriginalSpurnedChallenge 3.'
}
if ($OriginalRageOnBurnoutStackLoss) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPyreRevenge) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalExtractForEmberAndEchos) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalCarriageJack) { $Policy = 'units-and-junk' }
if ($OriginalFirstRoomAttachment) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalStartRoomAttachment -or $OriginalStartRoomAttachmentFloor2 -or $OriginalStartRoomAttachmentFloor3) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalInstalledInfernoRooms) {
    if ($OriginalStartRoomAttachment -or $OriginalStartRoomAttachmentFloor2 -or $OriginalStartRoomAttachmentFloor3 -or
        $InfernoRoom -or $Planner -or $Advisor -or $PlayerAdvisor -or $BattleDistance -ne 0) {
        throw 'Original installed Inferno rooms require a separate first-battle test.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($UnplayedCardTrigger) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($UnplayedCardEffects) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalRoomEntryStatusRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMoonPhaseEnergyRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($MoonHealCallbacks) { $OriginalMoonPhaseHealRelic = $true }
if ($RemovedStatusScaling) { $UnitUpgradeScaling = $true; $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($TowerCorruptionCallbacks) { $CorruptionKeeperTrigger = $true }
if ($NullAbility) { $AbilityActivation = $true; $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMoonPhaseHealRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMoonPhaseStatusRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalCardAttackRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalBalatroEventCavendish) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalUpgradeCountRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalHealingPowerRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStartCombatEnergyRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStartCombatHoardRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalForgeConservationRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalOpeningCorruptionRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSpellPlayThresholdRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalCombatTriggerRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalConduitRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalEquipmentGrowthRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalHealthChoiceRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalAfterDrawGenerationRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($CampaignDraftCalibration) { $BranchCardMasks = $true }
if ($OriginalAddSnackOnKill) {
    $BranchCardMasks = $true
    if (-not $PSBoundParameters.ContainsKey('Policy')) { $Policy = 'units-spells-and-junk' }
    if ($Policy -notin @('units-and-junk', 'units-spells-and-junk')) {
        throw 'Original AddSnackOnKill requires a model-driven card policy so recorded actions remain searchable.'
    }
}
if ($OriginalFinalEndingArtifact) {
    $BranchCardMasks = $true
    if (-not $PSBoundParameters.ContainsKey('Policy')) { $Policy = 'units-spells-and-junk' }
    if ($Policy -notin @('units-and-junk', 'units-spells-and-junk')) {
        throw 'Original FinalEndingArtifact requires a model-driven card policy so recorded actions remain searchable.'
    }
}
if ($OriginalBalatroEventYorick) {
    $BranchCardMasks = $true
    if (-not $PSBoundParameters.ContainsKey('Policy')) { $Policy = 'units-spells-and-junk' }
    if ($Policy -notin @('units-and-junk', 'units-spells-and-junk')) {
        throw 'Original BalatroEventYorick requires a model-driven card policy so recorded actions remain searchable.'
    }
}
if ($OriginalBalatroEventCavendish) {
    $BranchCardMasks = $true
    if (-not $PSBoundParameters.ContainsKey('Policy')) { $Policy = 'units-spells-and-junk' }
    if ($Policy -notin @('units-and-junk', 'units-spells-and-junk')) {
        throw 'Original BalatroEventCavendish requires a model-driven card policy so card modifiers remain searchable.'
    }
}
if ($OriginalGarfieldBoxRandomCard) {
    $BranchCardMasks = $true
    if ($Policy -eq 'steward-once') { $Policy = 'units-and-junk' }
}
if ($OriginalPartFactory) { $Policy = 'units-spells-and-junk' }
if ($OriginalPerkeoRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($CorruptedAngelsCostOrder) { $OriginalCorruptedAngelsRelic = $true }
if ($OriginalCorruptedAngelsRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalBigDamageFromManyMorsels) {
    $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $SettleDeathDissolves = $true; $SettleCardAnimations = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalDamageOnFloorTransition) { $Bump = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPyregelOnAscend) { $Bump = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalEarlyDiscardEnergy) { $BranchCardMasks = $true; $HandRemoval = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalUnitResourceRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalOpeningDrawRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalTurnDrawRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDeckTurnDrawRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalCardPlayDamageRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalConsumeDamageRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalEatenDamageRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalMoreCapacityRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalElleTier) {
    if ($PlayerAdvisor -or $Planner -or $Advisor -or $DotNetPlanner -or $InputProfile -or $BattleDistance -ne 0 -or
        $OriginalRandomRoomCapacityMutator -or $OriginalPyreCapacityCarryover -or $OriginalMagicPowerPerGold -or $OriginalShowtimeTier -or
        $OriginalTurnEndBump -or $OriginalSmallDeckDamage -or $OriginalBeeziebubTier -or $OriginalGoldieTier) {
        throw 'Original Elle calibration requires a fresh isolated first battle with fixed controls.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalMollisCycleOfLife) {
    if ($PlayerAdvisor -or $Planner -or $Advisor -or $DotNetPlanner -or $BattleDistance -ne 0 -or
        $OriginalBeeziebubTier -or $OriginalGoldieTier -or $OriginalElleTier -or $OriginalJuiceUpgrades) {
        throw 'Original Mollis requires an isolated first battle with its own native Soul assignment.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalFullCostReduction -or $OriginalFecundityOnCast) {
    $scenarioFlag = if ($OriginalFecundityOnCast) { 'OriginalFecundityOnCast' } else { 'OriginalFullCostReduction' }
    $allowed = @($scenarioFlag, 'BinaryCapture', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild',
        'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (!$BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw "$scenarioFlag requires a separate first-battle binary observation."
    }
    if ($OriginalFecundityOnCast -and $NativeWorker -lt 2) {
        throw 'OriginalFecundityOnCast requires an explicitly assigned isolated native worker.'
    }
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    if ($OriginalFecundityOnCast) { $SettleCardAnimations = $true }
    $Policy = 'units-spells-and-junk'
}
if ($OriginalMollisShelterObservation) {
    $allowed = @('OriginalMollisShelterObservation', 'BinaryCapture', 'NativeWorker', 'NativeBuildRoot', 'SkipBuild',
        'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (!$BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'Original Mollis Shelter requires a separate first-battle binary observation.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalGoldieTier) {
    if ($PlayerAdvisor -or $Planner -or $Advisor -or $DotNetPlanner -or $InputProfile -or $BattleDistance -ne 0 -or
        $OriginalRandomRoomCapacityMutator -or $OriginalPyreCapacityCarryover -or $OriginalMagicPowerPerGold -or $OriginalShowtimeTier -or
        $OriginalTurnEndBump -or $OriginalSmallDeckDamage -or $OriginalBeeziebubTier) {
        throw 'Original Goldie calibration requires a fresh isolated first battle with fixed controls.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalBeeziebubTier) {
    if ($PlayerAdvisor -or $Planner -or $Advisor -or $DotNetPlanner -or $InputProfile -or $BattleDistance -ne 0 -or
        $OriginalRandomRoomCapacityMutator -or $OriginalPyreCapacityCarryover -or $OriginalMagicPowerPerGold -or $OriginalShowtimeTier -or
        $OriginalTurnEndBump -or $OriginalSmallDeckDamage -or $OriginalSmeltedTreasure) {
        throw 'Original Beeziebub calibration requires a fresh isolated first battle with fixed controls.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalSmallDeckDamage) {
    if ($PlayerAdvisor -or $Planner -or $Advisor -or $DotNetPlanner -or $InputProfile -or $BattleDistance -ne 0 -or
        $OriginalRandomRoomCapacityMutator -or $OriginalPyreCapacityCarryover -or $OriginalMagicPowerPerGold -or $OriginalShowtimeTier -or $OriginalTurnEndBump) {
        throw 'Original small-deck damage calibration requires a fresh isolated first battle.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-and-junk'
}
if ($OriginalTurnEndBump) {
    if ($PlayerAdvisor -or $Planner -or $Advisor -or $DotNetPlanner -or $InputProfile -or $BattleDistance -ne 0 -or
        $OriginalRandomRoomCapacityMutator -or $OriginalPyreCapacityCarryover -or $OriginalMagicPowerPerGold -or $OriginalShowtimeTier) {
        throw 'Original turn-end movement calibration requires a fresh isolated first battle with fixed deployment controls.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-and-junk'
}
if ($OriginalShowtimeTier) {
    if ($PlayerAdvisor -or $Planner -or $Advisor -or $DotNetPlanner -or $InputProfile -or $BattleDistance -ne 0 -or
        $OriginalRandomRoomCapacityMutator -or $OriginalPyreCapacityCarryover -or $OriginalMagicPowerPerGold) {
        throw 'Original Showtime calibration requires a fresh isolated first battle with fixed deployment controls.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-and-junk'
}
if ($OriginalMagicPowerPerGold) {
    if ($PlayerAdvisor -or $Planner -or $Advisor -or $DotNetPlanner -or $InputProfile -or $BattleDistance -ne 0 -or
        $OriginalRandomRoomCapacityMutator -or $OriginalPyreCapacityCarryover -or $OriginalSmeltedTreasure) {
        throw 'Original gold-to-power calibration requires a fresh isolated first battle with fixed deployment controls.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-spells-and-junk'
}
if ($OriginalPyreCapacityCarryover -and ($OriginalRandomRoomCapacityMutator -or $InputProfile -or $BattleDistance -ne 0)) {
    throw 'Pyre capacity carryover selects one original Pyre in a fresh isolated run.'
}
if ($OriginalRandomRoomCapacityMutator -or $OriginalPyreCapacityCarryover) {
    if ($PlayerAdvisor -or $Planner -or $Advisor -or $DotNetPlanner) {
        throw 'Opening room capacity calibration uses three fixed deployment actions.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $SettleCardAnimations = $true
    $SettleDeathDissolves = $true
    $Policy = 'units-and-junk'
}
if ($OriginalBurnoutDamageRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalHealDamageRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalKillAttackRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalChanceToSilenceRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalFreezeReduceCostRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalRandomFreezeRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalRandomHandUpgradeRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalStartTurnPropagationRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalMooncycleFaeRelic) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalRandomDrawCostRelic) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalSuppressExhaustRelic) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalExpensiveCardUpgradeRelic) { $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($OriginalWolosBloodletterRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalCardTypeSequenceRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalWhelpCooldownRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalSpawnRetreatRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalGrosMichelRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalBoneDogRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalDecayDeathRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($ShroudSpikeFeeding) { $ForcedFeeding = $true }
if ($ForcedFeeding) { $CardBackedFeeding = $true }
if ($CardBackedFeeding) { $OriginalOpeningMorselsRelic = $true }
if ($OriginalOpeningMorselsRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalOpeningForsakenTrial) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalOpeningSpikeRocksTrial) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalOpeningDeckSpawnRelic) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-and-junk' }
if ($OriginalUnitPhaseUpgradeRelics) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSoloUnitUpgradeRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalFrontRoomHealthUpgradeRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalChampionStartTurnHealRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalNimsOathRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalJudgesScalesRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalFirstImpBonusRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMoonPhaseRoomsGainMagicPowerRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPropagateOnStatusEffectAppliedRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalNoUpgradeCardCostRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalPyreHealthCardCostRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalNullRelic -or $OriginalNullRelicBaseline) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalRelicCountAttack) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalMoreSpikes) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($HalfHealthBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($DamageReactionBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($DamageThresholdDrawBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($DevotionDamageBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($TenaciousBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($DevotionLateSpawnBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($ChainedStatusCalibration) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($ChainedBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($ChainedRemoteQueue) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($CelebrateHealthBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($DamagedFloorEnergyBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($DevotionSpawnBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($DevoteBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($FloorDamageBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($RelentlessBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($ZealHordeBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($HordeMaximumBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($LethalMaximumBattle) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalDeathwishAttack) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalStealthSlay) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalUnitUpgradeTriggerRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalTriggerRelicBatchStationaryReserve) {
    $allowed = @('OriginalTriggerRelicBatchStationaryReserve', 'BinaryCapture', 'NativeWorker', 'NativeBuildRoot',
        'SkipBuild', 'GameSpeed', 'TimeoutSeconds', 'Verbose', 'Debug', 'ErrorAction')
    if (-not $BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $allowed }).Count) {
        throw 'OriginalTriggerRelicBatchStationaryReserve requires the isolated binary trigger relic scenario.'
    }
    $OriginalTriggerRelicBatchStationary = $true
}
if ($OriginalTriggerRelicBatch -or $OriginalTriggerRelicBatchStationary -or $OriginalFusedPyreshard -or $OriginalLifecycleRelicBatch) {
    $BranchCardMasks = $true
    if (-not $OriginalTriggerRelicBatchStationary -or $OriginalTriggerRelicBatchStationaryReserve) {
        $PhysicalSpawnPoints = $true; $SettleDeathDissolves = $true; $SettleCardAnimations = $true
    }
    $Policy = 'units-spells-and-junk'
}
if ($ConditionalBattleRelicUpgrades) { $BattleRelicUpgrades = $true }
if ($RelicCardStatusUpgrades) { $BattleRelicUpgrades = $true }
if ($RelicCardPiercingUpgrades) { $BattleRelicUpgrades = $true }
if ($RelicCardSelfPurgeUpgrades) { $BattleRelicUpgrades = $true }
if ($RelicCardExhaustUpgrades) { $BattleRelicUpgrades = $true; $Policy = 'units-spells-and-junk' }
if ($RelicCardEphemeralUpgrades) { $BattleRelicUpgrades = $true; $Policy = 'units-spells-and-junk' }
if ($RelicCardHealthUpgrades) { $BattleRelicUpgrades = $true; $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($RelicCardUnhealedHealthUpgrades) { $BattleRelicUpgrades = $true; $Policy = 'units-spells-and-junk' }
if ($RelicCardAbilityUpgrades) { $BattleRelicUpgrades = $true }
if ($RelicCardTriggerUpgrades) { $BattleRelicUpgrades = $true }
if ($RelicCardCastTriggerUpgrades) { $BattleRelicUpgrades = $true; $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($RelicCardCastTriggerUnitUpgrades) { $BattleRelicUpgrades = $true; $BranchCardMasks = $true; $Policy = 'units-and-junk' }
if ($RelicCardReplacementUpgrades) { $BattleRelicUpgrades = $true }
if ($MixedCardlessRelicOrder) { $SpawnStatusRelicsClones = $true }
if ($DamageOverflow) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($BattleRelicUpgrades -or $SpawnStatusRelicsClones -or $OriginalRelicBatch -or $OriginalStingRelicBatch -or $OriginalDeployableRelic) { $BranchCardMasks = $true }
if ($SpawnStatusRelicsClones) { $SpawnStatusRelics = $true; $UnitClone = $true }
if ($EnchantmentWorld) { $EnchantmentCombat = $true }
if ($RelentlessOnly) {
    $relentlessArguments = @('RelentlessOnly', 'Policy', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'BinaryCapture', 'CaptureJson', 'SkipBuild',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction', 'InformationAction', 'ProgressAction', 'ErrorVariable', 'WarningVariable',
        'InformationVariable', 'OutVariable', 'OutBuffer', 'PipelineVariable')
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $relentlessArguments }).Count) { throw 'Relentless requires an isolated component mode.' }
    $Policy = 'steward-once'; $BranchCardMasks = $true
}
if ($DevotionOnly) {
    $devotionArguments = @('DevotionOnly', 'Policy', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'BinaryCapture', 'CaptureJson', 'SkipBuild',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction', 'InformationAction', 'ProgressAction', 'ErrorVariable', 'WarningVariable',
        'InformationVariable', 'OutVariable', 'OutBuffer', 'PipelineVariable')
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $devotionArguments }).Count) { throw 'Devotion requires an isolated component mode.' }
    $Policy = 'steward-once'; $BranchCardMasks = $true
}
if ($ZealStatusOnly -or $ZealHordeOnly -or $HordeMaximumOnly) {
    $zealArguments = @('ZealStatusOnly', 'ZealHordeOnly', 'HordeMaximumOnly', 'Policy', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'BinaryCapture', 'CaptureJson', 'SkipBuild',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction', 'InformationAction', 'ProgressAction', 'ErrorVariable', 'WarningVariable',
        'InformationVariable', 'OutVariable', 'OutBuffer', 'PipelineVariable')
    if (([int][bool]$ZealStatusOnly + [int][bool]$ZealHordeOnly + [int][bool]$HordeMaximumOnly) -ne 1 -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $zealArguments }).Count) { throw 'Health/status lifecycle requires one isolated component mode.' }
    $Policy = 'steward-once'
}
if ($DamageCardPreviewExtended -and -not $DamageCardPreviewOnly) { throw 'Extended damage hovers require DamageCardPreviewOnly.' }
if ($DamageCardPreviewRandom -and (-not $DamageCardPreviewOnly -or $DamageCardPreviewExtended)) { throw 'Random damage hovers require DamageCardPreviewOnly and cannot combine with Extended.' }
if ($DamageCardPreviewCompositions -and (-not $DamageCardPreviewOnly -or $DamageCardPreviewExtended -or $DamageCardPreviewRandom)) { throw 'Damage compositions require DamageCardPreviewOnly and cannot combine with Extended or Random.' }
if ($DamageCardPreviewBoundaries -and (-not $DamageCardPreviewOnly -or $DamageCardPreviewExtended -or $DamageCardPreviewRandom -or $DamageCardPreviewCompositions)) { throw 'Damage composition boundaries require DamageCardPreviewOnly and no other damage-hover modifier.' }
if ($DamageCardPreviewHealing -and (-not $DamageCardPreviewOnly -or $DamageCardPreviewExtended -or $DamageCardPreviewRandom -or $DamageCardPreviewCompositions -or $DamageCardPreviewBoundaries)) { throw 'Healing/damage compositions require DamageCardPreviewOnly and no other damage-hover modifier.' }
if ($DamageCardPreviewGroups -and (-not $DamageCardPreviewOnly -or $DamageCardPreviewExtended -or $DamageCardPreviewRandom -or $DamageCardPreviewCompositions -or $DamageCardPreviewBoundaries -or $DamageCardPreviewHealing)) { throw 'OnCast groups require DamageCardPreviewOnly and no other damage-hover modifier.' }
if ($PSBoundParameters.ContainsKey('MaximumHealthLethalPreviewTeam') -and -not ($MaximumHealthLethalPreviewOnly -or $DamageCardPreviewOnly)) {
    throw 'A card-hover target team requires MaximumHealthLethalPreviewOnly or DamageCardPreviewOnly.'
}
if ($MaximumHealthLethalPreviewOnly -or $DamageCardPreviewOnly -or $HalfHealthLifecycleOnly -or $HalfHealthMaximumOnly -or $HalfHealthUpgradeOnly -or $HalfHealthUpgradeEffectsOnly -or $DamageReactionsOnly -or $DamageReactionRevivalOnly -or $DamageReactionFinalDeathOnly) {
    $lifecycleArguments = @('Policy', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'MaximumHealthLethalPreviewOnly', 'DamageCardPreviewOnly', 'DamageCardPreviewExtended', 'DamageCardPreviewRandom', 'DamageCardPreviewCompositions', 'DamageCardPreviewBoundaries', 'DamageCardPreviewHealing', 'DamageCardPreviewGroups', 'MaximumHealthLethalPreviewTeam', 'HalfHealthLifecycleOnly', 'HalfHealthMaximumOnly', 'HalfHealthUpgradeOnly', 'HalfHealthUpgradeEffectsOnly', 'DamageReactionsOnly', 'DamageReactionRevivalOnly', 'DamageReactionFinalDeathOnly',
        'BinaryCapture', 'CaptureJson', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction', 'InformationAction',
        'ProgressAction', 'ErrorVariable', 'WarningVariable', 'InformationVariable', 'OutVariable', 'OutBuffer', 'PipelineVariable')
    if (@($MaximumHealthLethalPreviewOnly, $DamageCardPreviewOnly, $HalfHealthLifecycleOnly, $HalfHealthMaximumOnly, $HalfHealthUpgradeOnly, $HalfHealthUpgradeEffectsOnly, $DamageReactionsOnly, $DamageReactionRevivalOnly, $DamageReactionFinalDeathOnly | Where-Object { $_ }).Count -ne 1 -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $lifecycleArguments }).Count) {
        throw 'Half-health lifecycle sampling requires one isolated component mode without other scenarios.'
    }
    $Policy = 'steward-once'
    if ($DamageReactionsOnly -or $DamageReactionRevivalOnly -or $DamageReactionFinalDeathOnly) { $PhysicalSpawnPoints = $true }
    if ($MaximumHealthLethalPreviewOnly -or $DamageCardPreviewOnly) { $PhysicalSpawnPoints = $true; $BranchCardMasks = $true }
}
if ($HalfHealthDeathwishOnly) {
    $halfHealthArguments = @('Policy', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'HalfHealthDeathwishOnly',
        'BinaryCapture', 'CaptureJson', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction', 'InformationAction',
        'ProgressAction', 'ErrorVariable', 'WarningVariable', 'InformationVariable', 'OutVariable', 'OutBuffer', 'PipelineVariable')
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $halfHealthArguments }).Count) {
        throw 'HalfHealthDeathwishOnly requires an isolated component run without other scenarios.'
    }
    $Policy = 'steward-once'
}
if ($EnchantmentCombatOnly) {
    $componentArguments = @('Policy', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'EnchantmentCombat',
        'EnchantmentCombatOnly', 'BinaryCapture', 'CaptureJson', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction',
        'WarningAction', 'InformationAction', 'ProgressAction', 'ErrorVariable', 'WarningVariable',
        'InformationVariable', 'OutVariable', 'OutBuffer', 'PipelineVariable')
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $componentArguments }).Count) {
        throw 'EnchantmentCombatOnly requires an isolated component run without other scenarios.'
    }
    $EnchantmentCombat = $true
    $Policy = 'steward-once'
}
if ($OriginalAfterDrawSpawn) {
    $spawnArguments = @('OriginalAfterDrawSpawn', 'InputProfile', 'NativeWorker', 'GameSpeed', 'SkipBuild', 'TimeoutSeconds',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction', 'InformationAction', 'ProgressAction')
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $spawnArguments }).Count) {
        throw 'OriginalAfterDrawSpawn requires an isolated first-battle capture.'
    }
    $Policy = 'units-and-junk'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true
}
if ($OriginalHoldoverGrant) {
    $holdoverArguments = @('OriginalHoldoverGrant', 'InputProfile', 'NativeWorker', 'GameSpeed', 'SkipBuild', 'TimeoutSeconds',
        'Verbose', 'Debug', 'ErrorAction', 'WarningAction', 'InformationAction', 'ProgressAction')
    if (@($PSBoundParameters.Keys | Where-Object { $_ -notin $holdoverArguments }).Count) {
        throw 'OriginalHoldoverGrant requires an isolated first-battle capture.'
    }
    $Policy = 'units-and-junk'
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
    $SettleCardAnimations = $true
}
if ($OriginalThikDeckChange -or $OriginalThikBattle) {
    $componentArguments = @('OriginalThikDeckChange', 'OriginalThikBattle', 'OriginalThikTier', 'InputProfile', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'SkipBuild',
        'ShowWindow', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction', 'InformationAction', 'ProgressAction',
        'ErrorVariable', 'WarningVariable', 'InformationVariable', 'OutVariable', 'OutBuffer', 'PipelineVariable')
    if (($OriginalThikDeckChange -and $OriginalThikBattle) -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $componentArguments }).Count) {
        throw 'Select one isolated Thik first-battle scenario.'
    }
    $BinaryCapture = $true
    $SettleCardAnimations = $true
    $Policy = if ($OriginalThikBattle) { 'units-spells-and-junk' } else { 'no-cards' }
    if ($OriginalThikBattle) { $BranchCardMasks = $true }
} elseif ($PSBoundParameters.ContainsKey('OriginalThikTier')) {
    throw 'OriginalThikTier requires an isolated Thik scenario.'
}
if ($PersistentEnchantmentRevivals) { $PersistentEnchantmentDeaths = $true }
if ($PersistentEnchantmentDeaths) { $PersistentEnchantments = $true }
if ($PersistentEnchantmentRandomPools) { $PersistentEnchantments = $true }
if ($PersistentEnchantmentSummonsFresh) { $PersistentEnchantmentSummons = $true }
if ($PersistentEnchantmentSummons) {
    if ($PersistentEnchantmentDeaths -or $PersistentEnchantmentUpgrades -or $TriggeredSummons -or $TriggeredSummonsFresh -or $TriggeredSummonsDeath -or $TriggeredSummonsEquipment -or $TriggeredSummonsEquipmentOwned -or $TriggeredSummonsRevival) {
        throw 'Choose aura child summons or source death/upgrades/standalone summons.'
    }
    $PersistentEnchantments = $true
}
if ($PersistentEnchantmentUpgrades) {
    if ($PersistentEnchantmentDeaths) { throw 'Choose aura child upgrades or source death/revival.' }
    $PersistentEnchantments = $true
}
if ($PersistentEnchantments) { $PhysicalSpawnPoints = $true }
if ($Revival -and $TriggeredSummonsRevival) { throw 'Choose standalone revival or triggered summon revival.' }
if ($TriggeredSummonsRevival) { $TriggeredSummonsEquipmentOwned = $true; $TriggeredSummonsDeath = $true }
if ($TriggerRepeats) { $ConditionalTriggers = $true }
if ($TriggeredSummonsEquipmentOwned) { $TriggeredSummonsEquipment = $true }
if ($TriggeredSummonsFresh -or $TriggeredSummonsDeath -or $TriggeredSummonsEquipment) { $TriggeredSummons = $true }
if ($TriggeredSummons -or $Revival -or $HordeMerge -or $Bump -or $UnitClone -or $UnitCopy -or $HeroCopy -or $SpawnEnchant) { $PhysicalSpawnPoints = $true }
if ($MultiSummonUpgradeUnique -or $MultiSummonUpgradeRestricted) { $MultiSummonUpgrade = $true }
if ($MultiSummonAdditionalFresh) { $MultiSummonAdditional = $true; $MultiSummonFresh = $true }
$missingFresh = $MultiSummonPoolMissingFresh -or $MultiSummonPoolAdditionalMissingFresh -or $MultiSummonPoolNoPrimaryMissingFresh -or $MultiSummonPoolNoPrimaryMissingFreshDeaths
if ($missingFresh) { $MultiSummonPool = $true; $MultiSummonFresh = $true }
if ($MultiSummonPoolNoPrimaryMissingFreshDeaths) { $MultiSummonFreshDeaths = $true }
if ($MultiSummonPoolAdditional -or $MultiSummonPoolAdditionalFresh -or $MultiSummonPoolSingletonAdditional -or $MultiSummonPoolNoPrimary) { $MultiSummonPool = $true }
if ($MultiSummonPoolAdditionalFresh) { $MultiSummonFresh = $true }
if ($MultiSummonFreshDeaths) { $MultiSummonFresh = $true }
if ($MultiSummonZero -or $MultiSummonUpgrade -or $MultiSummonFresh -or $MultiSummonAdditional -or $MultiSummonPool) { $MultiSummon = $true }
if ($EquipmentExhausted -or $EquipmentOverflow -or $EquipmentTriggers) { $Equipment = $true }
if ($StatusCallbackActions) { $StatusCallbacks = $true }
if ($StatusCallbacks) { $TriggeredStatus = $true }
if ($PurifyQueues) { $Purify = $true }
if ($IncantThresholds) { $Incant = $true }
if ($CaptureJson) { $BinaryCapture = $true }
$damagePerHpModes = @()
if ($DamagePerHp) { $damagePerHpModes += 'damage-per-hp' }
if ($DamagePerHpArmor) { $damagePerHpModes += 'damage-per-hp-armor' }
if ($DamagePerHpLastAttacker) { $damagePerHpModes += 'damage-per-hp-last-attacker' }
if ($damagePerHpModes.Count -gt 1) { throw 'Choose one DamagePerHp scenario.' }
if ($DamagePerHpAbility -and $damagePerHpModes.Count -gt 0) { throw 'Choose the unit-ability scenario separately from spell scenarios.' }
$cardRecursionModes = @($CardRecursion, $CardRecursionDiscard, $CardRecursionChoose, $CardRecursionChooseToHand, $CardRecursionChooseFilter, $CardRecursionUpgrade, $CardRecursionUpgradeToHand, $CardRecursionUpgradeChoose, $CardRecursionUpgradeFilterChoose, $CardRecursionUpgradeReplacementChoose) |
    Where-Object { $_ }
if ($cardRecursionModes.Count -gt 1) { throw 'Choose one CardRecursion scenario.' }
if ($SacrificeEffects) { $Policy = 'units-spells-and-junk' }
if ($SetHealth) { $Policy = 'units-spells-and-junk' }
if ($SoldierOfFortune) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($DamageByUnitsKilledHigherRanks) {
    if (-not $BinaryCapture -or $InputProfile -or $BattleDistance -ne 0) {
        throw 'DamageByUnitsKilledHigherRanks requires a fresh original battle and binary capture.'
    }
    $DamageByUnitsKilled = $true
    $BranchCardMasks = $true
    $PhysicalSpawnPoints = $true
}
if ($DamageByUnitsKilled) { $Policy = 'units-spells-and-junk' }
if ($TransferAttack) { $Policy = 'units-spells-and-junk' }
if ($BrainTransfer) { $Policy = 'units-spells-and-junk' }
if ($FrostChanneling) { $Policy = 'units-spells-and-junk' }
if ($TransferAttackAbility) { $Policy = 'units-spells-and-junk' }
if ($CardEffectKill -and $CardEffectKillSubtype) { throw 'Choose either -CardEffectKill or -CardEffectKillSubtype.' }
if ($CardEffectKill -or $CardEffectKillSubtype) { $Policy = 'units-spells-and-junk' }
if ($NullForwarding) { $Policy = 'units-spells-and-junk' }
if ($NullTriggers) { $Policy = 'units-spells-and-junk' }
if ($OriginalNullScourges) { $NullTargetless = $true; $BranchCardMasks = $true }
if ($NullTargetless) { $Policy = 'units-spells-and-junk' }
if ($OriginalTrample) { $Policy = 'units-spells-and-junk' }
if ($OriginalSpellShield) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($ChooseDiscard) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($ChooseDiscardOthers) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($ChooseDiscardOthersPolicy) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($ChooseDiscardRefine) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($ChooseDiscardPersistent) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSmeltEmberRelic) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($OriginalSmeltEmberRelicZero -or $OriginalSmeltEmberRelicBulk) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($RemoveAllStatusEffects) { $Policy = 'units-spells-and-junk' }
if ($OriginalNefariousOverflow) { $Mix = $true; $MixUnstableExplosion = $true }
if ($OriginalUncontrolledGroup -and $MixChoices -and $MixChoices -ne '01') { throw 'UncontrolledGroup requires Mix choices 01.' }
if ($OriginalUncontrolledGroup) { $Mix = $true; $MixChoices = '01' }
if ($DragonHoard) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($TrainHeal) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($TrainHealPerEmber) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($TrainHealPerEmberX) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($CopyOnPlayTerminalConsume -or $CopyOnPlayTerminalPurge -or $CopyOnPlayTerminalThreat) { $CopyOnPlayTerminal = $true }
if ($CopyOnPlayTerminal) { $CopyOnPlay = $true }
if ($CopyOnPlay) { $BranchCardMasks = $true; $PhysicalSpawnPoints = $true; $Policy = 'units-spells-and-junk' }
if ($Overheal) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($Corruption) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($CorruptionUnitTrigger) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($CorruptionCarverTrigger) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($CorruptionKeeperTrigger) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($CorruptionRelicTrigger) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($PermanentCorruption) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($MoonPhaseCard) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($MoonPhaseAdvance) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($MoonPhaseCallbacks) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($ConditionalNoPlayerStatus) { $Policy = 'units-spells-and-junk' }
if ($SelfAttackStatus) { $Policy = 'units-spells-and-junk' }
if ($ConditionalPyreDamage) { $Policy = 'units-spells-and-junk' }
if ($ConditionalPyreLethal) { $Policy = 'units-spells-and-junk'; $PhysicalSpawnPoints = $true; $BranchCardMasks = $true }
if ($SoulSiphon) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($StatusUpgrade) { $BranchCardMasks = $true; $Policy = 'units-spells-and-junk' }
if ($CardRecursion -or $CardRecursionDiscard -or $CardRecursionChoose -or $CardRecursionChooseToHand -or $CardRecursionChooseFilter -or $CardRecursionUpgrade -or $CardRecursionUpgradeToHand -or $CardRecursionUpgradeChoose -or $CardRecursionUpgradeFilterChoose -or $CardRecursionUpgradeReplacementChoose) { $Policy = 'units-spells-and-junk'; $BranchCardMasks = $true }
if ($MixAlternate -and $MixChoices) { throw 'Choose either -MixAlternate or -MixChoices.' }
if ($OriginalSecretIngredient) {
    if ($Mix -or $MixAlternate -or $MixUnstableExplosion -or $OriginalTinkermasterMix -or $OriginalProgressPacemakerMix) {
        throw 'OriginalSecretIngredient is an isolated Mix scenario.'
    }
    if (-not $MixChoices) { $MixChoices = '00' }
}
if ($MixAlternate) { $MixChoices = '11' }
if ($MixUnstableExplosion -and $MixChoices -and $MixChoices -ne '01') { throw 'Unstable explosion requires Mix choices 01.' }
if ($MixUnstableExplosion) { $MixChoices = '01' }
if ($MixChoices) { $Mix = $true }
if ($Mix) { $Policy = 'units-spells-and-junk'; $BranchCardMasks = $true }
if ($OriginalTinkermasterMix -or $OriginalProgressPacemakerMix) { $Policy = 'units-spells-and-junk'; $BranchCardMasks = $true }
if ($OriginalCardTypeCostRelic -and $CardTypeCostUpgradeOrder) { throw 'Select the original cost witness or its ordering variant, not both.' }
if ($OriginalCardTypeCostRelic -or $CardTypeCostUpgradeOrder) { $Policy = 'units-spells-and-junk'; $BranchCardMasks = $true }
if ($OriginalPurgeToExhaustRelic) { $Policy = 'units-spells-and-junk'; $BranchCardMasks = $true }
if ($OriginalConserveEmber) { $Policy = 'units-spells-and-junk'; $BranchCardMasks = $true }
if ($SpawnOrStatus) { $Policy = 'units-and-junk' }
if ($AbilityTeleport) { $Policy = 'units-and-junk'; $PhysicalSpawnPoints = $true }
if ($damagePerHpModes.Count -gt 0) { $Policy = 'units-spells-and-junk' }
if ($DamagePerHpAbility) { $Policy = 'units-spells-and-junk' }
$workspace = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$nativeBuildWorkspace = if ($NativeBuildRoot) { (Resolve-Path -LiteralPath $NativeBuildRoot).Path } else { $workspace }
if ($CampaignBattlePolicy -and (!$RegionRunInput -or
    ($PSBoundParameters.ContainsKey('Policy') -and $Policy -ne 'units-spells-and-junk'))) {
    throw 'CampaignBattlePolicy requires RegionRunInput and the standard full-battle output policy.'
}
if ($ObserveRegionPreviewScheduling -and !$RegionRunInput) {
    throw 'ObserveRegionPreviewScheduling requires RegionRunInput.'
}
$regionAlternateTurns = if ($PSBoundParameters.ContainsKey('RegionAlternateEndTurnCount')) { $RegionAlternateEndTurnCount } elseif ($RegionAlternateEndTurn) { 1 } else { 0 }
if ($PSBoundParameters.ContainsKey('RegionAlternateSource') -or $PSBoundParameters.ContainsKey('RegionAlternate') -or $regionAlternateTurns) {
    if (!$RegionRunInput -or !$CampaignBattlePolicy -or !$RegionAlternateSource -or
        $RegionAlternate -cnotmatch '^[0-9]+,[1-9][0-9]*,[0-2],[1-9][0-9]*$') {
        throw 'RegionAlternate requires RegionRunInput, CampaignBattlePolicy, a source archive, and decision,card,room,target IDs.'
    }
    $regionAlternateIds = foreach ($field in $RegionAlternate.Split(',')) {
        $number = 0
        if (![int]::TryParse($field, [ref]$number)) { throw 'RegionAlternate IDs must fit an integer.' }
        $number
    }
    $RegionAlternateSource = (Resolve-Path -LiteralPath $RegionAlternateSource).Path
    if (!(Test-Path -LiteralPath $RegionAlternateSource -PathType Leaf)) { throw 'RegionAlternateSource must be a file.' }
    $regionAlternateSourceHash = (Get-FileHash -LiteralPath $RegionAlternateSource -Algorithm SHA256).Hash
}
if ($OriginalEquilibriusDrawWitness -and (!$RegionRunInput -or $BattleDistance -ne 3 -or $CampaignBattlePolicy -or $ObserveRegionPreviewScheduling)) {
    throw 'OriginalEquilibriusDrawWitness requires the native RegionRun distance-three input and isolated draw capture.'
}
if ($OriginalSproutWitness -and (!$RegionRunInput -or $BattleDistance -ne 3 -or $CampaignBattlePolicy -or
        $ObserveRegionPreviewScheduling -or $OriginalEquilibriusDrawWitness)) {
    throw 'OriginalSproutWitness requires the native RegionRun distance-three input and isolated callback capture.'
}
if ($PSBoundParameters.ContainsKey('OriginalSproutTier') -and !$OriginalSproutWitness) {
    throw 'OriginalSproutTier requires OriginalSproutWitness.'
}
if ($PSBoundParameters.ContainsKey('OriginalSilverTier') -and !$OriginalSilverPostBattle) {
    throw 'OriginalSilverTier requires OriginalSilverPostBattle.'
}
if ($OriginalSilverPostBattle) {
    $silverArguments = @('OriginalSilverPostBattle', 'OriginalSilverTier', 'RegionRunInput', 'InputProfile', 'BattleDistance', 'BinaryCapture',
        'NativeWorker', 'GameSpeed', 'TimeoutSeconds', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (!$RegionRunInput -or !$InputProfile -or !$BinaryCapture -or $BattleDistance -lt 1 -or
        @($PSBoundParameters.Keys | Where-Object { $_ -notin $silverArguments }).Count) {
        throw 'Original Silver post-battle requires an isolated RegionRun BattleIntro after an ordinary win and binary capture.'
    }
}
if ($RegionRunInput) {
    $regionArguments = @('RegionRunInput', 'OriginalSilverPostBattle', 'OriginalSilverTier', 'RegionAlternateSource', 'RegionAlternate', 'RegionAlternateEndTurn', 'RegionAlternateEndTurnCount', 'OriginalEquilibriusDrawWitness', 'OriginalSproutWitness', 'OriginalSproutTier', 'CampaignBattlePolicy', 'ObserveRegionPreviewScheduling', 'InputProfile', 'BattleDistance', 'Policy', 'BinaryCapture', 'NativeWorker',
        'GameSpeed', 'TimeoutSeconds', 'NativeBuildRoot', 'SkipBuild', 'Verbose', 'Debug', 'ErrorAction', 'WarningAction')
    if (!$InputProfile -or !$BinaryCapture -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $regionArguments }).Count) {
        throw 'RegionRunInput requires a native Soul Savior BattleIntro checkpoint and binary capture.'
    }
    $PhysicalSpawnPoints = $true
    $BranchCardMasks = $true
    $OuterBossTurns = $true
    $OuterBossBirth = $true
    if (!$PSBoundParameters.ContainsKey('Policy')) { $Policy = 'units-spells-and-junk' }
}
$gameRoot = Join-Path $workspace $(if ($NativeWorker -gt 1) { ".sandbox-game-worker$NativeWorker" } else { '.sandbox-game' })
if (-not (Test-Path -LiteralPath (Join-Path $gameRoot 'BepInEx/core/BepInEx.dll') -PathType Leaf)) {
    throw "Native worker $NativeWorker is not initialized; run scripts/Initialize-NativeWorker.ps1 -Worker $NativeWorker first."
}
if ($RegionRunInput -or $OriginalThikDeckChange -or $OriginalThikBattle -or $UnsupportedBranchInput -or $EffectOwnerType -or $CapturePlayerDeploymentOnly -or $AdvisorOffRoute -or $AdvisorRapidContinuation -or $AdvisorRestart -or $AdvisorUndo -or $AdvisorEndTurnConfirmation -or $AdvisorRejectedDeployment -or $AdvisorMixPrompt -or $AdvisorUnitMixPrompt -or $AdvisorSummonPrompt -or
    $OriginalOpeningRelicIds.Count -or $OriginalOpeningPhaseRelics -or $OriginalOpeningRelicRosterIds.Count -or $OriginalIsolatedSpellRelicIds.Count -or $OriginalOpeningPassiveRelics -or $OriginalHallGraftedBirth -or $OriginalFunguyDeckScalingDoubleUnits -or
    $OriginalPactDrawWitness -or $OriginalPactDrawBattle -or $OriginalEntropyDrawWitness -or
    $OriginalPyreAbilityCooldownWitness -or $OriginalPyreStewardDamageWitness -or $OriginalZarielPainWitness -or $OriginalZarielDevotionWitness -or $OriginalEmbeddedRoomWitness -or $OriginalEndlessEnemyScalingWitness -or $EndlessEnemyScalingFactorBatch -or
    $OriginalFhyraGoldWitness -or $OriginalFhyraGoldBattle -or $OriginalHandAndEmberWitness -or $OriginalFecundityOnCast -or
    $OriginalHealOnAscendWitness -or $OriginalFrontReanimationWitness -or $OriginalLoseMoneyOnHitBattle -or
    $OriginalDoubleStatusEffectsWitness -or $OriginalDoubleStatusEffectsBattle -or $OriginalLonelyRoomsBattle -or
    $OriginalShuffleUnitsWitness -or $OriginalShuffleUnitsBattle -or $OriginalDoubleFriendlyHealthWitness -or $OriginalDoubleFriendlyHealthBattle -or
    $OriginalBothSidesUnitsWitness -or $OriginalBothSidesUnitsBattle -or $OriginalSkullCollectorsWitness -or
    $PersistentMonsterHpCampaignContinuation -or $OriginalPersistentMonsterHpReload -or
    $OriginalDominionMothersRemnantWitness -or $OriginalGoldRewardMultiplier -or $OriginalSavageryDeckUpgrade -or $OriginalBattleSetupWitness -or
    $OriginalSaviorChampionRank -or $OriginalLazarusDevourRank -or $OriginalGluttonOnFeedWitness -or $OriginalBlightedTotemWitness -or $OriginalStardustHealDrawWitness -or
    $OriginalLittleFadeCostWitness -or $OriginalLittleFadeBuffFriendlyWitness -or $OriginalLittleFadePermanentSpikesWitness -or
    $DamageByUnitsKilledHigherRanks) {
    $nativeDll = Join-Path $gameRoot 'MonsterTrain2_Data/Managed/Assembly-CSharp.dll'
    $nativeDllStream = [IO.File]::OpenRead($nativeDll)
    try {
        $nativePe = [System.Reflection.PortableExecutable.PEReader]::new($nativeDllStream)
        try {
            $nativeMetadata = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($nativePe)
            $nativeModule = $nativeMetadata.GetGuid($nativeMetadata.GetModuleDefinition().Mvid)
        } finally { $nativePe.Dispose() }
    } finally { $nativeDllStream.Dispose() }
    if ($RegionRunInput -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'RegionRunInput requires the pinned 2.3.1 native module.'
    }
    if (($PersistentMonsterHpCampaignContinuation -or $OriginalPersistentMonsterHpReload) -and
        $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Persistent HP campaign continuation requires the pinned 2.3.1 native module.'
    }
    if ($OriginalDominionMothersRemnantWitness -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original Dominion paid-copy witness requires the pinned 2.3.1 native module.'
    }
    if ($OriginalSavageryDeckUpgrade -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original Savagery deck upgrade requires the pinned 2.3.1 native module.'
    }
    if ($OriginalGoldRewardMultiplier -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original gold reward multiplier requires the pinned 2.3.1 native module.'
    }
    if (($OriginalThikDeckChange -or $OriginalThikBattle) -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw "Original Thik capture requires the pinned 2.3.1 module. Worker $NativeWorker has module $nativeModule."
    }
    if ($OriginalHandAndEmberWitness -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original hand and Ember witness requires the pinned 2.3.1 game module.'
    }
    if ($OriginalBattleSetupWitness -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original battle setup witness requires the pinned 2.3.1 native module.'
    }
    if ($OriginalFecundityOnCast -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original Fecundity paid cast requires the pinned 2.3.1 game module.'
    }
    if (($OriginalHealOnAscendWitness -or $OriginalFrontReanimationWitness) -and
        $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original Sin witnesses require the pinned 2.3.1 game module.'
    }
    if ($OriginalSkullCollectorsWitness -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original SkullCollectors requires the pinned 2.3.1 game module.'
    }
    if ($OriginalAllSubtypesBattle -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original AllUnitsAllSubtypes requires the pinned 2.3.1 game module.'
    }
    if ($DamageByUnitsKilledHigherRanks -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'DamageByUnitsKilledHigherRanks requires the pinned 2.3.1 game module.'
    }
    if ($OriginalLoseMoneyOnHitBattle -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original LoseMoneyOnHit battle requires the pinned 2.3.1 game module.'
    }
    if (($OriginalDoubleStatusEffectsWitness -or $OriginalDoubleStatusEffectsBattle) -and
        $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original DoubleStatusEffects requires the pinned 2.3.1 game module.'
    }
    if ($OriginalLonelyRoomsBattle -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original LonelyRooms requires the pinned 2.3.1 game module.'
    }
    if (($OriginalShuffleUnitsWitness -or $OriginalShuffleUnitsBattle) -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original ShuffleUnits requires the pinned 2.3.1 game module.'
    }
    if (($OriginalDoubleFriendlyHealthWitness -or $OriginalDoubleFriendlyHealthBattle) -and
        $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original double-friendly-health birth requires the pinned 2.3.1 game module.'
    }
    if (($OriginalBothSidesUnitsWitness -or $OriginalBothSidesUnitsBattle) -and
        $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original BothSidesUnitsAreStronger requires the pinned 2.3.1 game module.'
    }
    if (($OriginalPyreAbilityCooldownWitness -or $OriginalFhyraGoldWitness -or $OriginalFhyraGoldBattle) -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw "Original Pyre witness requires the pinned 2.3.1 module. Worker $NativeWorker has module $nativeModule."
    }
    if ($OriginalPyreStewardDamageWitness -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original Pyre Steward damage requires the pinned 2.3.1 game module.'
    }
    if (($OriginalZarielPainWitness -or $OriginalZarielDevotionWitness) -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original Zariel damage requires the pinned 2.3.1 game module.'
    }
    if ($OriginalEmbeddedRoomWitness -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original embedded rooms require the pinned 2.3.1 game module.'
    }
    if ($OriginalStardustHealDrawWitness -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original Stardust heal-draw requires the pinned 2.3.1 game module.'
    }
    if (($OriginalEndlessEnemyScalingWitness -or $EndlessEnemyScalingFactorBatch) -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original Endless scaling requires the pinned 2.3.1 game module.'
    }
    if (($OriginalPactDrawWitness -or $OriginalPactDrawBattle) -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw "Original Pact draw requires the pinned 2.3.1 module. Worker $NativeWorker has module $nativeModule."
    }
    if ($OriginalEntropyDrawWitness -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Original Entropy draw requires the pinned 2.3.1 game module.'
    }
    if (($AdvisorOffRoute -or $AdvisorRapidContinuation -or $AdvisorRestart -or $AdvisorUndo -or $AdvisorEndTurnConfirmation -or $AdvisorRejectedDeployment -or $AdvisorMixPrompt -or $AdvisorUnitMixPrompt -or $AdvisorSummonPrompt) -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw "The player advisor observation requires the pinned 2.3.1 module. Worker $NativeWorker has module $nativeModule."
    }
    if (($OriginalOpeningRelicIds.Count -or $OriginalOpeningPhaseRelics -or $OriginalOpeningRelicRosterIds.Count -or $OriginalIsolatedSpellRelicIds.Count -or $OriginalOpeningPassiveRelics) -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw "Original opening relics require the pinned 2.3.1 module. Worker $NativeWorker has module $nativeModule."
    }
    if (($OriginalHallGraftedBirth -or $OriginalDoubleUnitsTriggeredSpawn) -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw "Original birth observation requires the pinned 2.3.1 module. Worker $NativeWorker has module $nativeModule."
    }
    if ($OriginalFunguyDeckScalingDoubleUnits -and $nativeModule -ne [Guid]'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw "Original Funguy deck scaling with DoubleUnits requires the pinned 2.3.1 module. Worker $NativeWorker has module $nativeModule."
    }
}
$runId = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$profile = Join-Path $workspace ('.probe-runs\full-battle-' + $Policy + '-' + $runId)
$rollingTimeoutSignal = if ($PreserveRollingPrefixOnTimeout) { Join-Path $profile 'rolling-timeout-request' } else { '' }
$originalLogRoot = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'AppData\LocalLow\Shiny Shoe\MonsterTrain2'

function Get-OriginalSignature([string] $Root = $originalLogRoot) {
    $parts = Get-ChildItem -LiteralPath $Root -File -Force -Recurse |
        Where-Object { $_.Extension -ne '.log' } |
        Sort-Object FullName | ForEach-Object {
            $_.FullName + ':' + $_.LastWriteTimeUtc.Ticks + ':' +
                (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
        }
    return [string]::Join('|', [string[]] @($parts))
}

function Copy-ProbeBaseline([string] $Source, [string] $Destination) {
    if ([IO.Directory]::Exists($Destination) -or [IO.File]::Exists($Destination)) {
        throw "Probe profile already exists: $Destination"
    }
    $directory = [IO.DirectoryInfo]::new($Source)
    $null = [IO.Directory]::CreateDirectory($Destination)
    foreach ($entry in $directory.EnumerateFileSystemInfos()) {
        $target = [IO.Path]::Combine($Destination, $entry.Name)
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            Copy-Item -LiteralPath $entry.FullName -Destination $target -Recurse
        } elseif ($entry -is [IO.DirectoryInfo]) {
            Copy-ProbeBaseline $entry.FullName $target
        } else {
            [IO.File]::Copy($entry.FullName, $target, $false)
        }
    }
}

$workerLockPath = Join-Path $workspace ".probe-runs\native-worker-$NativeWorker.lock"
$playerCheckPlugin = $null
$playerConfigPath = $null
$playerConfigBackup = $null
$process = $null
try {
    $nativeWorkerLease = [IO.File]::Open($workerLockPath, [IO.FileMode]::OpenOrCreate,
        [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
} catch {
    throw "Native worker $NativeWorker is already reserved or its lock is unavailable: $workerLockPath"
}
try {
# A prior launcher may have been interrupted while its game process survived.
$nativeGamePath = Join-Path $gameRoot 'MonsterTrain2.exe'
$existingGame = @(Get-CimInstance Win32_Process -Filter "Name = 'MonsterTrain2.exe'" |
    Where-Object { $_.ExecutablePath -ieq $nativeGamePath })
if ($existingGame.Count -gt 0) {
    throw "Native worker $NativeWorker is already running (PID $($existingGame.ProcessId -join ', '))."
}
if (-not $SkipBuild) {
    dotnet build (Join-Path $workspace 'src\Probe\Probe.csproj') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Probe build failed.' }
    if ($PlayerAdvisor) {
        dotnet build (Join-Path $workspace 'src/Advisor/Advisor.csproj') -c Release -p:WarningLevel=0 -v:q
        if ($LASTEXITCODE -ne 0) { throw 'Player advisor build failed.' }
    }
    if ($DotNetPlanner) {
        dotnet build (Join-Path $workspace 'src/FixtureTools/FixtureTools.csproj') -c Release --no-restore -p:WarningLevel=0 -v:q
        if ($LASTEXITCODE -ne 0) { throw 'External planner build failed.' }
    }
    if ($BinaryCapture -or $UnsupportedBranchSource) {
        dotnet build (Join-Path $workspace 'src\FixtureArchive\FixtureArchive.csproj') -c Release -f net8.0
        if ($LASTEXITCODE -ne 0) { throw 'Fixture inspection build failed.' }
    }
}
if ($DotNetPlanner -and -not (Test-Path -LiteralPath (Join-Path $workspace 'src/FixtureTools/bin/Release/net8.0/FixtureTools.dll'))) {
    throw 'External planner is not built; build FixtureTools or omit -SkipBuild.'
}
if ($UnsupportedBranchInput) {
    Add-Type -Path (Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $branchRequestDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($UnsupportedBranchInput)
    try {
        $branchRequest = $branchRequestDocument.RootElement
        [MonsterTrain2Poju.Fixtures.NativeBranchIdentity]::RequireModule($branchRequest, $nativeModule)
        if ($UnsupportedBranchSource) {
            $sourceStream = [IO.File]::OpenRead($UnsupportedBranchSource)
            try {
                $sourceHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($sourceStream)).ToLowerInvariant()
                if ($sourceHash -cne $branchRequest.GetProperty('SourceSHA256').GetString()) {
                    throw 'Fresh Ring9 source archive SHA-256 differs from the branch request.'
                }
                $sourceStream.Position = 0
                $sourceDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($sourceStream)
                try {
                    $source = $sourceDocument.RootElement
                    $expectedModule = [MonsterTrain2Poju.Fixtures.Game231FixtureCatalog]::Module
                    if ($source.GetProperty('GameVersion').GetString() -cne [MonsterTrain2Poju.Fixtures.Game231FixtureCatalog]::Version -or
                        $source.GetProperty('GameModuleMvid').GetString() -cne $expectedModule -or $nativeModule -ne [Guid]$expectedModule -or
                        -not $source.GetProperty('TerminalEffectsSettled').GetBoolean() -or
                        @('CaptureFailures', 'Mismatches', 'Unsupported', 'Pending').Where({ $source.GetProperty($_).GetInt32() -ne 0 }).Count) {
                        throw 'Fresh Ring9 branch source must be a settled native 2.3.1 battle with four zero counters.'
                    }
                    $route = $source.GetProperty('OriginalTrueFinalBossRoute')
                    $run = $source.GetProperty('NativeRunInput')
                    $scenario = 'Level9TrueFinalBoss_V2'
                    if ($route.GetProperty('Kind').GetString() -cne 'NativeCheatJumpToTFB' -or
                        $route.GetProperty('DistanceBefore').GetInt32() -ne 0 -or $route.GetProperty('DistanceAfter').GetInt32() -ne $BattleDistance -or
                        $route.GetProperty('Scenario').GetString() -cne $scenario -or $route.GetProperty('CovenantControl').ValueKind -ne 'Null' -or
                        -not $route.GetProperty('ScenarioAssetsUnchanged').GetBoolean() -or -not $route.GetProperty('CharacterAssetsUnchanged').GetBoolean() -or
                        -not $route.GetProperty('StartingDeckUnchanged').GetBoolean() -or
                        $source.GetProperty('BattleDistance').GetInt32() -ne $BattleDistance -or
                        $run.GetProperty('Schema').GetInt32() -ne 1 -or $run.GetProperty('Distance').GetInt32() -ne $BattleDistance -or
                        $run.GetProperty('Scenario').GetString() -cne $scenario -or $run.GetProperty('Seed').GetInt32() -ne $Seed -or
                        $run.GetProperty('StartingLevel').GetInt32() -ne 0 -or $run.GetProperty('AscensionLevel').GetInt32() -ne 0 -or
                        $source.GetProperty('ModifierScenario').ValueKind -ne 'Null' -or $source.GetProperty('StartingCovenantControl').ValueKind -ne 'Null') {
                        throw 'Fresh Ring9 source route, original assets or run input differs from the requested battle.'
                    }
                    $rolling = $source.GetProperty('RollingDecisions')
                    if ($rolling.GetArrayLength() -lt 1 -or
                        $rolling[0].GetProperty('Root').GetProperty('Spawn').GetProperty('Turn').GetInt32() -ne 0 -or
                        -not $branchRequest.GetProperty('Root').ContentEquals($rolling[0].GetProperty('Root'))) {
                        throw 'Fresh Ring9 branch request differs from the source rolling deployment root.'
                    }
                } finally { $sourceDocument.Dispose() }
            } finally { $sourceStream.Dispose() }
        }
        if ($ObserveRedCrownEquipment -and ($branchRequest.GetProperty('Reason').GetString() -cne 'Unmodeled status redcrown on LadyOfTheReformed' -or
            $nativeModule.ToString() -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d')) {
            throw 'ObserveRedCrownEquipment requires the original game 2.3.1 red crown branch request.'
        }
    } finally { $branchRequestDocument.Dispose() }
}
if ($PlayerAdvisor) {
    # The player payload owns the loaded shared assemblies. Reject stale outputs
    # before launch instead of discovering a MissingMethodException mid-battle.
    foreach ($dependency in @('Model', 'FixtureArchive')) {
        $expectedDependency = Join-Path $nativeBuildWorkspace "src/$dependency/bin/Release/netstandard2.1/$dependency.dll"
        $expectedHash = (Get-FileHash -LiteralPath $expectedDependency -Algorithm SHA256).Hash
        foreach ($consumer in @('Advisor', 'Probe')) {
            $consumerDependency = Join-Path $nativeBuildWorkspace "src/$consumer/bin/Release/netstandard2.1/$dependency.dll"
            if ((Get-FileHash -LiteralPath $consumerDependency -Algorithm SHA256).Hash -ne $expectedHash) {
                throw "Stale $consumer dependency: $dependency.dll; rebuild Advisor and Probe or omit -SkipBuild."
            }
        }
    }
}
$pluginDir = Join-Path $gameRoot 'BepInEx\plugins'
Copy-Item -LiteralPath (Join-Path $nativeBuildWorkspace 'src\Probe\bin\Release\netstandard2.1\Probe.dll') -Destination $pluginDir -Force
foreach ($dependency in @('Model', 'FixtureArchive')) {
    # Player acceptance must use the same complete payload as packaging, even
    # if a later checker build refreshed another project's dependency outputs.
    $dependencyRoot = if ($PlayerAdvisor) { 'Advisor' } else { $dependency }
    Copy-Item -LiteralPath (Join-Path $nativeBuildWorkspace "src/$dependencyRoot/bin/Release/netstandard2.1/$dependency.dll") -Destination $pluginDir -Force
}
if ($InputProfile) {
    $checkpoint = (Resolve-Path -LiteralPath $InputProfile).Path.TrimEnd('\')
    if ((Split-Path $checkpoint -Parent) -ine (Join-Path $workspace '.probe-runs')) {
        throw 'InputProfile must be a direct child of this workspace .probe-runs directory.'
    }
    $checkpointSave = Join-Path $checkpoint $(if ($RegionRunInput) { 'saves/save-regionRun.json' } else { 'saves/save-singlePlayer.json' })
    $checkpointData = Get-Content -LiteralPath $checkpointSave -Raw | ConvertFrom-Json
    $nativeEndlessDestination = $OriginalEndlessEnemyScalingWitness -and $checkpointData.gameSequence -eq 3 -and
        $checkpointData.runState.loopIndex -eq 1 -and $checkpointData.runState.numBattlesCompleted -gt 0 -and
        $checkpointData.wasDevCheatUsed -eq $false -and
        (Test-Path -LiteralPath (Join-Path $checkpoint 'native-endless-transition.mt2f') -PathType Leaf)
    if (($checkpointData.gameSequence -ne 6 -and !$nativeEndlessDestination) -or
        $checkpointData.runState.distance -ne $BattleDistance) {
        throw 'InputProfile must be a native BattleIntro checkpoint at BattleDistance.'
    }
    if ($OriginalEndlessEnemyScalingWitness) {
        if ($checkpointData.runType -cne 'Class' -or !$checkpointData.isEndless -or $checkpointData.isRegionRun) {
            throw 'Original Endless scaling InputProfile requires a native Class Endless checkpoint.'
        }
        if (($EndlessEnemyScalingAllWaves -or $EndlessEnemyScalingControlledNextRing -or $EndlessEnemyScalingControlledLoop2) -and !$nativeEndlessDestination) {
            throw 'This Endless witness requires a checkpoint saved by the original post-victory Endless transition.'
        }
        $endlessInputSignature = Get-OriginalSignature $checkpoint
    }
    if ($RegionRunInput) {
        if ($checkpointData.runType -cne 'RegionRun' -or $checkpointData.isEndless -or $checkpointData.wasDevCheatUsed -ne $false) {
            throw 'RegionRunInput requires an original RegionRun checkpoint.'
        }
        $regionInputSignature = Get-OriginalSignature $checkpoint
    }
    if ($OriginalSecondFloorEnemyOpening) {
        if ($checkpointData.runType -cne 'Class' -or $checkpointData.isEndless -or $checkpointData.isRegionRun -or
            $checkpointData.wasDevCheatUsed -ne $false -or $checkpointData.runState.numBattlesCompleted -ne 1 -or
            $checkpointData.startingConditions.ascensionLevel -ne 0) {
            throw 'Original second-floor enemy opening requires a standard native Rank 0 Ring 2 checkpoint.'
        }
        $secondFloorInputSignature = Get-OriginalSignature $checkpoint
    }
    if ($OriginalPersistentMonsterHpReload) {
        $ownerId = '4d5b56f1-65b8-4206-ace7-3629d623e0ec'
        $cardId = 'd14a50f3-728d-43e1-87f0-ef1b013f6678'
        $cardHealth = @($checkpointData.deckState | Where-Object cardDataID -CEQ $cardId |
            ForEach-Object { [int]$_.cardModifiers.persistentHP })
        if ($checkpointData.runType -cne 'Class' -or $checkpointData.isEndless -or $checkpointData.isRegionRun -or
            $checkpointData.wasDevCheatUsed -ne $false -or $checkpointData.runState.numBattlesCompleted -ne 1 -or
            @($checkpointData.completedBattles).Count -ne 1 -or $checkpointData.completedBattles[0].bossHPRemaining -ne 0 -or
            @($checkpointData.startingConditions.mutators | Where-Object { $_ -ceq $ownerId }).Count -ne 1 -or
            $cardHealth.Count -ne 2 -or @($cardHealth | Where-Object { $_ -gt 0 }).Count -ne 1 -or
            @($cardHealth | Where-Object { $_ -eq 0 }).Count -ne 1 -or
            -not (Test-Path -LiteralPath (Join-Path $checkpoint 'persistent-monster-hp-campaign-checkpoint.mt2f') -PathType Leaf)) {
            throw 'Persistent HP reload requires the controlled native Ring 2 checkpoint with one saved original Steward.'
        }
        $persistentInputSignature = Get-OriginalSignature $checkpoint
        $persistentInputSaveHash = (Get-FileHash -LiteralPath $checkpointSave -Algorithm SHA256).Hash.ToLowerInvariant()
        $persistentInputRunId = [string]$checkpointData.id
        Add-Type -Path (Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
        $donorDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read(
            (Join-Path $checkpoint 'persistent-monster-hp-campaign-checkpoint.mt2f'))
        try {
            $donor = $donorDocument.RootElement
            if ($donor.GetProperty('Boundary').GetString() -cne 'OriginalPersistentMonsterHealthCampaignCheckpoint' -or
                [Guid]$donor.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
                $donor.GetProperty('SaveSha256').GetString() -cne $persistentInputSaveHash -or
                $donor.GetProperty('RunId').GetString() -cne $persistentInputRunId -or
                -not $donor.GetProperty('DlcAvailable').GetBoolean() -or
                $donor.GetProperty('SavedHealth').GetInt32() -ne ($cardHealth | Where-Object { $_ -gt 0 } | Select-Object -First 1) -or
                $donor.GetProperty('EndOfBattleMatchedWrites').GetInt32() -ne 1) {
                throw 'The persistent HP input differs from its original native post-victory receipt.'
            }
        } finally { $donorDocument.Dispose() }
    }
    if ($OriginalHealOnAscendWitness -or $OriginalFrontReanimationWitness) {
        if ($checkpointData.runType -cne 'Class' -or $checkpointData.isEndless -or $checkpointData.isRegionRun -or
            $checkpointData.wasDevCheatUsed -ne $false -or $checkpointData.runState.numBattlesCompleted -ne 1 -or
            $checkpointData.startingConditions.ascensionLevel -ne 0) {
            throw 'Original Sin witnesses require a standard native Rank 0 Ring 2 checkpoint.'
        }
        if ($OriginalFrontReanimationWitness -and ($checkpointData.gameSequence -ne 6 -or
            $checkpointData.runState.distance -ne 1 -or @($checkpointData.startingConditions.mutators).Count -ne 0 -or
            @($checkpointData.startingConditions.covenants).Count -ne 0)) {
            throw 'First-spawn reanimation requires an original Ring 2 BattleIntro with no configured Mutators or Covenants.'
        }
        $healInputSignature = Get-OriginalSignature $checkpoint
    }
    if ($OriginalRandomizedWavesBattle) {
        if ($checkpointData.runType -cne 'Class' -or $checkpointData.isEndless -or $checkpointData.isRegionRun -or
            $checkpointData.wasDevCheatUsed -ne $false -or $checkpointData.runState.numBattlesCompleted -ne 0 -or
            $checkpointData.startingConditions.ascensionLevel -ne 0) {
            throw 'The randomized wave witness requires a standard native Rank 0 first-battle checkpoint.'
        }
        $waveInputSignature = Get-OriginalSignature $checkpoint
    }
    if ($OriginalMoreTreasureUnitsBattle -or $OriginalSkullCollectorsWitness) {
        if ($checkpointData.runType -cne 'Class' -or $checkpointData.isEndless -or $checkpointData.isRegionRun -or
            $checkpointData.wasDevCheatUsed -ne $false -or $checkpointData.runState.numBattlesCompleted -ne $treasureDistance -or
            $checkpointData.startingConditions.ascensionLevel -ne 0) {
            throw "The original treasure test requires a standard Rank 0 Ring $($treasureDistance + 1) checkpoint."
        }
        if ($OriginalSkullCollectorsWitness -and ($checkpointData.gameSequence -ne 6 -or
            $checkpointData.runState.distance -ne $treasureDistance -or
            @($checkpointData.startingConditions.mutators).Count -ne 0 -or @($checkpointData.startingConditions.covenants).Count -ne 0)) {
            throw 'SkullCollectors requires an original BattleIntro without existing mutators or Covenants.'
        }
        $treasureInputSignature = Get-OriginalSignature $checkpoint
    }
    if (($OriginalOpeningSpellIds.Count -or $OriginalOpeningUnitIds.Count) -and
        ($checkpointData.runType -cne 'Class' -or $checkpointData.isEndless -or $checkpointData.isRegionRun -or
         $checkpointData.wasDevCheatUsed -ne $false -or $checkpointData.runState.numBattlesCompleted -ne 0)) {
        throw 'Original opening cohorts require a standard native first-battle checkpoint.'
    }
    if ($CapturePlayerDeploymentOnly) { $deploymentInputSignature = Get-OriginalSignature $checkpoint }
    if ($AdvisorRestart -or $AdvisorUndo -or $AdvisorEndTurnConfirmation -or $AdvisorRejectedDeployment) {
        if ($checkpointData.runType -cne 'Class' -or $checkpointData.isEndless -or $checkpointData.isRegionRun -or $checkpointData.wasDevCheatUsed -ne $false) {
            throw 'Advisor restoration requires an unmodified standard Class checkpoint.'
        }
        $restartInputSignature = Get-OriginalSignature $checkpoint
    }
    if ($AdvisorSummonPrompt) {
        if ((Get-FileHash -LiteralPath (Join-Path $checkpoint 'saves/save-singlePlayer.json') -Algorithm SHA256).Hash -cne $summonCheckpoint.SaveSHA256) {
            throw 'The original GrimFlight checkpoint changed after native preflight.'
        }
        $summonInputSignature = Get-OriginalSignature $checkpoint
    }
    if ($OriginalUnrulyWitness -or $OriginalUnrulyBattle) { $unrulyInputSignature = Get-OriginalSignature $checkpoint }
    if ($OriginalPactDrawWitness -or $OriginalPactDrawBattle -or $OriginalEntropyDrawWitness) {
        if ($checkpointData.runType -cne 'Class' -or $checkpointData.isEndless -or $checkpointData.isRegionRun -or
            $checkpointData.wasDevCheatUsed -ne $false -or $checkpointData.runState.numBattlesCompleted -ne 0) {
            throw 'Original draw witness requires a standard native first battle checkpoint.'
        }
        $pactInputSignature = Get-OriginalSignature $checkpoint
    }
    if ($OriginalPyreAbilityCooldownWitness -or $OriginalFhyraGoldWitness -or $OriginalFhyraGoldBattle) {
        if ($checkpointData.runType -cne 'Class' -or $checkpointData.wasDevCheatUsed -ne $false -or
            $checkpointData.runState.numBattlesCompleted -ne 0) {
            throw 'Original Pyre witness requires a standard first battle checkpoint.'
        }
        $pyreBirthInputSignature = Get-OriginalSignature $checkpoint
    }
    if ($ContinueToNextRing) {
        $inputBattles = @($checkpointData.completedBattles)
        if ($checkpointData.runType -cne 'Class' -or $checkpointData.isEndless -or $checkpointData.isRegionRun -or
            $checkpointData.wasDevCheatUsed -ne $false -or $checkpointData.runState.numBattlesCompleted -ne $BattleDistance -or
            $inputBattles.Count -ne $BattleDistance -or @($inputBattles | Where-Object bossHPRemaining -NE 0).Count) {
            throw 'ContinueToNextRing requires a standard native campaign checkpoint with each prior battle won.'
        }
        $inputMeta = Join-Path $checkpoint 'metagameSave.json'
        $inputSaveHash = (Get-FileHash -LiteralPath $checkpointSave -Algorithm SHA256).Hash
        $inputMetaHash = (Get-FileHash -LiteralPath $inputMeta -Algorithm SHA256).Hash
    }
    if ($OriginalCaelTrialCovenant -eq 2 -and ([int]$checkpointData.startingConditions.ascensionLevel -ne 2 -or
        $checkpointData.runState.numBattlesCompleted -ne 5 -or $checkpointData.wasDevCheatUsed)) {
        throw 'The Cael shield birth diagnostic requires an original rank-two BattleIntro checkpoint after five wins.'
    }
    $null = New-Item -ItemType Directory -Path $profile
    foreach ($item in Get-ChildItem -LiteralPath $checkpoint) {
        if ($item.Name -in @('saves', 'metagameSave.json', 'preferences.json', 'preferences-local.json')) {
            Copy-Item -LiteralPath $item.FullName -Destination $profile -Recurse
        }
    }
    [pscustomobject]@{ InputProfile = $checkpoint; SHA256 = (Get-FileHash -LiteralPath $checkpointSave -Algorithm SHA256).Hash } |
        ConvertTo-Json | Set-Content -LiteralPath (Join-Path $profile 'native-checkpoint-input.json')
} else {
    Copy-ProbeBaseline (Join-Path $workspace '.probe-baseline') $profile
}
$preferencesPath = Join-Path $profile 'preferences.json'
if (Test-Path -LiteralPath $preferencesPath) {
    $preferences = Get-Content -LiteralPath $preferencesPath -Raw | ConvertFrom-Json
    if ($null -eq $preferences.audioSettings) { throw 'Probe profile is missing audio settings.' }
    $preferences.audioSettings.globalMuted = $true
    $preferences | ConvertTo-Json -Depth 32 -Compress | Set-Content -LiteralPath $preferencesPath -NoNewline -Encoding utf8
}
$environment = @{
    MT2_PROBE_CAPTURE_PROFILE = $(if ($ProfileCapture) { '1' } else { '0' })
    MT2_PROBE_RESUME_RUN = $(if ($InputProfile) { '1' } else { '0' })
    MT2_PROBE_REGION_RUN_INPUT = $(if ($RegionRunInput) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_SILVER_POSTBATTLE = $(if ($OriginalSilverPostBattle) { [string]$OriginalSilverTier } else { '0' })
    MT2_PROBE_REGION_ALTERNATE_SOURCE = $RegionAlternateSource
    MT2_PROBE_REGION_ALTERNATE_ACTION = $RegionAlternate
    MT2_PROBE_REGION_ALTERNATE_END_TURN = "$regionAlternateTurns"
    MT2_PROBE_EQUILIBRIUS_DRAW = $(if ($OriginalEquilibriusDrawWitness) { '1' } else { '0' })
    MT2_PROBE_SPROUT_WITNESS = $(if ($OriginalSproutWitness) { $OriginalSproutTier.ToString() } else { '0' })
    MT2_PROBE_CAMPAIGN_BATTLE_POLICY = $(if ($CampaignBattlePolicy) { '1' } else { '0' })
    MT2_PROBE_REGION_PREVIEW_SCHEDULING = $(if ($ObserveRegionPreviewScheduling) { '1' } else { '0' })
    MT2_PROBE_PRIMARY_CLAN = $PrimaryClan
    MT2_PROBE_SECONDARY_CLAN = $SecondaryClan
    MT2_PROBE_CONDUIT_MOVEMENT = $(if ($ConduitMovement) { '1' } else { '0' })
    MT2_PROBE_CONDUIT_ENEMY_MOVEMENT = $(if ($ConduitEnemyMovement) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_CALLBACKS = $(if ($RoomMoonCallbacks) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_REFRESH = $(if ($RoomMoonInactiveRefresh) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_MOVEMENT = $(if ($RoomMoonInactiveMovement) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_INFERNO_MOVEMENT = $(if ($RoomMoonInactiveInfernoMovement) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_INFERNO_EXIT = $(if ($RoomMoonInactiveInfernoExit) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_MUSHY_MOVEMENT = $(if ($RoomMoonInactiveMushyMovement) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_HELLFURNACE_MOVEMENT = $(if ($RoomMoonInactiveHellfurnaceMovement) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_ROOM_BATCH = $(if ($RoomMoonInactiveRoomBatch) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_TRIGGER_ROOMS = $(if ($RoomMoonInactiveTriggerRooms) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_MUSHY_TURN = $(if ($RoomMoonInactiveMushyTurn) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_ORIGINAL_TURN_ROOM = $RoomMoonInactiveOriginalTurnRoom
    MT2_PROBE_ROOM_MOON_INACTIVE_ORIGINAL_DEATH_ROOM = $RoomMoonInactiveOriginalDeathRoom
    MT2_PROBE_ROOM_MOON_INACTIVE_INFERNO_TURN = $(if ($RoomMoonInactiveInfernoTurn) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_INACTIVE_MUSHY_TWO_TURNS = $(if ($RoomMoonInactiveMushyTwoTurns) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_UPGRADES = $(if ($RoomMoonSpellUpgrades) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_ADVANCE = $(if ($RoomMoonSpellAdvance) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_COST_RELIC = $(if ($RoomMoonSpellCostRelic) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_ATTACK_RELIC = $(if ($RoomMoonSpellAttackRelic) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_HEALING_RELIC = $(if ($RoomMoonSpellHealingRelic) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_THRESHOLD_RELIC = $(if ($RoomMoonSpellThresholdRelic) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_PHASE_HEAL_RELIC = $(if ($RoomMoonSpellPhaseHealRelic) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_PHASE_ENERGY_RELIC = $(if ($RoomMoonSpellPhaseEnergyRelic) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_HAND_POWER_RELIC = $(if ($RoomMoonSpellHandPowerRelic) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SPELL_STATUS_RELIC = $(if ($RoomMoonSpellStatusRelic) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_SHADE = $(if ($RoomMoonCallbacksShade) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_MOVEMENT = $(if ($RoomMoonMovement) { '1' } else { '0' })
    MT2_PROBE_ROOM_MOON_ENEMY = $(if ($RoomMoonEnemyMovement) { '1' } else { '0' })
    MT2_PROBE_ROLLING_ADVICE = $(if ($RollingAdvice) { '1' } else { '0' })
    MT2_PROBE_CAMPAIGN_AFTER_ROLLING = $(if ($ContinueToNextRing) { '1' } else { '0' })
    MT2_PROBE_ROLLING_INPUT = $(if ($RollingInput) { (Resolve-Path -LiteralPath $RollingInput).Path } else { '' })
    MT2_PROBE_RESUME_ROLLING_ADVICE = $(if ($ResumeRollingAdvice) { '1' } else { '0' })
    MT2_PROBE_UNSUPPORTED_BRANCH = $UnsupportedBranchInput
    MT2_PROBE_OBSERVE_RED_CROWN_EQUIPMENT = $(if ($ObserveRedCrownEquipment) { '1' } else { '0' })
    MT2_PROBE_PREVIEW_ATTACK_TRACE = $(if ($PreviewAttackTrace) { '1' } else { '0' })
    MT2_PROBE_BOSS_ACTION_TARGETS = $(if ($BossActionTargets) { '1' } else { '0' })
    MT2_PROBE_BOSS_ACTION_CONTROLLERS = $(if ($BossActionControllers) { '1' } else { '0' })
    MT2_PROBE_OUTER_BOSS_PHASES = $(if ($OuterBossPhases) { '1' } else { '0' })
    MT2_PROBE_OUTER_BOSS_RELENTLESS = $(if ($OuterBossRelentless) { '1' } else { '0' })
    MT2_PROBE_OUTER_BOSS_RELENTLESS_HEALTH = [string]$OuterBossRelentlessHealth
    MT2_PROBE_OUTER_BOSS_RELENTLESS_PYRE_HEALTH = [string]$OuterBossRelentlessPyreHealth
    MT2_PROBE_OUTER_BOSS_TURNS = $(if ($OuterBossTurns) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_OUTER_BOSS = $OriginalOuterBossVariant
    MT2_PROBE_ORIGINAL_OUTER_BOSS_TRIAL = $(if ($OriginalOuterBossTrial) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_EARLY_TRIAL_FULL_BATTLE = $(if ($OriginalEarlyOuterBossTrialBattle) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_CAEL_TRIAL_COVENANT = $OriginalCaelTrialCovenant.ToString([Globalization.CultureInfo]::InvariantCulture)
    MT2_PROBE_ORIGINAL_TRUE_FINAL_BOSS = $(if ($OriginalTrueFinalBoss) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_SPELL_SLOT_RELIC = $(if ($TrueFinalBossSpellSlotRelic) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_DORMANT = $(if ($TrueFinalBossDormantSavagery) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_RELENTLESS = $(if ($TrueFinalBossRelentless) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_LETHAL = $(if ($TrueFinalBossLethal -or $TrueFinalBossLethalCombat) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_LETHAL_COMBAT = $(if ($TrueFinalBossLethalCombat) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_LETHAL_PREVIEW = $(if ($TrueFinalBossLethalPreview) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_LETHAL_SPELL_TARGET = $TrueFinalBossLethalSpellTarget
    MT2_PROBE_TRUE_FINAL_BOSS_ALLY_UPGRADE = $TrueFinalBossAllyUpgrade
    MT2_PROBE_TRUE_FINAL_BOSS_ORDINARY_ALLY = $TrueFinalBossOrdinaryAlly
    MT2_PROBE_TRUE_FINAL_BOSS_ORDINARY_ALLY_UPGRADE = $TrueFinalBossOrdinaryAllyUpgrade
    MT2_PROBE_TRUE_FINAL_BOSS_LETHAL_TARGET_ONLY = $(if ($TrueFinalBossProtectedSpellTarget) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_COMMANDED_ATTACK = $(if ($TrueFinalBossCommandedAttack) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_PYRE_COMMAND = $(if ($TrueFinalBossPyreCommand) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_FRONT_HEALTH = [string]$TrueFinalBossFrontHealth
    MT2_PROBE_TRUE_FINAL_BOSS_BIRTH = $(if ($TrueFinalBossBirth) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_COVENANT = $TrueFinalBossCovenant -join ';'
    MT2_PROBE_ENEMY_STAT_COVENANTS = $EnemyStatCovenant -join ';'
    MT2_PROBE_STARTING_COVENANT_LEVEL = $StartingCovenantLevel.ToString([Globalization.CultureInfo]::InvariantCulture)
    MT2_PROBE_TRUE_FINAL_BOSS_SPAWN = $(if ($TrueFinalBossSpawn) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_SCHEDULED_SPAWN = $(if ($TrueFinalBossScheduledSpawn) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_HEALTH = $(if ($TrueFinalBossHealth) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_LIFE_LINK = $(if ($TrueFinalBossLifeLink) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_HEALTH_UPDATES = $(if ($TrueFinalBossHealthUpdates) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_MAXIMUM_HEALTH = $(if ($TrueFinalBossMaximumHealth) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_MAXIMUM_PREVIEW = $(if ($TrueFinalBossMaximumPreview) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_MAXIMUM_CARD_PREVIEW = $(if ($TrueFinalBossMaximumCardPreview) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_MAXIMUM_BATTLE = $(if ($TrueFinalBossMaximumBattle) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_EARLY_ENTROPY = $TrueFinalBossMaximumEarlyEntropy
    MT2_PROBE_TRUE_FINAL_BOSS_MAXIMUM_SACRIFICE = $TrueFinalBossMaximumSacrifice
    MT2_PROBE_TRUE_FINAL_BOSS_MAXIMUM_SACRIFICE_RETAIN = $(if ($TrueFinalBossMaximumSacrificeRetainMax) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_MAXIMUM_COMMAND = $(if ($TrueFinalBossMaximumTerminalCommand) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_DAMAGE = $(if ($TrueFinalBossDamage) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_DAMAGE_ALL_TARGETS = $(if ($TrueFinalBossDamageAllTargets) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_SPELL_DAMAGE = $(if ($TrueFinalBossSpellDamage) { '1' } else { '0' })
    MT2_PROBE_PYREBANE_TARGETS = $(if ($TrueFinalBossPyreBaneTargets) { '1' } else { '0' })
    MT2_PROBE_TRUE_FINAL_BOSS_DEATH = $TrueFinalBossDeath
    MT2_PROBE_TRUE_FINAL_BOSS_DEATH_SPELL_SOURCE = $(if ($TrueFinalBossDeathSpellSource) { '1' } else { '0' })
    MT2_PROBE_OUTER_BOSS_BIRTH = $(if ($OuterBossBirth) { '1' } else { '0' })
    MT2_PROBE_OUTER_BOSS_PYRE = $(if ($OuterBossPyre) { '1' } else { '0' })
    MT2_PROBE_BATTLE_DISTANCE = "$BattleDistance"
    MT2_PROBE_PLANNER = $(if ($Planner) { '1' } else { '0' })
    MT2_PROBE_ADVISOR = $(if ($Advisor) { '1' } else { '0' })
    MT2_PROBE_PLAYER_ADVISOR = $(if ($PlayerAdvisor) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_DEVOTE_OBSERVATION = $(if ($AdvisorDevoteObservation) { '1' } else { '0' })
    MT2_PROBE_PLAYER_DEPLOYMENT_ONLY = $(if ($CapturePlayerDeploymentOnly) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_FLOOR_BROWSE = $(if ($AdvisorFloorBrowse) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_PRESENTATION = $(if ($AdvisorPresentation) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_DECK_CHOICE_DISPLAY = $(if ($AdvisorDeckChoiceDisplay) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_OFF_ROUTE = $(if ($AdvisorOffRoute) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_RAPID_CONTINUATION = $(if ($AdvisorRapidContinuation) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_RESTART = $(if ($AdvisorRestart) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_UNDO = $(if ($AdvisorUndo) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_END_TURN_CONFIRMATION = $(if ($AdvisorEndTurnConfirmation) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_REJECTED_DEPLOYMENT = $(if ($AdvisorRejectedDeployment) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_MIX_PROMPT = $(if ($AdvisorUnitMixPrompt) { 'unit' } elseif ($AdvisorMixPrompt) { '1' } else { '0' })
    MT2_PROBE_ADVISOR_SUMMON_PROMPT = $(if ($AdvisorSummonPrompt) { '1' } else { '0' })
    MT2_ADVISOR_SCREENSHOT = $(if ($Advisor) { '1' } else { '0' })
    MT2_PROBE_SEED = "$Seed"
    MT2_PROBE_PLANNER_TURN = "$PlannerTurn"
    MT2_PROBE_PLANNER_HORIZON = "$PlannerHorizon"
    MT2_PROBE_PLANNER_WHOLE_BATTLE = $(if ($PlannerWholeBattle) { '1' } else { '0' })
    MT2_PROBE_PLANNER_MAX_STEPS = "$PlannerMaxSteps"
    MT2_PROBE_PLANNER_SEARCH_WORKERS = "$PlannerSearchWorkers"
    MT2_PROBE_PLANNER_TACTICAL_SEED = $(if ($PlannerTacticalSeed) { '1' } else { '0' })
    MT2_PROBE_DOTNET_PLANNER = $(if ($DotNetPlanner) { Join-Path $workspace 'src/FixtureTools/bin/Release/net8.0/FixtureTools.dll' } else { '' })
    MT2_PROBE_PLANNER_DEPLOYMENT_ROOM = "$PlannerDeploymentRoom"
    MT2_PROBE_CHOSEN_INCANT_SPELL = $(if ($ChosenIncantSpell) { '1' } else { '0' })
    MT2_PROBE_ANGEL_DUO_INCANT = $(if ($AngelDuoIncant) { '1' } else { '0' })
    MT2_PROBE_ANGEL_DUO_HARVEST_DEATH = $(if ($AngelDuoHarvestDeath) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_ANGEL_DUO = $AngelDuoVariant
    MT2_PROBE_ORIGINAL_EARLY_OUTER_BOSS = $OriginalEarlyOuterBossVariant
    MT2_PROBE_ANGEL_DUO_FORCE_RELENTLESS = $(if ($AngelDuoForceRelentless) { '1' } else { '0' })
    MT2_PROBE_ANGEL_DUO_DEATH = $AngelDuoDeath
    MT2_PROBE_ANGEL_DUO_RELENTLESS_ENTRY = $(if ($AngelDuoRelentless) { '1' } else { '0' })
    MT2_PROBE_PLANNER_TIME_LIMIT_MS = "$PlannerTimeLimitMs"
    MT2_PROBE_PLANNER_INPUT = $(if ($PlannerInput) { (Resolve-Path -LiteralPath $PlannerInput).Path } else { '' })
    MT2_PROBE_DATA_DIR = $profile
    MT2_PROBE_ROLLING_TIMEOUT_SIGNAL = $rollingTimeoutSignal
    MT2_PROBE_SCENARIO = 'native-replay'
    MT2_PROBE_FULL_BATTLE = '1'
    MT2_PROBE_FULL_BATTLE_POLICY = $Policy
    MT2_PROBE_MODIFIERS = $(if ($RelicCardUnhealedHealthUpgrades) { 'relic-card-unhealed-upgrades' } elseif ($RelicCardStatusUpgrades) { 'relic-card-status-upgrades' } elseif ($ConditionalBattleRelicUpgrades) { 'conditional-relic-card-upgrades' } elseif ($Revival) { 'revival' } elseif ($TriggeredSummonsEquipment) { 'triggered-summon-equipment' + $(if ($TriggeredSummonsEquipmentOwned) { '-owned' } else { '' }) + $(if ($TriggeredSummonsDeath) { '-death' } else { '' }) + $(if ($TriggeredSummonsFresh) { '-fresh' } else { '' }) } elseif ($TriggeredSummonsDeath -and $TriggeredSummonsFresh) { 'triggered-summon-death-fresh' } elseif ($TriggeredSummonsDeath) { 'triggered-summon-death' } elseif ($TriggeredSummonsFresh) { 'triggered-summon-fresh' } elseif ($TriggeredSummons) { 'triggered-summon' } elseif ($SpawnPoints) { 'spawn-points' } elseif ($MultiSummonPoolNoPrimaryMissingFreshDeaths) { 'multi-summon-pool-no-primary-missing-fresh-deaths' } elseif ($MultiSummonPoolNoPrimaryMissingFresh) { 'multi-summon-pool-no-primary-missing-fresh' } elseif ($MultiSummonPoolAdditionalMissingFresh) { 'multi-summon-pool-additional-missing-fresh' } elseif ($MultiSummonPoolMissingFresh) { 'multi-summon-pool-missing-fresh' } elseif ($MultiSummonPoolAdditionalFresh) { 'multi-summon-pool-additional-fresh' } elseif ($MultiSummonPoolSingletonAdditional) { 'multi-summon-pool-singleton-additional' } elseif ($MultiSummonPoolNoPrimary) { 'multi-summon-pool-no-primary' } elseif ($MultiSummonPoolAdditional) { 'multi-summon-pool-additional' } elseif ($MultiSummonPool) { 'multi-summon-pool' } elseif ($MultiSummonAdditionalFresh) { 'multi-summon-additional-fresh' } elseif ($MultiSummonAdditional) { 'multi-summon-additional' } elseif ($MultiSummonFreshDeaths) { 'multi-summon-fresh-deaths' } elseif ($MultiSummonFresh) { 'multi-summon-fresh' } elseif ($MultiSummonUpgradeRestricted) { 'multi-summon-upgrade-restricted' } elseif ($MultiSummonUpgradeUnique) { 'multi-summon-upgrade-unique' } elseif ($MultiSummonUpgrade) { 'multi-summon-upgrade' } elseif ($MultiSummonZero) { 'multi-summon-zero' } elseif ($MultiSummon) { 'multi-summon' } elseif ($LethalRally) { 'rally-lethal' } elseif ($RallyTriggers) { 'rally-triggers' } elseif ($DyingHordeUpgrades) { 'dying-horde-upgrades' } elseif ($HordeUpgrades) { 'horde-upgrades' } elseif ($HordeDeath) { 'horde-death' } elseif ($HordeRemoval) { 'horde-removal' } elseif ($HarvestTriggers) { 'harvest-triggers' } elseif ($HordeStatuses) { 'horde-statuses' } elseif ($EquipmentAbilities) { 'equipment-abilities' } elseif ($AbilityEffects) { 'ability-effects' } elseif ($AbilityLifecycle) { 'ability-lifecycle' } elseif ($AbilityTeleport) { 'ability-teleport' } elseif ($AbilityActivationLethal) { 'ability-activation-lethal' } elseif ($AbilityActivationX) { 'ability-activation-x' } elseif ($AbilityActivation) { 'ability-activation' } elseif ($AbilityCache) { 'ability-cache' } elseif ($AbilityCooldown) { 'ability-cooldown' } elseif ($CompanionBoss) { 'companion-boss' } elseif ($ConditionalTriggers) { 'conditional-triggers' } elseif ($DetachedBonusDraw) { 'detached-bonus-draw' } elseif ($TriggerMutation) { 'trigger-mutation' } elseif ($EquipmentTriggers) { 'equipment-triggers' } elseif ($EquipmentOverflow) { 'equipment-overflow' } elseif ($EquipmentExhausted) { 'equipment-exhausted' } elseif ($Equipment) { 'equipment' } elseif ($DirectUnitUpgrades) { 'direct-unit-upgrades' } elseif ($RoomCapacityLethal) { 'room-capacity-lethal' } elseif ($RoomCapacity) { 'room-capacity' } elseif ($BonusDrawLethal) { 'bonus-draw-lethal' } elseif ($BonusDraw) { 'bonus-draw' } elseif ($XCostLethal) { 'x-cost-lethal' } elseif ($XCost) { 'x-cost' } elseif ($EnergyEffectsLethal) { 'energy-effects-lethal' } elseif ($EnergyEffects) { 'energy-effects' } elseif ($TriggeredStatus) { 'triggered-status' } elseif ($AttackTriggers) { 'attack-triggers' } elseif ($DyingUpgrades) { 'dying-upgrades' } elseif ($HitKill) { 'hit-kill' } elseif ($TerminalDeathDamage) { 'terminal-death-damage' } elseif ($DamageDeathQueue) { 'damage-death-queue' } elseif ($TriggeredDamage) { 'triggered-damage' } elseif ($PostCombatHealing) { 'post-combat-healing' } elseif ($TriggeredHealing) { 'triggered-healing' } elseif ($PreCombatLethal) { 'pre-combat-lethal' } elseif ($PreCombat) { 'pre-combat' } elseif ($CloneUpgradeRefresh) { 'clone-upgrade-refresh' } elseif ($PreHandDiscardLethal) { 'pre-hand-discard-lethal' } elseif ($PreHandDiscard) { 'pre-hand-discard' } elseif ($TeamTurnBegin) { 'team-turn-begin' } elseif ($UnitTurnBegin) { 'unit-turn-begin' } elseif ($SpawnTriggersLethal) { 'spawn-triggers-lethal' } elseif ($SpawnTriggers) { 'spawn-triggers' } elseif ($UnitTriggerUpgrades) { 'unit-trigger-upgrades' } elseif ($UnitUpgradeScaling) { 'unit-upgrade-scaling' } elseif ($StatusScaling) { 'status-scaling' } elseif ($DynamicStatistics) { 'dynamic-statistics' } elseif ($DamageScaling) { 'damage-scaling' } elseif ($GenerationLethal) { 'generation-lethal' } elseif ($Generation) { 'generation' } elseif ($HandRemovalLethal) { 'hand-removal-lethal' } elseif ($HandRemoval) { 'hand-removal' } elseif ($Drawing) { 'drawing' } elseif ($TargetFilters) { 'target-filters' } elseif ($NumericRangesLethal) { 'numeric-ranges-lethal' } elseif ($NumericRanges) { 'numeric-ranges' } elseif ($MaxHealthLethal) { 'max-health-lethal' } elseif ($MaxHealthSpells) { 'max-health-spells' } elseif ($AttackBuffs) { 'attack-buffs' } elseif ($CrossRoomTargets) { 'cross-room-targets' } elseif ($CrossRoomSpells) { 'cross-room-spells' } elseif ($RandomStatus) { 'random-status' } elseif ($RandomSpells) { 'random-spells' } elseif ($PostKillSpells) { 'post-kill-spells' } elseif ($TerminalSpells) { 'terminal-spells' } elseif ($RoomSpells) { 'room-spells' } elseif ($HealingTriggers) { 'healing-triggers' } elseif ($Healing) { 'healing' } elseif ($TargetedHandUpgrades) { 'targeted-hand-upgrades' } elseif ($HandUpgrades) { 'hand-upgrades' } elseif ($SacrificeUpgrades) { 'sacrifice-upgrades' } elseif ($DynamicUpgrades) { 'dynamic-upgrades' } elseif ($NumericUpgrades) { 'numeric-upgrades' } else { '' })
    MT2_PROBE_DIRECT_BRANCH = '1'
    MT2_PROBE_DEPTH = '100'
    MT2_PROBE_TARGET_TURN = '0'
    MT2_PROBE_SOURCE_PLAY_TURNS = ''
    MT2_PROBE_BRANCH_ANY_UNIT = '0'
    MT2_PROBE_FAST_REPLAY = '0'
    MT2_PROBE_GAME_SPEED = $GameSpeed
    MT2_PROBE_CHARACTER_REMOVAL = $(if ($CharacterRemoval) { '1' } else { '0' })
    MT2_PROBE_ENCHANTER_REMOVAL_TRACE = $(if ($TraceEnchanterRemoval) { '1' } else { '0' })
    MT2_PROBE_PREVIEW_REFERENCES = $(if ($PreviewReferences) { '1' } else { '0' })
    MT2_PROBE_RELIC_CATALOG = $(if ($RelicCatalog) { '1' } else { '0' })
    MT2_PROBE_EFFECT_OWNER_TYPE = $EffectOwnerType
    MT2_PROBE_PREVENT_MONSTER_DAMAGE_WITNESS = $(if ($OriginalPreventMonsterDamageWitness) { '1' } else { '0' })
    MT2_PROBE_LOSE_MONEY_ON_HIT = $(if ($OriginalLoseMoneyOnHitWitness) { '1' } else { '0' })
    MT2_PROBE_LOSE_MONEY_ON_HIT_BATTLE = $(if ($OriginalLoseMoneyOnHitBattle) { '1' } else { '0' })
    MT2_PROBE_ALL_UNIT_SUBTYPES = $(if ($OriginalAllSubtypesWitness) { '1' } else { '0' })
    MT2_PROBE_ALL_UNIT_SUBTYPES_BATTLE = $(if ($OriginalAllSubtypesBattle) { '1' } else { '0' })
    MT2_PROBE_SURGICAL_STRIKE_SUBTYPES = $(if ($OriginalSurgicalStrikeSubtypesWitness) { '1' } else { '0' })
    MT2_PROBE_DOUBLE_STATUS_EFFECTS = $(if ($OriginalDoubleStatusEffectsWitness) { '1' } else { '0' })
    MT2_PROBE_DOUBLE_STATUS_EFFECTS_BATTLE = $(if ($OriginalDoubleStatusEffectsBattle) { '1' } else { '0' })
    MT2_PROBE_LONELY_ROOMS_BATTLE = $(if ($OriginalLonelyRoomsBattle) { '1' } else { '0' })
    MT2_PROBE_SHUFFLE_UNITS_WITNESS = $(if ($OriginalShuffleUnitsWitness) { '1' } else { '0' })
    MT2_PROBE_SHUFFLE_UNITS_BATTLE = $(if ($OriginalShuffleUnitsBattle) { '1' } else { '0' })
    MT2_PROBE_SHUFFLE_UNITS_THREE_HOSTS = $(if ($ShuffleUnitsThreeHosts) { '1' } else { '0' })
    MT2_PROBE_DOUBLE_FRIENDLY_HEALTH_WITNESS = $(if ($OriginalDoubleFriendlyHealthWitness) { '1' } else { '0' })
    MT2_PROBE_DOUBLE_FRIENDLY_HEALTH_BATTLE = $(if ($OriginalDoubleFriendlyHealthBattle) { '1' } else { '0' })
    MT2_PROBE_BOTH_SIDES_UNITS_WITNESS = $(if ($OriginalBothSidesUnitsWitness) { '1' } else { '0' })
    MT2_PROBE_BOTH_SIDES_UNITS_BATTLE = $(if ($OriginalBothSidesUnitsBattle) { '1' } else { '0' })
    MT2_PROBE_BOTH_SIDES_UNITS_CARDLESS = $(if ($BothSidesUnitsCardless) { '1' } else { '0' })
    MT2_PROBE_PYRE_ABILITY_COOLDOWN_WITNESS = $OriginalPyreAbilityCooldownWitness
    MT2_PROBE_PYRE_STEWARD_DAMAGE = $(if ($OriginalPyreStewardDamageWitness) { '1' } else { '0' })
    MT2_PROBE_ZARIEL_PAIN_WITNESS = $(if ($OriginalZarielPainWitness) { $OriginalZarielPainTier.ToString() } else { '0' })
    MT2_PROBE_ZARIEL_DEVOTION_WITNESS = $(if ($OriginalZarielDevotionWitness) { '1' } else { '0' })
    MT2_PROBE_EMBEDDED_ROOM_WITNESS = $(if ($OriginalEmbeddedRoomWitness) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_WITNESS = $(if ($OriginalEndlessEnemyScalingWitness) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_FACTOR_BATCH = $(if ($EndlessEnemyScalingFactorBatch) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_ALL_WAVES = $(if ($EndlessEnemyScalingAllWaves) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_WHOLE_BATTLE = $(if ($EndlessEnemyScalingWholeBattle) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_SECOND_WAVE = $(if ($EndlessEnemyScalingControlledSecondWave) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_RING2_LATE_BOSS = $(if ($EndlessEnemyScalingRing2LateBoss) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_RING2_PAID_BOSS = $(if ($EndlessEnemyScalingRing2PaidBoss) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_CONTROLLED_NEXT_RING = $(if ($EndlessEnemyScalingControlledNextRing) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_CONTROLLED_LOOP2 = $(if ($EndlessEnemyScalingControlledLoop2) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_LOOP2_ADVISOR_OBSERVATION = $(if ($EndlessLoop2AdvisorObservation) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_LOOP2_ADVISOR_HANDOFF = $(if ($EndlessLoop2AdvisorHandoff) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_LOOP2_ADVISOR_FIRST_END_TURN = $(if ($EndlessLoop2AdvisorFirstEndTurn) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_LOOP2_CORRUPTION_PLAN = $EndlessEnemyScalingLoop2CorruptionPlan
    MT2_PROBE_ENDLESS_LOOP2_CORRUPTION_TERMINAL = $(if ($EndlessEnemyScalingLoop2CorruptionTerminal) { '1' } else { '0' })
    MT2_PROBE_ENDLESS_ENEMY_SCALING_CONTROLLED_DISTANCE = "$EndlessEnemyScalingControlledDistance"
    MT2_PROBE_ORIGINAL_PACT_DRAW = $(if ($OriginalPactDrawWitness) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_PACT_BATTLE = $(if ($OriginalPactDrawBattle) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_ENTROPY_DRAW = $(if ($OriginalEntropyDrawWitness) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_FHYRA_GOLD = $(if ($OriginalFhyraGoldWitness) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_FHYRA_BATTLE = $(if ($OriginalFhyraGoldBattle) { '1' } else { '0' })
    MT2_PROBE_PREVENT_MONSTER_DAMAGE_BATTLE = $(if ($OriginalPreventMonsterDamageBattle) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_RANDOMIZED_WAVES = $(if ($OriginalRandomizedWavesBattle) { '1' } else { '0' })
    MT2_PROBE_SECOND_FLOOR_ENEMY_OPENING = $(if ($SecondFloorEnemyOpeningFullBattle) { 'battle' } elseif ($OriginalSecondFloorEnemyOpening) { '1' } else { '0' })
    MT2_PROBE_HEAL_ON_ASCEND = $(if ($OriginalHealOnAscendWitness) { '1' } else { '0' })
    MT2_PROBE_FRONT_REANIMATION = $OriginalFrontReanimationWitness
    MT2_PROBE_FRONT_REANIMATION_FULL_BATTLE = $(if ($FrontReanimationFullBattle) { '1' } else { '0' })
    MT2_PROBE_DISABLED_ROOM_PREVIEW = $(if ($OriginalDisabledRoomPreviewBattle) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_MORE_TREASURE_UNITS = $(if ($OriginalMoreTreasureUnitsBattle) { '1' } else { '0' })
    MT2_PROBE_SKULL_COLLECTORS = $(if ($OriginalSkullCollectorsWitness) { [string]$SkullCollectorsTier } else { '0' })
    MT2_PROBE_SKULL_COLLECTORS_FULL_BATTLE = $(if ($SkullCollectorsFullBattle) { '1' } else { '0' })
    MT2_PROBE_HAND_AND_EMBER_WITNESS = $OriginalHandAndEmberWitness
    MT2_PROBE_ORIGINAL_BATTLE_SETUP = $(if ($OriginalBattleSetupWitness -eq 'Stock') { 'Stock' } elseif ($OriginalBattleSetupWitness) { 'Modified' } else { '' })
    MT2_PROBE_PLACEMENT_MUTATORS_WITNESS = $(if ($PlacementSummonBlockOnly) { 'block' } elseif ($OriginalPlacementMutatorsWitness) { '1' } else { '0' })
    MT2_PROBE_BIG_MONSTERS_CREATION = $(if ($OriginalBigMonstersCreationWitness) { '1' } else { '0' })
    MT2_PROBE_SPELL_DAMAGE_MOVE = $(if ($OriginalSpellDamageMoveWitness) { '1' } else { '0' })
    MT2_PROBE_RANDOM_SPELL_TARGETS_WITNESS = $(if ($OriginalRandomSpellTargetsWitness) { '1' } else { '0' })
    MT2_PROBE_RANDOM_SPELL_TARGETS_BATTLE = $(if ($OriginalRandomSpellTargetsBattle) { '1' } else { '0' })
    MT2_PROBE_RANDOM_JUST_CAUSE_WITNESS = $(if ($OriginalRandomJustCauseWitness) { '1' } else { '0' })
    MT2_PROBE_PERSISTENT_MONSTER_HP_WITNESS = $(if ($OriginalPersistentMonsterHpWitness) { '1' } else { '0' })
    MT2_PROBE_PERSISTENT_MONSTER_HP_BATTLE = $(if ($OriginalPersistentMonsterHpBattle) { '1' } else { '0' })
    MT2_PROBE_PERSISTENT_HP_CAMPAIGN = $(if ($PersistentMonsterHpCampaignContinuation) { '1' } else { '0' })
    MT2_PROBE_PERSISTENT_HP_RELOAD = $(if ($OriginalPersistentMonsterHpReload) { '1' } else { '0' })
    MT2_PROBE_PERSISTENT_HP_INPUT_SHA256 = $(if ($OriginalPersistentMonsterHpReload) { $persistentInputSaveHash } else { '' })
    MT2_PROBE_PERSISTENT_HP_INPUT_RUN_ID = $(if ($OriginalPersistentMonsterHpReload) { $persistentInputRunId } else { '' })
    MT2_PROBE_PERSISTENT_HP_ABOVE_MAX_AND_DEATH = $(if ($PersistentMonsterHpAboveMaxAndDeath) { '1' } else { '0' })
    MT2_PROBE_SAVIOR_CHAMPION_RANK = [string]$OriginalSaviorChampionRank
    MT2_PROBE_LAZARUS_DEVOUR_RANK = [string]$OriginalLazarusDevourRank
    MT2_PROBE_GLUTTON_ONFEED = $(if ($OriginalGluttonOnFeedWitness) { '1' } else { '0' })
    MT2_PROBE_BLIGHTED_TOTEM = $(if ($OriginalBlightedTotemWitness) { '1' } else { '0' })
    MT2_PROBE_STARDUST_HEAL_DRAW = $(if ($OriginalStardustHealDrawWitness) { '1' } else { '0' })
    MT2_PROBE_LITTLE_FADE_COST_WITNESS = $(if ($OriginalLittleFadeBuffFriendlyWitness) { 'BuffFriendly' }
        elseif ($OriginalLittleFadePermanentSpikesWitness) { 'PermanentSpikes' } elseif ($OriginalLittleFadeCostWitness) { '1' } else { '0' })
    MT2_PROBE_CARD_CATALOG = $(if ($CardCatalog) { '1' } else { '0' })
    MT2_PROBE_SUMMON_CHOICE_CALIBRATION = $(if ($SummonChoiceCalibration) { '1' } else { '0' })
    MT2_PROBE_ROOM_HEALTH_MECHANISM_BATCH = $(if ($RoomHealthMechanismBatch) { '1' } else { '0' })
    MT2_PROBE_JUICE_MECHANISM_BATCH = $(if ($JuiceMechanismBatch) { '1' } else { '0' })
    MT2_PROBE_PERCENTAGE_STATS_BATCH = $(if ($PercentageStatsMechanism) { '1' } else { '0' })
    MT2_PROBE_LATE_ATTACK_BATCH = $(if ($LateAttackMechanism) { '1' } else { '0' })
    MT2_PROBE_CAMPAIGN_RELICS = $(if ($CampaignRelicCalibration) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_SAVAGERY_DECK_UPGRADE = $(if ($OriginalSavageryDeckUpgrade) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_SAVAGERY_COMBAT = $(if ($OriginalSavageryChampionCombat) { '1' } else { '0' })
    MT2_PROBE_ORIGINAL_GOLD_MULTIPLIER = $(if ($OriginalGoldRewardMultiplier -eq 'Double') { 'Double' } elseif ($OriginalGoldRewardMultiplier) { 'Half' } else { '' })
    MT2_PROBE_CAMPAIGN_DRAFTS = $(if ($CampaignDraftCalibration) { '1' } else { '0' })
    MT2_PROBE_CAMPAIGN_POST_BATTLE = $(if ($CampaignPostBattleCalibration) { '1' } else { '0' })
    MT2_PROBE_CAMPAIGN_BATTLE_RESOURCES = $(if ($CampaignBattleResourceCalibration) { '1' } else { '0' })
    MT2_PROBE_CAMPAIGN_PURGE_GOLD = $(if ($CampaignPurgeGoldCalibration) { '1' } else { '0' })
    MT2_PROBE_CAMPAIGN_DECK_COPY = $(if ($CampaignDeckCopyCalibration) { '1' } else { '0' })
    MT2_PROBE_CAMPAIGN_DRAFT_ENHANCER_COUNT = $(if ($CampaignDraftEnhancerCountCalibration) { '1' } else { '0' })
    MT2_PROBE_FULL_RULE_CATALOG = $(if ($FullRuleCatalog) { '1' } else { '0' })
    MT2_PROBE_UPGRADE_MASKS = $(if ($UpgradeMasks) { '1' } else { '0' })
    MT2_PROBE_MODIFIER_OVERFLOW = $(if ($ModifierOverflow) { '1' } else { '0' })
    MT2_PROBE_TRAIT_COMPOSITION = $(if ($TraitComposition) { '1' } else { '0' })
    MT2_PROBE_CARD_STATUS_COMPOSITION = $(if ($CardStatusComposition) { '1' } else { '0' })
    MT2_PROBE_OWNED_CARD_MASKS = $(if ($OwnedCardMasks) { '1' } else { '0' })
    MT2_PROBE_CARD_UPGRADE_LIFECYCLE = $(if ($CardUpgradeLifecycle) { '1' } else { '0' })
    MT2_PROBE_BRANCH_CARD_MASKS = $(if ($BranchCardMasks -or $CardCatalog) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_UPGRADES = $(if ($RelicCardUpgrades) { '1' } else { '0' })
    MT2_PROBE_BATTLE_RELIC_UPGRADES = $(if ($BattleRelicUpgrades) { '1' } else { '0' })
    MT2_PROBE_CONDITIONAL_BATTLE_RELIC_UPGRADES = $(if ($ConditionalBattleRelicUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_STATUS_UPGRADE = $(if ($RelicCardStatusUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_PIERCING_UPGRADE = $(if ($RelicCardPiercingUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_SELF_PURGE_UPGRADE = $(if ($RelicCardSelfPurgeUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_EXHAUST_UPGRADE = $(if ($RelicCardExhaustUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_EPHEMERAL_UPGRADE = $(if ($RelicCardEphemeralUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_HEALTH_UPGRADE = $(if ($RelicCardHealthUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_UNHEALED_UPGRADE = $(if ($RelicCardUnhealedHealthUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_ABILITY_UPGRADE = $(if ($RelicCardAbilityUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_TRIGGER_UPGRADE = $(if ($RelicCardTriggerUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_CAST_TRIGGER_UPGRADE = $(if ($RelicCardCastTriggerUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_CAST_TRIGGER_UNIT_UPGRADE = $(if ($RelicCardCastTriggerUnitUpgrades) { '1' } else { '0' })
    MT2_PROBE_RELIC_CARD_REPLACEMENT_UPGRADE = $(if ($RelicCardReplacementUpgrades) { '1' } else { '0' })
    MT2_PROBE_GENERATION = $(if ($Generation) { '1' } else { '0' })
    MT2_PROBE_MIXED_CARDLESS_RELIC_ORDER = $(if ($MixedCardlessRelicOrder) { '1' } else { '0' })
    MT2_PROBE_SETTLE_DEATH_DISSOLVES = $(if ($SettleDeathDissolves) { '1' } else { '0' })
    MT2_PROBE_SETTLE_CARD_ANIMATIONS = $(if ($SettleCardAnimations) { '1' } else { '0' })
    MT2_PROBE_STATUS_CALLBACKS = $(if ($HordeStatuses -or $StatusCallbacks) { '1' } else { '0' })
    MT2_PROBE_STATUS_CALLBACK_ACTIONS = $(if ($StatusCallbackActions) { '1' } else { '0' })
    MT2_PROBE_PHYSICAL_SPAWNPOINTS = $(if ($PhysicalSpawnPoints) { '1' } else { '0' })
    MT2_PROBE_ISOLATED_CONDUIT = $(if ($IsolatedUnitConduit) { '1' } else { '0' })
    MT2_PROBE_BINARY_CAPTURE = $(if ($BinaryCapture) { '1' } else { '0' })
    MT2_PROBE_CAPTURE_JSON = $(if ($CaptureJson) { '1' } else { '0' })
    MT2_PROBE_NO_TIMEOUT = '1'
    MT2_PROBE_ISOLATE_PREVIEW_RNG = $(if ($OriginalDevoteTreasure -or $OriginalSummonChoice -or $OriginalPunishedSkills -or $OriginalSpiteEquipment -or $OriginalPunishedSpike -or $OriginalPunishedSpells -or $OriginalMissingHealthStatus -or $OriginalPunishedUnits -or $OriginalHalo -or $OriginalPenitent -or $OriginalCloister -or $OriginalSpare -or $OriginalExaltation -or $OriginalUpgradeEnchantment -or $OriginalFriendlyDamageStatus -or $OriginalMissingHealthUpgrade -or $OriginalDevotionUpgrade -or $OriginalDragThemDown -or $OriginalWickedFervor -or $OriginalArbitraryVerdict -or $OnCastGroupsBattle -or $TriggeredStatus -or $PersistentEnchantments -or $OriginalSupportUnits -or $OriginalDivineDancer -or $OriginalIsolatedUnitBatch -or $OriginalIsolatedColdstrikeSiren -or $isolatedUnitIds.Count -gt 0) { '1' } else { '0' })
    MT2_PROBE_ISOLATE_UI_RNG = $(if ($OriginalDevoteTreasure -or $OriginalSummonChoice -or $OriginalPunishedSkills -or $OriginalSpiteEquipment -or $OriginalPunishedSpike -or $OriginalPunishedSpells -or $OriginalMissingHealthStatus -or $OriginalPunishedUnits -or $OriginalHalo -or $OriginalPenitent -or $OriginalCloister -or $OriginalSpare -or $OriginalExaltation -or $OriginalUpgradeEnchantment -or $OriginalFriendlyDamageStatus -or $OriginalMissingHealthUpgrade -or $OriginalDevotionUpgrade -or $OriginalDragThemDown -or $OriginalWickedFervor -or $OriginalArbitraryVerdict -or $OnCastGroupsBattle -or $CompanionBoss -or $ConditionalTriggers -or $DetachedBonusDraw -or $RoomCapacity -or $RoomCapacityLethal -or $RoomCapacityAttachment -or $BonusDraw -or $BonusDrawLethal -or $NumericRanges -or $NumericRangesLethal -or $Drawing -or $TriggeredHealing -or $PostCombatHealing -or $TriggeredDamage -or $DamageDeathQueue -or $TerminalDeathDamage -or $HitKill -or $DyingUpgrades -or $AttackTriggers -or $TriggeredStatus) { '1' } else { '0' })
    MT2_PROBE_STATISTIC_QUERIES = $(if ($StatisticQueries) { '1' } else { '0' })
    MT2_PROBE_STATISTIC_OVERFLOW = $(if ($StatisticOverflow) { '1' } else { '0' })
    MT2_PROBE_MONSTER_DAMAGE_STATISTICS = $(if ($MonsterDamageStatistics) { '1' } else { '0' })
    MT2_PROBE_HORDE_STATS = $(if ($HordeStats) { '1' } else { '0' })
    MT2_PROBE_ENCHANTMENT_LIFECYCLE = $(if ($EnchantmentLifecycle) { '1' } else { '0' })
    MT2_PROBE_ENCHANTMENT_COMBAT = $(if ($EnchantmentCombat) { '1' } else { '0' })
    MT2_PROBE_ENCHANTMENT_COMBAT_ONLY = $(if ($EnchantmentCombatOnly) { '1' } else { '0' })
    MT2_PROBE_HALF_HEALTH_DEATHWISH = $(if ($HalfHealthDeathwishOnly) { '1' } else { '0' })
    MT2_PROBE_HALF_HEALTH_LIFECYCLE = $(if ($HalfHealthLifecycleOnly -or $MaximumHealthLethalPreviewOnly -or $DamageCardPreviewOnly) { '1' } else { '0' })
    MT2_PROBE_MAXIMUM_HEALTH_LETHAL_PREVIEW = $(if ($MaximumHealthLethalPreviewOnly) { '1' } else { '0' })
    MT2_PROBE_DIRECT_DAMAGE_CARD_HOVER = $(if ($DamageCardPreviewOnly) { '1' } else { '0' })
    MT2_PROBE_COMPOSITE_DAMAGE_CARD_HOVER = $(if ($DamageCardPreviewExtended) { '1' } else { '0' })
    MT2_PROBE_RANDOM_DAMAGE_CARD_HOVER = $(if ($DamageCardPreviewRandom) { '1' } else { '0' })
    MT2_PROBE_HEALING_DAMAGE_CARD_HOVER = $(if ($DamageCardPreviewHealing) { '1' } else { '0' })
    MT2_PROBE_ONCAST_GROUPS_CARD_HOVER = $(if ($DamageCardPreviewGroups) { '1' } else { '0' })
    MT2_PROBE_DAMAGE_CARD_COMPOSITIONS = $(if ($DamageCardPreviewCompositions) { '1' } else { '0' })
    MT2_PROBE_DAMAGE_CARD_BOUNDARIES = $(if ($DamageCardPreviewBoundaries) { '1' } else { '0' })
    MT2_PROBE_MAXIMUM_HEALTH_LETHAL_PREVIEW_ENEMY = $(if (($MaximumHealthLethalPreviewOnly -or $DamageCardPreviewOnly) -and $MaximumHealthLethalPreviewTeam -eq 'Enemy') { '1' } else { '0' })
    MT2_PROBE_ZEAL_STATUS = $(if ($ZealStatusOnly -or $ZealHordeOnly -or $HordeMaximumOnly) { '1' } else { '0' })
    MT2_PROBE_ZEAL_HORDE = $(if ($ZealHordeOnly -or $HordeMaximumOnly) { '1' } else { '0' })
    MT2_PROBE_HORDE_MAXIMUM = $(if ($HordeMaximumOnly) { '1' } else { '0' })
    MT2_PROBE_DEVOTION = $(if ($DevotionOnly) { '1' } else { '0' })
    MT2_PROBE_RELENTLESS = $(if ($RelentlessOnly) { '1' } else { '0' })
    MT2_PROBE_HALF_HEALTH_MAXIMUM = $(if ($HalfHealthMaximumOnly) { '1' } else { '0' })
    MT2_PROBE_HALF_HEALTH_UPGRADE = $(if ($HalfHealthUpgradeOnly) { '1' } else { '0' })
    MT2_PROBE_HALF_HEALTH_UPGRADE_EFFECTS = $(if ($HalfHealthUpgradeEffectsOnly) { '1' } else { '0' })
    MT2_PROBE_DAMAGE_REACTIONS = $(if ($DamageReactionsOnly) { '1' } else { '0' })
    MT2_PROBE_DAMAGE_REACTION_REVIVAL = $(if ($DamageReactionRevivalOnly) { '1' } else { '0' })
    MT2_PROBE_DAMAGE_REACTION_FINAL_DEATH = $(if ($DamageReactionFinalDeathOnly) { '1' } else { '0' })
    MT2_PROBE_ENCHANTMENT_WORLD = $(if ($EnchantmentWorld) { '1' } else { '0' })
    MT2_PROBE_TRIGGER_REPEATS = $(if ($TriggerRepeats) { '1' } else { '0' })
}
if ($AdvisorSummonPrompt) {
    $environment['MT2_PROBE_GRIM_FLIGHT_RANK'] = [string]$summonCheckpoint.GrimFlightRank
    $environment['MT2_PROBE_ADVISOR_SUMMON_CHECKPOINT_SHA256'] = $summonCheckpoint.SaveSHA256
}
if ($ContinueToNextRing) {
    $environment.MT2_PROBE_CAMPAIGN_AFTER_REPLAY = '0'
    $environment.MT2_PROBE_CAMPAIGN_STOP_RING = [string]($BattleDistance + 2)
}
if ($PersistentMonsterHpCampaignContinuation) {
    $environment.MT2_PROBE_CAMPAIGN_AFTER_REPLAY = '1'
    $environment.MT2_PROBE_CAMPAIGN_STOP_RING = '2'
}
if ($EquipmentBuff) { $environment['MT2_PROBE_MODIFIERS'] = 'equipment-buff' }
if ($ForgePointsEffects) { $environment['MT2_PROBE_MODIFIERS'] = 'forge-points' }
if ($TriggeredSummonsRevival) {
    $environment['MT2_PROBE_MODIFIERS'] = 'triggered-summon-equipment-owned-death-revival' + $(if ($TriggeredSummonsFresh) { '-fresh' } else { '' })
}
if ($HordeMerge) { $environment['MT2_PROBE_MODIFIERS'] = 'horde-merge' }
if ($Bump) { $environment['MT2_PROBE_MODIFIERS'] = 'bump' }
if ($OriginalDamageOnFloorTransition) { $environment['MT2_PROBE_ORIGINAL_FLOOR_TRANSITION_DAMAGE'] = '1' }
if ($OriginalPyregelOnAscend) { $environment['MT2_PROBE_ORIGINAL_PYREGEL_ON_ASCEND'] = '1' }
if ($UnitClone) { $environment['MT2_PROBE_MODIFIERS'] = 'unit-clone' }
if ($UnitCopy) { $environment['MT2_PROBE_MODIFIERS'] = 'unit-copy' }
if ($HeroCopy) { $environment['MT2_PROBE_MODIFIERS'] = 'hero-copy' }
if ($SpawnEnchant) { $environment['MT2_PROBE_MODIFIERS'] = 'spawn-enchant' }
if ($Purify) {
    $environment['MT2_PROBE_MODIFIERS'] = $(if ($PurifyQueues) { 'purify-queues' } else { 'purify' })
    $environment['MT2_PROBE_STATUS_CALLBACKS'] = '1'
}

if ($SpawnStatusRelics) {
    $environment['MT2_PROBE_MODIFIERS'] = $(if ($OriginalSpawnCombatRelics) { 'spawn-status-relics-combat' } elseif ($OriginalChicotRelic) { 'spawn-status-relics-boss-mute' } elseif ($OriginalTunedGearRelic) { 'spawn-status-relics-tuned-gear' } elseif ($OriginalEggTransformation) { 'spawn-status-relics-egg-transformation' } elseif ($OriginalEggHatchRelic) { 'spawn-status-relics-egg-hatch' } elseif ($OriginalTeamSpawnStatusRelic) { 'spawn-status-relics-team-wide' } elseif ($OriginalStealthWaxersRelic) { 'spawn-status-relics-stealth-waxers' } elseif ($SpawnStatusRelicsClones) { 'spawn-status-relics-clones' } else { 'spawn-status-relics' })
    $environment['MT2_PROBE_STATUS_CALLBACKS'] = '1'
}
if ($OriginalEggCard -or $OriginalEggCardDelayed) {
    $environment['MT2_PROBE_MODIFIERS'] = $(if ($OriginalEggCardDelayed) { 'original-egg-card-delayed' } else { 'original-egg-card' })
    $environment['MT2_PROBE_STATUS_CALLBACKS'] = '1'
}
if ($OriginalDoubleUnitsTriggeredSpawn) { $environment['MT2_PROBE_DOUBLE_UNITS_TRIGGERED'] = '1' }
if ($MixedCardlessRelicOrder) {
    $environment['MT2_PROBE_MODIFIERS'] = 'spawn-status-relics-mixed-cardless-order'
}
if ($RelicCardPiercingUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-piercing-upgrades' }
if ($RelicCardSelfPurgeUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-self-purge-upgrades' }
if ($RelicCardExhaustUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-exhaust-upgrades' }
if ($RelicCardEphemeralUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-ephemeral-upgrades' }
if ($RelicCardHealthUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-health-upgrades' }
if ($RelicCardAbilityUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-ability-upgrades' }
if ($RelicCardTriggerUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-trigger-upgrades' }
if ($RelicCardCastTriggerUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-cast-trigger-upgrades' }
if ($RelicCardCastTriggerUnitUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-cast-trigger-unit-upgrades' }
if ($RelicCardReplacementUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'relic-card-replacement-upgrades' }
if ($IncantRelics) { $IncantRelic = $true }
if ($IncantRelic) { $Incant = $true }
if ($Incant) {
    $environment['MT2_PROBE_MODIFIERS'] = $(if ($IncantRelics) { 'incant-relic-combined' } elseif ($IncantRelic) { 'incant-relic' } elseif ($IncantThresholds) { 'incant-thresholds' } else { 'incant' })
    $environment['MT2_PROBE_STATUS_CALLBACKS'] = '1'
}
if ($AbilityIncant) {
    $environment['MT2_PROBE_MODIFIERS'] = 'ability-incant'
    $environment['MT2_PROBE_STATUS_CALLBACKS'] = '1'
}
if ($PersistentEnchantments) {
    $environment['MT2_PROBE_MODIFIERS'] = 'persistent-enchantment' + $(if ($PersistentEnchantmentRandomPools) { '-random' } else { '' }) +
        $(if ($PersistentEnchantmentRevivals) { '-revivals' } elseif ($PersistentEnchantmentDeaths) { '-deaths' } elseif ($PersistentEnchantmentUpgrades) { '-upgrades' } elseif ($PersistentEnchantmentSummons) { '-summons' + $(if ($PersistentEnchantmentSummonsFresh) { '-fresh' } else { '' }) } else { '' })
}
if ($Sentry -or $SentryLethal) {
    $environment['MT2_PROBE_MODIFIERS'] = $(if ($SentryLethal) { 'sentry-lethal' } else { 'sentry' })
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($SacrificeEffects) {
    $environment['MT2_PROBE_MODIFIERS'] = 'sacrifice-effects'
}
if ($SetHealth) { $environment['MT2_PROBE_MODIFIERS'] = 'set-health' }
if ($SoldierOfFortune) { $environment['MT2_PROBE_MODIFIERS'] = 'soldier-of-fortune' }
if ($RestorationDetonation) { $environment['MT2_PROBE_MODIFIERS'] = 'restoration-detonation' }
if ($RunCardGeneration) { $environment['MT2_PROBE_MODIFIERS'] = 'run-card-generation' }
if ($ArmamentDrive) { $environment['MT2_PROBE_MODIFIERS'] = 'armament-drive' }
if ($Preserve) { $environment['MT2_PROBE_MODIFIERS'] = 'preserve' }
if ($CardDuplicate) { $environment['MT2_PROBE_MODIFIERS'] = 'card-duplicate' }
if ($StardustInvocation) { $environment['MT2_PROBE_MODIFIERS'] = 'stardust-invocation' }
if ($AdaptiveMutation) { $environment['MT2_PROBE_MODIFIERS'] = 'adaptive-mutation' }
if ($Mixalot) { $environment['MT2_PROBE_MODIFIERS'] = 'mixalot' }
if ($SmallBox) { $environment['MT2_PROBE_MODIFIERS'] = 'small-box' }
if ($MagneticRelay) { $environment['MT2_PROBE_MODIFIERS'] = 'magnetic-relay' }
if ($TranscendImp) { $environment['MT2_PROBE_MODIFIERS'] = 'transcend-imp' }
if ($FusedWeaponry) { $environment['MT2_PROBE_MODIFIERS'] = 'fused-weaponry' }
if ($EclipseChamber) { $environment['MT2_PROBE_MODIFIERS'] = 'eclipse-chamber' }
if ($EclipseChamberCallbacks) { $environment['MT2_PROBE_ECLIPSE_CALLBACKS'] = '1' }
if ($EclipseChamberShadeCallbacks) { $environment['MT2_PROBE_ECLIPSE_SHADE_CALLBACKS'] = '1' }
if ($EclipseChamberMovement) { $environment['MT2_PROBE_ECLIPSE_MOVEMENT'] = '1' }
if ($EclipseChamberEnemyMovement) { $environment['MT2_PROBE_ECLIPSE_ENEMY_MOVEMENT'] = '1' }
if ($EclipseChamberEnemyCallbacks) { $environment['MT2_PROBE_ECLIPSE_ENEMY_CALLBACKS'] = '1' }
if ($EclipseChamberEnemyConduit) { $environment['MT2_PROBE_ECLIPSE_ENEMY_CONDUIT'] = '1' }
if ($EclipseChamberMixedConduit) { $environment['MT2_PROBE_ECLIPSE_MIXED_CONDUIT'] = '1' }
if ($OriginalRoomCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-room-cards' }
if ($OriginalForgeCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-forge-cards' }
if ($OriginalStatusCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-status-cards' }
if ($OriginalDeckSpell) { $environment['MT2_PROBE_MODIFIERS'] = 'original-deck-spell' }
if ($OriginalDeepOffering) { $environment['MT2_PROBE_MODIFIERS'] = 'original-deep-offering' }
if ($OriginalMolded) { $environment['MT2_PROBE_MODIFIERS'] = 'original-molded' }
if ($OriginalBrokenMemories) { $environment['MT2_PROBE_MODIFIERS'] = 'original-broken-memories' }
if ($OriginalWickedBlaze) { $environment['MT2_PROBE_MODIFIERS'] = 'original-wicked-blaze' }
if ($OriginalOfferingToken) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-offering-token'
    $environment['MT2_PROBE_OFFERING_TOKEN_DISCARD_DRAWN'] = $(if ($OriginalOfferingTokenDiscardDrawn) { '1' } else { '0' })
}
if ($OriginalMoonRitual) { $environment['MT2_PROBE_MODIFIERS'] = 'original-moon-ritual' }
if ($OriginalSelfPurgeEnergyGain) { $environment['MT2_PROBE_MODIFIERS'] = 'original-self-purge-energy-gain' }
if ($OriginalSmeltedTreasure) { $environment['MT2_PROBE_MODIFIERS'] = 'original-smelted-treasure' }
if ($OriginalPyreGro) { $environment['MT2_PROBE_MODIFIERS'] = 'original-pyre-gro' }
if ($OriginalDeadlyVariant) { $environment['MT2_PROBE_MODIFIERS'] = 'original-deadly-variant' }
if ($OriginalDrain) { $environment['MT2_PROBE_MODIFIERS'] = 'original-drain' }
if ($OriginalStarterFrostbiteDiscard) { $environment['MT2_PROBE_MODIFIERS'] = 'original-starter-frostbite-discard' }
if ($OriginalFeedingFrenzy) { $environment['MT2_PROBE_MODIFIERS'] = 'original-feeding-frenzy' }
if ($OriginalTitansGratitude) { $environment['MT2_PROBE_MODIFIERS'] = 'original-titans-gratitude' }
if ($OriginalPerfectInsanity) { $environment['MT2_PROBE_MODIFIERS'] = 'original-perfect-insanity' }
if ($OriginalStarterReform) { $environment['MT2_PROBE_MODIFIERS'] = 'original-starter-reform' }
if ($OriginalRapidRaise) { $environment['MT2_PROBE_MODIFIERS'] = 'original-rapid-raise' }
if ($Goldmance) { $environment['MT2_PROBE_MODIFIERS'] = 'goldmance' }
if ($EngineUpgrade) { $environment['MT2_PROBE_MODIFIERS'] = 'engine-upgrade' }
if ($StewardsQuarters) { $environment['MT2_PROBE_MODIFIERS'] = 'stewards-quarters' }
if ($ZoneOfSilence) { $environment['MT2_PROBE_MODIFIERS'] = 'zone-of-silence' }
if ($Memorial) { $environment['MT2_PROBE_MODIFIERS'] = 'memorial' }
if ($Planetarium) { $environment['MT2_PROBE_MODIFIERS'] = 'planetarium' }
if ($GrowRoom) { $environment['MT2_PROBE_MODIFIERS'] = 'grow-room' }
if ($MushyRoom) { $environment['MT2_PROBE_MODIFIERS'] = 'mushy-room' }
if ($OriginalPiercingCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-piercing-cards' }
if ($InfernoRoom) { $environment['MT2_PROBE_MODIFIERS'] = 'inferno-room' }
if ($OriginalConsumeCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-consume-cards' }
if ($OriginalStrongMagicCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-strong-magic-cards' }
if ($OriginalXDamageCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-x-damage-cards' }
if ($OriginalUnpurgableCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-unpurgable-cards' }
if ($OriginalHandCosts) { $environment['MT2_PROBE_MODIFIERS'] = 'original-hand-costs' }
if ($OriginalLimitedRange) { $environment['MT2_PROBE_MODIFIERS'] = 'original-limited-range' }
if ($OriginalMonsterHandCosts) { $environment['MT2_PROBE_MODIFIERS'] = 'original-monster-hand-costs' }
if ($OriginalUnplayableCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-unplayable-cards' }
if ($OriginalPermafrostCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-permafrost-cards' }
if ($HoldoverCalibration) { $environment['MT2_PROBE_HOLDOVER_CALIBRATION'] = '1' }
if ($HoldoverVariants) { $environment['MT2_PROBE_HOLDOVER_VARIANTS'] = '1' }
if ($PermanentTraits) { $environment['MT2_PROBE_PERMANENT_TRAITS'] = '1' }
if ($TitaniteCalibration) { $environment['MT2_PROBE_TITANITE'] = '1' }
if ($TitaniteCombinations) { $environment['MT2_PROBE_TITANITE_COMBINATIONS'] = '1' }
if ($StatusTriggerOrder) { $environment['MT2_PROBE_STATUS_TRIGGER_ORDER'] = '1' }
if ($TitaniteWeakness) { $environment['MT2_PROBE_TITANITE_WEAKNESS'] = '1' }
if ($BossPreviewEnchantments) { $environment['MT2_PROBE_BOSS_PREVIEW_ENCHANTMENTS'] = '1' }
if ($OriginalOverflowCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-overflow-cards' }
if ($OriginalCorruptRestricted) { $environment['MT2_PROBE_MODIFIERS'] = 'original-corrupt-restricted' }
if ($OriginalStatusStackDamage) { $environment['MT2_PROBE_MODIFIERS'] = 'original-status-stack-damage' }
if ($OriginalSpecificCardDamage) { $environment['MT2_PROBE_MODIFIERS'] = 'original-specific-card-damage' }
if ($OriginalScaledEnergy) { $environment['MT2_PROBE_MODIFIERS'] = 'original-scaled-energy' }
if ($OriginalStatusRemovalScaling) { $environment['MT2_PROBE_MODIFIERS'] = 'original-status-removal-scaling' }
if ($OriginalEffectApplications) { $environment['MT2_PROBE_MODIFIERS'] = 'original-effect-applications' }
if ($OriginalPileDraw) { $environment['MT2_PROBE_MODIFIERS'] = 'original-pile-draw' }
if ($OriginalCardDrawPotion) { $environment['MT2_PROBE_MODIFIERS'] = 'original-card-draw-potion' }
if ($OriginalAcceleratedIncubation) { $environment['MT2_PROBE_MODIFIERS'] = 'original-accelerated-incubation' }
if ($OriginalEagerConscript) { $environment['MT2_PROBE_MODIFIERS'] = 'original-eager-conscript' }
if ($OriginalSpawningPods) { $environment['MT2_PROBE_MODIFIERS'] = 'original-spawning-pods' }
if ($OriginalMindsOfTheirOwn) { $environment['MT2_PROBE_MODIFIERS'] = 'original-minds-of-their-own' }
if ($OriginalMetallurgy) { $environment['MT2_PROBE_MODIFIERS'] = 'original-metallurgy' }
if ($OriginalGrowRoomSmeltObservation) { $environment['MT2_PROBE_ORIGINAL_GROW_ROOM_SMELT_OBSERVATION'] = '1' }
if ($OriginalFertileGround) { $environment['MT2_PROBE_MODIFIERS'] = 'original-fertile-ground' }
if ($OriginalCoverOfNight) { $environment['MT2_PROBE_MODIFIERS'] = 'original-cover-of-night' }
if ($OriginalWaxenSpike) { $environment['MT2_PROBE_MODIFIERS'] = 'original-waxen-spike' }
if ($OriginalImpPressive) { $environment['MT2_PROBE_MODIFIERS'] = 'original-imp-pressive' }
if ($OriginalTomeOfEvergrowth) { $environment['MT2_PROBE_MODIFIERS'] = 'original-tome-of-evergrowth' }
if ($OriginalTomeOfTheLostPath) { $environment['MT2_PROBE_MODIFIERS'] = 'original-tome-of-the-lost-path' }
if ($OriginalMakeItRain) { $environment['MT2_PROBE_MODIFIERS'] = 'original-make-it-rain' }
if ($OriginalDeathroar) { $environment['MT2_PROBE_MODIFIERS'] = 'original-deathroar' }
if ($OriginalGreenRecruit) { $environment['MT2_PROBE_MODIFIERS'] = 'original-green-recruit' }
if ($OriginalPrimordium) { $environment['MT2_PROBE_MODIFIERS'] = 'original-primordium' }
if ($OriginalCheeryDeathcap) { $environment['MT2_PROBE_MODIFIERS'] = 'original-cheery-deathcap' }
if ($OriginalEnthusiasticFan) { $environment['MT2_PROBE_MODIFIERS'] = 'original-enthusiastic-fan' }
if ($OriginalCopyMorselTwice) { $environment['MT2_PROBE_MODIFIERS'] = 'original-copy-morsel-twice' }
if ($OriginalLazarusLeagueSpike) { $environment['MT2_PROBE_MODIFIERS'] = 'original-lazarus-league-spike' }
if ($OriginalTomeOfContracts) { $environment['MT2_PROBE_MODIFIERS'] = 'original-tome-of-contracts' }
if ($OriginalPileRecursion) { $environment['MT2_PROBE_MODIFIERS'] = 'original-pile-recursion' }
if ($OriginalScaledBuff) { $environment['MT2_PROBE_MODIFIERS'] = 'original-scaled-buff' }
if ($OriginalPileStatus) { $environment['MT2_PROBE_MODIFIERS'] = 'original-pile-status' }
if ($OriginalDrawUpgradeScaling) { $environment['MT2_PROBE_MODIFIERS'] = 'original-draw-upgrade-scaling' }
if ($OriginalConsumedUpgrade) { $environment['MT2_PROBE_MODIFIERS'] = 'original-consumed-upgrade' }
if ($OriginalStatusCompositions) { $environment['MT2_PROBE_MODIFIERS'] = 'original-status-compositions' }
if ($OriginalGraftedEquipment) { $environment['MT2_PROBE_MODIFIERS'] = 'original-grafted-equipment' }
if ($OriginalSelfAttack) { $environment['MT2_PROBE_MODIFIERS'] = 'original-self-attack' }
if ($OriginalHealingCleanse) { $environment['MT2_PROBE_MODIFIERS'] = 'original-healing-cleanse' }
if ($OriginalOnKill) { $environment['MT2_PROBE_MODIFIERS'] = 'original-on-kill' }
if ($OriginalOnKillGeneration) { $environment['MT2_PROBE_MODIFIERS'] = 'original-on-kill-generation' }
if ($OriginalMorselEaten) { $environment['MT2_PROBE_MODIFIERS'] = 'original-morsel-eaten' }
if ($OriginalSourceBackedFeeding) { $environment['MT2_PROBE_MODIFIERS'] = 'original-source-backed-feeding' }
if ($SourceBackedExtraFeedTrigger) { $environment['MT2_PROBE_SOURCE_BACKED_EXTRA_FEED'] = '1' }
if ($OriginalUnitBuffs) { $environment['MT2_PROBE_MODIFIERS'] = 'original-unit-buffs' }
if ($OriginalKillCopy) { $environment['MT2_PROBE_MODIFIERS'] = 'original-kill-copy' }
if ($OriginalFriendlyStatuses) { $environment['MT2_PROBE_MODIFIERS'] = 'original-friendly-statuses' }
if ($OriginalBasicDamage) { $environment['MT2_PROBE_MODIFIERS'] = 'original-basic-damage' }
if ($OriginalResourceSpells) { $environment['MT2_PROBE_MODIFIERS'] = 'original-resource-spells' }
if ($OriginalHostileStatuses) { $environment['MT2_PROBE_MODIFIERS'] = 'original-hostile-statuses' }
if ($OriginalFuel) { $environment['MT2_PROBE_MODIFIERS'] = 'original-fuel' }
if ($OriginalSupportUnits) { $environment['MT2_PROBE_MODIFIERS'] = 'original-support-units' }
if ($OriginalDivineDancer) { $environment['MT2_PROBE_MODIFIERS'] = 'original-divine-dancer' }
if ($OriginalIsolatedUnitBatch) { $environment['MT2_PROBE_MODIFIERS'] = 'original-isolated-unit-batch' }
if ($OriginalIsolatedColdstrikeSiren) { $environment['MT2_PROBE_MODIFIERS'] = 'original-isolated-coldstrike-siren' }
if ($OriginalIsolatedUnitIds.Count -gt 0) { $environment['MT2_PROBE_MODIFIERS'] = 'original-isolated-unit-batch:' + ($OriginalIsolatedUnitIds -join ',') }
elseif ($OriginalIsolatedUnitId) { $environment['MT2_PROBE_MODIFIERS'] = 'original-isolated-unit:' + $OriginalIsolatedUnitId }
if ($OriginalAttackOverrides) { $environment['MT2_PROBE_MODIFIERS'] = 'original-attack-overrides' }
if ($OriginalReactiveUnits) { $environment['MT2_PROBE_MODIFIERS'] = 'original-reactive-units' }
if ($OriginalBaseChampions) { $environment['MT2_PROBE_MODIFIERS'] = 'original-base-champions' }
if ($OriginalStatusUnits) { $environment['MT2_PROBE_MODIFIERS'] = 'original-status-units' }
if ($OriginalEquipmentCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-equipment-cards' }
if ($OriginalIsolatedEquipmentIds.Count -gt 0) { $environment['MT2_PROBE_MODIFIERS'] = 'original-isolated-equipment:' + ($OriginalIsolatedEquipmentIds -join ',') }
if ($OriginalSupportSpells) { $environment['MT2_PROBE_MODIFIERS'] = 'original-support-spells' }
if ($OriginalHallGraftedBirth) {
    $environment['MT2_PROBE_ORIGINAL_HALL_GRAFTED_BIRTH'] = '1'
    $environment['MT2_PROBE_HALL_EXTRA_SPAWN'] = $(if ($OriginalHallExtraSpawn) { '1' } else { '0' })
    $environment['MT2_PROBE_DOUBLE_UNITS_FIRST_SHIELD'] = $(if ($OriginalDoubleUnitsFirstShield) { '1' } else { '0' })
    $environment['MT2_PROBE_DOUBLE_UNITS_SPAWN_ARMOR'] = $(if ($OriginalDoubleUnitsSpawnArmor) { '1' } else { '0' })
    $environment['MT2_PROBE_DOUBLE_UNITS_ORDINARY'] = $(if ($OriginalDoubleUnitsOrdinary) { '1' } else { '0' })
    $environment['MT2_PROBE_DOUBLE_UNITS_SPAWN_OR_STATUS'] = $(if ($OriginalDoubleUnitsSpawnOrStatus) { '1' } else { '0' })
}
if ($OriginalIsolatedSpellIds.Count -gt 0) { $environment['MT2_PROBE_MODIFIERS'] = 'original-isolated-spells:' + ($OriginalIsolatedSpellIds -join ',') }
if ($OriginalIsolatedSpellRelicIds.Count) { $environment['MT2_PROBE_ISOLATED_SPELL_RELICS'] = $OriginalIsolatedSpellRelicIds -join ',' }
if ($OriginalEchoVaultSilver) { $environment['MT2_PROBE_ECHO_VAULT_SILVER'] = '1' }
if ($OriginalHallowedHallsDraftRelic) { $environment['MT2_PROBE_HALLOWED_HALLS_DRAFT_RELIC'] = '1' }
if ($OriginalIsolatedSpellUpgrades.Count -gt 0) {
    if ($OriginalIsolatedSpellIds.Count -eq 0) { throw 'Isolated spell upgrades require an isolated spell batch.' }
    $OriginalIsolatedSpellUpgrades = @($OriginalIsolatedSpellUpgrades | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
    if (@($OriginalIsolatedSpellUpgrades | Where-Object { $_ -notmatch '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' }).Count -gt 0) {
        throw 'Isolated spell upgrades must be native upgrade UUIDs.'
    }
    $environment['MT2_PROBE_ISOLATED_SPELL_UPGRADES'] = $OriginalIsolatedSpellUpgrades -join ','
}
if ($OriginalUnitAbilityId) {
    if ($OriginalUnitAbilityId -notmatch '^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$' -or $OriginalIsolatedSpellIds.Count -eq 0) {
        throw 'Original unit ability requires a native UUID and an isolated original spell control batch.'
    }
    $environment['MT2_PROBE_ORIGINAL_UNIT_ABILITY'] = $OriginalUnitAbilityId.ToLowerInvariant()
}
if ($OriginalRearrangeSpells) { $environment['MT2_PROBE_MODIFIERS'] = 'original-rearrange-spells' }
if ($OriginalMovementSpells) { $environment['MT2_PROBE_MODIFIERS'] = 'original-movement-spells' }
if ($OriginalScaledDamage) { $environment['MT2_PROBE_MODIFIERS'] = 'original-scaled-damage' }
if ($OriginalKillResource) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-kill-resources'
    $environment['MT2_PROBE_KILL_RESOURCE'] = $OriginalKillResource
}
if ($OriginalScaledMoonPhase) { $environment['MT2_PROBE_MODIFIERS'] = 'original-scaled-moon-phase' }
if ($OriginalPositiveStatus) { $environment['MT2_PROBE_MODIFIERS'] = 'original-positive-status' }
if ($OriginalSpellCompositions) { $environment['MT2_PROBE_MODIFIERS'] = 'original-spell-compositions' }
if ($OnCastGroupsBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'oncast-groups-battle' }
if ($OriginalArbitraryVerdict) { $environment['MT2_PROBE_MODIFIERS'] = 'original-arbitrary-verdict' }
if ($OriginalWickedFervor) { $environment['MT2_PROBE_MODIFIERS'] = 'original-wicked-fervor' }
if ($PercentageStatsMechanism) { $environment['MT2_PROBE_MODIFIERS'] = 'original-percentage-stats' }
if ($LateAttackMechanism) { $environment['MT2_PROBE_MODIFIERS'] = 'original-late-attack' }
if ($PyreDamageTakenMechanism) {
    $environment['MT2_PROBE_MODIFIERS'] = 'pyre-damage-taken'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($PileSpawnUpgradeMechanism) {
    $environment['MT2_PROBE_MODIFIERS'] = 'pile-spawn-upgrade'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($SpawnStatusScalingMechanism) {
    $environment['MT2_PROBE_MODIFIERS'] = 'spawn-status-scaling'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($BeforeDrawOrdering) {
    $environment['MT2_PROBE_MODIFIERS'] = 'before-draw-order-' + $BeforeDrawOrder
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OccupiedFloorDrawMechanism -or $RelentlessDrawMechanism) {
    $environment['MT2_PROBE_MODIFIERS'] = $(if ($RelentlessDrawMechanism) { 'relentless-draw' } else { 'occupied-floor-draw' })
    if ($RelentlessDrawMechanism) { $environment['MT2_PROBE_RELENTLESS_DRAW_TIER'] = $RelentlessDrawTier.ToString() }
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($TurnEnergyMechanism) {
    $environment['MT2_PROBE_MODIFIERS'] = 'turn-energy'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalJuiceUpgrades) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-juice-upgrades'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($JuiceUpgradeMechanism) {
    $environment['MT2_PROBE_MODIFIERS'] = 'juice-upgrade'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalDevoteTreasure) { $environment['MT2_PROBE_MODIFIERS'] = 'original-devote-treasure' }
if ($OriginalSpare) { $environment['MT2_PROBE_MODIFIERS'] = 'original-spare' }
if ($OriginalCloister) { $environment['MT2_PROBE_MODIFIERS'] = 'original-cloister' }
if ($OriginalPenitent) { $environment['MT2_PROBE_MODIFIERS'] = 'original-penitent' }
if ($OriginalHalo) { $environment['MT2_PROBE_MODIFIERS'] = 'original-halo' }
if ($OriginalPunishedUnits) { $environment['MT2_PROBE_MODIFIERS'] = 'original-punished-units' }
if ($OriginalMissingHealthStatus) { $environment['MT2_PROBE_MODIFIERS'] = 'original-missing-health-status' }
if ($OriginalSummonChoice) { $environment['MT2_PROBE_MODIFIERS'] = 'original-summon-choice' }
if ($OriginalRoomHealthAttack) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-room-health-attack'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($RoomHealthCardHover) { $environment['MT2_PROBE_ROOM_HEALTH_CARD_HOVER'] = '1' }
if ($OriginalPunishedSkills) { $environment['MT2_PROBE_MODIFIERS'] = 'original-punished-skills' }
if ($OriginalSpiteEquipment) { $environment['MT2_PROBE_MODIFIERS'] = 'original-spite-equipment' }
if ($OriginalPunishedSpike) { $environment['MT2_PROBE_MODIFIERS'] = 'original-punished-spike' }
if ($OriginalPunishedSpells) { $environment['MT2_PROBE_MODIFIERS'] = 'original-punished-spells' }
if ($OriginalCaelShieldTrialIsolateRng) {
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalCaelShieldTrialIsolateTestQueries) { $environment['MT2_PROBE_CAEL_SHIELD_ISOLATE_TEST_QUERIES'] = '1' }
if ($PyreSpikesMode) { $environment['MT2_PROBE_MODIFIERS'] = 'pyre-spikes-' + $PyreSpikesMode.ToLowerInvariant(); $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'; $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1' }
if ($OriginalExaltation) { $environment['MT2_PROBE_MODIFIERS'] = 'original-exaltation' }
if ($OriginalUpgradeEnchantment) { $environment['MT2_PROBE_MODIFIERS'] = 'original-upgrade-enchantment' }
if ($OriginalFriendlyDamageStatus) { $environment['MT2_PROBE_MODIFIERS'] = 'original-friendly-damage-status' }
if ($OriginalMissingHealthUpgrade) { $environment['MT2_PROBE_MODIFIERS'] = 'original-missing-health-upgrade' }
if ($OriginalDevotionUpgrade) { $environment['MT2_PROBE_MODIFIERS'] = 'original-devotion-upgrade' }
if ($OriginalDragThemDown) { $environment['MT2_PROBE_MODIFIERS'] = 'original-drag-them-down' }
if ($OriginalDiscardDraw) { $environment['MT2_PROBE_MODIFIERS'] = 'original-discard-draw' }
if ($OriginalMoonCardUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'original-moon-card-upgrades' }
if ($OriginalMoonCardUpgradesLiveRelics) { $environment['MT2_PROBE_MOON_UPGRADE_LIVE_RELICS'] = '1' }
if ($OriginalMoonCardUpgradesRoomMask) { $environment['MT2_PROBE_MOON_UPGRADE_ROOM_MASK'] = '1' }
if ($OriginalMoonCardUpgradesLunacy) { $environment['MT2_PROBE_MOON_UPGRADE_LUNACY'] = '1' }
if ($OriginalMoonCardUpgradesCostRelic) { $environment['MT2_PROBE_MOON_UPGRADE_COST_RELIC'] = '1' }
if ($OriginalMoonCardUpgradesAttackRelic) { $environment['MT2_PROBE_MOON_UPGRADE_ATTACK_RELIC'] = '1' }
if ($OriginalMoonCardUpgradesHealingRelic) { $environment['MT2_PROBE_MOON_UPGRADE_HEALING_RELIC'] = '1' }
if ($OriginalMoonCardUpgradesThresholdRelic) { $environment['MT2_PROBE_MOON_UPGRADE_THRESHOLD_RELIC'] = '1' }
if ($OriginalMoonCardUpgradesPhaseHealRelic) { $environment['MT2_PROBE_MOON_UPGRADE_PHASE_HEAL_RELIC'] = '1' }
if ($OriginalMoonCardUpgradesPhaseEnergyRelic) { $environment['MT2_PROBE_MOON_UPGRADE_PHASE_ENERGY_RELIC'] = '1' }
if ($OriginalMoonCardUpgradesHandPowerRelic) { $environment['MT2_PROBE_MOON_UPGRADE_HAND_POWER_RELIC'] = '1' }
if ($OriginalMoonCardUpgradesStatusRelic) { $environment['MT2_PROBE_MOON_UPGRADE_STATUS_RELIC'] = '1' }
if ($OriginalRoomStatusDamage) { $environment['MT2_PROBE_MODIFIERS'] = 'original-room-status-damage' }
if ($OriginalCorruptionDamage) { $environment['MT2_PROBE_MODIFIERS'] = 'original-corruption-damage' }
if ($OriginalXStatusCards) { $environment['MT2_PROBE_MODIFIERS'] = 'original-x-status-cards' }
if ($OriginalXBanishedSpike) { $environment['MT2_PROBE_MODIFIERS'] = 'original-x-banished-spike' }
if ($OriginalXLunaSpike) { $environment['MT2_PROBE_MODIFIERS'] = 'original-x-luna-spike' }
if ($OriginalXStygianSpike) { $environment['MT2_PROBE_MODIFIERS'] = 'original-x-stygian-spike' }
if ($OriginalXWurmkinSpike) { $environment['MT2_PROBE_MODIFIERS'] = 'original-x-wurmkin-spike' }
if ($OriginalMineCollapse) { $environment['MT2_PROBE_MODIFIERS'] = 'original-mine-collapse' }
if ($OriginalImpOlate) { $environment['MT2_PROBE_MODIFIERS'] = 'original-imp-olate' }
if ($OriginalPyreshot) { $environment['MT2_PROBE_MODIFIERS'] = 'original-pyreshot' }
if ($OriginalRetch) { $environment['MT2_PROBE_MODIFIERS'] = 'original-retch' }
if ($DamageByUnitsKilled) {
    $environment['MT2_PROBE_MODIFIERS'] = if ($DamageByUnitsKilledHigherRanks) { 'damage-by-units-killed-higher-ranks' } else { 'damage-by-units-killed' }
}
if ($TransferAttack) { $environment['MT2_PROBE_MODIFIERS'] = 'transfer-attack' }
if ($BrainTransfer) { $environment['MT2_PROBE_MODIFIERS'] = 'brain-transfer' }
if ($FrostChanneling) { $environment['MT2_PROBE_MODIFIERS'] = 'frost-channeling' }
if ($Mix) { $environment['MT2_PROBE_MODIFIERS'] = 'card-effect-mix' }
if ($OriginalTinkermasterMix) { $environment['MT2_PROBE_MODIFIERS'] = 'original-tinkermaster-mix' }
if ($OriginalSecretIngredient) { $environment['MT2_PROBE_MODIFIERS'] = 'original-secret-ingredient-mix' }
if ($OriginalPartFactory) { $environment['MT2_PROBE_MODIFIERS'] = 'original-part-factory' }
if ($OriginalBigDamageFromManyMorsels) { $environment['MT2_PROBE_MODIFIERS'] = 'original-big-damage-many-morsels' }
if ($OriginalEarlyDiscardEnergy) { $environment['MT2_PROBE_MODIFIERS'] = 'hand-removal'; $environment['MT2_PROBE_ORIGINAL_EARLY_DISCARD_ENERGY'] = '1' }
if ($OriginalProgressPacemakerMix) { $environment['MT2_PROBE_MODIFIERS'] = 'original-progress-pacemaker-mix' }
if ($OriginalCardTypeCostRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-card-type-cost-relic' }
if ($OriginalPurgeToExhaustRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-purge-to-exhaust-relic' }
if ($OriginalConserveEmber) { $environment['MT2_PROBE_MODIFIERS'] = 'original-conserve-ember-relic' }
if ($CardTypeCostUpgradeOrder) { $environment['MT2_PROBE_MODIFIERS'] = if ($CardTypeCostUpgradeOrder -eq 'DiscountFirst') { 'card-type-cost-discount-first' } else { 'card-type-cost-upgrade-first' } }
if ($Mix) { $environment['MT2_PROBE_MIX_CHOICES'] = if ($MixChoices) { $MixChoices } else { '00' } }
if ($MixUnstableExplosion) { $environment['MT2_PROBE_MIX_UNSTABLE_EXPLOSION'] = '1' }
if ($TransferAttackAbility) { $environment['MT2_PROBE_MODIFIERS'] = 'transfer-attack-ability' }
if ($CardEffectKill -or $CardEffectKillSubtype) {
    $environment['MT2_PROBE_MODIFIERS'] = if ($CardEffectKillSubtype) { 'card-effect-kill-subtype' } else { 'card-effect-kill' }
}
if ($NullForwarding) { $environment['MT2_PROBE_MODIFIERS'] = 'null-forwarding' }
if ($NullTriggers) { $environment['MT2_PROBE_MODIFIERS'] = 'null-triggers' }
if ($NullTargetless) { $environment['MT2_PROBE_MODIFIERS'] = 'null-targetless' }
if ($OriginalNullScourges) { $environment['MT2_PROBE_MODIFIERS'] = 'original-null-scourges' }
if ($OriginalTrample) { $environment['MT2_PROBE_MODIFIERS'] = 'original-trample' }
if ($OriginalSpellShield) { $environment['MT2_PROBE_MODIFIERS'] = 'original-spell-shield' }
if ($ChooseDiscard) { $environment['MT2_PROBE_MODIFIERS'] = 'card-effect-choose-discard' }
if ($ChooseDiscardOthers) { $environment['MT2_PROBE_MODIFIERS'] = 'card-effect-choose-discard-others' }
if ($ChooseDiscardOthersPolicy) { $environment['MT2_PROBE_MODIFIERS'] = 'card-effect-choose-discard-others-policy' }
if ($ChooseDiscardRefine) { $environment['MT2_PROBE_MODIFIERS'] = 'card-effect-choose-discard-refine' }
if ($ChooseDiscardPersistent) { $environment['MT2_PROBE_MODIFIERS'] = 'card-effect-choose-discard-persistent' }
if ($OriginalSmeltEmberRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-smelt-ember-relic' }
if ($OriginalSmeltEmberRelicZero) { $environment['MT2_PROBE_MODIFIERS'] = 'original-smelt-ember-relic-zero' }
if ($OriginalSmeltEmberRelicBulk) { $environment['MT2_PROBE_MODIFIERS'] = 'original-smelt-ember-relic-bulk' }
if ($RemoveAllStatusEffects) { $environment['MT2_PROBE_MODIFIERS'] = 'remove-all-status-effects' }
if ($DragonHoard) { $environment['MT2_PROBE_MODIFIERS'] = 'dragon-hoard' }
if ($TrainHeal) { $environment['MT2_PROBE_MODIFIERS'] = 'train-heal' }
if ($TrainHealPerEmber) { $environment['MT2_PROBE_MODIFIERS'] = 'train-heal-per-ember' }
if ($TrainHealPerEmberX) { $environment['MT2_PROBE_MODIFIERS'] = 'train-heal-per-ember-x' }
if ($CopyOnPlay) { $environment['MT2_PROBE_MODIFIERS'] = 'copy-on-play' }
if ($CopyOnPlayTerminal) { $environment['MT2_PROBE_COPY_ON_PLAY_TERMINAL'] = '1' }
if ($CopyOnPlayTerminalConsume) { $environment['MT2_PROBE_COPY_ON_PLAY_TERMINAL_CONSUME'] = '1' }
if ($CopyOnPlayTerminalPurge) { $environment['MT2_PROBE_COPY_ON_PLAY_TERMINAL_PURGE'] = '1' }
if ($CopyOnPlayTerminalThreat) { $environment['MT2_PROBE_COPY_ON_PLAY_TERMINAL_THREAT'] = '1' }
if ($Overheal) { $environment['MT2_PROBE_MODIFIERS'] = 'overheal' }
if ($Corruption) { $environment['MT2_PROBE_MODIFIERS'] = 'corruption' }
if ($CorruptionUnitTrigger) { $environment['MT2_PROBE_MODIFIERS'] = 'corruption-unit-trigger' }
if ($CorruptionCarverTrigger) { $environment['MT2_PROBE_MODIFIERS'] = 'corruption-carver-trigger' }
if ($CorruptionKeeperTrigger) { $environment['MT2_PROBE_MODIFIERS'] = 'corruption-keeper-trigger' }
if ($TowerCorruptionCallbacks) { $environment['MT2_PROBE_TOWER_CORRUPTION_CALLBACKS'] = '1' }
if ($CorruptionRelicTrigger) { $environment['MT2_PROBE_MODIFIERS'] = 'corruption-relic-trigger' }
if ($PermanentCorruption) { $environment['MT2_PROBE_MODIFIERS'] = 'permanent-corruption' }
if ($MoonPhaseCard) { $environment['MT2_PROBE_MODIFIERS'] = 'moon-phase-card' }
if ($MoonPhaseAdvance) { $environment['MT2_PROBE_MODIFIERS'] = 'moon-phase-advance' }
if ($MoonPhaseCallbacks) { $environment['MT2_PROBE_MODIFIERS'] = 'moon-phase-callbacks' }
if ($ConditionalNoPlayerStatus) { $environment['MT2_PROBE_MODIFIERS'] = 'conditional-no-player-status' }
if ($SelfAttackStatus) { $environment['MT2_PROBE_MODIFIERS'] = 'self-attack-status' }
if ($ConditionalPyreDamage) { $environment['MT2_PROBE_MODIFIERS'] = 'conditional-pyre-damage' }
if ($ConditionalPyreLethal) { $environment['MT2_PROBE_MODIFIERS'] = 'conditional-pyre-damage-lethal' }
if ($SoulSiphon) { $environment['MT2_PROBE_MODIFIERS'] = 'soul-siphon' }
if ($StatusUpgrade) { $environment['MT2_PROBE_MODIFIERS'] = 'status-upgrade' }
if ($CardRecursion -or $CardRecursionDiscard -or $CardRecursionChoose -or $CardRecursionChooseToHand -or $CardRecursionChooseFilter -or $CardRecursionUpgrade -or $CardRecursionUpgradeToHand -or $CardRecursionUpgradeChoose -or $CardRecursionUpgradeFilterChoose -or $CardRecursionUpgradeReplacementChoose) {
    $environment['MT2_PROBE_MODIFIERS'] = if ($CardRecursionDiscard) { 'card-effect-recursion-discard-choice' } elseif ($CardRecursionUpgradeReplacementChoose) { 'card-effect-recursion-upgrade-replacement-choice' } elseif ($CardRecursionUpgradeFilterChoose) { 'card-effect-recursion-upgrade-filter-choice' } elseif ($CardRecursionUpgradeChoose) { 'card-effect-recursion-upgrade-choice' } elseif ($CardRecursionUpgradeToHand) { 'card-effect-recursion-upgrade-hand' } elseif ($CardRecursionUpgrade) { 'card-effect-recursion-upgrade' } elseif ($CardRecursionChooseFilter) { 'card-effect-recursion-filter-choice' } elseif ($CardRecursionChooseToHand) { 'card-effect-recursion-choose-to-hand' } elseif ($CardRecursionChoose) { 'card-effect-recursion-choice' } else { 'card-effect-recursion' }
}
if ($OriginalRelicBatch) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-relic-batch'
}
if ($OriginalDeployableRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-deployable-relic' }
if ($AllUnitsMultistrikeMutator) { $environment['MT2_PROBE_MODIFIERS'] = 'all-units-multistrike-mutator' }
if ($OriginalStingRelicBatch) { $environment['MT2_PROBE_MODIFIERS'] = 'original-sting-relics' }
if ($OriginalUnitRelicBatch) { $environment['MT2_PROBE_MODIFIERS'] = 'original-unit-relic-batch' }
if ($OriginalEndlessReturn) { $environment['MT2_PROBE_MODIFIERS'] = 'original-endless-return' }
if ($OriginalTriggerRelicBatch -or $OriginalTriggerRelicBatchStationary -or $OriginalFusedPyreshard) {
    $environment['MT2_PROBE_MODIFIERS'] = if ($OriginalFusedPyreshard) { 'original-fused-pyreshard' } else { 'original-trigger-relic-batch' }
    $environment['MT2_PROBE_ORIGINAL_TRIGGER_RELIC_BATCH_STATIONARY'] = $(if ($OriginalTriggerRelicBatchStationary) { '1' } else { '0' })
    if ($OriginalTriggerRelicBatchStationaryReserve) { $environment['MT2_PROBE_ORIGINAL_TRIGGER_RELIC_BATCH_STATIONARY_RESERVE'] = '1' }
}
if ($CovenantCharacterFilter) { $environment['MT2_PROBE_MODIFIERS'] = 'covenant-character-filter' }
if ($TitanSkinCombat) { $environment['MT2_PROBE_MODIFIERS'] = 'titan-skin-combat' }
if ($OriginalStatusRelicBatch) { $environment['MT2_PROBE_MODIFIERS'] = 'original-status-relic-batch' }
if ($OriginalStatusRelicBatchBurnout) { $environment['MT2_PROBE_MODIFIERS'] = 'original-status-relic-batch-burnout' }
if ($OriginalMagnitudeRelicBatch) { $environment['MT2_PROBE_MODIFIERS'] = 'original-magnitude-relic-batch' }
if ($OriginalStatusMagnitudeWitness -or $OriginalStatusMagnitudeMoonWitness -or $OriginalRoomStatusSpells -or $OriginalTargetedStatusSpells -or $OriginalOpeningSpellIds.Count) {
    $environment['MT2_PROBE_MODIFIERS'] = $(if ($OriginalOpeningSpellIds.Count) {
        'original-opening-spells:' + ($OriginalOpeningSpellIds -join ',')
    } elseif ($OriginalTargetedStatusSpells) {
        'original-targeted-status-spells'
    } elseif ($OriginalRoomStatusSpells) {
        'original-room-status-spells'
    } elseif ($OriginalStatusMagnitudeMoonWitness) {
        'original-status-magnitude-moon-witness'
    } else { 'original-status-magnitude-witness' })
    if ($OriginalRoomStatusSpellsFullBattle) { $environment['MT2_PROBE_ROOM_STATUS_FULL_BATTLE'] = '1' }
    if ($WithOriginalStatusMagnitudeRelics) { $environment['MT2_PROBE_TARGETED_STATUS_WITH_MAGNITUDE_RELICS'] = '1' }
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalOpeningUnitIds.Count) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-opening-units:' + ($OriginalOpeningUnitIds -join ',')
    if ($UseOpeningUnitAbilities) { $environment['MT2_PROBE_OPENING_UNIT_ABILITIES'] = '1' }
    if ($OpeningUnitRoomCorruption) { $environment['MT2_PROBE_OPENING_UNIT_CORRUPTION'] = $OpeningUnitRoomCorruption.ToString([Globalization.CultureInfo]::InvariantCulture) }
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
} elseif ($AdvisorUnitMixPrompt) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-opening-units:acf2b858-7dc9-492f-b01c-cbb8278fd43a'
}
if ($OriginalOpeningRelicIds.Count -or $OriginalOpeningPhaseRelics) {
    $environment['MT2_PROBE_MODIFIERS'] = if ($OriginalOpeningPhaseRelics) { 'original-opening-phase-relics' } else {
        'original-opening-relics:' + ($OriginalOpeningRelicIds -join ',')
    }
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalOpeningRelicRosterIds.Count) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-opening-relic-roster:' + ($OriginalOpeningRelicRosterIds -join ',')
    if (!$OriginalOpeningRelicRosterNativeRng) {
        $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
        $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
    }
}
if ($OriginalOpeningPassiveRelics) {
    $environment['MT2_PROBE_MODIFIERS'] = if ($OriginalOpeningPassiveRelicsFullBattle) {
        'original-opening-passive-relics-full-battle'
    } else { 'original-opening-passive-relics' }
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalLifecycleRelicBatch) { $environment['MT2_PROBE_MODIFIERS'] = 'original-lifecycle-relic-batch' }
if ($OriginalDecayRelicBatch) { $environment['MT2_PROBE_MODIFIERS'] = 'original-decay-relic-batch' }
if ($OriginalResourceRelicBatch) { $environment['MT2_PROBE_MODIFIERS'] = 'original-resource-relic-batch' }
if ($PyreResourceRefresh) { $environment['MT2_PROBE_MODIFIERS'] = 'pyre-resource-refresh' }
if ($OriginalFloorCapacityRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-floor-capacity-relics' }
if ($Mageblade) { $environment['MT2_PROBE_MODIFIERS'] = 'mageblade' }
if ($OriginalMagebladeMagnitudeRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-mageblade-magnitude' }
if ($OriginalCardPlayMagicPower) { $environment['MT2_PROBE_MODIFIERS'] = 'original-card-play-magic-power' }
if ($OriginalTwoChargesOnCardConsumed) { $environment['MT2_PROBE_MODIFIERS'] = 'original-two-charges-on-card-consumed' }
if ($OriginalChanceForSpellWeakness) { $environment['MT2_PROBE_MODIFIERS'] = 'original-chance-for-spell-weakness' }
if ($OriginalChanceToCleanse) { $environment['MT2_PROBE_MODIFIERS'] = 'original-chance-to-cleanse' }
if ($OriginalExtraFeedTrigger) { $environment['MT2_PROBE_MODIFIERS'] = 'original-extra-feed-trigger' }
if ($OriginalSummonWithAvarice) { $environment['MT2_PROBE_MODIFIERS'] = 'original-summon-with-avarice' }
if ($OriginalCheaperSpellCost) { $environment['MT2_PROBE_MODIFIERS'] = 'original-reduce-spell-cost-cheaper' }
if ($OriginalFirstCardCost) { $environment['MT2_PROBE_MODIFIERS'] = 'original-reduce-first-spell-cost-per-deck-size' }
if ($OriginalDiscountedFlicker -or $OriginalDiscountedInferno) { $environment['MT2_PROBE_DISCOUNTED_SPELL_COPY'] = $discountedSpell }
if ($OriginalArmoredUnitRecall) { $environment['MT2_PROBE_ARMORED_UNIT_RECALL'] = '1' }
if ($OriginalRebalanceValor) { $environment['MT2_PROBE_MODIFIERS'] = 'original-rebalance-valor' }
if ($OriginalNefariousOverflow) { $environment['MT2_PROBE_MODIFIERS'] = 'original-nefarious-overflow' }
if ($OriginalUncontrolledGroup) { $environment['MT2_PROBE_MODIFIERS'] = 'original-uncontrolled-group' }
if ($OriginalCopyFirstSpellPlayed) { $environment['MT2_PROBE_MODIFIERS'] = 'original-copy-first-spell-played' }
if ($OriginalCopyFirstConsumePlayed) { $environment['MT2_PROBE_MODIFIERS'] = 'original-copy-first-consume-played' }
if ($OriginalCopyConsumedCard) { $environment['MT2_PROBE_MODIFIERS'] = 'original-copy-consumed-card' }
if ($OriginalMothersRemnant3Relic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-mothers-remnant3' }
if ($OriginalDominionMothersRemnantWitness) { $environment['MT2_PROBE_DOMINION_MOTHERS_REMNANT'] = '1' }
if ($OriginalTribouletRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-balatro-event-triboulet' }
if ($OriginalCooldownOnDamageRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-cooldown-on-damage-dh' }
if ($OriginalMonsterSpellTargeting) { $environment['MT2_PROBE_MODIFIERS'] = 'original-monster-spell-targeting' }
if ($OriginalFunguyDeckScaling) { $environment['MT2_PROBE_MODIFIERS'] = 'original-funguy-deck-scaling' }
if ($OriginalFunguyDeckScalingDoubleUnits) { $environment['MT2_PROBE_FUNGUY_DECK_DOUBLE_UNITS'] = '1' }
if ($OriginalCardDrawOnHeal) { $environment['MT2_PROBE_MODIFIERS'] = 'original-card-draw-on-heal' }
if ($OriginalBrokenRailRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-broken-rail' }
if ($OriginalHephsBlueprints) { $environment['MT2_PROBE_MODIFIERS'] = 'original-hephs-blueprints' }
if ($OriginalHephsEquipmentPool) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-hephs-blueprints'
    $environment['MT2_PROBE_HEPHS_POOL_CONTROLS'] = '1'
}
if ($OriginalChangedTempUpgradeRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-changed-temp-upgrade-relics' }
if ($OriginalPriorityRelicBattle) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-priority-relic-battle'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalAffordableNonPlayable) { $environment['MT2_PROBE_MODIFIERS'] = 'original-affordable-nonplayable' }
if ($OriginalSpurned) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-spurned'
    $environment['MT2_PROBE_PHYSICAL_SPAWNPOINTS'] = '1'
    $environment['MT2_PROBE_SPURNED_CHALLENGE'] = [string]$OriginalSpurnedChallenge
}
if ($OriginalUnrulyWitness -or $OriginalUnrulyBattle) {
    $environment['MT2_PROBE_ORIGINAL_UNRULY'] = if ($OriginalUnrulyBattle) { 'battle' } else { 'component' }
    $environment['MT2_PROBE_UNRULY_VARIANT'] = $originalSoulSaviorVariant
    if ($OriginalLifemotherReanimateBattle -or $OriginalLifemotherInfestedObservation -or $OriginalLifemotherDebuffs) {
        $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
    }
    if ($LifemotherDebuffsWholeBattle) { $environment['MT2_PROBE_LIFEMOTHER_DEBUFFS_BATTLE'] = '1' }
    if ($LifemotherInfestedWholeBattle) {
        $environment['MT2_PROBE_LIFEMOTHER_INFESTED_WHOLE'] = if ($LifemotherInfestedChamberBattle) { 'chamber' } else { 'deployment' }
    }
    if ($IndulgentTrampleCasting) { $environment['MT2_PROBE_INDULGENT_TRAMPLE_CASTING'] = '1' }
}
if ($OriginalSpurnedBattle) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-spurned-battle'
    $environment['MT2_PROBE_SPURNED_CHALLENGE'] = [string]$OriginalSpurnedChallenge
    $environment['MT2_PROBE_SPURNED_RETAIN_PILES'] = $(if ($OriginalSpurnedRetainPiles) { '1' } else { '0' })
    if ($OriginalSpurnedChallenge -eq 1) {
        $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
        $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
    }
}
if ($OriginalRageOnBurnoutStackLoss) { $environment['MT2_PROBE_MODIFIERS'] = 'original-rage-on-burnout-stack-loss' }
if ($RankThreeRoomSlayExecution) { $environment['MT2_PROBE_MODIFIERS'] = 'rank-three-room-slay-execution' }
if ($OriginalPyreRevenge) { $environment['MT2_PROBE_MODIFIERS'] = 'original-pyre-revenge' }
if ($OriginalExtractForEmberAndEchos) { $environment['MT2_PROBE_MODIFIERS'] = 'original-extract-for-ember-and-echos' }
if ($OriginalCardDrawOnCardPlay) { $environment['MT2_PROBE_MODIFIERS'] = 'original-card-draw-on-card-play' }
if ($OriginalCarriageJack) { $environment['MT2_PROBE_MODIFIERS'] = 'original-carriage-jack' }
if ($OriginalFirstRoomAttachment) { $environment['MT2_PROBE_MODIFIERS'] = 'original-first-room-attachment' }
if ($OriginalStartRoomAttachment) { $environment['MT2_PROBE_MODIFIERS'] = 'original-start-room-attachment' }
if ($OriginalStartRoomAttachmentFloor2) { $environment['MT2_PROBE_MODIFIERS'] = 'original-start-room-attachment-floor2' }
if ($OriginalStartRoomAttachmentFloor3) { $environment['MT2_PROBE_MODIFIERS'] = 'original-start-room-attachment-floor3' }
if ($OriginalInstalledInfernoRooms) { $environment['MT2_PROBE_MODIFIERS'] = 'original-installed-inferno-rooms' }
if ($UnplayedCardTrigger) { $environment['MT2_PROBE_MODIFIERS'] = 'unplayed-card-trigger' }
if ($UnplayedCardEffects) { $environment['MT2_PROBE_MODIFIERS'] = 'unplayed-card-effects' }
if ($OriginalRoomEntryStatusRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-room-entry-status-relics' }
if ($OriginalMoonPhaseEnergyRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-moon-phase-energy-relic' }
if ($OriginalMoonPhaseHealRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-moon-phase-heal-relic' }
if ($MoonHealCallbacks) { $environment['MT2_PROBE_MOON_HEAL_CALLBACKS'] = '1' }
if ($RemovedStatusScaling) { $environment['MT2_PROBE_REMOVAL_SCALING'] = '1' }
if ($NullAbility) { $environment['MT2_PROBE_NULL_ABILITY'] = '1' }
if ($OriginalMoonPhaseStatusRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-moon-phase-status-relic' }
if ($OriginalCardAttackRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-card-attack-relic' }
if ($OriginalUpgradeCountRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-upgrade-count-relics' }
if ($OriginalHealingPowerRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-healing-power-relic' }
if ($OriginalStartCombatEnergyRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-start-combat-energy-relic' }
if ($OriginalStartCombatHoardRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-start-combat-hoard-relic' }
if ($OriginalForgeConservationRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-forge-conservation-relic' }
if ($OriginalOpeningCorruptionRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-opening-corruption-relics' }
if ($OriginalSpellPlayThresholdRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-spell-play-threshold-relics' }
if ($OriginalCombatTriggerRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-combat-trigger-relics' }
if ($OriginalConduitRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-conduit-relics' }
if ($OriginalEquipmentGrowthRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-equipment-growth-relics' }
if ($OriginalHealthChoiceRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-health-choice-relic' }
if ($OriginalAfterDrawGenerationRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-after-draw-generation-relics' }
if ($OriginalAddSnackOnKill) { $environment['MT2_PROBE_MODIFIERS'] = 'original-add-snack-on-kill' }
if ($OriginalFinalEndingArtifact) { $environment['MT2_PROBE_MODIFIERS'] = 'original-final-ending-artifact' }
if ($OriginalBalatroEventYorick) { $environment['MT2_PROBE_MODIFIERS'] = 'original-balatro-event-yorick' }
if ($OriginalBalatroEventCavendish) { $environment['MT2_PROBE_MODIFIERS'] = 'original-balatro-event-cavendish' }
if ($OriginalGarfieldBoxRandomCard) { $environment['MT2_PROBE_MODIFIERS'] = 'original-garfield-box-random-card-per-turn' }
if ($OriginalPartFactory) { $environment['MT2_PROBE_MODIFIERS'] = 'original-part-factory' }
if ($OriginalBigDamageFromManyMorsels) { $environment['MT2_PROBE_MODIFIERS'] = 'original-big-damage-many-morsels' }
if ($OriginalEarlyDiscardEnergy) { $environment['MT2_PROBE_MODIFIERS'] = 'hand-removal'; $environment['MT2_PROBE_ORIGINAL_EARLY_DISCARD_ENERGY'] = '1' }
if ($OriginalUnitResourceRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-unit-resource-relics' }
if ($OriginalOpeningDrawRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-opening-draw-relics' }
if ($OriginalTurnDrawRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-turn-draw-relics' }
if ($OriginalDeckTurnDrawRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-deck-turn-draw' }
if ($OriginalCardPlayDamageRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-card-play-damage' }
if ($OriginalConsumeDamageRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-consume-damage' }
if ($OriginalEatenDamageRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-eaten-damage' }
if ($OriginalMoreCapacityRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-more-capacity' }
if ($OriginalElleTier) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-elle'
    $environment['MT2_PROBE_ELLE_TIER'] = $OriginalElleTier.ToString()
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalGoldieTier) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-goldie'
    $environment['MT2_PROBE_GOLDIE_TIER'] = $OriginalGoldieTier.ToString()
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalMollisCycleOfLife) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-mollis-cycle-of-life'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalFullCostReduction) { $environment['MT2_PROBE_MODIFIERS'] = 'original-full-cost-reduction' }
if ($OriginalFecundityOnCast) { $environment['MT2_PROBE_MODIFIERS'] = 'original-fecundity-oncast' }
if ($OriginalMollisShelterObservation) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-mollis-shelter-observation'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalBeeziebubTier) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-beeziebub'
    $environment['MT2_PROBE_BEEZIEBUB_TIER'] = $OriginalBeeziebubTier.ToString()
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalSmallDeckDamage) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-small-deck-damage'
    $environment['MT2_PROBE_SMALL_DECK_DAMAGE'] = $OriginalSmallDeckDamage
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalTurnEndBump) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-turn-end-bump'
    $environment['MT2_PROBE_TURN_END_BUMP'] = $OriginalTurnEndBump
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalShowtimeTier) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-showtime'
    $environment['MT2_PROBE_SHOWTIME_TIER'] = $OriginalShowtimeTier.ToString()
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalMagicPowerPerGold) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-magic-power-per-gold'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalRandomRoomCapacityMutator -or $OriginalPyreCapacityCarryover) {
    $environment['MT2_PROBE_MODIFIERS'] = if ($OriginalPyreCapacityCarryover) { 'original-pyre-capacity-carryover' } else { 'original-random-room-capacity' }
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
    if ($OriginalPyreCapacityCarryover) { $environment['MT2_PROBE_PYRE_CAPACITY_MODE'] = $OriginalPyreCapacityCarryover }
}
if ($OriginalBurnoutDamageRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-burnout-death-damage' }
if ($OriginalHealDamageRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-heal-to-damage' }
if ($OriginalKillAttackRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-kill-attack' }
if ($OriginalChanceToSilenceRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-chance-to-silence' }
if ($OriginalFreezeReduceCostRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-freeze-reduce-cost' }
if ($OriginalRandomFreezeRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-random-freeze' }
if ($OriginalRandomHandUpgradeRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-random-hand-upgrade' }
if ($OriginalStartTurnPropagationRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-start-turn-propagation' }
if ($OriginalMooncycleFaeRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-mooncycle-fae' }
if ($OriginalRandomDrawCostRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-random-draw-cost' }
if ($OriginalSuppressExhaustRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-suppress-exhaust' }
if ($OriginalExpensiveCardUpgradeRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-expensive-card-upgrade' }
if ($OriginalWolosBloodletterRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-wolos-bloodletter' }
if ($OriginalCardTypeSequenceRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-card-type-sequence' }
if ($OriginalWhelpCooldownRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-whelp-spawn-cooldown' }
if ($OriginalSpawnRetreatRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-spawn-retreat' }
if ($OriginalGrosMichelRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-gros-michel' }
if ($OriginalBoneDogRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-bone-dog' }
if ($OriginalDecayDeathRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-decay-death' }
if ($OriginalOpeningMorselsRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-opening-morsels' }
if ($OriginalOpeningForsakenTrial) { $environment['MT2_PROBE_MODIFIERS'] = 'original-opening-forsaken-trial' }
if ($OriginalOpeningSpikeRocksTrial) { $environment['MT2_PROBE_MODIFIERS'] = 'original-opening-spikerocks-trial' }
if ($CardBackedFeeding) { $environment['MT2_PROBE_FOOD_CARDS'] = '1' }
if ($ForcedFeeding) { $environment['MT2_PROBE_FORCED_FEEDING'] = '1' }
if ($ShroudSpikeFeeding) { $environment['MT2_PROBE_SHROUD_SPIKE'] = '1' }
if ($OriginalOpeningDeckSpawnRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-opening-deck-spawn' }
if ($OriginalPerkeoRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-perkeo' }
if ($OriginalAfterDrawSpawn) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-after-draw-spawn'
    $environment['MT2_PROBE_AFTER_DRAW_SPAWN'] = $OriginalAfterDrawSpawn
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalHoldoverGrant) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-holdover-grant'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalThikDeckChange -or $OriginalThikBattle) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-thik-deck-change'
    $environment['MT2_PROBE_THIK_TIER'] = $OriginalThikTier.ToString([Globalization.CultureInfo]::InvariantCulture)
}
if ($OriginalThikBattle) {
    $environment['MT2_PROBE_THIK_FULL_BATTLE'] = '1'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($OriginalCorruptedAngelsRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-corrupted-angels' }
if ($CorruptedAngelsCostOrder) { $environment['MT2_PROBE_ANGELS_COST_ORDER'] = $CorruptedAngelsCostOrder }
if ($OriginalUnitPhaseUpgradeRelics) { $environment['MT2_PROBE_MODIFIERS'] = 'original-unit-phase-upgrade-relics' }
if ($OriginalSoloUnitUpgradeRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-add-stats-to-solo-units' }
if ($OriginalFrontRoomHealthUpgradeRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-front-room-health-upgrade' }
if ($OriginalChampionStartTurnHealRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-champion-start-turn-heal' }
if ($OriginalNimsOathRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-nims-oath' }
if ($OriginalJudgesScalesRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-judges-scales' }
if ($OriginalFirstImpBonusRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-first-imp-bonus' }
if ($OriginalMoonPhaseRoomsGainMagicPowerRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-moon-phase-rooms-magic-power' }
if ($OriginalPropagateOnStatusEffectAppliedRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-propagate-on-status-effect-applied' }
if ($OriginalNoUpgradeCardCostRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-reduce-cost-unit-no-upgrade' }
if ($OriginalPyreHealthCardCostRelic) {
    $environment['MT2_PROBE_MODIFIERS'] = 'original-pyre-health-card-cost'
    $environment['MT2_PROBE_ISOLATE_PREVIEW_RNG'] = '1'
}
if ($OriginalNullRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-null-relic' }
if ($OriginalNullRelicBaseline) { $environment['MT2_PROBE_MODIFIERS'] = 'original-null-relic-baseline' }
if ($OriginalRelicCountAttack) { $environment['MT2_PROBE_MODIFIERS'] = 'original-relic-count-attack' }
if ($OriginalMoreSpikes) { $environment['MT2_PROBE_MODIFIERS'] = 'original-more-spikes' }
if ($HalfHealthBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'half-health-battle' }
if ($DamageReactionBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'damage-reaction-battle' }
if ($DamageThresholdDrawBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'damage-threshold-draw-battle' }
if ($DevotionDamageBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'devotion-damage-battle' }
if ($TenaciousBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'tenacious-battle' }
if ($DevotionLateSpawnBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'devotion-late-spawn-battle' }
if ($ChainedStatusCalibration) { $environment['MT2_PROBE_MODIFIERS'] = 'chained-status-calibration' }
if ($ChainedBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'chained-battle' }
if ($ChainedRemoteQueue) { $environment['MT2_PROBE_MODIFIERS'] = 'chained-remote-queue' }
if ($CelebrateHealthBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'celebrate-health-battle' }
if ($DamagedFloorEnergyBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'damaged-floor-energy-battle' }
if ($DevotionSpawnBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'devotion-spawn-battle' }
if ($DevoteBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'devote-battle' }
if ($FloorDamageBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'floor-damage-battle' }
if ($RelentlessBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'relentless-battle-' + $RelentlessBattle.ToLowerInvariant() }
if ($ZealHordeBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'zeal-horde-battle' }
if ($HordeMaximumBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'horde-maximum-battle' }
if ($LethalMaximumBattle) { $environment['MT2_PROBE_MODIFIERS'] = 'lethal-maximum-battle-' + $LethalMaximumBattle }
if ($OriginalDeathwishAttack) { $environment['MT2_PROBE_MODIFIERS'] = 'original-deathwish-attack' }
if ($OriginalStealthSlay) { $environment['MT2_PROBE_MODIFIERS'] = 'original-stealth-slay' }
if ($OriginalUnitUpgradeTriggerRelic) { $environment['MT2_PROBE_MODIFIERS'] = 'original-unit-upgrade-trigger-relic' }
if ($TypedDraw) {
    $environment['MT2_PROBE_MODIFIERS'] = 'typed-draw'
    $environment['MT2_PROBE_ISOLATE_UI_RNG'] = '1'
}
if ($PermanentConsumeHandUpgrades) { $environment['MT2_PROBE_MODIFIERS'] = 'permanent-consume-hand-upgrades' }
if ($PermanentConsumeOverTemporary) { $environment['MT2_PROBE_MODIFIERS'] = 'permanent-consume-over-temporary' }
if ($GenerationPermanentConsume) { $environment['MT2_PROBE_MODIFIERS'] = 'generation-permanent-consume' }
$originalBefore = Get-OriginalSignature
$unityLog = Join-Path $profile 'unity-scenario.log'
$nativeTimer = [System.Diagnostics.Stopwatch]::StartNew()
if ($FailFastOnIsolatedUnitReject -and -not $OriginalIsolatedUnitId -and $OriginalIsolatedUnitIds.Count -eq 0 -and $OriginalIsolatedEquipmentIds.Count -eq 0 -and $OriginalIsolatedSpellIds.Count -eq 0) {
    throw 'FailFastOnIsolatedUnitReject requires isolated original card IDs.'
}
if ($SpawnOrStatus) {
    $environment.MT2_PROBE_MODIFIERS = 'spawn-or-status'
    $environment.MT2_PROBE_PHYSICAL_SPAWNPOINTS = '1'
}
if ($DamagePerHp) { $environment.MT2_PROBE_MODIFIERS = 'damage-per-hp' }
if ($DamagePerHpArmor) { $environment.MT2_PROBE_MODIFIERS = 'damage-per-hp-armor' }
if ($DamagePerHpLastAttacker) { $environment.MT2_PROBE_MODIFIERS = 'damage-per-hp-last-attacker' }
if ($DamagePerHpAbility) { $environment.MT2_PROBE_MODIFIERS = 'damage-per-hp-ability' }
if ($DamageOverflow) { $environment.MT2_PROBE_MODIFIERS = 'damage-overflow' }
if ($RandomDiscard) {
    $environment.MT2_PROBE_MODIFIERS = 'random-discard'
    $environment.MT2_PROBE_BRANCH_CARD_MASKS = '1'
}
if ($RoomCapacityAttachment) { $environment['MT2_PROBE_MODIFIERS'] = 'room-capacity-attachment' }
if ($CardCatalog) {
    $cardCatalogAllowedArguments = @('Policy', 'GameSpeed', 'NativeWorker', 'TimeoutSeconds', 'CardCatalog',
        'BinaryCapture', 'CaptureJson', 'SkipBuild', 'FullRuleCatalog', 'RelicCatalog', 'Verbose', 'Debug', 'ErrorAction',
        'WarningAction', 'InformationAction', 'ProgressAction', 'ErrorVariable', 'WarningVariable',
        'InformationVariable', 'OutVariable', 'OutBuffer', 'PipelineVariable')
    if ($Policy -ne 'no-cards' -or @($PSBoundParameters.Keys | Where-Object { $_ -notin $cardCatalogAllowedArguments }).Count -gt 0) {
        throw 'CardCatalog requires the no-cards baseline without authored mechanism scenarios.'
    }
}
$gameArguments = @('-logFile', $unityLog)
if ($PlayerAdvisor) {
    $existingPlayer = @(Get-ChildItem -LiteralPath $pluginDir -Filter 'MonsterTrain2Poju.Advisor.dll' -File -Recurse)
    if ($existingPlayer.Count -ne 0) { throw 'Remove the existing player advisor from this isolated worker before running PlayerAdvisor.' }
    $playerCheckPlugin = Join-Path $pluginDir ('PojuPlayerCheck-' + [Guid]::NewGuid().ToString('N'))
    $null = New-Item -ItemType Directory -Path $playerCheckPlugin
    Copy-Item -LiteralPath (Join-Path $nativeBuildWorkspace 'src/Advisor/bin/Release/netstandard2.1/MonsterTrain2Poju.Advisor.dll') -Destination $playerCheckPlugin
    $playerConfigPath = Join-Path $gameRoot 'BepInEx/config/netcan.monstertrain2.advisor.cfg'
    $playerConfigBackup = Join-Path $profile 'original-player-advisor.cfg'
    if (Test-Path -LiteralPath $playerConfigPath) { Move-Item -LiteralPath $playerConfigPath -Destination $playerConfigBackup }
    @"
[General]
Enabled = true
PauseWhenHidden = true
[Search]
Horizon = $PlannerHorizon
WholeBattle = $([bool]$PlannerWholeBattle)
MaxSteps = $PlannerMaxSteps
SearchWorkers = $PlannerSearchWorkers
TimeLimitMs = $PlannerTimeLimitMs
PreferredFloor = $($PlannerDeploymentRoom + 1)
TacticalSeed = $([bool]$PlannerTacticalSeed)
"@ | Set-Content -LiteralPath $playerConfigPath -Encoding utf8
}
if ($ShowWindow) { $gameArguments += @('-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '800') }
$process = Start-Process -FilePath (Join-Path $gameRoot 'MonsterTrain2.exe') `
    -WorkingDirectory $gameRoot -ArgumentList $gameArguments `
    -Environment $environment -WindowStyle $(if ($ShowWindow) { 'Normal' } else { 'Hidden' }) -PassThru
Write-Output "FULL-BATTLE-RUN pid=$($process.Id) worker=$NativeWorker policy=$Policy profile=$profile"
. (Join-Path $PSScriptRoot 'NativeBattleProcess.ps1')
Wait-NativeBattleExit -Process $process -Timer $nativeTimer -UnityLog $unityLog -Profile $profile `
    -TimeoutSeconds $TimeoutSeconds -SoftTimeoutSignalPath $rollingTimeoutSignal `
    -FailFastOnIsolatedUnitReject:$FailFastOnIsolatedUnitReject
$nativeTimer.Stop()
Write-Output "FULL-BATTLE-TIMING speed=$GameSpeed elapsedSeconds=$($nativeTimer.Elapsed.TotalSeconds.ToString('F2', [Globalization.CultureInfo]::InvariantCulture))"
if ($OriginalSproutWitness) {
    $capturePath = Join-Path $profile "sprout-t$OriginalSproutTier-hivemind.mt2f"
    if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        !(Select-String -LiteralPath $unityLog -SimpleMatch "DEPTH-PASS Original SproutT$OriginalSproutTier Hivemind callback captured." -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $regionInputSignature) {
        throw "Original SproutT$OriginalSproutTier Hivemind callback capture failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-SPROUT-T$OriginalSproutTier-HIVEMIND PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath).Hash)"
    return
}
if ($OriginalEquilibriusDrawWitness) {
    $capturePath = Join-Path $profile 'equilibrius-t3-draw.mt2f'
    if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        !(Select-String -LiteralPath $unityLog -SimpleMatch 'DEPTH-PASS Original Equilibrius T3 positive draw captured.' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $regionInputSignature) {
        throw "Original Equilibrius positive draw capture failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-EQUIBRIUS-T3-DRAW PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath).Hash)"
    return
}
if ($AdvisorOffRoute -or $AdvisorRapidContinuation -or $AdvisorMixPrompt -or $AdvisorUnitMixPrompt -or $AdvisorSummonPrompt) {
    $captureName = if ($AdvisorSummonPrompt) { 'player-advisor-summon-prompt.mt2f' }
        elseif ($AdvisorUnitMixPrompt) { 'player-advisor-unit-mix-prompt.mt2f' }
        elseif ($AdvisorMixPrompt) { 'player-advisor-mix-prompt.mt2f' }
        elseif ($AdvisorRapidContinuation) { 'player-advisor-rapid-continuation.mt2f' } else { 'player-advisor-off-route.mt2f' }
    $capturePath = Join-Path $profile $captureName
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        (Get-OriginalSignature) -cne $originalBefore -or
        ($AdvisorSummonPrompt -and (Get-OriginalSignature $checkpoint) -cne $summonInputSignature)) {
        throw "Player advisor observation failed. Expected $captureName. Inspect $unityLog"
    }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Trace=$capturePath; SHA256=(Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash } | ConvertTo-Json
    return
}
if ($AdvisorRestart -or $AdvisorUndo -or $AdvisorEndTurnConfirmation -or $AdvisorRejectedDeployment) {
    $captureName = if ($AdvisorUndo) { 'player-advisor-undo.mt2f' }
        elseif ($AdvisorEndTurnConfirmation) { 'player-advisor-end-turn-confirmation.mt2f' }
        elseif ($AdvisorRejectedDeployment) { 'player-advisor-rejected-deployment.mt2f' }
        else { 'player-advisor-restart.mt2f' }
    $marker = if ($AdvisorUndo) { 'Player Advisor restored original turn after undo.' }
        elseif ($AdvisorEndTurnConfirmation) { 'Player Advisor preserved advice after canceled end turn and observed accepted end turn.' }
        elseif ($AdvisorRejectedDeployment) { 'Player Advisor preserved its search after a rejected native deployment.' }
        else { 'Player Advisor restored original deployment after restart.' }
    $capturePath = Join-Path $profile $captureName
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch "DEPTH-PASS $marker" -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $restartInputSignature) {
        throw "Player Advisor restoration observation failed. Inspect $unityLog"
    }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true; InputProfileUnchanged=$true;
        Trace=$capturePath; SHA256=(Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash } | ConvertTo-Json
    return
}
if ($CapturePlayerDeploymentOnly) {
    $capturePath = Join-Path $profile 'player-deployment.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch 'DEPTH-PASS Player deployment captured without battle inputs.' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or
        (Get-OriginalSignature $checkpoint) -cne $deploymentInputSignature) {
        throw "Player deployment capture failed or original files changed. Inspect $unityLog"
    }
    Add-Type -Path (Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $document = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $document.RootElement
        $player = $capture.GetProperty('PlayerAdvisor')
        $overlay = $player.GetProperty('Overlay')
        $frozen = $player.GetProperty('FrozenObservation')
        if ($capture.GetProperty('Schema').GetInt32() -ne 1 -or
            $capture.GetProperty('EvidenceKind').GetString() -cne 'NativeDeploymentObservation' -or
            [Guid]$capture.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
            $capture.GetProperty('Root').GetProperty('Spawn').GetProperty('Turn').GetInt32() -ne 0 -or
            $player.GetProperty('Assembly').GetString() -cne 'MonsterTrain2Poju.Advisor' -or
            !$frozen.GetProperty('Paused').GetBoolean() -or !$frozen.GetProperty('FinalAdviceAbsent').GetBoolean() -or
            $overlay.GetProperty('Captures').GetInt32() -ne 1 -or $overlay.GetProperty('PurityFailures').GetInt32() -ne 0 -or
            $overlay.GetProperty('Failures').GetInt32() -ne 0 -or $overlay.GetProperty('Searches').GetInt64() -ne 0 -or
            $overlay.GetProperty('Published').GetInt32() -ne 0) {
            throw 'Expected one pure turn-zero observation from the paused player advisor.'
        }
    } finally { $document.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeDeploymentCaptured=$true; InputProfileUnchanged=$true;
        OriginalFilesUnchanged=$true; Trace=$capturePath; SHA256=(Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash } |
        ConvertTo-Json
    return
}
if ($OriginalSilverPostBattle) {
    $capturePath = Join-Path $profile 'original-silver-postbattle.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Silver post-battle callback captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $regionInputSignature) {
        throw "Original Silver post-battle callback failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-SILVER-POSTBATTLE PASS tier=$OriginalSilverTier trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalSavageryDeckUpgrade) {
    $capturePath = Join-Path $profile 'original-savagery-deck-upgrade.mt2f'
    $combatPath = Join-Path $profile 'original-savagery-champion-combat.mt2f'
    $marker = if ($OriginalSavageryChampionCombat) { 'DEPTH-PASS Original Savagery champion combat captured.' }
        else { 'DEPTH-PASS Original Savagery deck upgrades captured.' }
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        ($OriginalSavageryChampionCombat -and -not (Test-Path -LiteralPath $combatPath -PathType Leaf)) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch $marker -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Savagery deck upgrade failed. Inspect $unityLog"
    }
    if ($OriginalSavageryChampionCombat) {
        Write-Output "NATIVE-SAVAGERY-CHAMPION-COMBAT PASS trace=$combatPath sha256=$((Get-FileHash -LiteralPath $combatPath -Algorithm SHA256).Hash) deckTrace=$capturePath"
    }
    else {
        Write-Output "NATIVE-SAVAGERY-DECK-UPGRADE PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    }
    return
}
if ($OriginalGoldRewardMultiplier) {
    $capturePath = Join-Path $profile 'original-gold-reward-multiplier.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original gold reward multiplier grant captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original gold reward multiplier grant failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-GOLD-REWARD-MULTIPLIER PASS variant=$OriginalGoldRewardMultiplier trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalDominionMothersRemnantWitness) {
    $capturePath = Join-Path $profile 'dominion-mothers-remnant.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Dominion paid MothersRemnant copy captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Dominion paid-copy witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-DOMINION-MOTHERS-REMNANT PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalPersistentMonsterHpWitness) {
    $capturePath = Join-Path $profile 'persistent-monster-hp.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original persistent monster health component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original persistent monster health witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-PERSISTENT-MONSTER-HP PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalPersistentMonsterHpReload) {
    $capturePath = Join-Path $profile 'persistent-monster-hp-campaign-reload.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch 'DEPTH-PASS Original persistent monster HP survived save/reload and paid deployment.' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $persistentInputSignature) {
        throw "Original persistent monster HP reload failed. Inspect $unityLog"
    }
    Add-Type -Path (Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $document = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $root = $document.RootElement
        if ($root.GetProperty('Boundary').GetString() -cne 'OriginalPersistentMonsterHealthCampaignReload' -or
            [Guid]$root.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
            $root.GetProperty('SaveSha256').GetString() -cne $persistentInputSaveHash -or
            $root.GetProperty('RunId').GetString() -cne $persistentInputRunId -or
            $root.GetProperty('StoredHealth').GetInt32() -le 0 -or
            $root.GetProperty('ActorHealth').GetInt32() -ne $root.GetProperty('StoredHealth').GetInt32()) {
            throw 'The original paid birth did not restore the reloaded positive HP.'
        }
    } finally { $document.Dispose() }
    Write-Output "NATIVE-PERSISTENT-HP-RELOAD PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalSaviorChampionRank) {
    $capturePath = Join-Path $profile 'savior-champion-ability.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Savior champion ability captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Savior champion ability witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-SAVIOR-CHAMPION PASS rank=$OriginalSaviorChampionRank trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalLazarusDevourRank) {
    $capturePath = Join-Path $profile 'lazarus-devour-ability.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Lazarus Devour champion ability captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Lazarus Devour champion ability witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-LAZARUS-DEVOUR PASS rank=$OriginalLazarusDevourRank trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalGluttonOnFeedWitness) {
    $capturePath = Join-Path $profile 'glutton-onfeed.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Glutton OnFeed captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Glutton OnFeed witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-GLUTTON-ONFEED PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalBlightedTotemWitness) {
    $capturePath = Join-Path $profile 'blighted-totem-spell.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Blighted Totem CardSpellPlayed captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Blighted Totem witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-BLIGHTED-TOTEM PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalStardustHealDrawWitness) {
    $capturePath = Join-Path $profile 'stardust-heal-draw.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Stardust heal-draw hand choice captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Stardust heal-draw witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-STARDUST-HEAL-DRAW PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalLittleFadeCostWitness -or $OriginalLittleFadeBuffFriendlyWitness -or $OriginalLittleFadePermanentSpikesWitness) {
    $witnessName, $passName = if ($OriginalLittleFadeBuffFriendlyWitness) { 'BuffFriendly', 'BUFF-FRIENDLY' }
        elseif ($OriginalLittleFadePermanentSpikesWitness) { 'PermanentSpikes', 'PERMANENT-SPIKES' }
        else { 'Endless cost', 'ENDLESS-COST' }
    $capturePath = Join-Path $profile ('little-fade-' + $passName.ToLowerInvariant() + '.mt2f')
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern "DEPTH-PASS Original Little Fade $witnessName captured" -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Little Fade $witnessName witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-LITTLE-FADE-$passName PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalRandomJustCauseWitness) {
    $capturePath = Join-Path $profile 'random-just-cause.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original random Just Cause component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original randomized Just Cause witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-RANDOM-JUST-CAUSE PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalRandomSpellTargetsWitness) {
    $capturePath = Join-Path $profile 'random-spell-targets.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original random spell targets component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original random spell targeting witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-RANDOM-SPELL-TARGETS PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalLoseMoneyOnHitWitness) {
    $capturePath = Join-Path $profile 'lose-money-on-hit.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original LoseMoneyOnHit component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original LoseMoneyOnHit witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-LOSE-MONEY-ON-HIT PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalAllSubtypesWitness) {
    $capturePath = Join-Path $profile 'all-unit-subtypes.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original all-unit subtype queries captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original all-unit subtype query witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-ALL-UNIT-SUBTYPES PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalSurgicalStrikeSubtypesWitness) {
    $capturePath = Join-Path $profile 'surgical-strike-subtypes.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Surgical Strike subtype kill controls captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Surgical Strike subtype kill witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-SURGICAL-STRIKE-SUBTYPES PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalDoubleStatusEffectsWitness) {
    $capturePath = Join-Path $profile 'double-status-effects.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original DoubleStatusEffects component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original DoubleStatusEffects witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-DOUBLE-STATUS-EFFECTS PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalShuffleUnitsWitness) {
    $capturePath = Join-Path $profile $(if ($ShuffleUnitsThreeHosts) { 'shuffle-units-three-hosts.mt2f' } else { 'shuffle-units.mt2f' })
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original ShuffleUnits component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original ShuffleUnits witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-SHUFFLE-UNITS PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalSkullCollectorsWitness -and -not $SkullCollectorsFullBattle) {
    $capturePath = Join-Path $profile 'skull-collectors.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original SkullCollectors first treasure birth captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $treasureInputSignature) {
        throw "Original SkullCollectors witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-SKULL-COLLECTORS PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalDoubleFriendlyHealthWitness) {
    $capturePath = Join-Path $profile 'original-double-friendly-health.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original double-friendly-health birth captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original double-friendly-health birth witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-DOUBLE-FRIENDLY-HEALTH PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalBothSidesUnitsWitness) {
    $capturePath = Join-Path $profile $(if ($BothSidesUnitsCardless) { 'both-sides-units-cardless.mt2f' } else { 'both-sides-units.mt2f' })
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original BothSidesUnitsAreStronger captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original BothSidesUnitsAreStronger witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-BOTH-SIDES-UNITS PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalSecondFloorEnemyOpening -and -not $SecondFloorEnemyOpeningFullBattle) {
    $capturePath = Join-Path $profile 'second-floor-enemy-opening.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original second-floor enemy opening captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $secondFloorInputSignature) {
        throw "Original second-floor enemy opening capture failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-SECOND-FLOOR-ENEMY-OPENING PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalFrontReanimationWitness -and -not $FrontReanimationFullBattle) {
    $capturePath = Join-Path $profile 'front-reanimation.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original first-spawn reanimation component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $healInputSignature) {
        throw "Original first-spawn reanimation witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-FRONT-REANIMATION PASS tier=$OriginalFrontReanimationWitness trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalHealOnAscendWitness) {
    $capturePath = Join-Path $profile 'heal-on-ascend.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Ascend healing trial captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $healInputSignature) {
        throw "Original Ascend healing witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-HEAL-ON-ASCEND PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalPreventMonsterDamageWitness) {
    $capturePath = Join-Path $profile 'prevent-monster-damage.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original monster damage prevention component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original monster damage prevention witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-PREVENT-MONSTER-DAMAGE PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalPlacementMutatorsWitness) {
    $capturePath = Join-Path $profile 'placement-mutators.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original deployment floor and unit size mutators captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original deployment floor and unit size witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-PLACEMENT-MUTATORS PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalBigMonstersCreationWitness) {
    $capturePath = Join-Path $profile 'big-monsters-creation.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original BigMonsters card generation captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original BigMonsters card generation witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-BIG-MONSTERS-CREATION PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalSpellDamageMoveWitness) {
    $capturePath = Join-Path $profile 'spell-damage-move.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original spell-damage move captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original spell-damage move witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-SPELL-DAMAGE-MOVE PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalEntropyDrawWitness) {
    $capturePath = Join-Path $profile 'entropy-draw-owned-blight.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Entropy owned Blight draw captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $pactInputSignature) {
        throw "Original Entropy draw witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-ENTROPY-DRAW PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalPactDrawWitness) {
    $capturePath = Join-Path $profile 'pact-draw-after-each-clan.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Pact draw component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $pactInputSignature) {
        throw "Original Pact draw witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-PACT-DRAW PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalFhyraGoldWitness) {
    $capturePath = Join-Path $profile 'fhyra-gold-on-pyre-damage.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Fhyra gold on Pyre damage component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $pyreBirthInputSignature) {
        throw "Original Fhyra gold on Pyre damage witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-FHYRA-GOLD PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalPyreAbilityCooldownWitness) {
    $boundary = if ($OriginalPyreAbilityCooldownWitness.EndsWith('Reuse')) { 'reuse' } else { 'birth' }
    $capturePath = Join-Path $profile "pyre-ability-cooldown-$boundary.mt2f"
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern "DEPTH-PASS Original Pyre ability cooldown $boundary captured" -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or
        (Get-OriginalSignature $checkpoint) -cne $pyreBirthInputSignature) {
        throw "Original Pyre ability cooldown $boundary failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-PYRE-ABILITY-COOLDOWN-$($boundary.ToUpperInvariant()) PASS mode=$OriginalPyreAbilityCooldownWitness trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalPyreStewardDamageWitness) {
    $capturePath = Join-Path $profile 'pyre-steward-damage.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Pyre Steward damage captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Pyre Steward damage witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-PYRE-STEWARD-DAMAGE PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalZarielPainWitness) {
    $tierLabel = @('I', 'II', 'III')[$OriginalZarielPainTier - 1]
    $capturePath = Join-Path $profile "zariel-pain-tier$OriginalZarielPainTier.mt2f"
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch "DEPTH-PASS Original Zariel Tier $tierLabel pain damage captured." -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Zariel Tier $tierLabel damage witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-ZARIEL-PAIN PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalZarielDevotionWitness) {
    $capturePath = Join-Path $profile 'zariel-devotion-tier1.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch 'DEPTH-PASS Original Zariel Tier I Devotion damage captured.' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Zariel Devotion damage witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-ZARIEL-DEVOTION PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalEmbeddedRoomWitness) {
    $capturePath = Join-Path $profile 'original-embedded-room.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch 'DEPTH-PASS Original embedded room attachment captured.' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original embedded room attachment witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-EMBEDDED-ROOM PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($EndlessEnemyScalingFactorBatch) {
    $capturePath = Join-Path $profile 'endless-enemy-scaling-factors.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch 'DEPTH-PASS Original Endless scaling factor queries captured.' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Endless scaling factor batch failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-ENDLESS-ENEMY-SCALING-FACTORS PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($EndlessLoop2AdvisorObservation) {
    $captureName = if ($EndlessLoop2AdvisorFirstEndTurn) { 'endless-loop2-advisor-first-end-turn.mt2f' }
        elseif ($EndlessLoop2AdvisorHandoff) { 'endless-loop2-advisor-handoff.mt2f' }
        else { 'endless-loop2-advisor-observation.mt2f' }
    $capturePath = Join-Path $profile $captureName
    $marker = if ($EndlessLoop2AdvisorFirstEndTurn) { 'Player Advisor retained the original Endless Loop 2 suffix through the first EndTurn.' }
        elseif ($EndlessLoop2AdvisorHandoff) { 'Player Advisor verified the original Endless Loop 2 suffix after one native card.' }
        else { 'Player Advisor displayed the original Endless Loop 2 deployment without battle inputs.' }
    $screenshot = Join-Path $profile 'advisor-ready.png'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Test-Path -LiteralPath $screenshot -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch "DEPTH-PASS $marker" -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $endlessInputSignature) {
        throw "Original Endless Loop 2 Advisor observation failed. Inspect $unityLog"
    }
    Add-Type -Path (Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $document = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $document.RootElement
        if ($EndlessLoop2AdvisorFirstEndTurn) {
            $paid = $capture.GetProperty('AcceptedCardInputs').GetInt64()
            if ($capture.GetProperty('Schema').GetInt32() -ne 1 -or
                $capture.GetProperty('EvidenceKind').GetString() -cne 'NativeEndlessLoop2AdvisorFirstEndTurn' -or
                $capture.GetProperty('GameVersion').GetString() -cne '2.3.1' -or
                [Guid]$capture.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
                $capture.GetProperty('Loop').GetInt32() -ne 2 -or $capture.GetProperty('Distance').GetInt32() -ne 0 -or
                $capture.GetProperty('Assembly').GetString() -cne 'MonsterTrain2Poju.Advisor' -or
                $paid -lt 1 -or $capture.GetProperty('Actions').GetArrayLength() -ne $paid -or
                $capture.GetProperty('EndTurnInputs').GetInt32() -ne 1 -or $capture.GetProperty('EnemyWave').GetArrayLength() -ne 5 -or
                $capture.GetProperty('FinalRoot').GetProperty('Spawn').GetProperty('Turn').GetInt32() -ne 1 -or
                !$capture.GetProperty('ReusedContinuation').GetBoolean() -or $capture.GetProperty('PurityFailures').GetInt32() -ne 0 -or
                $capture.GetProperty('OriginalSearches').GetInt64() -ne $capture.GetProperty('FinalSearches').GetInt64() -or
                $capture.GetProperty('FinalSteps').GetArrayLength() -ne $capture.GetProperty('OriginalSteps').GetArrayLength() - $paid - 1) {
                throw 'Expected the first scaled wave and retained original Loop 2 Advisor suffix after one EndTurn.'
            }
            Write-Output "NATIVE-ENDLESS-LOOP2-ADVISOR-FIRST-END-TURN PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash) screenshot=$screenshot"
            return
        }
        if ($EndlessLoop2AdvisorHandoff) {
            if ($capture.GetProperty('Schema').GetInt32() -ne 1 -or
                $capture.GetProperty('EvidenceKind').GetString() -cne 'NativeEndlessLoop2AdvisorHandoff' -or
                $capture.GetProperty('GameVersion').GetString() -cne '2.3.1' -or
                [Guid]$capture.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
                $capture.GetProperty('Loop').GetInt32() -ne 2 -or $capture.GetProperty('Distance').GetInt32() -ne 0 -or
                $capture.GetProperty('Assembly').GetString() -cne 'MonsterTrain2Poju.Advisor' -or
                $capture.GetProperty('AcceptedCardInputs').GetInt64() -ne 1 -or $capture.GetProperty('EndTurnInputs').GetInt32() -ne 0 -or
                !$capture.GetProperty('ReusedContinuation').GetBoolean() -or $capture.GetProperty('PurityFailures').GetInt32() -ne 0 -or
                $capture.GetProperty('OriginalSearches').GetInt64() -ne $capture.GetProperty('FinalSearches').GetInt64() -or
                $capture.GetProperty('FinalPublications').GetInt32() -ne $capture.GetProperty('OriginalPublications').GetInt32() + 1 -or
                $capture.GetProperty('FinalSteps').GetArrayLength() -ne $capture.GetProperty('OriginalSteps').GetArrayLength() - 1) {
                throw 'Expected the original Loop 2 Advisor to verify its suffix after one accepted card.'
            }
            Write-Output "NATIVE-ENDLESS-LOOP2-ADVISOR-HANDOFF PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash) screenshot=$screenshot"
            return
        }
        if ($capture.GetProperty('Schema').GetInt32() -ne 1 -or
            $capture.GetProperty('EvidenceKind').GetString() -cne 'NativeEndlessLoop2AdvisorObservation' -or
            $capture.GetProperty('GameVersion').GetString() -cne '2.3.1' -or
            [Guid]$capture.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
            $capture.GetProperty('Loop').GetInt32() -ne 2 -or $capture.GetProperty('Distance').GetInt32() -ne 0 -or
            $capture.GetProperty('Root').GetProperty('Spawn').GetProperty('Turn').GetInt32() -ne 0 -or
            $capture.GetProperty('Assembly').GetString() -cne 'MonsterTrain2Poju.Advisor' -or
            $capture.GetProperty('Steps').GetInt32() -lt 1 -or $capture.GetProperty('Publications').GetInt32() -lt 1 -or
            $capture.GetProperty('PublicationRootChecks').GetInt32() -lt 1 -or $capture.GetProperty('PurityFailures').GetInt32() -ne 0 -or
            $capture.GetProperty('PanelVertices').GetInt32() -lt 1 -or $capture.GetProperty('PanelPixels').GetInt32() -lt 1000 -or
            $capture.GetProperty('CardInputs').GetInt32() -ne 0 -or $capture.GetProperty('EndTurnInputs').GetInt32() -ne 0 -or
            !$capture.GetProperty('OpeningStateAndGameplayRngUnchanged').GetBoolean() -or !$capture.GetProperty('RenderStateAndRngUnchanged').GetBoolean()) {
            throw 'Expected a rendered standalone Advisor publication from the original Loop 2 deployment with zero battle inputs and unchanged state and RNG.'
        }
        $forecast = if ($capture.GetProperty('CurrentActionOnly').GetBoolean()) { 'first-action' }
            elseif ($capture.GetProperty('Terminal').GetBoolean()) { 'complete' }
            else { 'partial' }
        Write-Output "NATIVE-ENDLESS-LOOP2-ADVISOR PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash) screenshot=$screenshot forecast=$forecast"
    }
    finally { $document.Dispose() }
    return
}
if ($OriginalEndlessEnemyScalingWitness) {
    $captureName = if ($EndlessEnemyScalingRing2PaidBoss) { 'endless-enemy-scaling-ring2-paid-boss.mt2f' }
        elseif ($EndlessEnemyScalingRing2LateBoss) { 'endless-enemy-scaling-ring2-late-boss.mt2f' }
        elseif ($EndlessEnemyScalingAllWaves) { 'endless-enemy-scaling-waves.mt2f' }
        elseif ($EndlessEnemyScalingControlledLoop2) { 'endless-enemy-scaling-controlled-loop2.mt2f' }
        elseif ($EndlessEnemyScalingControlledNextRing) { 'endless-enemy-scaling-controlled-next-ring.mt2f' }
        else { 'endless-enemy-scaling.mt2f' }
    $secondWavePath = Join-Path $profile 'endless-enemy-scaling-controlled-ring2-second-wave.mt2f'
    $captureMarker = if ($EndlessEnemyScalingRing2LateBoss) { 'Original Endless Ring 2 late boss captured.' }
        elseif ($EndlessEnemyScalingControlledSecondWave) { 'Original Endless Ring 2 second wave captured.' }
        elseif ($EndlessEnemyScalingLoop2CorruptionTerminal) { 'Original Endless Loop 2 paid Horde death and defeat captured.' }
        elseif ($EndlessEnemyScalingLoop2CorruptionPlan) { 'Original Endless Loop 2 paid Horde death captured.' }
        elseif ($controlledEndlessRing2WholeBattle) { 'Original Endless Ring 2 no-card terminal settlement captured.' }
        elseif ($controlledEndlessWholeBattle) { 'Original Endless Arkion no-card terminal settlement captured.' }
        elseif ($EndlessEnemyScalingWholeBattle) { 'Original Endless enemy scaling terminal settlement captured.' }
        elseif ($EndlessEnemyScalingAllWaves) { 'Original Endless enemy scaling waves captured.' }
        else { 'Original Endless enemy scaling captured.' }
    $capturePath = Join-Path $profile $captureName
    $corruptionPath = Join-Path $profile 'endless-loop2-paid-horde-death.mt2f'
    $wholeBattlePath = Join-Path $profile 'full-battle.mt2f'
    $outerBossPath = Join-Path $profile 'outer-boss-birth-calibration.mt2f'
    $controlledMarker = "ENDLESS-ENEMY-SCALING-CONTROLLED-NEXT-RING OBSERVED loop=1 distance=$EndlessEnemyScalingControlledDistance"
    $loop2Marker = 'ENDLESS-ENEMY-SCALING-CONTROLLED-LOOP2 OBSERVED loop=2 distance=0'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        (($EndlessEnemyScalingWholeBattle -or $EndlessEnemyScalingLoop2CorruptionTerminal) -and
            -not (Test-Path -LiteralPath $wholeBattlePath -PathType Leaf)) -or
        ($EndlessEnemyScalingControlledSecondWave -and -not (Test-Path -LiteralPath $secondWavePath -PathType Leaf)) -or
        ($OuterBossBirth -and -not (Test-Path -LiteralPath $outerBossPath -PathType Leaf)) -or
        ($EndlessEnemyScalingControlledNextRing -and !$EndlessEnemyScalingRing2LateBoss -and
            -not (Select-String -LiteralPath $unityLog -SimpleMatch $controlledMarker -Quiet)) -or
        ($EndlessEnemyScalingControlledLoop2 -and -not (Select-String -LiteralPath $unityLog -SimpleMatch $loop2Marker -Quiet)) -or
        ($EndlessEnemyScalingLoop2CorruptionPlan -and ((Get-FileHash -LiteralPath $EndlessEnemyScalingLoop2CorruptionPlan -Algorithm SHA256).Hash -cne $loop2PlanHash -or
            -not (Test-Path -LiteralPath $corruptionPath -PathType Leaf))) -or
        -not (Select-String -LiteralPath $unityLog -SimpleMatch "DEPTH-PASS $captureMarker" -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or
        ($InputProfile -and (Get-OriginalSignature $checkpoint) -cne $endlessInputSignature)) {
        throw "Original Endless enemy scaling witness failed. Inspect $unityLog"
    }
    if ($EndlessEnemyScalingRing2LateBoss) {
        Write-Output "NATIVE-ENDLESS-RING2-LATE-BOSS CAPTURED trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    }
    elseif ($EndlessEnemyScalingAllWaves) {
        $summary = Select-String -LiteralPath $unityLog -SimpleMatch 'ENDLESS-ENEMY-SCALING-WAVES OBSERVED' | Select-Object -Last 1
        if ($EndlessEnemyScalingWholeBattle) {
            Write-Output "NATIVE-ENDLESS-ENEMY-SCALING-TERMINAL PASS trace=$wholeBattlePath sha256=$((Get-FileHash -LiteralPath $wholeBattlePath -Algorithm SHA256).Hash) waveTrace=$capturePath $($summary.Line)"
        }
        else {
            Write-Output "NATIVE-ENDLESS-ENEMY-SCALING-WAVES PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash) $($summary.Line)"
        }
    }
    elseif ($controlledEndlessWholeBattle) {
        Write-Output "NATIVE-ENDLESS-ARKION-TERMINAL PASS trace=$wholeBattlePath sha256=$((Get-FileHash -LiteralPath $wholeBattlePath -Algorithm SHA256).Hash) openingTrace=$capturePath outerBossTrace=$outerBossPath"
    }
    elseif ($controlledEndlessRing2WholeBattle) {
        Write-Output "NATIVE-ENDLESS-RING2-TERMINAL CAPTURED trace=$wholeBattlePath sha256=$((Get-FileHash -LiteralPath $wholeBattlePath -Algorithm SHA256).Hash) openingTrace=$capturePath"
    }
    elseif ($EndlessEnemyScalingControlledSecondWave) {
        Write-Output "NATIVE-ENDLESS-RING2-SECOND-WAVE PASS trace=$secondWavePath sha256=$((Get-FileHash -LiteralPath $secondWavePath -Algorithm SHA256).Hash) openingTrace=$capturePath"
    }
    elseif ($EndlessEnemyScalingControlledNextRing) {
        Write-Output "NATIVE-ENDLESS-ENEMY-SCALING-CONTROLLED-NEXT-RING PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    }
    elseif ($EndlessEnemyScalingLoop2CorruptionTerminal) {
        Write-Output "NATIVE-ENDLESS-LOOP2-PAID-TERMINAL PASS trace=$wholeBattlePath sha256=$((Get-FileHash -LiteralPath $wholeBattlePath -Algorithm SHA256).Hash) corruptionTrace=$corruptionPath openingTrace=$capturePath"
    }
    elseif ($EndlessEnemyScalingLoop2CorruptionPlan) {
        Write-Output "NATIVE-ENDLESS-LOOP2-PAID-HORDE-DEATH PASS trace=$corruptionPath sha256=$((Get-FileHash -LiteralPath $corruptionPath -Algorithm SHA256).Hash) openingTrace=$capturePath"
    }
    elseif ($EndlessEnemyScalingControlledLoop2) {
        Write-Output "NATIVE-ENDLESS-ENEMY-SCALING-CONTROLLED-LOOP2 PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    }
    else {
        Write-Output "NATIVE-ENDLESS-ENEMY-SCALING PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    }
    return
}
if ($OriginalHandAndEmberWitness) {
    $capturePath = Join-Path $profile 'hand-and-ember.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original hand and Ember component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original hand and Ember witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-HAND-AND-EMBER PASS mode=$OriginalHandAndEmberWitness trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalBattleSetupWitness) {
    $capturePath = Join-Path $profile 'original-battle-setup.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original battle setup deployment captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original battle setup witness failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-ORIGINAL-BATTLE-SETUP PASS mode=$OriginalBattleSetupWitness trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($EffectOwnerType) {
    if ($process.ExitCode -ne 0 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original effect owners captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original effect owner query failed; inspect $unityLog"
    }
    Add-Type -Path (Join-Path $nativeBuildWorkspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    foreach ($effectOwner in $effectOwnerTypes) {
        $archiveName = if ($effectOwnerTypes.Count -eq 1) { 'effect-owners.mt2f' } else { "effect-owners-$effectOwner.mt2f" }
        $capturePath = Join-Path $profile $archiveName
        $effectOwnersDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
        try {
            $effectOwnersRoot = $effectOwnersDocument.RootElement
            $count = $effectOwnersRoot.GetProperty('MatchCount').GetInt32()
            $rows = $effectOwnersRoot.GetProperty('Matches').GetArrayLength()
            $definitionCounts = $effectOwnersRoot.GetProperty('Definitions')
            if ($effectOwnersRoot.GetProperty('Schema').GetInt32() -ne 1 -or
                $effectOwnersRoot.GetProperty('Scope').GetString() -cne 'AllGameDataEffectLists' -or
                $effectOwnersRoot.GetProperty('EffectType').GetString() -cne $effectOwner -or
                [Guid]$effectOwnersRoot.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
                -not $effectOwnersRoot.GetProperty('DecisionUnchanged').GetBoolean() -or
                $effectOwnersRoot.GetProperty('FrameBefore').GetInt32() -ne $effectOwnersRoot.GetProperty('FrameAfter').GetInt32() -or
                -not $effectOwnersRoot.GetProperty('RngBefore').ContentEquals($effectOwnersRoot.GetProperty('RngAfter')) -or
                @('Cards', 'Characters', 'Upgrades', 'Relics').Where({ $definitionCounts.GetProperty($_).GetInt32() -le 0 }).Count -gt 0 -or
                $count -lt 0 -or $rows -ne [Math]::Min(128, $count) -or
                $effectOwnersRoot.GetProperty('MatchesTruncated').GetBoolean() -ne ($rows -lt $count)) {
                throw "Effect owner query scope, counts or native invariants differ for $effectOwner."
            }
            Write-Output "NATIVE-EFFECT-OWNERS PASS: type=$effectOwner matches=$count rows=$rows trace=$capturePath"
        } finally {
            $effectOwnersDocument.Dispose()
        }
    }
    return
}
if ($RoomHealthCardHover) {
    $capturePath = Join-Path $profile 'room-health-card-hover.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Room-health card-hover component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Room-health card hover failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $captureDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $captureDocument.RootElement
        if ($capture.GetProperty('Boundary').GetString() -cne 'NativeOriginalRoomHealthCardHover' -or
            -not $capture.GetProperty('NativeCompleted').GetBoolean() -or $capture.GetProperty('Samples').GetArrayLength() -ne 49 -or
            $capture.GetProperty('OriginalSuppression').GetInt32() -ne $capture.GetProperty('FinalSuppression').GetInt32()) {
            throw 'Incomplete room-health card-hover capture.'
        }
    } finally { $captureDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        ModelAcceptance='Pending independent focused checker'; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($MaximumHealthLethalPreviewOnly -or $DamageCardPreviewOnly) {
    $hoverFile = if ($DamageCardPreviewGroups) { 'oncast-groups-card-preview.mt2f' } elseif ($DamageCardPreviewHealing) { 'healing-damage-card-preview.mt2f' } elseif ($DamageCardPreviewBoundaries) { 'damage-card-preview-boundaries.mt2f' } elseif ($DamageCardPreviewCompositions) { 'damage-card-preview-compositions.mt2f' } elseif ($DamageCardPreviewRandom) { 'damage-card-preview-random.mt2f' } elseif ($DamageCardPreviewExtended) { 'damage-card-preview-extended.mt2f' } elseif ($DamageCardPreviewOnly) { 'damage-card-preview.mt2f' } else { 'maximum-health-lethal-preview.mt2f' }
    $hoverBoundary = if ($DamageCardPreviewGroups) { 'NativeOnCastGroupsCardHover' } elseif ($DamageCardPreviewHealing) { 'NativeHealingDamageCardHover' } elseif ($DamageCardPreviewBoundaries) { 'NativeDamageCompositionBoundaryCardHover' } elseif ($DamageCardPreviewCompositions) { 'NativeDamageCompositionCardHover' } elseif ($DamageCardPreviewRandom) { 'NativeRandomDamageCardHover' } elseif ($DamageCardPreviewExtended) { 'NativeCompositeDamageCardHover' } elseif ($DamageCardPreviewOnly) { 'NativeDirectDamageCardHover' } else { 'NativeMaximumHealthLethalCardHover' }
    $hoverPass = if ($DamageCardPreviewOnly) { 'DEPTH-PASS Direct-damage card preview component captured' } else { 'DEPTH-PASS Maximum-health lethal card preview component captured' }
    $hoverCount = if ($DamageCardPreviewGroups) { 576 } elseif ($DamageCardPreviewHealing) { 640 } elseif ($DamageCardPreviewBoundaries) { 192 } elseif ($DamageCardPreviewCompositions) { 384 } elseif ($DamageCardPreviewRandom) { 512 } elseif ($DamageCardPreviewExtended) { 96 } elseif ($DamageCardPreviewOnly) { 32 } else { 16 }
    $capturePath = Join-Path $profile $hoverFile
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern $hoverPass -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Card-hover component failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $captureDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $captureDocument.RootElement
        if ($capture.GetProperty('Boundary').GetString() -cne $hoverBoundary -or
            $capture.GetProperty('TargetTeam').GetString() -cne $MaximumHealthLethalPreviewTeam -or
            -not $capture.GetProperty('NativeCompleted').GetBoolean() -or $capture.GetProperty('Samples').GetArrayLength() -ne $hoverCount -or
            $capture.GetProperty('OriginalSuppression').GetInt32() -ne $capture.GetProperty('FinalSuppression').GetInt32()) {
            throw 'Incomplete card-hover capture.'
        }
    } finally { $captureDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        ModelAcceptance='Pending independent focused checker'; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($HalfHealthLifecycleOnly -or $HalfHealthMaximumOnly -or $HalfHealthUpgradeOnly -or $HalfHealthUpgradeEffectsOnly -or $DamageReactionsOnly -or $DamageReactionRevivalOnly -or $DamageReactionFinalDeathOnly) {
    $lifecycleFile = if ($DamageReactionFinalDeathOnly) { 'damage-reaction-final-death.mt2f' } elseif ($DamageReactionRevivalOnly) { 'damage-reaction-revival.mt2f' } elseif ($DamageReactionsOnly) { 'damage-reactions.mt2f' } elseif ($HalfHealthUpgradeEffectsOnly) { 'half-health-upgrade-effects.mt2f' } elseif ($HalfHealthUpgradeOnly) { 'half-health-upgrade.mt2f' } elseif ($HalfHealthMaximumOnly) { 'half-health-maximum.mt2f' } else { 'half-health-lifecycle.mt2f' }
    $lifecycleBoundary = if ($DamageReactionFinalDeathOnly) { 'NativeBloodshedPunishFinalDeathDamage' } elseif ($DamageReactionRevivalOnly) { 'NativeBloodshedPunishUndyingLifecycle' } elseif ($DamageReactionsOnly) { 'NativeBloodshedPunishDamageLifecycle' } elseif ($HalfHealthUpgradeEffectsOnly) { 'NativeHalfHealthUnitUpgradeEffects' } elseif ($HalfHealthUpgradeOnly) { 'NativeHalfHealthUnitUpgradeLifecycle' } elseif ($HalfHealthMaximumOnly) { 'NativeHalfHealthMaximumHealthLifecycle' } else { 'NativeHalfHealthDamageHealLifecycle' }
    $lifecyclePass = if ($DamageReactionFinalDeathOnly) { 'DEPTH-PASS Bloodshed/Punish final-death damage component captured' } elseif ($DamageReactionRevivalOnly) { 'DEPTH-PASS Bloodshed/Punish Undying lifecycle component captured' } elseif ($DamageReactionsOnly) { 'DEPTH-PASS Bloodshed/Punish damage lifecycle component captured' } elseif ($HalfHealthUpgradeEffectsOnly) { 'DEPTH-PASS Half-health Deathwish unit-upgrade effects component captured' } elseif ($HalfHealthUpgradeOnly) { 'DEPTH-PASS Half-health Deathwish unit-upgrade lifecycle component captured' } elseif ($HalfHealthMaximumOnly) { 'DEPTH-PASS Half-health Deathwish maximum-health lifecycle component captured' } else { 'DEPTH-PASS Half-health Deathwish damage/heal lifecycle component captured' }
    $lifecycleCount = if ($DamageReactionFinalDeathOnly) { 18 } elseif ($DamageReactionRevivalOnly) { 20 } elseif ($DamageReactionsOnly) { 33 } elseif ($HalfHealthUpgradeEffectsOnly) { 28 } elseif ($HalfHealthUpgradeOnly) { 27 } elseif ($HalfHealthMaximumOnly) { 23 } else { 13 }
    $lifecyclePath = Join-Path $profile $lifecycleFile
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $lifecyclePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern $lifecyclePass -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Half-health lifecycle component failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $lifecycleDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($lifecyclePath)
    try {
        $lifecycle = $lifecycleDocument.RootElement
        if ($lifecycle.GetProperty('Boundary').GetString() -ne $lifecycleBoundary -or
            -not $lifecycle.GetProperty('LiveContextUnchanged').GetBoolean() -or -not $lifecycle.GetProperty('EffectsDrained').GetBoolean() -or
            $lifecycle.GetProperty('Mismatches').GetInt32() -ne 0 -or $lifecycle.GetProperty('Samples').GetArrayLength() -ne $lifecycleCount) {
            throw 'Incomplete half-health damage/heal lifecycle component.'
        }
        if ($DamageReactionFinalDeathOnly) {
            $removals = $lifecycle.GetProperty('Removals')
            if ($lifecycle.GetProperty('RestorationBoundary').GetString() -cne 'BeforePhysicalRemovalSequence' -or $removals.GetArrayLength() -ne 2) {
                throw 'Missing final-death restoration checkpoint or physical removals.'
            }
            foreach ($removal in $removals.EnumerateArray()) {
                if (-not $removal.GetProperty('Completed').GetBoolean() -or $removal.GetProperty('Difference').ValueKind.ToString() -cne 'Null' -or
                    $removal.GetProperty('PendingAfterDrain').GetInt32() -ne 0) { throw 'Incomplete final physical removal.' }
            }
        }
    } finally { $lifecycleDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        ModelAcceptance='Pending independent focused checker'; Trace=$lifecyclePath } | ConvertTo-Json
    return
}
if ($RelentlessOnly) {
    $relentlessPath = Join-Path $profile 'relentless.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $relentlessPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Relentless notification component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Relentless component failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $relentlessDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($relentlessPath)
    try {
        $relentless = $relentlessDocument.RootElement
        if ($relentless.GetProperty('Boundary').GetString() -cne 'NativeRelentlessNotification' -or
            -not $relentless.GetProperty('LiveContextUnchanged').GetBoolean() -or
            $relentless.GetProperty('Mismatches').GetInt32() -ne 0 -or $relentless.GetProperty('Samples').GetArrayLength() -ne 8) {
            throw 'Incomplete Relentless notification component.'
        }
    } finally { $relentlessDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        ModelAcceptance='Pending independent focused checker'; Trace=$relentlessPath } | ConvertTo-Json
    return
}
if ($DevotionOnly) {
    $devotionPath = Join-Path $profile 'devotion.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $devotionPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Devotion resource and card-effect component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Devotion component failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $devotionDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($devotionPath)
    try {
        $devotion = $devotionDocument.RootElement
        if ($devotion.GetProperty('Boundary').GetString() -cne 'NativeDevotionResourceAndCardEffects' -or
            -not $devotion.GetProperty('LiveContextUnchanged').GetBoolean() -or -not $devotion.GetProperty('EffectsDrained').GetBoolean() -or
            $devotion.GetProperty('Mismatches').GetInt32() -ne 0 -or $devotion.GetProperty('Samples').GetArrayLength() -ne 21) {
            throw 'Incomplete Devotion component.'
        }
    } finally { $devotionDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        ModelAcceptance='Pending independent focused checker'; Trace=$devotionPath } | ConvertTo-Json
    return
}
if ($ZealStatusOnly -or $ZealHordeOnly -or $HordeMaximumOnly) {
    $zealPath = Join-Path $profile $(if ($HordeMaximumOnly) { 'horde-maximum.mt2f' } elseif ($ZealHordeOnly) { 'zeal-horde.mt2f' } else { 'zeal-status.mt2f' })
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $zealPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Zeal status lifecycle component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Zeal component failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $zealDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($zealPath)
    try {
        $zeal = $zealDocument.RootElement
        if ($zeal.GetProperty('Boundary').GetString() -cne $(if ($HordeMaximumOnly) { 'NativeHordeMaximumHealthLifecycle' } elseif ($ZealHordeOnly) { 'NativeZealHordeLifecycle' } else { 'NativeZealStatusLifecycle' }) -or
            -not $zeal.GetProperty('LiveContextUnchanged').GetBoolean() -or -not $zeal.GetProperty('EffectsDrained').GetBoolean() -or
            $zeal.GetProperty('Mismatches').GetInt32() -ne 0 -or $zeal.GetProperty('Samples').GetArrayLength() -ne $(if ($HordeMaximumOnly) { 22 } elseif ($ZealHordeOnly) { 13 } else { 19 })) {
            throw 'Incomplete Zeal status lifecycle component.'
        }
    } finally { $zealDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        ModelAcceptance='Pending independent focused checker'; Trace=$zealPath } | ConvertTo-Json
    return
}
if ($HalfHealthDeathwishOnly) {
    $halfHealthPath = Join-Path $profile 'half-health-deathwish.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $halfHealthPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Half-health Deathwish activation component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Half-health activation component failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $halfHealthDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($halfHealthPath)
    try {
        $halfHealth = $halfHealthDocument.RootElement
        if ($halfHealth.GetProperty('Boundary').GetString() -ne 'NativeHalfHealthActivationAndQueueAdmission' -or
            -not $halfHealth.GetProperty('LiveContextUnchanged').GetBoolean() -or $halfHealth.GetProperty('EffectsDrained').GetBoolean() -or
            $halfHealth.GetProperty('Mismatches').GetInt32() -ne 0 -or
            @($halfHealth.GetProperty('Samples').EnumerateArray()).Count -ne 27) { throw 'Incomplete half-health activation component.' }
    } finally { $halfHealthDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        ModelAcceptance='Pending independent focused checker'; Trace=$halfHealthPath } | ConvertTo-Json
    return
}
if ($EnchantmentCombatOnly) {
    $componentPath = Join-Path $profile 'enchantment-combat-calibration.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $componentPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Enchantment combat component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Enchantment combat component failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $componentDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($componentPath)
    try {
        $component = $componentDocument.RootElement
        $samples = @($component.GetProperty('Samples').EnumerateArray())
        if ($component.GetProperty('Schema').GetInt32() -ne 1 -or
            $component.GetProperty('Boundary').GetString() -ne 'RealStatusAndDrainedQueue' -or
            -not $component.GetProperty('LiveContextUnchanged').GetBoolean() -or
            $component.GetProperty('StatusMutationsSuppressed').GetBoolean() -or
            -not $component.GetProperty('ExternalPreviewPreparationsRecorded').GetBoolean() -or
            $component.GetProperty('Mismatches').GetInt32() -ne 0 -or $samples.Count -ne 41 -or
            @($samples | Where-Object { -not $_.GetProperty('Completed').GetBoolean() -or
                $_.GetProperty('Difference').ValueKind -ne 'Null' }).Count) {
            throw 'Incomplete or mismatched enchantment combat component.'
        }
    } finally { $componentDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        ModelAcceptance='Pending independent focused checker'; Trace=$componentPath } | ConvertTo-Json
    return
}
if ($earlyTrialSubstitution) {
    $capturePath = Join-Path $profile 'early-titan-trial-substitution.mt2f'
    $birthPath = Join-Path $profile 'outer-boss-birth-calibration.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or -not (Test-Path -LiteralPath $birthPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-EARLY-TRIAL-BIRTH matched' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original Titan Trial substitution capture failed. Inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $document = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $document.RootElement.ToObjectGraph()
        $matchingMappings = @($capture.Mappings | Where-Object { $_.Source -ceq $capture.Source -and $_.Replacement -ceq $capture.Replacement })
        if ($capture.Schema -ne 1 -or $capture.Boundary -cne 'NativeOriginalEarlyTitanTrialSubstitution' -or
            $capture.GameVersion -cne '2.3.1' -or $capture.GameModuleMvid -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
            $capture.Scenario -cne $earlyTrialVariant.Scenario -or $capture.OwnerKey -cne $earlyTrialVariant.Owner -or $capture.OwnerId -cne $earlyTrialVariant.OwnerId -or
            $matchingMappings.Count -ne 1 -or $capture.Projection.Key -cne $capture.Replacement -or
            -not [guid]::TryParse($capture.SourceId, [ref]([guid]::Empty)) -or -not [guid]::TryParse($capture.ReplacementId, [ref]([guid]::Empty)) -or
            $capture.SourceId -ceq $capture.ReplacementId -or
            $capture.Replacement -cne $capture.Unit.AssetKey -or -not $capture.TitanTrial -or -not $capture.Intro.EnabledAfter) {
            throw 'Expected the original trial owner, source and installed replacement on a created boss.'
        }
        if ($caelTrial) {
            if ($capture.AscensionLevel -ne $OriginalCaelTrialCovenant -or -not $capture.OuterBoss -or
                $capture.Source -cne $earlyTrialVariant.Source -or $capture.Replacement -cne ($earlyTrialVariant.Source + '_TitanTrial') -or
                $capture.SourceId -cne $earlyTrialVariant.SourceId -or $capture.ReplacementId -cne $earlyTrialVariant.ReplacementId -or
                $matchingMappings[0].SourceId -cne $capture.SourceId -or $matchingMappings[0].ReplacementId -cne $capture.ReplacementId) {
                throw 'Expected the selected original Cael Trial rank and an exact authored mapping.'
            }
            if ($OriginalCaelShieldTrialIsolateRng -and (-not $capture.IsolatePreviewRng -or -not $capture.IsolateUiRng)) {
                throw 'Expected active preview and UI RNG isolation in the original Cael Trial capture.'
            }
            if ($OriginalCaelShieldTrialIsolateTestQueries -and -not $capture.IsolateTestQueries) {
                throw 'Expected the advisor test query isolation in the original Cael Trial capture.'
            }
        } elseif ($capture.OuterBoss -or $capture.Source -cne $earlyTrialVariant.Source -or
            $capture.Replacement -cne ($earlyTrialVariant.Source + '_TitanTrial') -or $capture.Turn -lt 1) {
            throw 'Expected the original Fleshweaver trial mini after deployment.'
        }
    } finally { $document.Dispose() }
    if (-not $OriginalEarlyOuterBossTrialBattle) {
        if ($capture.BranchCardMasksEnabled -ne $true -or $capture.Mismatches -ne 0 -or
            ($caelTrial -and -not $OriginalCaelTrialBirthDiagnostic -and $capture.Unsupported -ne 0)) {
            throw "Original Titan Trial substitution component has missing card state, mismatches, or unsupported stages. Inspect $capturePath and $unityLog"
        }
        [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true; Source=$capture.Source;
            BirthDiagnostic=$OriginalCaelTrialBirthDiagnostic.IsPresent; AscensionLevel=$capture.AscensionLevel;
            Replacement=$capture.Replacement; Mismatches=$capture.Mismatches; Unsupported=$capture.Unsupported;
            ProjectionInteractions=$capture.Projection.ExternalInteractions;
            Trace=$capturePath; Birth=$birthPath } | ConvertTo-Json
        return
    }
}
if ($OriginalLifemotherDebuffs -and -not $lifemotherBranchObservation) {
    $capturePath = Join-Path $profile 'lifemother-debuffs.mt2f'
    if ((-not $LifemotherDebuffsWholeBattle -and ($process.ExitCode -ne 0 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Lifemother Debuffs component' -Quiet))) -or
        -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $unrulyInputSignature) {
        throw "Original Lifemother Debuffs capture failed. Inspect $unityLog and $capturePath"
    }
    Add-Type -Path (Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $document = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $document.RootElement.ToObjectGraph()
        $kinds = @($capture.Applications | Where-Object PositiveMalaise | ForEach-Object Kind)
        if ($capture.Schema -ne 1 -or $capture.Boundary -cne 'OriginalLifemotherDebuffs' -or
            $capture.GameVersion -cne '2.3.1' -or $capture.GameModuleMvid -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
            $capture.ScenarioId -cne '9928005f-f7da-42c7-887a-b26b38ae8bcb' -or
            $capture.BossId -cne '9dc77d80-0ab2-471e-af73-135080c7d4a6' -or
            $capture.OwnerId -cne '93efdaa9-7496-46d3-ae86-7a08223b8f94' -or -not $capture.Complete -or
            'OnAttacking' -cnotin $kinds -or 'OnAnyMonsterDeathOnFloor' -cnotin $kinds) {
            throw "Expected both original Malaise application and positive death transfer. Inspect $capturePath"
        }
    } finally { $document.Dispose() }
    Write-Output "NATIVE-LIFEMOTHER-DEBUFFS PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    if (-not $LifemotherDebuffsWholeBattle) { return }
}
if ($OriginalUnrulyWitness) {
    $capturePath = Join-Path $profile 'unruly-post-combat.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Unruly PostCombat component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $unrulyInputSignature) {
        throw "Original Unruly PostCombat capture failed. Inspect $unityLog"
    }
    Write-Output "NATIVE-UNRULY-POSTCOMBAT PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalSpurned -and $OriginalSpurnedChallenge -eq 1) {
    $capturePath = Join-Path $profile 'spurned-health-threshold.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Spurned component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original Spurned threshold capture failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $document = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $document.RootElement.ToObjectGraph()
        if ($capture.Schema -ne 1 -or $capture.Boundary -cne 'NativeOriginalSpurnedHealthThreshold' -or
            $capture.GameVersion -cne '2.3.1' -or $capture.GameModuleMvid -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
            $capture.Scenario -cne 'SoulSavior_R4_BossBattle_EstrangedChild_1' -or $capture.BossKey -cne 'Boss_SoulSavior_R4_Spurned_DualismAt50' -or
            -not $capture.TestScenario -or ($capture.Samples.Health -join ',') -cne '601,600,599') {
            throw 'Expected three original Spurned threshold samples in its installed TestScenario.'
        }
        foreach ($sample in $capture.Samples) {
            $roomStatus = $sample.Applications[0]
            $threshold = $sample.Applications[1]
            $beforeMalaise = [int]($roomStatus.TargetsBefore[0].Statuses | Where-Object Id -CEQ 'malaise').Stacks
            $afterMalaise = [int]($roomStatus.TargetsAfter[0].Statuses | Where-Object Id -CEQ 'malaise').Stacks
            $bossMalaise = @($threshold.Actual.StatusRegistry | Where-Object Id -CEQ 'malaise')
            $duality = @($threshold.Actual.Statuses | Where-Object Id -CEQ 'duality')
            if (-not $sample.TestReturned -or $sample.Maximum -ne 1200 -or $sample.Before.Health -ne $sample.Health -or
                ($sample.Applications.Effect -join ',') -cne 'CardEffectAddStatusEffect,CardEffectAddStatusEffectDependingOnHealthPercent' -or
                @($roomStatus.TargetsBefore).Count -ne 1 -or $afterMalaise - $beforeMalaise -ne 2 -or
                $bossMalaise.Count -ne 1 -or $bossMalaise[0].Stacks -ne 0 -or
                ($sample.RngBefore.Battle -join ',') -cne ($sample.RngAfterTest.Battle -join ',') -or
                ($sample.RngBefore.BattleTest -join ',') -ceq ($sample.RngAfterTest.BattleTest -join ',') -or
                ($threshold.RngBefore.Battle -join ',') -cne ($threshold.RngAfter.Battle -join ',') -or
                ($threshold.RngBefore.BattleTest -join ',') -cne ($threshold.RngAfter.BattleTest -join ',') -or
                ($sample.Health -le 600 -and ($duality.Count -ne 1 -or $duality[0].Stacks -ne 1)) -or
                ($sample.Health -gt 600 -and $duality.Count -ne 0)) {
                throw "Unexpected native branch at $($sample.Health) HP. Inspect $capturePath"
            }
        }
    } finally { $document.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true; TestScenario=$true; Samples=3; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($OriginalSpurned) {
    $capturePath = Join-Path $profile 'spurned-attack.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Spurned component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original Spurned capture failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $document = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $document.RootElement.ToObjectGraph()
        $damage = @($capture.TickDamage)
        if ($capture.Schema -ne 1 -or $capture.Boundary -cne 'NativeOriginalSpurnedAttack' -or
            $capture.GameVersion -cne '2.3.1' -or $capture.GameModuleMvid -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
            $capture.Scenario -cne 'SoulSavior_R4_BossBattle_EstrangedChild_2' -or -not $capture.TestScenario -or
            $capture.Attacks -ne 1 -or -not $capture.TickFired -or $null -eq $capture.AfterAttack.Train.Context.SpawnPoints -or
            ($damage.Before.Id -join ',') -ne "$($capture.AfterAttack.Target.Id),$($capture.AfterAttack.Boss.Id)" -or
            @($damage | Where-Object { $_.Amount -ne 2 -or $null -eq $_.After }).Count -ne 0 -or
            $capture.AfterMalaise.Boss.MaxHealth - $capture.BeforeMalaise.Boss.MaxHealth -ne -2 -or
            $capture.AfterRemoval.Boss.MaxHealth -ne $capture.BeforeMalaise.Boss.MaxHealth -or
            ($capture.AfterAttack.Boss.Statuses | Where-Object Id -EQ 'armor').Stacks -ne 6 -or
            ($capture.AfterAttack.Target.Statuses | Where-Object Id -EQ 'witherbloom').Stacks -ne 2) {
            throw 'Original Spurned component did not observe Malaise, a native attack and ordered Witherbloom damage.'
        }
    } finally { $document.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true; TestScenario=$true; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($OriginalAffordableNonPlayable) {
    $capturePath = Join-Path $profile 'affordable-nonplayable.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original affordable nonplayable component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original affordable nonplayable capture failed; inspect $unityLog" }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($OriginalRoomStatusSpells -and -not $OriginalRoomStatusSpellsFullBattle) {
    $capturePath = Join-Path $profile 'room-status-spells.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original room status spells captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original room status spells capture failed; inspect $unityLog" }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Trace=$capturePath } | ConvertTo-Json
    return
}
if ($OriginalStatusMagnitudeWitness -or $OriginalStatusMagnitudeMoonWitness) {
    $filename = if ($OriginalStatusMagnitudeMoonWitness) { 'status-magnitude-moon.mt2f' } else { 'status-magnitude.mt2f' }
    $capturePath = Join-Path $profile $filename
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original status magnitude witness captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original status magnitude witness failed; inspect $unityLog" }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        MoonPhaseWitness=[bool]$OriginalStatusMagnitudeMoonWitness; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($OriginalFecundityOnCast) {
    $capturePath = Join-Path $profile 'fecundity-oncast.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Fecundity paid cast captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original Fecundity paid cast observation failed; inspect $unityLog" }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Cases=1; Trace=$capturePath; SHA256=(Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash } | ConvertTo-Json
    return
}
if ($OriginalDiscountedFlicker -or $OriginalDiscountedInferno) {
    $capturePath = Join-Path $profile "discounted-$($discountedSpell.ToLowerInvariant()).mt2f"
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern "DEPTH-PASS Original discounted $discountedSpell captured" -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original discounted $discountedSpell capture failed. Inspect $unityLog" }
    Write-Output "NATIVE-DISCOUNTED-$($discountedSpell.ToUpperInvariant()) PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalArmoredUnitRecall) {
    $capturePath = Join-Path $profile 'armored-unit-recall.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original armored unit recall captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original armored unit recall capture failed. Inspect $unityLog" }
    Write-Output "NATIVE-ARMORED-UNIT-RECALL PASS trace=$capturePath sha256=$((Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash)"
    return
}
if ($OriginalFullCostReduction) {
    $capturePath = Join-Path $profile 'full-cost-reduction.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original full-cost reduction captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original full-cost reduction observation failed; inspect $unityLog" }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Cases=3; Trace=$capturePath; SHA256=(Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash } | ConvertTo-Json
    return
}
if ($OriginalMollisShelterObservation) {
    $capturePath = Join-Path $profile 'mollis-shelter.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Mollis Shelter casts captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original Mollis Shelter observation failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $document = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $document.RootElement
        $cases = @($capture.GetProperty('Cases').EnumerateArray())
        if ($capture.GetProperty('Schema').GetInt32() -ne 1 -or
            $capture.GetProperty('Boundary').GetString() -cne 'OriginalMollisShelterCasts' -or
            $capture.GetProperty('GameVersion').GetString() -cne '2.3.1' -or
            $capture.GetProperty('GameModuleMvid').GetString() -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
            $capture.GetProperty('Corruption').GetInt32() -ne 3 -or $cases.Count -ne 2 -or
            $cases[0].GetProperty('WithMollis').GetBoolean() -or !$cases[1].GetProperty('WithMollis').GetBoolean() -or
            !$capture.GetProperty('Definition').ContentEquals($capture.GetProperty('DefinitionAfter'))) {
            throw 'Incomplete original Shelter control and Mollis T3 observations.'
        }
    } finally { $document.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Cases=2; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($OriginalGrowRoomSmeltObservation) {
    $capturePath = Join-Path $profile 'grow-room-smelt-costs.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath -PathType Leaf) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original GrowRoom smelt observation failed. Inspect $unityLog"
    }
    Add-Type -Path (Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $observation = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $root = $observation.RootElement
        if ($root.GetProperty('Boundary').GetString() -cne 'NativeOriginalGrowRoomSmeltCosts' -or
            $root.GetProperty('GameVersion').GetString() -cne '2.3.1' -or
            $root.GetProperty('GameModuleMvid').GetString() -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
            $root.GetProperty('Turn').GetInt32() -ne 1 -or
            -not $root.GetProperty('DecisionUnchanged').GetBoolean() -or
            $root.GetProperty('FrameBefore').GetInt32() -ne $root.GetProperty('FrameAfter').GetInt32() -or
            -not $root.GetProperty('RngBefore').ContentEquals($root.GetProperty('RngAfter'))) {
            throw 'GrowRoom smelt observation has the wrong original scope or changed live state.'
        }
        $rows = @($root.GetProperty('Rows').EnumerateArray() | ForEach-Object { $_.ToObjectGraph() })
        $domain = @($rows | ForEach-Object { "$($_.Room)/$($_.Input)" }) -join ','
        if ($domain -cne '0/0,0/1,0/2,1/0,1/1,1/2') { throw 'Incomplete native GrowRoom smelt queries.' }
        Write-Output "ORIGINAL-GROW-ROOM-SMELT PASS $(@($rows | ForEach-Object { "$($_.Room)/$($_.Input)=$($_.Forge)/$($_.Ember)" }) -join ',')"
    } finally { $observation.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Trace=$capturePath; SHA256=(Get-FileHash -LiteralPath $capturePath -Algorithm SHA256).Hash } | ConvertTo-Json
    return
}
if ($OriginalOpeningPassiveRelics -and !$OriginalOpeningPassiveRelicsFullBattle) {
    $capturePath = Join-Path $profile 'opening-passive-relics.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original opening passive relics component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original opening passive relics capture failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $document = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $document.RootElement
        if ($capture.GetProperty('Schema').GetInt32() -ne 1 -or
            $capture.GetProperty('Boundary').GetString() -cne 'DeploymentOriginalPassiveRelicComparison' -or
            $capture.GetProperty('GameVersion').GetString() -cne '2.3.1' -or
            $capture.GetProperty('GameModuleMvid').GetString() -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
            $capture.GetProperty('OwnerIds').GetArrayLength() -ne 6 -or
            $capture.GetProperty('Cases').GetArrayLength() -ne 8) { throw 'Incomplete original opening passive relics capture.' }
    } finally { $document.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Owners=6; Cases=8; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($OriginalChangedTempUpgradeRelics) {
    $capturePath = Join-Path $profile 'changed-temp-upgrade-relics.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original changed temporary-upgrade relics component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original changed temporary-upgrade relics capture failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $captureDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $captureDocument.RootElement
        if ($capture.GetProperty('Schema').GetInt32() -ne 1 -or
            $capture.GetProperty('Boundary').GetString() -cne 'DeploymentOriginalCardModifierComparison' -or
            $capture.GetProperty('GameVersion').GetString() -cne '2.3.1' -or
            $capture.GetProperty('GameModuleMvid').GetString() -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
            $capture.GetProperty('Cases').GetArrayLength() -ne 9) { throw 'Incomplete original changed temporary-upgrade relics capture.' }
    } finally { $captureDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Cases=9; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($OriginalHephsEquipmentPool) {
    $capturePath = Join-Path $profile 'hephs-blueprints-equipment-pool.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original HephsBlueprints equipment-pool component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original HephsBlueprints equipment-pool capture failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $captureDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $captureDocument.RootElement
        if ($capture.GetProperty('Boundary').GetString() -cne 'NativeOriginalHephsEquipmentPool' -or
            $capture.GetProperty('GameVersion').GetString() -cne '2.3.1' -or
            $capture.GetProperty('GameModuleMvid').GetString() -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
            $capture.GetProperty('Cases').GetArrayLength() -ne 6) { throw 'Incomplete original HephsBlueprints equipment-pool capture.' }
    } finally { $captureDocument.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Cases=6; Trace=$capturePath } | ConvertTo-Json
    return
}
if ($OriginalThikDeckChange) {
    $capturePath = Join-Path $profile 'original-thik-deck-change.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $capturePath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original Thik deck-change component captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Original Thik deck-change capture failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $captureDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($capturePath)
    try {
        $capture = $captureDocument.RootElement
        $definition = $capture.GetProperty('Definition')
        if ($capture.GetProperty('Boundary').GetString() -cne 'NativeOriginalThikDeckChange' -or
            $definition.GetProperty('Tier').GetInt32() -ne $OriginalThikTier -or
            $capture.GetProperty('SettledPlays').GetArrayLength() -ne 2) { throw 'Incomplete original Thik deck-change capture.' }
        $soulId = $definition.GetProperty('Id').GetString()
    } finally { $captureDocument.Dispose() }
    $summary = [ordered]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        ThikTier=$OriginalThikTier; ThikId=$soulId; Trace=$capturePath }
    if ($OriginalThikTier -eq 3) { $summary['ThikT3Id'] = $soulId }
    [pscustomobject]$summary | ConvertTo-Json
    return
}
if ($OriginalSourceBackedFeeding) {
    $feedingPath = Join-Path $profile $(if ($SourceBackedExtraFeedTrigger) { 'extra-feed-trigger-meal.mt2f' } else { 'source-backed-feeding.mt2f' })
    $feedingPass = if ($SourceBackedExtraFeedTrigger) { 'ORIGINAL-EXTRA-FEED-MEAL PASS' } else { 'ORIGINAL-SOURCE-BACKED-FEEDING PASS' }
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $feedingPath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern $feedingPass -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original source-backed feeding capture failed. Inspect $unityLog"
    }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true; Trace=$feedingPath } | ConvertTo-Json
    return
}
if ($OriginalFunguyDeckScalingDoubleUnits) {
    $componentPath = Join-Path $profile 'funguy-deck-scaling-double-units.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $componentPath -PathType Leaf) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Funguy deck scaling with DoubleUnits failed. Inspect $unityLog"
    }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Trace=$componentPath; SHA256=(Get-FileHash -LiteralPath $componentPath -Algorithm SHA256).Hash } | ConvertTo-Json
    return
}
if ($OriginalDoubleUnitsTriggeredSpawn) {
    $componentPath = Join-Path $profile 'double-units-triggered.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $componentPath -PathType Leaf) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original DoubleUnits triggered summon failed. Inspect $unityLog"
    }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Trace=$componentPath; SHA256=(Get-FileHash -LiteralPath $componentPath -Algorithm SHA256).Hash } | ConvertTo-Json
    return
}
if ($OriginalHallGraftedBirth) {
    $componentPath = Join-Path $profile 'hall-grafted-birth.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $componentPath -PathType Leaf) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-HALL-GRAFTED-BIRTH PASS' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) {
        throw "Original Hall grafted birth observation failed. Inspect $unityLog"
    }
    Add-Type -Path (Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $component = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($componentPath)
    try {
        $result = $component.RootElement
        $extraSpawnValue = $result
        $extraSpawn = $result.TryGetProperty('ExtraSpawn', [ref]$extraSpawnValue) -and $extraSpawnValue.GetBoolean()
        $scopeValue = $result
        $scope = if ($result.TryGetProperty('Scope', [ref]$scopeValue)) { $scopeValue.GetString() } else { '' }
        $expectedScope = if ($OriginalDoubleUnitsSpawnArmor) { 'NativeOriginalDoubleUnitsSpawnArmor' }
            elseif ($OriginalDoubleUnitsFirstShield) { 'NativeOriginalDoubleUnitsFirstShield' }
            elseif ($OriginalDoubleUnitsOrdinary) { 'NativeOriginalDoubleUnitsOrdinary' }
            elseif ($OriginalDoubleUnitsSpawnOrStatus) { 'NativeOriginalDoubleUnitsSpawnOrStatus' } else { '' }
        if ($result.GetProperty('Boundary').GetString() -cne 'NativeOriginalHallGraftedBirth' -or
            [Guid]$result.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
            $result.GetProperty('GameVersion').GetString() -cne '2.3.1' -or
            $extraSpawn -ne [bool]$OriginalHallExtraSpawn -or
            $scope -cne $expectedScope -or
            $result.GetProperty('CaptureFailures').GetInt32() -ne 0 -or $result.GetProperty('Pending').GetInt32() -ne 0) {
            throw 'Original Hall grafted birth observation identity or native capture is incomplete.'
        }
    } finally { $component.Dispose() }
    [pscustomobject]@{ Profile=$profile; NativeComponentCaptured=$true; OriginalFilesUnchanged=$true;
        Trace=$componentPath; SHA256=(Get-FileHash -LiteralPath $componentPath -Algorithm SHA256).Hash } | ConvertTo-Json
    return
}
if ($TrueFinalBossBirth) {
    $componentNames = @('true-final-boss-birth-calibration.mt2f')
    if ($TrueFinalBossSpawn) { $componentNames += 'true-final-boss-spawn-calibration.mt2f' }
    if ($TrueFinalBossScheduledSpawn) { $componentNames += @('true-final-boss-scheduled-spawn-calibration.mt2f', 'true-final-boss-continuation-calibration.mt2f') }
    if ($TrueFinalBossPyreBaneTargets) { $componentNames += 'true-final-boss-pyrebane-targets-calibration.mt2f' }
    if ($TrueFinalBossHealth) { $componentNames += 'true-final-boss-linked-health-calibration.mt2f' }
    if ($TrueFinalBossLifeLink) { $componentNames += 'true-final-boss-life-link-calibration.mt2f' }
    if ($TrueFinalBossHealthUpdates) { $componentNames += 'true-final-boss-health-updates-calibration.mt2f' }
    if ($TrueFinalBossMaximumHealth) { $componentNames += 'true-final-boss-maximum-health.mt2f' }
    if ($TrueFinalBossMaximumPreview) { $componentNames += 'true-final-boss-maximum-preview.mt2f' }
    if ($TrueFinalBossMaximumCardPreview) { $componentNames += 'true-final-boss-maximum-card-preview.mt2f' }
    if ($TrueFinalBossDamage) { $componentNames += $(if ($TrueFinalBossSpellDamage) { 'true-final-boss-spell-damage-calibration.mt2f' } elseif ($TrueFinalBossDamageAllTargets) { 'true-final-boss-all-target-damage-calibration.mt2f' } else { 'true-final-boss-damage-calibration.mt2f' }) }
    if ($TrueFinalBossDeath) { $componentNames += "true-final-boss-$(if ($TrueFinalBossDeathSpellSource) { 'spell-death' } else { 'death' })-$($TrueFinalBossDeath.ToLowerInvariant()).mt2f" }
    $componentPaths = @($componentNames | ForEach-Object { Join-Path $profile $_ })
    $componentPath = $componentPaths[-1]
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $componentPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'TRUE-FINAL-BOSS-BIRTH-NATIVE PASS' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "True-final-boss birth observation failed; inspect $unityLog" }
    if (@($componentPaths | Where-Object { -not (Test-Path -LiteralPath $_) }).Count) { throw 'An explicitly requested true-final-boss component archive is missing.' }
    [pscustomobject]@{ Profile = $profile; NativeComponentCaptured = $true; OriginalFilesUnchanged = $true;
        ModelAcceptance = 'Pending independent focused checker; full battle remains guarded'; Trace = $componentPath } | ConvertTo-Json
    return
}
if ($RoomMoonCallbacks) {
    $componentPath = Join-Path $profile $(if ($RoomMoonInactiveTriggerRooms) { 'room-moon-inactive-trigger-rooms-calibration.mt2f' } elseif ($RoomMoonInactiveRoomBatch) { 'room-moon-inactive-room-batch-calibration.mt2f' } elseif ($RoomMoonInactiveHellfurnaceMovement) { 'room-moon-inactive-hellfurnace-movement-calibration.mt2f' } elseif ($RoomMoonInactiveMushyTwoTurns) { 'room-moon-inactive-mushy-two-turns-calibration.mt2f' } elseif ($RoomMoonInactiveInfernoTurn) { 'room-moon-inactive-inferno-turn-calibration.mt2f' } elseif ($RoomMoonInactiveMushyTurn) { 'room-moon-inactive-mushy-turn-calibration.mt2f' } elseif ($RoomMoonInactiveMushyMovement) { 'room-moon-inactive-mushy-movement-calibration.mt2f' } elseif ($RoomMoonInactiveInfernoExit) { 'room-moon-inactive-inferno-exit-calibration.mt2f' } elseif ($RoomMoonInactiveInfernoMovement) { 'room-moon-inactive-inferno-movement-calibration.mt2f' } elseif ($RoomMoonInactiveMovement) { 'room-moon-inactive-movement-calibration.mt2f' } elseif ($RoomMoonInactiveRefresh) { 'room-moon-inactive-refresh-calibration.mt2f' } elseif ($RoomMoonSpellPhaseHealRelic) { 'room-moon-spell-phase-heal-relic-calibration.mt2f' } elseif ($RoomMoonSpellHealingRelic) { 'room-moon-spell-healing-relic-calibration.mt2f' } elseif ($RoomMoonSpellAttackRelic) { 'room-moon-spell-attack-relic-calibration.mt2f' } elseif ($RoomMoonSpellCostRelic) { 'room-moon-spell-cost-relic-calibration.mt2f' } elseif ($RoomMoonSpellAdvance) { 'room-moon-spell-advance-calibration.mt2f' } elseif ($RoomMoonSpellUpgrades) { 'room-moon-spell-upgrade-calibration.mt2f' } elseif ($RoomMoonEnemyMovement) { 'room-moon-enemy-movement-calibration.mt2f' } elseif ($RoomMoonMovement) { 'room-moon-movement-calibration.mt2f' } else { 'room-moon-callback-calibration.mt2f' })
    if ($RoomMoonInactiveOriginalTurnRoom) { $componentPath = Join-Path $profile ("room-moon-inactive-original-{0}-turn-calibration.mt2f" -f $RoomMoonInactiveOriginalTurnRoom.ToLowerInvariant()) }
    if ($RoomMoonInactiveOriginalDeathRoom) { $componentPath = Join-Path $profile ("room-moon-inactive-original-{0}-death-calibration.mt2f" -f $RoomMoonInactiveOriginalDeathRoom.ToLowerInvariant()) }
    if ($RoomMoonSpellPhaseEnergyRelic) { $componentPath = Join-Path $profile 'room-moon-spell-phase-energy-relic-calibration.mt2f' }
    if ($RoomMoonSpellHandPowerRelic) { $componentPath = Join-Path $profile 'room-moon-spell-hand-power-relic-calibration.mt2f' }
    if ($RoomMoonSpellStatusRelic) { $componentPath = Join-Path $profile 'room-moon-spell-status-relic-calibration.mt2f' }
    if ($RoomMoonSpellThresholdRelic) { $componentPath = Join-Path $profile 'room-moon-spell-threshold-relic-calibration.mt2f' }
    if ($StartingCovenantLevel -gt 0) { $componentPath = Join-Path $profile ('room-moon-spell-covenant-{0:00}-calibration.mt2f' -f $StartingCovenantLevel) }
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $componentPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ROOM-MOON-CALLBACK-NATIVE PASS' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Room moon native calibration failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $component = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($componentPath)
    try {
        $captured = $component.RootElement.ToObjectGraph()
        $isTurnComponent = $RoomMoonInactiveMushyTurn -or $RoomMoonInactiveOriginalTurnRoom -or $RoomMoonInactiveOriginalDeathRoom -or $RoomMoonInactiveInfernoTurn -or $RoomMoonInactiveMushyTwoTurns
        if (-not $captured.NativeCompleted -or (-not $isTurnComponent -and -not $captured.RngUnchanged) -or
            (-not $isTurnComponent -and -not $captured.PreviewUpdatesSuppressed) -or (-not $isTurnComponent -and $(if ($RoomMoonInactiveTriggerRooms -or $RoomMoonInactiveRoomBatch) { @($captured.Groups).Count -ne $(if ($RoomMoonInactiveTriggerRooms) { 2 } else { 5 }) -or @($captured.Groups | Where-Object { @($_.Rows).Count -ne 6 }).Count -ne 0 } else { @($captured.Rows).Count -ne $(if ($RoomMoonInactiveMushyMovement -or $RoomMoonInactiveHellfurnaceMovement) { 6 } elseif ($RoomMoonInactiveInfernoExit) { 2 } elseif ($RoomMoonInactiveInfernoMovement) { 4 } elseif ($RoomMoonInactiveMovement) { 8 } elseif ($RoomMoonInactiveRefresh) { 4 } elseif ($RoomMoonSpellHandPowerRelic) { 19 } elseif ($RoomMoonSpellUpgrades) { 15 } elseif ($RoomMoonEnemyMovement) { 39 } elseif ($RoomMoonMovement) { 37 } elseif ($RoomMoonCallbacksShade) { 15 } else { 13 }) })) -or
            $(if ($RoomMoonInactiveTriggerRooms -or $RoomMoonInactiveRoomBatch) { $captured.EnemyId -le 0 } elseif ($RoomMoonInactiveMushyTwoTurns) { $captured.EnemyId -le 0 -or $captured.Before.Spawn.Turn -ge $captured.AfterFirst.Spawn.Turn -or $captured.AfterFirst.Spawn.Turn -ge $captured.AfterSecond.Spawn.Turn } elseif ($RoomMoonInactiveOriginalDeathRoom) { $captured.EnemyId -le 0 -or $captured.DefenderId -le 0 -or @($captured.Rows).Count -ne 2 -or $captured.Before.Spawn.Turn -ge $captured.Actual.Spawn.Turn } elseif ($RoomMoonInactiveMushyTurn -or $RoomMoonInactiveOriginalTurnRoom -or $RoomMoonInactiveInfernoTurn) { $captured.EnemyId -le 0 -or $captured.Before.Spawn.Turn -ge $captured.Actual.Spawn.Turn } elseif ($RoomMoonInactiveMovement -or $RoomMoonInactiveInfernoMovement -or $RoomMoonInactiveInfernoExit -or $RoomMoonInactiveMushyMovement -or $RoomMoonInactiveHellfurnaceMovement) { $captured.OrdinaryEnemyId -le 0 -or $captured.CallbackEnemyId -le 0 -or $captured.OrdinaryEnemyId -eq $captured.CallbackEnemyId } else { @($captured.ActorIds).Count -ne $(if ($RoomMoonInactiveRefresh) { 2 } elseif ($RoomMoonSpellStatusRelic) { 2 } elseif ($RoomMoonSpellPhaseHealRelic) { 1 } elseif ($RoomMoonSpellUpgrades) { 0 } elseif ($RoomMoonEnemyMovement) { 12 } elseif ($RoomMoonCallbacksShade) { 6 } else { 3 }) }) -or
            [string]$captured.OriginalTurnRoom -ne [string]$RoomMoonInactiveOriginalTurnRoom -or
            [string]$captured.OriginalDeathRoom -ne [string]$RoomMoonInactiveOriginalDeathRoom -or
            [bool]$captured.InactiveMovement -ne [bool]$RoomMoonInactiveMovement -or
            [bool]$captured.InactiveInfernoMovement -ne [bool]$RoomMoonInactiveInfernoMovement -or
            [bool]$captured.InactiveInfernoExit -ne [bool]$RoomMoonInactiveInfernoExit -or
            [bool]$captured.InactiveMushyMovement -ne [bool]$RoomMoonInactiveMushyMovement -or
            [bool]$captured.InactiveHellfurnaceMovement -ne [bool]$RoomMoonInactiveHellfurnaceMovement -or
            [bool]$captured.InactiveRoomBatch -ne [bool]$RoomMoonInactiveRoomBatch -or
            [bool]$captured.InactiveTriggerRooms -ne [bool]$RoomMoonInactiveTriggerRooms -or
            [bool]$captured.InactiveMushyTurn -ne [bool]$RoomMoonInactiveMushyTurn -or
            [bool]$captured.InactiveMushyTwoTurns -ne [bool]$RoomMoonInactiveMushyTwoTurns -or
            [bool]$captured.InactiveRefresh -ne [bool]$RoomMoonInactiveRefresh -or
            [bool]$captured.SpellUpgradeControls -ne [bool]$RoomMoonSpellUpgrades -or
            [bool]$captured.SpellAdvanceControls -ne [bool]$RoomMoonSpellAdvance -or
            [bool]$captured.CostRelicControls -ne [bool]$RoomMoonSpellCostRelic -or
            [bool]$captured.AttackRelicControls -ne [bool]$RoomMoonSpellAttackRelic -or
            [bool]$captured.HealingRelicControls -ne [bool]$RoomMoonSpellHealingRelic -or
            [bool]$captured.ThresholdRelicControls -ne [bool]$RoomMoonSpellThresholdRelic -or
            [bool]$captured.PhaseHealRelicControls -ne [bool]$RoomMoonSpellPhaseHealRelic -or
            [bool]$captured.PhaseEnergyRelicControls -ne [bool]$RoomMoonSpellPhaseEnergyRelic -or
            [bool]$captured.HandPowerRelicControls -ne [bool]$RoomMoonSpellHandPowerRelic -or
            [bool]$captured.StatusRelicControls -ne [bool]$RoomMoonSpellStatusRelic -or
            [int]$captured.StartingCovenantLevel -ne $StartingCovenantLevel -or
            [bool]$captured.ShadeCallbacks -ne [bool]$RoomMoonCallbacksShade -or
            [bool]$captured.EnemyControls -ne [bool]$RoomMoonEnemyMovement) {
            throw 'Incomplete room moon callback calibration.'
        }
    } finally { $component.Dispose() }
    [pscustomobject]@{ Profile = $profile; NativeComponentCaptured = $true; OriginalFilesUnchanged = $true; ModelAcceptance = 'Pending independent focused checker'; Trace = $componentPath } | ConvertTo-Json
    return
}
if ($ConduitMovement) {
    $componentPath = Join-Path $profile $(if ($ConduitEnemyMovement) { 'conduit-enemy-movement-calibration.mt2f' } else { 'conduit-movement-calibration.mt2f' })
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $componentPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'CONDUIT-MOVEMENT-NATIVE PASS' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore) { throw "Conduit native calibration failed; inspect $unityLog" }
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $component = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($componentPath)
    try {
        $captured = $component.RootElement.ToObjectGraph()
        if (-not $captured.NativeCompleted -or -not $captured.RngUnchanged -or @($captured.Rows).Count -ne 38 -or
            @($captured.Previews).Count -ne 3 -or [bool]$captured.EnemyCarrier -ne [bool]$ConduitEnemyMovement) { throw 'Incomplete Conduit movement calibration.' }
    } finally { $component.Dispose() }
    [pscustomobject]@{ Profile = $profile; NativeComponentCaptured = $true; Rows = 38; Previews = 3; OriginalFilesUnchanged = $true; ModelAcceptance = 'Pending independent focused checker'; Trace = $componentPath } | ConvertTo-Json
    return
}
if ($RegionAlternateSource) {
    $componentPath = Join-Path $profile 'region-run-alternate.mt2f'
    if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $componentPath -PathType Leaf) -or
        !(Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS Original RegionRun alternate captured' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or (Get-OriginalSignature $checkpoint) -cne $regionInputSignature -or
        (Get-FileHash -LiteralPath $RegionAlternateSource -Algorithm SHA256).Hash -cne $regionAlternateSourceHash) {
        throw "Native RegionRun alternate capture failed; inspect $unityLog"
    }
    $catalogAssembly = Join-Path $nativeBuildWorkspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll'
    Add-Type -Path $catalogAssembly
    $alternateDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($componentPath)
    try {
        $alternate = $alternateDocument.RootElement
        $action = $alternate.GetProperty('Action')
        if ($alternate.GetProperty('Boundary').GetString() -cne 'NativeRegionRunAlternate' -or
            !$alternate.GetProperty('NativeCompleted').GetBoolean() -or
            [Guid]$alternate.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
            $alternate.GetProperty('SourceSHA256').GetString() -ine $regionAlternateSourceHash -or
            $alternate.GetProperty('DecisionIndex').GetInt32() -ne $regionAlternateIds[0] -or
            $action.GetProperty('CardInstanceId').GetInt32() -ne $regionAlternateIds[1] -or
            $action.GetProperty('RoomIndex').GetInt32() -ne $regionAlternateIds[2] -or
            $action.GetProperty('TargetUnitId').GetInt32() -ne $regionAlternateIds[3] -or
            $alternate.GetProperty('Before').ValueKind -ne 'Object' -or $alternate.GetProperty('Actual').ValueKind -ne 'Object') {
            throw "Native RegionRun alternate receipt differs from the requested observation; inspect $unityLog"
        }
        foreach ($field in @('EndTurn', 'SecondEndTurn', 'ThirdEndTurn') | Select-Object -First $regionAlternateTurns) {
            $endTurn = $alternate.GetProperty($field)
            if ($endTurn.ValueKind -ne 'Object' -or $endTurn.GetProperty('Before').ValueKind -ne 'Object' -or
                $endTurn.GetProperty('Actual').ValueKind -ne 'Object' -or
                $endTurn.GetProperty('ActualOutcome').ValueKind -ne 'Number' -or
                $alternate.GetProperty("${field}Phases").ValueKind -ne 'Object') {
                throw "Native RegionRun alternate did not record the requested EndTurn; inspect $unityLog"
            }
        }
    } finally { $alternateDocument.Dispose() }
    [pscustomobject]@{ Profile = $profile; NativeComponentCaptured = $true; OriginalFilesUnchanged = $true;
        GameModuleMvid = $nativeModule; SourceSHA256 = $regionAlternateSourceHash; Trace = $componentPath } | ConvertTo-Json
    return
}
if ($UnsupportedBranchInput) {
    $componentPath = Join-Path $profile 'unsupported-branch-native.mt2f'
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $componentPath) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'UNSUPPORTED-BRANCH-NATIVE PASS' -Quiet) -or
        (Get-OriginalSignature) -cne $originalBefore -or
        ($controlledLifemotherBranch -and (Get-OriginalSignature $checkpoint) -cne $unrulyInputSignature)) {
        throw "Native candidate observation failed; inspect $unityLog"
    }
    $branchDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($componentPath)
    try {
        $branchResult = $branchDocument.RootElement
        if ([MonsterTrain2Poju.Fixtures.NativeBranchIdentity]::ObservationModule($branchResult) -ne $nativeModule -or
            -not $branchResult.GetProperty('Request').ContentEquals($branchRequest)) {
            throw "Native candidate observation changed its input request or module; inspect $unityLog"
        }
        if ($lifemotherBranchObservation -and $branchResult.GetProperty('LifemotherMixedTransfers').GetArrayLength() -ne 2) {
            throw "Native Lifemother candidate omitted the two original preview transfers; inspect $unityLog"
        }
        if ($ObserveRedCrownEquipment) {
            $redCrown = $branchResult.GetProperty('RedCrownEquipment')
            if ($redCrown.GetProperty('Pool').GetString() -cne 'RedCrownEquipmentPool' -or
                $redCrown.GetProperty('OrderedCardDataIds').GetArrayLength() -lt 1 -or
                $redCrown.GetProperty('CardId').GetInt32() -lt 1 -or $redCrown.GetProperty('HostUnitId').GetInt32() -lt 1 -or
                $redCrown.GetProperty('RngBefore').ContentEquals($redCrown.GetProperty('RngAfter'))) {
                throw "Native red crown equipment pool or attachment observation is incomplete; inspect $unityLog"
            }
        }
    } finally { $branchDocument.Dispose() }
    [pscustomobject]@{ Profile = $profile; NativeComponentCaptured = $true; OriginalFilesUnchanged = $true;
        GameModuleMvid = $nativeModule; ModelAcceptance = 'Pending independent focused checker'; Trace = $componentPath } | ConvertTo-Json
    return
}
$tracePath = Join-Path $profile $(if ($BinaryCapture) { 'full-battle.mt2f' } else { 'full-battle.json' })
if (-not (Test-Path -LiteralPath $tracePath)) {
    $nativeFailure = Select-String -LiteralPath $unityLog -Pattern 'DEPTH-FAIL' | Select-Object -First 1
    $reason = if ($nativeFailure) { ' ' + $nativeFailure.Line.Trim() } else { '' }
    throw "Missing battle trace (native exit code $($process.ExitCode));$reason Inspect $unityLog"
}
$inspectionTimer = [System.Diagnostics.Stopwatch]::StartNew()
if ($BinaryCapture) {
    if (-not $LifemotherDebuffsWholeBattle) {
        Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    }
    $archive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($tracePath)
    try {
        $prefix = [MonsterTrain2Poju.Fixtures.FixtureValue]::new()
        if ($archive.RootElement.TryGetProperty('RollingTimeoutPrefix', [ref]$prefix) -and $prefix.ValueKind -eq 'Number') {
            $count = $prefix.GetInt32()
            if (-not $PreserveRollingPrefixOnTimeout -or $count -lt 1 -or
                $archive.RootElement.GetProperty('NativeWon').ValueKind -ne 'Null' -or
                $archive.RootElement.GetProperty('RollingDecisions').GetArrayLength() -ne $count -or
                (Get-OriginalSignature) -cne $originalBefore) {
                throw "Invalid incomplete rolling capture. Inspect $tracePath and $unityLog"
            }
            throw "Rolling battle timed out with $count settled inputs preserved for -ResumeRollingAdvice. Trace: $tracePath"
        }
        $trace = $archive.RootElement.ToObjectGraph()
        if ($OriginalSpurnedRetainPiles) {
            $referencePath = Join-Path $workspace 'tests/compatibility/game-2.3.1/mechanics/spurned/witherbloom-battle.mt2f'
            $reference = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($referencePath)
            try {
                $plays = @($archive.RootElement.GetProperty('Actions').EnumerateArray())
                $referencePlays = @($reference.RootElement.GetProperty('Actions').EnumerateArray())
                if ($plays.Count -ne 20 -or $referencePlays.Count -lt $plays.Count) {
                    throw "Original Spurned retained-pile route must capture 20 plays. Inspect $tracePath and $unityLog"
                }
                for ($i = 0; $i -lt $plays.Count; $i++) {
                    $turn = $plays[$i].GetProperty('Before').GetProperty('Spawn').GetProperty('Turn').GetInt32()
                    $referenceTurn = $referencePlays[$i].GetProperty('Before').GetProperty('Spawn').GetProperty('Turn').GetInt32()
                    if ($turn -ne $referenceTurn -or $turn -ge 4 -or
                        -not $plays[$i].GetProperty('Action').ContentEquals($referencePlays[$i].GetProperty('Action'))) {
                        throw "Original Spurned retained-pile route changed opening play $i. Inspect $tracePath and $unityLog"
                    }
                }
            } finally { $reference.Dispose() }
        }
    } finally { $archive.Dispose() }
} else {
    $trace = Get-Content -LiteralPath $tracePath -Raw | ConvertFrom-Json
}
$inspectionTimer.Stop()
Write-Output "FULL-BATTLE-INSPECTION elapsedSeconds=$($inspectionTimer.Elapsed.TotalSeconds.ToString('F3', [Globalization.CultureInfo]::InvariantCulture))"
if ($OriginalTriggerRelicBatchStationaryReserve) {
    $stationaryReserveWitnesses = @(foreach ($row in $trace.Actions) {
        if ($row.Before.Spawn.Turn -eq 0 -or $row.Action.CardInstanceId -le 0 -or $row.Action.TargetUnitId -le 0) { continue }
        $card = $row.Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -eq $row.Action.CardInstanceId
        $rule = $row.Before.PlayRules.Cards | Where-Object DataId -eq $card.DataId
        if ($null -eq $rule.Equipment -or 'CardTraitFreeze' -cnotin $card.MaskDescriptor.TemporaryTraits.RuntimeType) { continue }
        $room = $row.Before.Spawn.Train.Rooms | Where-Object RoomIndex -eq $row.Action.RoomIndex
        $actor = $room.Units | Where-Object Id -eq $row.Action.TargetUnitId
        $afterRoom = $row.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -eq $row.Action.RoomIndex
        $after = $afterRoom.Units | Where-Object Id -eq $row.Action.TargetUnitId
        if ($actor.Team -eq 0 -and -not $actor.IsBoss -and $null -ne $actor.MoonPhaseMask -and
            'SubtypesData_Angel' -cin $actor.Subtypes -and $row.Action.CardInstanceId -in $after.EquipmentCards) { $row }
    })
    if ($trace.ModifierScenario -cne 'original-trigger-relic-batch' -or $trace.Schema -ne 106 -or $stationaryReserveWitnesses.Count -ne 1) {
        throw "Expected one native stationary enemy Angel equipment witness with a captured Moon mask. Inspect $tracePath"
    }
    $witnessAction = $stationaryReserveWitnesses[0].Action
    Write-Output "ORIGINAL-TRIGGER-RELIC-STATIONARY-ENEMY-EQUIP PASS card=$($witnessAction.CardInstanceId) target=$($witnessAction.TargetUnitId)"
}
if ($OriginalUnrulyBattle) {
    $unruly = $trace.OriginalUnrulyBattle
    $unrulyScenario = if ($OriginalUnrulyVariant -eq 'SniperAdvance') { 'SoulSavior_R3_BossBattle_StealBuffs1' }
        elseif ($OriginalDutifulBurstBattle) { 'SoulSavior_R1_BossBattle_DutifulChild_Burst' }
        elseif ($OriginalDutifulVariant -eq 'Armor') { 'SoulSavior_R1_BossBattle_DutifulChild_Heal' }
        elseif ($OriginalDutifulVariant -eq 'AscendDescend') { 'SoulSavior_R1_BossBattle_DutifulChild_AscendDescend' }
        elseif ($OriginalIndulgentTitanskinBattle) { 'SoulSavior_R2_BossBattle_FavoredChild_3' }
        elseif ($OriginalIndulgentCapacityBattle) { 'SoulSavior_R2_BossBattle_FavoredChild_2' }
        elseif ($OriginalIndulgentGorgeOnSlay) { 'SoulSavior_R2_BossBattle_FavoredChild_1' }
        elseif ($OriginalLifemotherReanimateBattle) { 'SoulSavior_R5_BossBattle_Lifemother_Reanimate' }
        elseif ($OriginalLifemotherInfestedObservation) { 'SoulSavior_R5_BossBattle_Lifemother_Infested' }
        elseif ($LifemotherDebuffsWholeBattle) { 'SoulSavior_R5_BossBattle_Lifemother_Debuffs' }
        else { "SoulSavior_R3_BossBattle_$OriginalUnrulyVariant" }
    $unrulyBoss = if ($originalDutifulBattle) { 'Boss_SoulSavior_R1_Dutiful_' + $originalSoulSaviorVariant.Substring('Dutiful'.Length) }
        elseif ($OriginalIndulgentTitanskinBattle) { 'Boss_SoulSavior_R2_Indulgent_Titanskin' }
        elseif ($OriginalIndulgentCapacityBattle) { 'Boss_SoulSavior_R2_Indulgent_ReduceCapacityResolve' }
        elseif ($OriginalIndulgentGorgeOnSlay) { 'Boss_SoulSavior_R2_Indulgent_GorgeOnSlay' }
        elseif ($OriginalLifemotherReanimateBattle) { 'Boss_SoulSavior_Final_Lifemother_HealReanimate' }
        elseif ($OriginalLifemotherInfestedObservation) { 'Boss_SoulSavior_Final_Lifemother_Infested' }
        elseif ($LifemotherDebuffsWholeBattle) { 'Boss_SoulSavior_Final_Lifemother_Debuffer' }
        else { "Boss_SoulSavior_R3_Unruly_$OriginalUnrulyVariant" }
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $unruly.Scenario -cne $unrulyScenario -or $unruly.BossKey -cne $unrulyBoss -or
        -not $unruly.ControlledTestScenario -or -not $unruly.RailforgedInstalled -or
        @($trace.Actions).Count -eq 0 -or @($trace.Turns).Count -eq 0 -or -not $trace.TerminalEffectsSettled -or
        (Get-OriginalSignature $checkpoint) -cne $unrulyInputSignature) {
        throw "Original Soul Savior battle did not settle ordinary play in the unchanged test scenario. Inspect $tracePath and $unityLog"
    }
    if ($OriginalLifemotherInfestedObservation) {
        $firstDraw = @($trace.Turns | Where-Object { $_.Before.Spawn.Turn -eq 0 -and $_.Actual.Spawn.Turn -eq 1 })
        $boss = if ($firstDraw.Count -eq 1) { $firstDraw[0].Actual.Spawn.OuterBoss }
        $nativeActor = @($firstDraw.Actual.Spawn.Train.Rooms | ForEach-Object { $_.Units } |
            Where-Object { $_.Id -eq $boss.UnitId -and $_.AssetKey -ceq $unrulyBoss })
        $committedGrants = @($unruly.InfestedDeathGrants | Where-Object {
            -not $_.Preview -and $_.ActorId -eq $boss.UnitId -and $_.TargetId -eq $_.ActorId -and
            $null -ne $_.AfterStacks -and $_.AfterStacks -eq ($_.BeforeStacks + 2)
        })
        if ($process.ExitCode -ne 0 -or (Get-OriginalSignature) -cne $originalBefore -or
            $trace.CaptureFailures -ne 0 -or $trace.Pending -ne 0 -or
            $trace.TerminalCaptureBoundary -cne 'AfterStopCombatLoop' -or
            $unruly.Owner -cne 'Boss_Railforged_Lifemother_Infested' -or
            $unruly.OwnerId -cne '72f9f4e3-df23-4954-99e6-9040ab573590' -or
            $null -eq $boss -or $boss.AssetKey -cne $unrulyBoss -or $boss.Phase -cne 'Casting' -or
            $null -eq $boss.Controller -or @($boss.Actions).Count -ne 1 -or
            $nativeActor.Count -ne 1 -or $committedGrants.Count -eq 0) {
            throw "Original Lifemother Infested has incomplete controller or status-grant observations. Inspect $tracePath and $unityLog"
        }
        if (-not $LifemotherInfestedWholeBattle) {
            [pscustomobject]@{ Profile = $profile; NativeComponentCaptured = $true; OriginalFilesUnchanged = $true;
                FirstDrawBossRoom = $boss.Room; DeathGrants = $committedGrants.Count; SourceUnsupported = $trace.Unsupported;
                SourceMismatches = $trace.Mismatches; Trace = $tracePath;
                SHA256 = (Get-FileHash -LiteralPath $tracePath -Algorithm SHA256).Hash } | ConvertTo-Json
            return
        }
        $route = @('0:7:0:0:0', '0:6:0:0:0', '0:5:1:0:0', '0:4:1:0:0', '0:1:2:0:0')
        if ($LifemotherInfestedChamberBattle) { $route += @('1:2:2:1:0', '1:17:1:-1:4', '1:29:1:-1:0') }
        $played = @($trace.Actions | ForEach-Object {
            '{0}:{1}:{2}:{3}:{4}' -f $_.Before.Spawn.Turn, $_.Action.CardInstanceId, $_.Action.RoomIndex,
                $_.Action.PlayerPosition, $_.Action.TargetUnitId
        })
        if (($played -join ',') -cne ($route -join ',')) {
            throw "Original Lifemother Infested did not replay the recorded deployment prefix. Inspect $tracePath and $unityLog"
        }
    }
    if ($OriginalLifemotherReanimateBattle) {
        $postCombat = @($trace.TriggeredStatuses | Where-Object { $_.Completed -and $_.Kind -ceq 'PostCombat' })
        $grantedStatuses = @($postCombat | Where-Object { @($_.Targets).Count -gt 0 } |
            ForEach-Object { $_.Effect.Action.Statuses.Id })
        if ('witherbloom' -cnotin $grantedStatuses -or 'undying' -cnotin $grantedStatuses -or
            @($trace.UiRngIsolation).Count -eq 0) {
            throw "Original Lifemother did not record both native PostCombat grants and UI query RNG isolation. Inspect $tracePath and $unityLog"
        }
    }
    if ($originalDutifulBattle) {
        $status, $kind, $stacks = switch ($originalSoulSaviorVariant) {
            'DutifulBurst' { 'burst', 'PostCombat', 1 }
            'DutifulArmor' { 'armor', 'PostCombat', 12 }
            'DutifulAscendDescend' { 'buff', 'OnShift', 3 }
        }
        $gains = @($trace.TriggeredStatuses | ForEach-Object {
            $grant = $_
            if ($grant.Completed -and $grant.Kind -ceq $kind -and $grant.Effect.Action.Statuses.Id -ceq $status -and
                @($grant.BeforeUnits | Where-Object { $_.Id -eq $grant.ActorId -and $_.AssetKey -ceq $unrulyBoss }).Count -eq 1) {
                foreach ($prior in $grant.BeforeUnits | Where-Object { $_.Id -in $grant.Targets }) {
                    $after = $grant.ActualUnits | Where-Object { $_.Id -eq $prior.Id }
                    $beforeStacks = ($prior.Statuses | Where-Object { $_.Id -ceq $status } | ForEach-Object { [int]$_.Stacks } | Measure-Object -Sum).Sum
                    $afterStacks = ($after.Statuses | Where-Object { $_.Id -ceq $status } | ForEach-Object { [int]$_.Stacks } | Measure-Object -Sum).Sum
                    $gain = [int]$afterStacks - [int]$beforeStacks
                    if ($gain -eq $stacks) { $prior.Id }
                }
            }
        })
        if ($gains.Count -eq 0) {
            throw "Original Dutiful did not grant native $status. Inspect $tracePath and $unityLog"
        }
    }
    if ($OriginalUnrulyVariant -eq 'Scourge') {
        $scourge = '4d1f27af-3122-4a08-87e3-5ef5a14ced94'
        $awards = @($trace.CardGenerations | Where-Object {
            $beforeIds = @($_.Before.Cards.Hand.InstanceId)
            $_.Origin -ceq 'Unit' -and $_.SourceCardId -eq 0 -and $_.Rule.Destination -ceq 'HandPile' -and
            $_.Rule.Count -eq 1 -and $_.Rule.Pool.DataId -ceq $scourge -and
            @($_.Actual.Cards.Hand | Where-Object { $_.DataId -ceq $scourge -and $_.InstanceId -notin $beforeIds }).Count -eq 1
        })
        if ($awards.Count -eq 0) {
            throw "Original Unruly Scourge did not award a new native card to hand. Inspect $tracePath and $unityLog"
        }
    }
    if ($OriginalIndulgentTitanskinBattle) {
        $absorptions = @($unruly.TitanSkinAbsorptions | Where-Object {
            $_.UnitId -gt 0 -and $_.Absorbed -gt 0 -and $_.HealthDamage -ge 0 -and $_.BlockedDamage -ge 0
        })
        if ($absorptions.Count -eq 0) {
            throw "Original Indulgent did not absorb a native damage instance. Inspect $tracePath and $unityLog"
        }
    }
    if ($OriginalUnrulyVariant -eq 'SniperAdvance') {
        $advances = @($unruly.Advances | Where-Object {
            $_.BossId -gt 0 -and $_.TargetId -gt 0 -and $_.Before.Count -gt 1 -and
            $_.Before[0] -ne $_.TargetId -and $_.TargetId -in $_.Before -and
            $_.After.Count -gt 0 -and $_.After[0] -eq $_.TargetId
        })
        if ($advances.Count -eq 0) {
            throw "Original Unruly Sniper did not move a native attacked unit to the front. Inspect $tracePath and $unityLog"
        }
    }
}
if ($OriginalSpurnedBattle) {
    $spurned = $trace.OriginalSpurnedBattle
    $spurnedBoss = switch ($OriginalSpurnedChallenge) {
        1 { 'Boss_SoulSavior_R4_Spurned_DualismAt50' }
        2 { 'Boss_SoulSavior_R4_Spurned_ArmorPerDebuff' }
        3 { 'Boss_SoulSavior_R4_Spurned_WitherbloomOnAction' }
    }
    if ($trace.ModifierScenario -cne 'original-spurned-battle' -or $trace.GameVersion -cne '2.3.1' -or
        $trace.GameModuleMvid -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $spurned.Scenario -cne "SoulSavior_R4_BossBattle_EstrangedChild_$OriginalSpurnedChallenge" -or
        $spurned.BossKey -cne $spurnedBoss -or -not $spurned.TestScenario -or
        @($trace.Actions).Count -eq 0 -or @($trace.Turns).Count -eq 0 -or -not $trace.TerminalEffectsSettled) {
        throw "Original Spurned battle did not complete ordinary inputs and terminal capture. Inspect $tracePath and $unityLog"
    }
    if ($OriginalSpurnedChallenge -eq 1 -and (-not $spurned.IsolatePreviewRng -or -not $spurned.IsolateUiRng)) {
        throw "Original Spurned health-threshold battle lacks preview and UI RNG isolation. Inspect $tracePath and $unityLog"
    }
    if ($OriginalSpurnedRetainPiles) {
        $endTurns = @($trace.Turns | ForEach-Object { $_.Before.Spawn.Turn })
        $terminal = $trace.Turns[-1].Actual.Spawn.Train.Context
        $exhausted = @($terminal.OtherPiles | Where-Object Name -CEQ 'Exhausted')
        if ($spurned.EndTurnOnlyFromTurn -ne 4 -or ($endTurns -join ',') -cne '0,1,2,3,4,5,6' -or
            $trace.NativeWon -ne $false -or $terminal.KillCamActivated -ne $false -or
            @($terminal.CardInstances).Count -ne 25 -or @($terminal.Cards.Draw).Count -ne 3 -or
            @($terminal.Cards.Discard).Count -ne 10 -or $exhausted.Count -ne 1 -or @($exhausted[0].Cards).Count -ne 12) {
            throw "Original Spurned retained-pile route did not settle the expected defeat and card piles. Inspect $tracePath and $unityLog"
        }
        Write-Output 'ORIGINAL-SPURNED-RETAIN-PILES PASS: 20 matching opening plays, seven EndTurns, and 25 retained cards.'
    }
}
if ($TrueFinalBossMaximumEarlyEntropy) {
    $earlyEntropyFloor = @{Bottom=0; Middle=1; Top=2}[$TrueFinalBossMaximumEarlyEntropy]
    $terminalAction = @($trace.Actions)[-1].Action
    if (-not $trace.TrueFinalBossMaximumBattle.Prepared -or -not $trace.TrueFinalBossMaximumBattle.EarlyEntropy -or
        $trace.TrueFinalBossMaximumBattle.CompletedControlPlays -ne 6 -or @($trace.Actions).Count -ne 6 -or @($trace.Turns).Count -ne 2 -or
        $terminalAction.RoomIndex -ne $earlyEntropyFloor -or $terminalAction.TargetUnitId -ne (4 + $earlyEntropyFloor) -or
        -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled) {
        throw 'Original early Entropy did not finish its declared native target and terminal path.'
    }
} elseif ($TrueFinalBossMaximumBattle -and (-not $trace.TrueFinalBossMaximumBattle.Prepared -or
    $trace.TrueFinalBossMaximumBattle.CompletedControlPlays -ne $(if ($TrueFinalBossMaximumSacrifice) { 11 } else { 10 }) -or
    @($trace.Actions).Count -ne $(if ($TrueFinalBossMaximumSacrifice) { 11 } else { 10 }) -or
    @($trace.Turns).Count -ne $(if ($TrueFinalBossMaximumSacrifice) { 3 } else { 4 }) -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled)) {
    throw 'Original TFB maximum-health battle did not finish its declared plays, EndTurns and native victory.'
}
if ($TrueFinalBossSpellSlotRelic) {
    $owners = @($trace.Turns[0].Before.Spawn.Train.Context.Relics | Where-Object {
        $_.DataId -ceq '60a7f580-0788-42f2-8896-cb8d22e849a5' -and $_.AssetKey -ceq 'ExtraSpellUpgrades' -and
        @($_.EffectTypes).Count -eq 1 -and $_.EffectTypes[0] -ceq 'RelicEffectAddSpellUpgradeSlot'
    })
    if ($trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or $owners.Count -ne 1) {
        throw 'Missing the original spell-slot relic at the Ring 9 decision boundary.'
    }
}
if ($Planner) {
    $plannerRuns = @($trace.PlannerRuns)
    if ($plannerRuns.Count -ne 1 -or -not $plannerRuns[0].Completed -or $null -ne $plannerRuns[0].Difference -or
        @($plannerRuns[0].Steps).Count -eq 0 -or @($plannerRuns[0].Steps).Count -ne @($plannerRuns[0].Actual).Count -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'PLANNER-REPLAY-PASS' -Quiet)) {
        throw 'Native planner recommendation did not complete with every step verified.'
    }
}
if ($RollingAdvice -and (@($trace.RollingDecisions).Count -eq 0 -or
    @($trace.RollingDecisions | Where-Object { $null -eq $_.Actual -or $null -ne $_.Difference }).Count -ne 0 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ROLLING-REPLAY-PASS' -Quiet))) {
    $nativeFailure = Select-String -LiteralPath $unityLog -Pattern 'DEPTH-FAIL' | Select-Object -First 1
    $reason = if ($nativeFailure) { ' ' + $nativeFailure.Line.Trim() } else { '' }
    throw "Rolling advisor did not complete every native decision through terminal combat.$reason Inspect $unityLog"
}
if ($Advisor -and ($trace.Advisor.Captures -lt 1 -or $trace.Advisor.PurityFailures -ne 0 -or $trace.Advisor.Failures -gt 0 -or
    $trace.Advisor.Published -lt 2 -or $trace.Advisor.Invalidations -lt 1 -or $trace.Advisor.PlanningFrames -lt 2 -or
    ($null -ne $trace.Advisor.PanelVertices -and ($trace.Advisor.PanelVertices -lt 1 -or $trace.Advisor.PanelPixels -lt 1000)) -or
    -not (Test-Path -LiteralPath (Join-Path $profile 'advisor-ready.png')))) {
    throw 'Live advisor lacks pure capture, a rendered recommendation, background frames or action invalidation evidence.'
}
if ($PlayerAdvisor -and -not $PlannerInput -and -not $RollingInput) {
    $playerEvidence = $trace.PlayerAdvisor.Overlay
    if ($trace.PlayerAdvisor.Assembly -cne 'MonsterTrain2Poju.Advisor' -or -not $trace.PlayerAdvisor.InteractionsPassed -or
        -not $trace.PlayerAdvisor.IdlePassed -or -not $trace.PlayerAdvisor.PlanPreviewPassed -or
        $playerEvidence.Captures -lt 1 -or $playerEvidence.PurityFailures -ne 0 -or $playerEvidence.Failures -ne 0 -or
        $playerEvidence.PreparedObservations -lt $playerEvidence.Published -or
        $playerEvidence.MainThreadId -lt 1 -or $playerEvidence.PreparationThreadId -lt 1 -or
        $playerEvidence.MainThreadId -eq $playerEvidence.PreparationThreadId -or
        $playerEvidence.Published -lt 4 -or $playerEvidence.Invalidations -lt 3 -or $playerEvidence.PlanningFrames -lt 2 -or
        $playerEvidence.PanelVertices -lt 1 -or $playerEvidence.PanelPixels -lt 1000 -or
        -not (Test-Path -LiteralPath (Join-Path $profile 'advisor-ready.png')) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'PLAYER-ADVISOR-UI-PASS' -Quiet) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'POJU-READY' -Quiet) -or $null -ne $trace.Advisor) {
        throw 'Real player advisor did not pass isolated recommendation and pointer/state acceptance.'
    }
    Write-Output "PLAYER-ADVISOR-PASS version=$($trace.PlayerAdvisor.Version) publications=$($playerEvidence.Published)"
    $searchSamples = @($playerEvidence.Publications | Where-Object { $_.SearchMs -gt 0 })
    if ($searchSamples.Count -eq 0 -or @($searchSamples | Where-Object {
        $null -eq $_.SearchMetrics -or $_.SearchMetrics.SimulatedCandidates -lt 1 -or
        $_.SearchMetrics.CandidateRequests -ne ($_.SearchMetrics.SimulatedCandidates + $_.SearchMetrics.CachedCandidates + $_.SearchMetrics.PrefilteredCandidates) -or
        $_.SearchMetrics.EndTurnRequests -ne ($_.SearchMetrics.SimulatedEndTurns + $_.SearchMetrics.CachedEndTurns)
    }).Count -ne 0) { throw 'Native search transition counters are absent or inconsistent.' }
    Write-Output "PLAYER-SEARCH-METRICS-PASS samples=$($searchSamples.Count)"
    if ($PlannerWholeBattle -and (-not $playerEvidence.WholeBattle -or $playerEvidence.MaxSteps -ne $PlannerMaxSteps -or
        @($playerEvidence.Publications | Where-Object { -not $_.SearchedToBattleEnd }).Count -ne 0)) {
        throw 'Whole-battle mode was not used for every native publication.'
    }
    $expectedSearchWorkers = [Math]::Min($PlannerSearchWorkers, [Math]::Max(1, [Environment]::ProcessorCount - 1))
    if (@($playerEvidence.Publications | Where-Object {
        $_.SearchWorkers -ne $expectedSearchWorkers -or
        @($_.WorkerThreadIds).Count -ne $expectedSearchWorkers -or
        $playerEvidence.MainThreadId -in $_.WorkerThreadIds }).Count -ne 0) {
        throw 'Search workers did not remain independent of the Unity thread.'
    }
}
if ($AdvisorFloorBrowse -and -not $RollingInput -and ($null -eq $trace.PlayerAdvisor.FloorBrowse -or
    -not $trace.PlayerAdvisor.FloorBrowse.Passed -or -not $trace.PlayerAdvisor.FloorBrowse.DuringSearch -or
    $trace.PlayerAdvisor.FloorBrowse.Switches -ne 7 -or $trace.PlayerAdvisor.FloorBrowse.CaptureFreeSwitches -ne 7 -or
    $trace.PlayerAdvisor.Overlay.BrowseSelections -lt 7 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'PLAYER-ADVISOR-FLOOR-BROWSE-PASS .*newSearches=0' -Quiet))) {
    throw 'Real player floor browsing did not preserve its generation and search count through seven switches.'
}
if ($OriginalConduitRelics -and $AdvisorFloorBrowse -and -not $RollingInput -and
    (-not $trace.PlayerAdvisor.FloorBrowse.DeployedConduitPassed -or
        $trace.PlayerAdvisor.FloorBrowse.DeployedConduitSwitches -ne 4)) {
    throw 'Deployed Conduit floor browsing did not preserve capture/publication/search counts and the readable view.'
}
if ($AdvisorPresentation -and -not $RollingInput) {
    $presentation = $trace.PlayerAdvisor.Presentation
    if ($null -eq $presentation -or $presentation.RetainedInputs -lt 1 -or $presentation.PendingFrames -lt 1 -or
        $presentation.ReusedPublications -lt 1 -or $presentation.ScrolledPublications -lt 1 -or $presentation.Resets -lt 1 -or
        $presentation.BudgetChanges -lt 4 -or $presentation.CollapsedTurnResets -lt 1 -or
        $presentation.CardIdentityChecks -lt 4 -or $presentation.CardHoverChecks -lt 5 -or
        $presentation.ForecastScopeChecks -lt 7 -or $presentation.DebugSnapshotChecks -lt 1 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'PLAYER-ADVISOR-PRESENTATION-PASS' -Quiet) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'PLAYER-ADVISOR-DEBUG-SNAPSHOT-PASS' -Quiet)) {
        throw 'Player UI did not retain pending text and reading position across native inputs and reused publications.'
    }
    $guidance = $trace.PlayerAdvisor.Guidance
    if ($null -eq $guidance -or -not $guidance.Passed -or
        $guidance.PersistentCardChecks -lt 1 -or $guidance.PlacementChecks -lt 1 -or
        $guidance.DeselectChecks -lt 1 -or $guidance.RaycastChecks -lt 1 -or
        $guidance.DimChecks -lt 1 -or $guidance.ProjectionChecks -lt 1 -or
        $guidance.NativePurityChecks -lt 1 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'PLAYER-ADVISOR-GUIDANCE-PASS' -Quiet)) {
        $guidanceError = if ($guidance -and $guidance.Error) { " Error: $($guidance.Error)" } else { '' }
        throw "Player guidance highlight did not pass native selection acceptance.$guidanceError"
    }
    Write-Output "PLAYER-GUIDANCE-PASS persistent=$($guidance.PersistentCardChecks) placement=$($guidance.PlacementChecks) deselect=$($guidance.DeselectChecks) dim=$($guidance.DimChecks) projection=$($guidance.ProjectionChecks) purity=$($guidance.NativePurityChecks)"
    & (Join-Path $PSScriptRoot 'Check-AdviceDiagnosticHistory.ps1') `
        -Directory (Join-Path $profile 'PojuAdvisor/diagnostics') `
        -CardPlays @($trace.Actions).Count -EndTurns @($trace.Turns).Count `
        -Publications $trace.PlayerAdvisor.Overlay.Published `
        -MainThreadId $trace.PlayerAdvisor.Overlay.MainThreadId `
        -WriterThreadId $trace.PlayerAdvisor.Overlay.DiagnosticHistory.WriterThreadId
    Write-Output "PLAYER-PRESENTATION-PASS retainedInputs=$($presentation.RetainedInputs) pendingFrames=$($presentation.PendingFrames) reusedPublications=$($presentation.ReusedPublications) scrolledPublications=$($presentation.ScrolledPublications) resets=$($presentation.Resets) budgetChanges=$($presentation.BudgetChanges) collapsedTurnResets=$($presentation.CollapsedTurnResets)"
}
if ($AdvisorDeckChoiceDisplay -and -not (Select-String -LiteralPath $unityLog -SimpleMatch 'PLAYER-ADVISOR-DECK-DISPLAY-PASS' -Quiet)) {
    throw "Missing a visible deck choice from the production advisor. Inspect $unityLog"
}
if ($ResumeRollingAdvice) {
    $resume = $trace.RollingPrefixResume
    $decisions = @($trace.RollingDecisions)
    if ($null -eq $resume -or -not $resume.Resumed -or $resume.PrefixInputs -lt 1 -or
        $resume.PrefixInputs -ge $decisions.Count -or $resume.FirstFreshGeneration -le $resume.ResumeGeneration -or
        $resume.SourceSHA256 -ine (Get-FileHash -LiteralPath $RollingInput -Algorithm SHA256).Hash -or
        @($decisions | Select-Object -First $resume.PrefixInputs | Where-Object { $_.Mode -cne 'prefix-replay' -or $_.Nodes -ne 0 }).Count -ne 0 -or
        $decisions[$resume.PrefixInputs].Mode -cne 'rolling' -or $trace.PlayerAdvisor.Overlay.PurityFailures -ne 0 -or
        $trace.PlayerAdvisor.Overlay.Failures -ne 0) {
        throw 'The verified rolling prefix did not hand off to a fresh player recommendation.'
    }
    Write-Output "PLAYER-PREFIX-RESUME PASS: inputs=$($resume.PrefixInputs) stalePredictions=$($resume.StalePredictions) generation=$($resume.FirstFreshGeneration)"
} elseif ($PlayerAdvisor -and $RollingInput) {
    $frozen = $trace.PlayerAdvisor.FrozenObservation
    $overlay = $trace.PlayerAdvisor.Overlay
    if ($null -eq $frozen -or -not $frozen.Paused -or -not $frozen.FinalAdviceAbsent -or
        $frozen.SearchesAfterPause -ne 0 -or $overlay.Searches -ne $frozen.SearchesAtPause -or
        $overlay.Published -ne 0 -or $overlay.PurityFailures -ne 0 -or $overlay.Failures -ne 0) {
        throw 'Frozen player replay started background advice after pausing or failed projection purity.'
    }
    Write-Output "PLAYER-FROZEN-REPLAY PASS: searchesAfterPause=0 publications=0 captures=$($overlay.Captures)."
}
if ($TitanSkinCombat -and ($trace.ModifierScenario -ne 'titan-skin-combat' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'TITAN-SKIN-COMBAT-PREPARED .*starting titanskin stacks=2' -Quiet))) {
    throw 'Titan Skin native combat setup did not run.'
}
if ($AllUnitsMultistrikeMutator -and ($trace.ModifierScenario -ne 'all-units-multistrike-mutator' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ALL-UNITS-MULTISTRIKE-MUTATOR-PREPARED original AllUnitsMultistrike' -Quiet))) {
    throw 'AllUnitsMultistrike native mutator setup did not run.'
}
$nativePassed = [bool] (Select-String -LiteralPath $unityLog -Pattern 'DEPTH-PASS' -Quiet)
if ($damagePerHpModes.Count -gt 0 -and
    ($trace.ModifierScenario -ne $damagePerHpModes[0] -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'DAMAGE-PER-HP-PREPARED' -Quiet))) {
    throw 'DamagePerHp native setup did not run.'
}
if ($DamagePerHpAbility -and ($trace.ModifierScenario -ne 'damage-per-hp-ability' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ABILITY-ACTIVATION-PREPARED .*damagePerHp=True' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'DAMAGE-PER-HP-ABILITY-INPUT actor=' -Quiet))) {
    throw 'DamagePerHp unit-ability native setup did not run.'
}
if ($DamageOverflow -and ($trace.ModifierScenario -ne 'damage-overflow' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'DAMAGE-OVERFLOW-PREPARED friendly-team damage=20' -Quiet))) {
    throw 'Damage overflow native setup did not run.'
}
if ($OriginalLoseMoneyOnHitBattle) {
    $owners = @($trace.Turns[0].Before.Spawn.Train.Context.Relics | Where-Object DataId -ceq '4c17065c-6391-45ce-a009-39ed89e1ba9c')
    $positiveHits = @($trace.HitKills | Where-Object {
        $_.Completed -and $_.Stage -ceq 'Fire' -and $_.Kind -ceq 'OnHit' -and $null -ne $_.ExchangeIndex -and
        $_.GoldBefore -gt 0 -and $_.GoldAfter -eq ($_.GoldBefore - 1)
    })
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $owners.Count -ne 1 -or $owners[0].AssetKey -cne 'LoseMoneyOnHit' -or
        ($owners[0].EffectTypes -join ',') -cne 'RelicEffectAddTrigger' -or $positiveHits.Count -eq 0) {
        throw "The full battle did not capture a positive original LoseMoneyOnHit exchange. Inspect $tracePath and $unityLog"
    }
}
if ($OriginalDoubleStatusEffectsBattle) {
    $owners = @($trace.Turns[0].Before.Spawn.Train.Context.Relics | Where-Object DataId -ceq '459c7ec3-9c35-4298-8873-bda051605210')
    $rules = @($owners | ForEach-Object StatusStackAdditions)
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $owners.Count -ne 1 -or $owners[0].AssetKey -cne 'DoubleStatusEffects' -or
        ($owners[0].EffectTypes -join ',') -cne 'RelicEffectAddStatusEffectMultiplier' -or
        $rules.Count -ne 1 -or $rules[0].EffectIndex -ne 0 -or $rules[0].MultiplierPercent -ne 200) {
        throw "The full battle did not capture the original DoubleStatusEffects owner. Inspect $tracePath and $unityLog"
    }
}
if ($OriginalBothSidesUnitsBattle) {
    $owners = @($trace.Turns[0].Before.Spawn.Train.Context.Relics | Where-Object DataId -ceq 'b75d5726-62ef-47ce-9378-ac3721594bab')
    $pyreRules = @($owners | ForEach-Object ResourceEffects | Where-Object Type -ceq 'RelicEffectTowerDamageDealtModified')
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $owners.Count -ne 1 -or $owners[0].AssetKey -cne 'BothSidesUnitsAreStronger' -or $owners[0].EffectTypes.Count -ne 7 -or
        $pyreRules.Count -ne 1 -or $pyreRules[0].EffectIndex -ne 6 -or $pyreRules[0].Amount -ne 10) {
        throw "The full battle did not capture the original stronger units owner. Inspect $tracePath and $unityLog"
    }
}
if ($OriginalShuffleUnitsBattle) {
    $owners = @($trace.Turns[0].Before.Spawn.Train.Context.Relics | Where-Object DataId -ceq 'afcb1af2-64f5-4887-9f7b-7e509e326604')
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $owners.Count -ne 1 -or $owners[0].AssetKey -cne 'ShuffleUnits' -or -not $owners[0].DisallowedInPlacementPhase -or
        ($owners[0].EffectTypes -join ',') -cne 'RelicEffectShuffleUnitsEndOfTurn') {
        throw "The full battle did not capture the original ShuffleUnits owner. Inspect $tracePath and $unityLog"
    }
}
if ($OriginalDoubleFriendlyHealthBattle) {
    $owners = @($trace.Turns[0].Before.Spawn.Train.Context.Relics | Where-Object DataId -ceq 'ca916209-1309-4e3f-985c-f09b87583f93')
    $rules = @($owners | ForEach-Object PercentageStats)
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $owners.Count -ne 1 -or $owners[0].AssetKey -cne 'Echoes_DoubleFriendlyUnitHealthUnhealed' -or
        ($owners[0].EffectTypes -join ',') -cne 'RelicEffectModifyCharacterMaxHealthPercentage' -or
        $rules.Count -ne 1 -or $rules[0].EffectIndex -ne 0 -or $rules[0].Multiplier -ne 2 -or $rules[0].SourceTeam -cne 'Monsters') {
        throw "The full battle did not capture the original unhealed friendly health owner. Inspect $tracePath and $unityLog"
    }
}
if ($OriginalLonelyRoomsBattle) {
    $battleContext = $trace.Turns[0].Before.Spawn.Train.Context
    $owners = @($battleContext.Relics | Where-Object DataId -ceq '2b03086c-4fdb-4d08-806c-99c307de3085')
    $battleFloors = @($battleContext.RoomCapacities | Where-Object { -not $_.IsPyre })
    $players = @($battleContext.SpawnPoints.Groups | Where-Object {
        $_.Team -eq 1 -and $null -eq $_.PreviewCopyId -and $_.RoomIndex -in $battleFloors.RoomIndex
    })
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $owners.Count -ne 1 -or $owners[0].AssetKey -cne 'LonelyRooms' -or
        ($owners[0].EffectTypes -join ',') -cne 'RelicEffectRoomMonsterCapacityModifier' -or
        $battleFloors.Count -ne 3 -or $players.Count -ne 3 -or
        @($players | Where-Object { $_.InnerCount -ne 1 -or $_.GroupCount -ne 1 }).Count -gt 0) {
        throw "The battle did not capture the original LonelyRooms slots. Inspect $tracePath and $unityLog"
    }
}
if ($OriginalMoreTreasureUnitsBattle) {
    $deployment = $trace.Turns[0].Before.Spawn
    $owners = @($deployment.Train.Context.Relics | Where-Object DataId -ceq 'cbacfccc-fc3b-43b9-b1d2-27a4c30ed628')
    $births = @($trace.Spawns | Where-Object {
        $_.IncludeTreasure -and $_.Actual.TreasuresRemaining -eq ($_.Before.TreasuresRemaining - 1)
    })
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        (Get-OriginalSignature $checkpoint) -cne $treasureInputSignature -or -not $deployment.TreasureEnabled -or
        $deployment.TreasuresRemaining -ne 2 -or @($deployment.Treasures).Count -eq 0 -or $owners.Count -ne 1 -or
        ($owners[0].EffectTypes -join ',') -cne 'RelicEffectChangeTreasureUnitCount' -or $births.Count -ne 2) {
        throw "MoreTreasureUnits did not settle two original treasure births. Inspect $tracePath and $unityLog"
    }
}
$terminalSettled = $trace.TerminalCaptureBoundary -eq 'AfterStopCombatLoop' -and $trace.TerminalEffectsSettled -eq $true
$originalUnchanged = (Get-OriginalSignature) -ceq $originalBefore
if ($SkullCollectorsFullBattle -and (
    -not (Test-Path -LiteralPath (Join-Path $profile 'skull-collectors.mt2f') -PathType Leaf) -or
    (Get-OriginalSignature $checkpoint) -cne $treasureInputSignature)) {
    throw 'The original SkullCollectors battle requires a captured collector birth and unchanged donor checkpoint.'
}
if ($SecondFloorEnemyOpeningFullBattle -and (
    -not (Test-Path -LiteralPath (Join-Path $profile 'second-floor-enemy-opening.mt2f') -PathType Leaf) -or
    (Get-OriginalSignature $checkpoint) -cne $secondFloorInputSignature)) {
    throw 'The original second-floor battle requires a captured opening and unchanged donor checkpoint.'
}
if ($FrontReanimationFullBattle -and (
    -not (Test-Path -LiteralPath (Join-Path $profile 'front-reanimation.mt2f') -PathType Leaf) -or
    (Get-OriginalSignature $checkpoint) -cne $healInputSignature)) {
    throw 'The original reanimation battle requires a captured opening and unchanged donor checkpoint.'
}
if ($RegionRunInput -and ((Get-OriginalSignature $checkpoint) -cne $regionInputSignature -or
    $trace.NativeRunInput.RunType -cne 'RegionRun' -or $trace.NativeRunInput.WasDevCheatUsed -ne $false -or
    $trace.NativeRunInput.Distance -ne $BattleDistance -or $trace.NativeRunInput.Seed -ne $checkpointData.startingConditions.seed -or
    $trace.NativeRunInput.BattlesWon -ne $checkpointData.runState.numBattlesCompleted)) {
    throw "Natural Soul Savior battle lineage differs from its native checkpoint. Inspect $tracePath and $unityLog"
}
if ($CampaignBattlePolicy -and $trace.CampaignBattlePolicy -ne $true) {
    throw "The native trace did not record the requested campaign battle policy. Inspect $tracePath and $unityLog"
}
if ($OriginalRandomizedWavesBattle) {
    if ($InputProfile -and (Get-OriginalSignature $checkpoint) -cne $waveInputSignature) {
        throw 'The randomized wave donor checkpoint changed.'
    }
    $order = @($trace.OriginalRandomizedWaves.AuthoredWaveIndices)
    $owners = @($trace.Turns[0].Before.Spawn.Train.Context.Relics | Where-Object DataId -ceq 'f6ab3e2c-2e61-4a53-ac4a-501ecda375ac')
    $sortedOrder = @($order | Sort-Object)
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $order.Count -lt 4 -or
        ($sortedOrder -join ',') -ne ((0..($order.Count - 1)) -join ',') -or
        $order[-2] -ne ($order.Count - 2) -or $order[-1] -ne ($order.Count - 1) -or
        $trace.OriginalRandomizedWaves.BonusCovenantId -ne '92c18b99-e4c0-4953-ba2c-4815f570a66e' -or
        $owners.Count -ne 1 -or $trace.Turns[0].Before.Spawn.Looping -or
        ($owners[0].EffectTypes -join ',') -cne 'RelicEffectRandomizeWaveOrder,RelicEffectForceBonusEnemyCovenant') {
        throw "Expected a native wave permutation with the final two authored waves. Inspect $tracePath and $unityLog"
    }
}
if ($OriginalIndulgentCapacityBattle) {
    $reductions = @($trace.CapacityEffects | Where-Object {
        $_.Completed -and $_.SourceCardId -eq 0 -and $_.Effect.Type -ceq 'AdjustCapacity' -and $_.Effect.Value -eq -1 -and
        @($_.Before.Units | Where-Object AssetKey -CEQ 'Boss_SoulSavior_R2_Indulgent_ReduceCapacityResolve').Count -eq 1 -and
        @($_.Attempts | Where-Object { $_.Requested -eq -1 -and $_.Approved -eq -1 -and $_.Allowed }).Count -gt 0
    })
    if ($process.ExitCode -ne 0 -or -not $terminalSettled -or -not $originalUnchanged -or
        $trace.CaptureFailures -ne 0 -or $trace.Pending -ne 0 -or $reductions.Count -eq 0) {
        throw "Original Indulgent did not settle a native capacity witness. Inspect $tracePath and $unityLog"
    }
    if (-not $IndulgentTrampleWholeBattle) {
        [pscustomobject]@{ Profile = $profile; NativeComponentCaptured = $true; OriginalFilesUnchanged = $true;
            CapacityReductions = $reductions.Count; SourceUnsupported = $trace.Unsupported; SourceMismatches = $trace.Mismatches;
            Trace = $tracePath; SHA256 = (Get-FileHash -LiteralPath $tracePath -Algorithm SHA256).Hash } | ConvertTo-Json
        return
    }
}
if ($OriginalIndulgentGorgeOnSlay) {
    $replays = @($trace.OriginalUnrulyBattle.GorgeOnSlayReplays | Where-Object {
        $replay = $_
        if (-not $replay.Completed -or $replay.Trigger -cne 'OnKill' -or $replay.Replay -cne 'OnFeed' -or
            $replay.QueuedOnFeed -ne 1 -or $replay.BossId -le 0 -or $replay.GrantSequence -le 0) { return $false }
        $grant = @($trace.TriggeredStatuses | Where-Object { $_.Sequence -eq $replay.GrantSequence })
        if ($grant.Count -ne 1 -or -not $grant[0].Completed -or $grant[0].Kind -cne 'OnFeed' -or
            $grant[0].ActorId -ne $replay.BossId -or @($grant[0].Targets).Count -ne 1 -or
            $grant[0].Targets[0] -ne $replay.BossId -or $grant[0].Effect.Action.Statuses.Id -cne 'buff') { return $false }
        $prior = $grant[0].BeforeUnits | Where-Object Id -eq $replay.BossId
        $after = $grant[0].ActualUnits | Where-Object Id -eq $replay.BossId
        $beforeRage = [int](($prior.Statuses | Where-Object Id -ceq 'buff').Stacks)
        $afterRage = [int](($after.Statuses | Where-Object Id -ceq 'buff').Stacks)
        $afterRage -eq ($beforeRage + 3)
    })
    if ($process.ExitCode -ne 0 -or -not $terminalSettled -or -not $originalUnchanged -or
        $trace.CaptureFailures -ne 0 -or $trace.Pending -ne 0 -or $replays.Count -eq 0) {
        throw "Original GorgeOnSlay did not settle a native OnKill → self OnFeed +3 Rage witness. Inspect $tracePath and $unityLog"
    }
    if (-not $IndulgentTrampleWholeBattle) {
        [pscustomobject]@{ Profile = $profile; NativeComponentCaptured = $true; OriginalFilesUnchanged = $true;
            GorgeOnSlayReplays = $replays.Count; SourceUnsupported = $trace.Unsupported; SourceMismatches = $trace.Mismatches;
            Trace = $tracePath; SHA256 = (Get-FileHash -LiteralPath $tracePath -Algorithm SHA256).Hash } | ConvertTo-Json
        return
    }
}
if ($OriginalPactDrawBattle -and (Get-OriginalSignature $checkpoint) -cne $pactInputSignature) {
    throw 'The Pact battle donor checkpoint changed.'
}
if ($OriginalFhyraGoldBattle -and (Get-OriginalSignature $checkpoint) -cne $pyreBirthInputSignature) {
    throw 'The Fhyra battle donor checkpoint changed.'
}
if ($OriginalOpeningRelicRosterIds.Count) {
    $turns = @($trace.Turns)
    $expectedOwners = @($trace.OriginalOpeningRelicRosterOwners)
    $ids = $OriginalOpeningRelicRosterIds -join ','
    if ($trace.ModifierScenario -cne ('original-opening-relic-roster:' + $ids) -or
        $trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        !$turns.Count -or $turns[0].Before.Spawn.Turn -ne 0 -or ($expectedOwners.DataId -join ',') -cne $ids) {
        throw "Expected original relic roster and pinned native deployment. Inspect $unityLog"
    }
    $owners = @($turns[0].Before.Spawn.Train.Context.Relics | Where-Object DataId -CIn $OriginalOpeningRelicRosterIds)
    if (($owners.DataId -join ',') -cne $ids) {
        throw "Active deployment relic roster differs from original acquisition order. Inspect $unityLog"
    }
    for ($index = 0; $index -lt $expectedOwners.Count; $index++) {
        $owner = $owners[$index]
        $expected = $expectedOwners[$index]
        if ($owner.AssetKey -cne $expected.AssetKey -or $owner.IsCovenant -ne $false -or
            $owner.DisallowedInPlacementPhase -ne $expected.DisallowedInPlacementPhase -or
            ($owner.EffectTypes -join ',') -cne ($expected.EffectTypes -join ',')) {
            throw "Active deployment relic roster differs from the original definition $($expected.AssetKey). Inspect $unityLog"
        }
    }
    Write-Output "ORIGINAL-OPENING-RELIC-ROSTER BATTLE: $($owners.Count) original collectible owners with ordered effects."
}
if ($OriginalOpeningPassiveRelicsFullBattle) {
    $turns = @($trace.Turns)
    $expectedOwners = @($trace.OriginalOpeningPassiveRelicOwners)
    if ($trace.ModifierScenario -cne 'original-opening-passive-relics-full-battle' -or
        $trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        !$turns.Count -or $turns[0].Before.Spawn.Turn -ne 0 -or $expectedOwners.Count -ne 6) {
        throw "Original passive relics require current native deployment with all six owners. Inspect $unityLog"
    }
    $owners = @($turns[0].Before.Spawn.Train.Context.Relics | Where-Object DataId -CIn $expectedOwners.DataId)
    if (($owners.DataId -join ',') -cne ($expectedOwners.DataId -join ',')) {
        throw "Native passive relics differ from the original acquisition order. Inspect $unityLog"
    }
    for ($index = 0; $index -lt $expectedOwners.Count; $index++) {
        $owner = $owners[$index]
        $expected = $expectedOwners[$index]
        if ($owner.AssetKey -cne $expected.AssetKey -or $owner.IsCovenant -ne $false -or
            $owner.DisallowedInPlacementPhase -ne $false -or
            ($owner.EffectTypes -join ',') -cne ($expected.EffectTypes -join ',')) {
            throw "Native passive relic roster differs for $($expected.AssetKey). Inspect $unityLog"
        }
    }
    Write-Output "ORIGINAL-OPENING-PASSIVE-RELICS BATTLE: six original collectible owners with ordered effects."
}
if ($OriginalOpeningPhaseRelics -and ($trace.ModifierScenario -cne 'original-opening-phase-relics' -or
    $trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
    !$terminalSettled -or !$originalUnchanged -or @($trace.RelicAfterDrawGeneration).Count -lt 3 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw "Original opening phase relics require a settled 2.3.1 battle with native generation witnesses and four zero counters. Inspect $unityLog"
}
if ($OriginalOpeningRelicIds.Count) {
    $expectedModifier = 'original-opening-relics:' + ($OriginalOpeningRelicIds -join ',')
    $plays = @($trace.Actions)
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $trace.ModifierScenario -cne $expectedModifier -or !$terminalSettled -or !$originalUnchanged -or !$plays.Count -or
        $plays[0].Before.Spawn.Turn -ne 0 -or $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or
        $trace.Unsupported -ne 0 -or $trace.Pending -ne 0) {
        throw "Original opening relics require an unchanged, settled 2.3.1 battle with four zero counters. Inspect $unityLog"
    }
    $births = @($trace.RelicSpawnStatuses)
    $roster = @($plays[0].Before.Spawn.Train.Context.Relics)
    $owners = @($roster | Where-Object DataId -CIn $OriginalOpeningRelicIds)
    if (($owners.DataId -join ',') -cne ($OriginalOpeningRelicIds -join ',') -or !$births.Count) {
        throw "Native opening owners must match the requested order and have recorded births. Inspect $unityLog"
    }
    foreach ($owner in $owners) {
        $rules = @($owner.SpawnStatuses)
        if ($owner.IsCovenant -ne $false -or $owner.DisallowedInPlacementPhase -ne $false -or
            ($owner.EffectTypes -join ',') -cne 'RelicEffectAddStatusEffectOnSpawn' -or $rules.Count -ne 1 -or
            $rules[0].EffectIndex -ne 0 -or @($rules[0].Statuses).Count -ne 1 -or
            $rules[0].TargetPlayer -eq $rules[0].TargetEnemy -or @($rules[0].Conditions).Count -ne 0) {
            throw "Unexpected native opening owner projection for $($owner.AssetKey). Inspect $unityLog"
        }
        $status = $rules[0].Statuses[0]
        $positive = 0
        foreach ($birth in $births) {
            if (!$birth.Completed -or $birth.OnlyCovenants -or $birth.Difference -or $null -eq $birth.After) { continue }
            $before = @($birth.Before.Units | Where-Object Id -EQ $birth.UnitId)[0]
            $after = @($birth.After.Units | Where-Object Id -EQ $birth.UnitId)[0]
            if (!$before -or !$after -or $before.IsPyre -or $before.Team -ne $(if ($rules[0].TargetPlayer) { 1 } else { 0 })) { continue }
            $cohort = @($birth.Before.Context.Relics)
            if ((@($cohort | Where-Object DataId -CIn $OriginalOpeningRelicIds).DataId -join ',') -cne ($OriginalOpeningRelicIds -join ',')) { continue }
            $otherProviders = @($cohort | Where-Object {
                $_.DataId -cne $owner.DataId -and $_.SpawnStatuses.Statuses.Id -ccontains $status.Id
            })
            if ($otherProviders.Count) { continue }
            $oldStacks = ($before.Statuses | Where-Object Id -CEQ $status.Id | ForEach-Object { [int]$_.Stacks } | Measure-Object -Sum).Sum
            $newStacks = ($after.Statuses | Where-Object Id -CEQ $status.Id | ForEach-Object { [int]$_.Stacks } | Measure-Object -Sum).Sum
            if ([int]$newStacks - [int]$oldStacks -eq $status.Stacks) { $positive++ }
        }
        if (!$positive) { throw "Original opening relic $($owner.AssetKey) has no attributable native birth delta. Inspect $unityLog" }
        Write-Output "ORIGINAL-OPENING-RELIC PASS $($owner.AssetKey) owner=$($owner.DataId) status=$($status.Id) stacks=$($status.Stacks) births=$positive"
    }
}
if ($OriginalOpeningUnitIds.Count) {
    $expectedModifier = 'original-opening-units:' + ($OriginalOpeningUnitIds -join ',')
    $deployment = @($trace.Actions | Where-Object { $_.Before.Spawn.Turn -eq 0 })
    $deploymentTurn = @($trace.Turns | Where-Object { $_.Before.Spawn.Turn -eq 0 })
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $trace.ModifierScenario -cne $expectedModifier -or !$terminalSettled -or
        $deployment.Count -lt $OriginalOpeningUnitIds.Count -or $deploymentTurn.Count -ne 1 -or @($trace.Turns).Count -lt 2 -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0) {
        throw "The original opening unit battle must capture deployment through settled terminal with four zero counters. Inspect $unityLog"
    }
    $openingHand = @($deployment[0].Before.Spawn.Train.Context.Cards.Hand)
    $stock = @($openingHand | Where-Object DataId -CNotIn $OriginalOpeningUnitIds)
    $units = @($openingHand | Where-Object DataId -CIn $OriginalOpeningUnitIds)
    $played = @($deployment | ForEach-Object { $_.Action.CardInstanceId })
    if (!$stock.Count -or $units.Count -ne $OriginalOpeningUnitIds.Count -or
        (($played | Sort-Object) -join ',') -cne (($openingHand.InstanceId | Sort-Object) -join ',') -or
        @($played | Select-Object -First $stock.Count | Where-Object { $_ -notin $stock.InstanceId }).Count) {
        throw "Original deployment must play the complete stock hand before the requested units. Inspect $unityLog"
    }
    $observedUnits = @(foreach ($play in ($deployment | Select-Object -Skip $stock.Count)) {
        $card = $units | Where-Object InstanceId -EQ $play.Action.CardInstanceId
        $rule = $play.Before.PlayRules.Cards | Where-Object DataId -CEQ $card.DataId
        $room = $play.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $play.Action.RoomIndex
        $born = @($room.Units | Where-Object {
            $_.SpawnerCardId -eq $play.Action.CardInstanceId -and $_.AssetKey -ceq $rule.SpawnUnit.AssetKey -and $_.Team -eq 1
        })
        # A native deployment can grant Ember after its fixed cost is paid.
        if ($rule.Effect -cne 'SpawnMonster' -or $born.Count -ne 1 -or $play.Before.Energy -lt $rule.Cost -or
            !$play.Predicted.Supported -or $play.Actual.Energy -ne $play.Predicted.State.Energy) {
            throw "The requested original unit must spawn from its played card in the selected room. Inspect $unityLog"
        }
        $card.DataId
    })
    if (($observedUnits -join ',') -cne ($OriginalOpeningUnitIds -join ',')) {
        throw "Original deployment did not spawn all requested units in order. Inspect $unityLog"
    }
    if ($UseOpeningUnitAbilities) {
        $activated = @(foreach ($play in $trace.Actions) {
            if ($play.Action.ActivatorUnitId -le 0) { continue }
            $actor = $play.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $play.Action.ActivatorUnitId
            $owner = $units | Where-Object InstanceId -EQ $actor.SpawnerCardId
            if ($owner -and $actor.Ability.HasAbility -and $play.Predicted.Supported) { $owner.DataId }
        })
        if ((($activated | Sort-Object) -join ',') -cne (($OriginalOpeningUnitIds | Sort-Object) -join ',')) {
            throw "The original opening units must each complete one native ability activation. Inspect $unityLog"
        }
    }
}
if ($OriginalRoomStatusSpellsFullBattle -or $OriginalTargetedStatusSpells -or $OriginalOpeningSpellIds.Count) {
    $openingActions = @($trace.Actions | Where-Object { $_.Before.Spawn.Turn -eq 1 })
    $opening = @($openingActions | ForEach-Object {
        $action = $_.Action
        $_.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $action.CardInstanceId | ForEach-Object DataId
    })
    if ($OriginalOpeningSpellIds.Count) {
        $expected = $OriginalOpeningSpellIds
        $expectedModifier = 'original-opening-spells:' + ($expected -join ',')
        if ($expected.Count -lt 5) {
            $opening = @($opening | Select-Object -First $expected.Count)
        }
        if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
            throw "The original opening spell battle requires the pinned 2.3.1 module. Inspect $unityLog"
        }
    } elseif ($OriginalTargetedStatusSpells) {
        $expectedModifier = 'original-targeted-status-spells'
        $expected = @('4ca4ed47-9867-4004-acf0-171c3282751f', 'a7207665-b6d1-4cd1-997e-8a7bb789c766',
            '141494fe-0ac3-41ad-b1e6-05aeafe060f6', '806fd915-b85c-4d0b-8490-fca08c2e0c0d',
            'ec0980cf-9f88-4d38-9704-b89042f2f625')
    } else {
        $expectedModifier = 'original-room-status-spells'
        $expected = @('479ceb1b-fc8c-420f-8fa0-17683cee4511', '47df0371-7bd9-4bc2-b8e1-de61cc0060c7',
            '75ce1442-757b-4e9f-826d-8325f3dc7d9e', '768a53f0-2743-4298-82c3-8541cbecf935',
            '9ea70171-8afd-4fab-ad54-7ff5c8b478b8')
    }
    if ($trace.ModifierScenario -cne $expectedModifier -or
        ($opening -join ',') -cne ($expected -join ',') -or @($trace.Turns | Where-Object { $_.Before.Spawn.Turn -eq 0 }).Count -ne 1) {
        throw "Original spell battle must record deployment and all configured first-turn spells in order. Inspect $unityLog"
    }
    if ($OriginalOpeningSpellIds.Count -eq 1 -and $expected[0] -ceq 'ab3c2bfa-0ad4-4be0-a050-293f4866bd65') {
        $spikePlay = $openingActions[0]
        $targetId = $spikePlay.Action.TargetUnitId
        $targetBefore = @($spikePlay.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $targetId)
        $targetAfter = @($spikePlay.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $targetId)
        $spent = [int]$spikePlay.Before.Energy - [int]$spikePlay.Actual.Energy
        $spike = $spikePlay.Actual.Spawn.Train.Context.CardRegistry | Where-Object InstanceId -EQ $spikePlay.Action.CardInstanceId
        if ($spent -le 0 -or $spikePlay.Actual.Energy -ne 0 -or $spike.LastPlayedCost -ne $spent -or
            $targetBefore.Count -ne 1 -or $targetAfter.Count -ne 1 -or $targetBefore[0].Team -ne 1) {
            throw "The original Spike must consume positive Ember on the selected ally. Inspect $unityLog"
        }
        $valorBefore = ($targetBefore[0].Statuses | Where-Object { $_.Id -ceq 'valor' } | ForEach-Object { $_.Stacks } | Measure-Object -Sum).Sum
        $valorAfter = ($targetAfter[0].Statuses | Where-Object { $_.Id -ceq 'valor' } | ForEach-Object { $_.Stacks } | Measure-Object -Sum).Sum
        if (([int]$valorAfter - [int]$valorBefore) -ne 4 * $spent) {
            throw "The original Spike must grant four Valor per Ember to the selected ally. Inspect $unityLog"
        }
    }
}
if ($WithOriginalStatusMagnitudeRelics) {
    $owners = [ordered]@{
        DoubleMagebladeDamage = '622860d3-b2ca-45b0-991a-b7745e1dcd5c'
        StrongerSpikes = 'aa94ad34-ee09-464e-89ff-2a2c2867c097'
        IncreaseRageDamage = 'b9bddf11-acaa-40fb-bc40-eee83e478424'
        AwokenRegen = '1fd244de-7d7b-4345-974b-4e5bf287a3df'
    }
    $roots = @($trace.Actions[0].Before, $trace.Turns[-1].Before)
    foreach ($root in $roots) {
        $relics = @($root.Spawn.Train.Context.Relics | Where-Object { $_.DataId -cin $owners.Values })
        if (($relics.DataId -join ',') -cne ($owners.Values -join ',') -or
            ($relics.AssetKey -join ',') -cne ($owners.Keys -join ',') -or
            @($relics | Where-Object { ($_.EffectTypes -join ',') -cne 'RelicEffectModifyStatusMagnitude' }).Count) {
            throw "The original status magnitude roster differs. Inspect $unityLog"
        }
    }
    $positiveStatuses = [ordered]@{
        '4ca4ed47-9867-4004-acf0-171c3282751f' = @{ Id = 'buff'; Stacks = 3 }
        'ec0980cf-9f88-4d38-9704-b89042f2f625' = @{ Id = 'spikes'; Stacks = 10 }
    }
    foreach ($card in $positiveStatuses.GetEnumerator()) {
        $play = @($trace.Actions | Where-Object {
            $action = $_.Action
            $_.Before.Spawn.Turn -eq 1 -and @($_.Before.Spawn.Train.Context.Cards.Hand |
                Where-Object { $_.InstanceId -eq $action.CardInstanceId -and $_.DataId -ceq $card.Key }).Count -eq 1
        })
        if ($play.Count -ne 1) { throw "Expected one positive original magnitude cast $($card.Key). Inspect $unityLog" }
        $targetId = $play[0].Action.TargetUnitId
        $beforeTarget = @($play[0].Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $targetId)
        $actualTarget = @($play[0].Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $targetId)
        $beforeStatus = @($beforeTarget.Statuses | Where-Object Id -CEQ $card.Value.Id)
        $actualStatus = @($actualTarget.Statuses | Where-Object Id -CEQ $card.Value.Id)
        $beforeStacks = if ($beforeStatus.Count) { $beforeStatus[0].Stacks } else { 0 }
        $nativeQueries = @($trace.RelicStatusMagnitudeQueries | Where-Object { $_.StatusId -ceq $card.Value.Id -and
            $_.NativeTeam -eq 2 -and $_.Actual -eq 1 -and -not $_.Matrix -and -not $_.Preview })
        if ($beforeTarget.Count -ne 1 -or $actualTarget.Count -ne 1 -or $actualStatus.Count -ne 1 -or
            $beforeStatus.Count -gt 1 -or ($actualStatus[0].Stacks - $beforeStacks) -ne $card.Value.Stacks -or $nativeQueries.Count -eq 0) {
            throw "Missing the positive original $($card.Value.Id) state or magnitude query. Inspect $unityLog"
        }
    }
    Write-Output 'ORIGINAL-STATUS-MAGNITUDE-BATTLE: four ordered original relics and positive native Rage and Spikes.'
}
$nextInputProfile = $null
if ($ContinueToNextRing) {
    if ((Get-FileHash -LiteralPath $checkpointSave -Algorithm SHA256).Hash -cne $inputSaveHash -or
        (Get-FileHash -LiteralPath $inputMeta -Algorithm SHA256).Hash -cne $inputMetaHash) {
        throw 'The original campaign input changed during the advisor run.'
    }
    if ($null -eq $trace.NativeWon -or -not $terminalSettled -or $trace.CaptureFailures -ne 0 -or
        $trace.Pending -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0) {
        throw "The advisor battle must settle with all four capture counters zero before campaign continuation. Inspect $unityLog"
    }
    $nextRing = $BattleDistance + 2
    $expectedProfile = "$profile-before-ring$nextRing"
    $auditPath = Join-Path $profile 'campaign-audit.jsonl'
    if ($trace.NativeWon) {
        if (-not (Test-Path -LiteralPath $auditPath)) { throw "The victory did not reach the native campaign handoff. Inspect $unityLog" }
        $audit = @(Get-Content -LiteralPath $auditPath | ForEach-Object { $_ | ConvertFrom-Json })
        $live = @($audit | Where-Object kind -EQ 'battle-live-complete')
        $outcomes = @($audit | Where-Object kind -EQ 'battle-outcome')
        $checkpoints = @($audit | Where-Object kind -EQ 'checkpoint')
        if ($process.ExitCode -ne 0 -or $audit[-1].kind -ne 'complete' -or
            $live.Count -ne 1 -or $live[0].data.decisions -ne @($trace.RollingDecisions).Count -or
            $live[0].data.archive -cne 'full-battle.mt2f' -or
            $outcomes.Count -ne 1 -or $outcomes[0].data.won -ne $true -or $outcomes[0].data.distance -ne $BattleDistance -or
            $checkpoints.Count -ne 1 -or $checkpoints[0].data.ring -ne $nextRing -or
            $checkpoints[0].data.profile -ine $expectedProfile) {
            throw "Original campaign did not reach the verified BattleIntro for ring $nextRing. Inspect $auditPath"
        }
        $nextSave = Join-Path $expectedProfile 'saves/save-singlePlayer.json'
        $nextData = Get-Content -LiteralPath $nextSave -Raw | ConvertFrom-Json
        $nextBattles = @($nextData.completedBattles)
        if ((Get-FileHash -LiteralPath $nextSave -Algorithm SHA256).Hash -ine $checkpoints[0].data.sha256 -or
            $nextData.gameSequence -ne 6 -or $nextData.runState.distance -ne ($BattleDistance + 1) -or
            $nextData.runState.numBattlesCompleted -ne ($BattleDistance + 1) -or $nextData.wasDevCheatUsed -ne $false -or
            $nextData.id -cne $checkpointData.id -or $nextData.startingConditions.seed -ne $checkpointData.startingConditions.seed -or
            $nextData.startingConditions.ascensionLevel -ne $checkpointData.startingConditions.ascensionLevel -or
            $nextBattles.Count -ne ($BattleDistance + 1) -or $nextBattles[-1].battleIndex -ne $BattleDistance -or
            $nextBattles[-1].bossHPRemaining -ne 0 -or
            $nextBattles[-1].titanTrial -ne $checkpointData.runState.nodes[$BattleDistance].titanTrialEnabled) {
            throw "The native checkpoint did not preserve the run identity and the newly completed battle. Inspect $nextSave"
        }
        for ($index = 0; $index -lt $BattleDistance; $index++) {
            if (($nextBattles[$index] | ConvertTo-Json -Depth 10 -Compress) -cne ($inputBattles[$index] | ConvertTo-Json -Depth 10 -Compress)) {
                throw "The native checkpoint changed prior battle $index. Inspect $nextSave"
            }
        }
        $nextInputProfile = $expectedProfile
        Write-Output "CAMPAIGN-NEXT-PASS ring=$nextRing profile=$nextInputProfile"
    } else {
        if ((Test-Path -LiteralPath $auditPath) -or (Test-Path -LiteralPath $expectedProfile)) { throw 'A defeated battle unexpectedly entered campaign continuation.' }
        Write-Output 'CAMPAIGN-NEXT-SKIPPED native defeat'
    }
}
if ($PersistentMonsterHpCampaignContinuation) {
    $nextInputProfile = "$profile-before-ring2"
    $nextSave = Join-Path $nextInputProfile 'saves/save-singlePlayer.json'
    $receiptPath = Join-Path $nextInputProfile 'persistent-monster-hp-campaign-checkpoint.mt2f'
    $auditPath = Join-Path $profile 'campaign-audit.jsonl'
    if ($process.ExitCode -ne 0 -or $trace.NativeWon -ne $true -or -not $terminalSettled -or
        $trace.CaptureFailures -ne 0 -or $trace.Pending -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or
        -not (Test-Path -LiteralPath $nextSave -PathType Leaf) -or
        -not (Test-Path -LiteralPath $receiptPath -PathType Leaf) -or
        -not (Test-Path -LiteralPath $auditPath -PathType Leaf)) {
        throw "Original persistent HP campaign did not complete the Ring 2 checkpoint. Inspect $unityLog"
    }
    $audit = @(Get-Content -LiteralPath $auditPath | ForEach-Object { $_ | ConvertFrom-Json })
    $complete = @($audit | Where-Object kind -CEQ 'complete')
    $outcome = @($audit | Where-Object kind -CEQ 'battle-outcome')
    $checkpoint = @($audit | Where-Object kind -CEQ 'checkpoint')
    $saved = Get-Content -LiteralPath $nextSave -Raw | ConvertFrom-Json
    $ownerId = '4d5b56f1-65b8-4206-ace7-3629d623e0ec'
    $cardId = 'd14a50f3-728d-43e1-87f0-ef1b013f6678'
    $cardHealth = @($saved.deckState | Where-Object cardDataID -CEQ $cardId |
        ForEach-Object { [int]$_.cardModifiers.persistentHP })
    $saveHash = (Get-FileHash -LiteralPath $nextSave -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($audit[-1].kind -cne 'complete' -or $complete.Count -ne 1 -or $outcome.Count -ne 1 -or
        $outcome[0].data.won -ne $true -or $outcome[0].data.distance -ne 0 -or
        $checkpoint.Count -ne 1 -or $checkpoint[0].data.ring -ne 2 -or
        $checkpoint[0].data.sha256.ToLowerInvariant() -cne $saveHash -or
        $saved.gameSequence -ne 6 -or $saved.runState.distance -ne 1 -or
        $saved.runState.numBattlesCompleted -ne 1 -or @($saved.completedBattles).Count -ne 1 -or
        $saved.completedBattles[0].bossHPRemaining -ne 0 -or $saved.wasDevCheatUsed -ne $false -or
        @($saved.startingConditions.mutators | Where-Object { $_ -ceq $ownerId }).Count -ne 1 -or
        $cardHealth.Count -ne 2 -or @($cardHealth | Where-Object { $_ -gt 0 }).Count -ne 1 -or
        @($cardHealth | Where-Object { $_ -eq 0 }).Count -ne 1) {
        throw "The native Ring 2 save lacks one positive original Steward health value. Inspect $nextSave"
    }
    $receiptDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($receiptPath)
    try {
        $receipt = $receiptDocument.RootElement
        if ($receipt.GetProperty('Boundary').GetString() -cne 'OriginalPersistentMonsterHealthCampaignCheckpoint' -or
            [Guid]$receipt.GetProperty('GameModuleMvid').GetString() -ne $nativeModule -or
            $receipt.GetProperty('SaveSha256').GetString() -cne $saveHash -or
            $receipt.GetProperty('RunId').GetString() -cne $saved.id -or
            -not $receipt.GetProperty('DlcAvailable').GetBoolean() -or
            $receipt.GetProperty('PreEndTurnHealth').GetInt32() -lt ($cardHealth | Where-Object { $_ -gt 0 } | Select-Object -First 1) -or
            $receipt.GetProperty('SavedHealth').GetInt32() -ne ($cardHealth | Where-Object { $_ -gt 0 } | Select-Object -First 1) -or
            $receipt.GetProperty('EndOfBattleMatchedWrites').GetInt32() -ne 1) {
            throw 'The original post-victory writeback receipt differs from the saved campaign card.'
        }
        $requiredDlc = $receipt.GetProperty('RequiredDlc').GetString()
    } finally { $receiptDocument.Dispose() }
    Write-Output "NATIVE-PERSISTENT-HP-CAMPAIGN PASS profile=$nextInputProfile savedHp=$($cardHealth | Where-Object { $_ -gt 0 }) requiredDlc=$requiredDlc receipt=$receiptPath sha256=$((Get-FileHash -LiteralPath $receiptPath -Algorithm SHA256).Hash)"
}
if ($EquipmentBuff -and ($trace.ModifierScenario -ne 'equipment-buff' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'EQUIPMENT-PREPARED .*buff=True' -Quiet))) {
    throw 'Equipment buff scenario setup did not run.'
}
if (($CardEffectKill -or $CardEffectKillSubtype) -and ($trace.ModifierScenario -ne $(if ($CardEffectKillSubtype) { 'card-effect-kill-subtype' } else { 'card-effect-kill' }) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CARD-EFFECT-KILL-PREPARED native KillRandomUnit' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CARD-EFFECT-KILL-SUBTYPE-NATIVE .*result=true/false' -Quiet) -or
    ($CardEffectKillSubtype -and -not (Select-String -LiteralPath $unityLog -Pattern 'CARD-EFFECT-KILL-SUBTYPE-PLAY targets=.* result=supported' -Quiet)))) {
    throw 'CardEffectKill native setup did not run.'
}
if ($NullForwarding -and ($trace.ModifierScenario -ne 'null-forwarding' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'NULL-FORWARDING-PREPARED original=Cleave' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'NULL-FORWARDING-PLAY room=' -Quiet) -or
    -not (Select-String -LiteralPath (Join-Path $profile 'logfile.log') -Pattern 'Attacker Cleave dealing [1-9][0-9]* damage' -Quiet))) {
    throw 'Original Cleave did not deal damage in the native battle.'
}
if ($NullTriggers -and ($trace.ModifierScenario -ne 'null-triggers' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'NULL-TRIGGERS-PREPARED originals=' -Quiet) -or
    @(@('LunaCovenChamp1', 'LunaCovenChamp2') | Where-Object {
        -not (Select-String -LiteralPath $unityLog -Pattern "NULL-TRIGGERS-PLAY original=$_" -Quiet)
    }).Count -ne 0 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'NULL-TRIGGER-TEST actor=MonsterChampionLunaCoven1 targets=1 result=True' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'NULL-TRIGGER-TEST actor=MonsterChampionLunaCoven2 targets=0 result=False' -Quiet))) {
    throw 'Original null-trigger target tests did not run in the native battle.'
}
$nullOriginalKeys = if ($OriginalNullScourges) { @('ScourgeT2', 'ScourgeT3', 'Scourge_SoulSavior') } else { @('ScourgeT1', 'SelfPurgeBlight') }
$nullOriginalScenario = if ($OriginalNullScourges) { 'original-null-scourges' } else { 'null-targetless' }
if ($NullTargetless -and ($trace.ModifierScenario -ne $nullOriginalScenario -or
    -not (Select-String -LiteralPath $unityLog -Pattern ('NULL-TARGETLESS-PREPARED originals=' + ($nullOriginalKeys -join ',')) -Quiet) -or
    @($nullOriginalKeys | Where-Object {
        -not (Select-String -LiteralPath $unityLog -Pattern "NULL-TARGETLESS-PLAY original=$_ room=0" -Quiet) -or
        -not (Select-String -LiteralPath $unityLog -Pattern "NULL-TARGETLESS-TEST original=$_ targets=0 result=True" -Quiet)
    }).Count -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne $nullOriginalKeys.Count)) {
    throw 'Original targetless null effects did not resolve in the native battle.'
}
if ($OriginalTrample -and ($trace.ModifierScenario -ne 'original-trample' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'TRAMPLE-PREPARED original=Basher unit=MonsterBasher stacks=1' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'TRAMPLE-PLAY original=Basher room=0' -Quiet) -or
    -not (Select-String -LiteralPath (Join-Path $profile 'logfile.log') -Pattern 'Attacker .* dealing [1-9][0-9]* damage .* with damage type Trample' -Quiet))) {
    throw 'Original Basher did not deliver Trample damage in the native battle.'
}
if ($OriginalSpellShield -and ($trace.ModifierScenario -ne 'original-spell-shield' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'SPELL-SHIELD-PREPARED original=HordeT3_PureSouls stacks=2' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'SPELL-SHIELD-PLAY target=.* stacks=2 spell=' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'SPELL-SHIELD-PLAY target=.* stacks=1 spell=' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2)) {
    throw 'Original Pure Souls did not consume both Spell Shield stacks in the native battle.'
}
if ($ChooseDiscard -and ($trace.ModifierScenario -ne 'card-effect-choose-discard' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CHOOSE-DISCARD-AUTOSELECT card=\d+ cost=2' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 1)) {
    throw 'Original StarterScrap did not consume the selected cost-2 card in the native battle.'
}
if ($DevotionLateSpawnBattle -and ($trace.ModifierScenario -cne 'devotion-late-spawn-battle' -or
    -not $trace.DevotionLateSpawnBattle.Prepared -or $trace.DevotionLateSpawnBattle.CompletedControlPlays -ne 8 -or
    @($trace.Actions).Count -ne 8 -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    -not $trace.DevotionLateSpawnBattle.Gates.LiveContextUnchanged -or @($trace.DevotionLateSpawnBattle.Gates.Samples).Count -ne 20 -or
    @($trace.DevotionLateSpawnBattle.Records).Count -eq 0 -or
    @($trace.DevotionLateSpawnBattle.Records | Where-Object { -not $_.Completed -or $_.Error -or $_.Difference -or $_.UnsupportedReason }).Count -ne 0)) {
    throw 'Missing original late-spawn victory, eight inputs, native gates or complete callback comparisons.'
}
if ($ChainedRemoteQueue -and ($trace.ModifierScenario -cne 'chained-remote-queue' -or -not $trace.ChainedBattle.Prepared -or
    -not $trace.ChainedBattle.RemoteQueue -or $trace.ChainedBattle.CompletedControlPlays -ne 5 -or
    $trace.ChainedBattle.RemoteActivations -ne 3 -or @($trace.Actions).Count -ne 8 -or
    @($trace.ChainedBattle.Requests | Where-Object { -not $_.Completed }).Count -ne 0 -or
    @($trace.ChainedBattle.Propagations | Where-Object { -not $_.Completed }).Count -ne 0 -or
    @($trace.ChainedBattle.Requests | Where-Object { -not $_.Preview -and $_.Damage -eq 50 -and $_.Source.Health -eq 4 }).Count -eq 0 -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Missing complete remote-ability Chained victory and Bloodshed-before-propagation observations.'
}
if ($ChainedBattle -and ($trace.ModifierScenario -cne 'chained-battle' -or -not $trace.ChainedBattle.Prepared -or
    $trace.ChainedBattle.CompletedControlPlays -ne 13 -or @($trace.Actions).Count -ne 13 -or
    @($trace.ChainedBattle.Requests).Count -eq 0 -or
    @($trace.ChainedBattle.Requests | Where-Object { -not $_.Completed }).Count -ne 0 -or
    @($trace.ChainedBattle.Propagations | Where-Object { -not $_.Completed }).Count -ne 0 -or
    @($trace.ChainedBattle.Propagations | Where-Object { -not $_.Preview -and $_.Before.Health -eq 0 -and $_.After.Health -gt 0 }).Count -eq 0 -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Missing original chained owner victory, thirteen inputs, complete secondary damage or early Undying revival.'
}
if ($ChainedStatusCalibration -and ($trace.ModifierScenario -cne 'chained-status-calibration' -or
    -not $trace.ChainedStatusCalibration.Prepared -or -not $trace.ChainedStatusCalibration.Calibration.Completed -or
    -not $trace.ChainedStatusCalibration.Calibration.LiveContextUnchanged -or
    @($trace.ChainedStatusCalibration.Calibration.Tests).Count -ne 111 -or
    @($trace.ChainedStatusCalibration.Calibration.Requests).Count -ne 35 -or
    @($trace.ChainedStatusCalibration.Calibration.Requests | Where-Object { -not $_.Completed -or $null -ne $_.Difference }).Count -ne 0 -or
    @($trace.Actions).Count -ne 1 -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Missing restored chained status admission/raw-request calibration and baseline native victory.'
}
if ($CelebrateHealthBattle -and ($trace.ModifierScenario -cne 'celebrate-health-battle' -or
    -not $trace.CelebrateHealthBattle.Prepared -or $trace.CelebrateHealthBattle.CompletedControlPlays -ne 9 -or
    @($trace.Actions).Count -ne 9 -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    -not $trace.CelebrateHealthBattle.Calibration.Completed -or -not $trace.CelebrateHealthBattle.Calibration.LiveContextUnchanged -or
    @($trace.CelebrateHealthBattle.Calibration.Samples).Count -ne 48 -or
    @($trace.CelebrateHealthBattle.Calibration.Samples | Where-Object { -not $_.Completed -or $null -ne $_.Difference }).Count -ne 0 -or
    @($trace.OriginalEquipmentGrowthEncounterComplete).Count -ne 1 -or
    -not $trace.OriginalEquipmentGrowthEncounterComplete[0].Completed -or
    $null -eq $trace.OriginalEquipmentGrowthEncounterComplete[0].After)) {
    throw 'Missing celebrate-health victory, nine inputs or settled encounter-complete observation.'
}
if ($DamagedFloorEnergyBattle -and ($trace.ModifierScenario -cne 'damaged-floor-energy-battle' -or
    -not $trace.DamagedFloorEnergyBattle.Prepared -or $trace.DamagedFloorEnergyBattle.CompletedControlPlays -ne 8 -or
    @($trace.Actions).Count -ne 8 -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    -not $trace.DamagedFloorEnergyBattle.Calibration.Completed -or -not $trace.DamagedFloorEnergyBattle.Calibration.LiveContextUnchanged -or
    @($trace.DamagedFloorEnergyBattle.Calibration.Samples).Count -ne 20 -or
    @($trace.DamagedFloorEnergyBattle.Operations).Count -lt 2 -or
    @($trace.DamagedFloorEnergyBattle.Operations | Where-Object { -not $_.Completed -or $null -ne $_.Difference }).Count -ne 0)) {
    throw 'Missing damaged-floor energy victory, eight plays, restored native controls or complete timing callbacks.'
}
if ($TenaciousBattle -and ($trace.ModifierScenario -cne 'tenacious-battle' -or
    -not $trace.TenaciousBattle.Prepared -or $trace.TenaciousBattle.CompletedControlPlays -ne 11 -or
    @($trace.Actions).Count -ne 11 -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    -not $trace.TenaciousBattle.Calibration.Completed -or -not $trace.TenaciousBattle.Calibration.LiveContextUnchanged -or
    @($trace.TenaciousBattle.Calibration.Samples).Count -ne 58 -or
    @($trace.TenaciousBattle.Calibration.Admissions).Count -ne 4 -or
    @($trace.TenaciousBattle.Calibration.Admissions | Where-Object { -not $_.Completed -or $null -ne $_.Difference }).Count -ne 0)) {
    throw 'Missing original Tenacious victory, eleven plays, native stage matrix or restored complete state.'
}
if ($DevoteBattle -and ($trace.ModifierScenario -cne 'devote-battle' -or
    -not $trace.DevoteBattle.Prepared -or $null -ne $trace.DevoteBattle.Error -or $trace.DevoteBattle.Devotes -ne 14 -or
    @($trace.Actions).Count -ne 15 -or @($trace.Actions | Where-Object { $_.Action.Operation -ceq 'Devote' }).Count -ne 14 -or
    @($trace.DevoteBattle.Observations).Count -ne 28 -or @($trace.DevoteBattle.Gates).Count -ne 7 -or
    @($trace.DevoteBattle.Gates | Where-Object { $_.Yielded -or $null -ne $_.Difference }).Count -ne 0 -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Missing native Devote victory, fourteen complete tribute inputs, rejected no-op controls or full matching successors.'
}
if ($AdvisorDevoteObservation) {
    & (Join-Path $PSScriptRoot 'Check-AdvisorDevoteObservation.ps1') -Trace $trace `
        -Directory $trace.PlayerAdvisor.Overlay.DiagnosticHistory.Directory
}
if ($ZealHordeBattle -and ($trace.ModifierScenario -cne 'zeal-horde-battle' -or
    -not $trace.ZealHordeBattle.Prepared -or $trace.ZealHordeBattle.CompletedControlPlays -ne 5 -or
    @($trace.Actions).Count -ne 5 -or @($trace.Turns).Count -ne 7 -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Missing native Zeal/Horde victory, five actual inputs, settled effects or matching complete successors.'
}
if ($HordeMaximumBattle -and ($trace.ModifierScenario -cne 'horde-maximum-battle' -or
    -not $trace.HordeMaximumBattle.Prepared -or -not $trace.HordeMaximumBattle.MaximumHealth -or $trace.HordeMaximumBattle.CompletedControlPlays -ne 5 -or
    @($trace.Actions).Count -ne 5 -or @($trace.Turns).Count -ne 7 -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Missing native Horde maximum-health victory, five actual inputs, settled effects or matching complete successors.'
}
if ($LethalMaximumBattle -and ($trace.ModifierScenario -cne ('lethal-maximum-battle-' + $LethalMaximumBattle) -or
    -not $trace.LethalMaximumBattle.Prepared -or $trace.LethalMaximumBattle.CompletedControlPlays -ne 5 -or
    @($trace.Actions).Count -ne 5 -or @($trace.Turns).Count -ne 7 -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Missing native lethal maximum-health victory, five actual inputs, settled effects or matching complete successors.'
}
if ($RelentlessBattle) {
    $abandon = $RelentlessBattle -ceq 'Abandon'
    $dialogs = @($trace.RelentlessBattle.Dialogs)
    $invalidDialogs = $dialogs.Count -eq 0 -or @($dialogs | Where-Object { $_.CompletedRounds % 3 -ne 0 }).Count -ne 0
    if ($Planner -and $PlannerWholeBattle) {
        $plan = @($trace.PlannerRuns) | Select-Object -First 1
        $expected = @(for ($index = 0; $index -lt $plan.Steps.Count; $index++) {
            $before = if ($index -eq 0) { $plan.Root } else { $plan.Actual[$index - 1] }
            foreach ($choice in $plan.Steps[$index].RelentlessDecisions) {
                "$($before.Spawn.Turn)/$($choice.RoomIndex)/$($choice.CompletedRounds)/$($choice.Continue)"
            }
        })
        $observed = @($dialogs | ForEach-Object { "$($_.Turn)/$($_.RoomIndex)/$($_.CompletedRounds)/$($_.Continue)" })
        $invalidDialogs = $invalidDialogs -or -not $plan.Completed -or $expected.Count -eq 0 -or
            ($observed -join ',') -cne ($expected -join ',')
    } else {
        $invalidDialogs = $invalidDialogs -or @($dialogs | Where-Object { $_.Continue -eq $abandon }).Count -ne 0
    }
    if ($trace.ModifierScenario -cne ('relentless-battle-' + $RelentlessBattle.ToLowerInvariant()) -or
        -not $trace.RelentlessBattle.Prepared -or $trace.RelentlessBattle.Abandon -ne $abandon -or
        @($trace.Actions).Count -ne 1 -or @($trace.Turns).Count -ne 7 -or
        $invalidDialogs -or @($trace.RelentlessBattle.RoomStates).Count -lt 7 -or
        -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0) {
        throw 'Missing complete native Relentless policy, seven turns, observed dialogs/floor states or matching successors.'
    }
}
if ($FloorDamageBattle -and ($trace.ModifierScenario -cne 'floor-damage-battle' -or
    -not $trace.FloorDamageBattle.Prepared -or $trace.FloorDamageBattle.CompletedControlPlays -ne 12 -or
    @($trace.Actions).Count -ne 12 -or @($trace.FloorDamageBattle.Sweeps).Count -lt 5 -or
    @($trace.FloorDamageBattle.Sweeps | Where-Object { -not $_.Completed }).Count -ne 0 -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Missing original floor damage victory, scheduled inputs, completed native sweeps or matching full successors.'
}
if ($DevotionSpawnBattle -and ($trace.ModifierScenario -cne 'devotion-spawn-battle' -or
    -not $trace.DevotionSpawnBattle.Prepared -or $trace.DevotionSpawnBattle.CompletedControlPlays -ne 12 -or
    @($trace.Actions).Count -ne 12 -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    @($trace.RelicSpawnStatuses).Count -lt 3 -or @($trace.RelicSpawnStatuses | Where-Object {
        -not $_.Completed -or $_.Difference -or $_.UnsupportedQueueReason -or $null -eq $_.AfterTrain }).Count -ne 0)) {
    throw 'Missing original Devotion spawn battle, twelve inputs, settled victory or matching complete birth callbacks.'
}
if ($DevotionDamageBattle -and ($trace.ModifierScenario -cne 'devotion-damage-battle' -or
    -not $trace.DevotionDamageBattle.Prepared -or $trace.DevotionDamageBattle.CompletedControlPlays -ne 12 -or
    @($trace.Actions).Count -ne 12 -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    @($trace.DevotionDamageCallbacks).Count -eq 0 -or @($trace.DevotionDamageCallbacks | Where-Object {
        -not $_.Completed -or $_.CaptureError -or $_.Difference -or $_.UnsupportedReason -or $null -eq $_.Actual }).Count -ne 0)) {
    throw 'Missing original Devotion damage battle, twelve inputs, settled victory or complete matching callbacks.'
}
if ($DamageThresholdDrawBattle -and ($trace.ModifierScenario -cne 'damage-threshold-draw-battle' -or
    -not $trace.DamageThresholdDrawBattle.Prepared -or $trace.DamageThresholdDrawBattle.CompletedControlPlays -ne 9 -or
    @($trace.Actions).Count -ne 9 -or @($trace.DamageThresholdDrawCallbacks | Where-Object {
        $_.Actual.Cards.Hand.Count -gt $_.Before.Cards.Hand.Count }).Count -lt 3 -or
    @($trace.DamageThresholdDrawBattle.Transitions | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0 -or
    @($trace.DamageThresholdDrawBattle.Transitions | Where-Object { -not $_.Preview -and $_.Kind -eq 'OnHit' -and
        $_.GoldAfter - $_.GoldBefore -eq 10 }).Count -eq 0)) {
    throw 'Missing native threshold crossings/resets, nine authored inputs or executed double-Hit evidence.'
}
if ($DamageReactionBattle -and ($trace.ModifierScenario -cne 'damage-reaction-battle' -or
    -not $trace.DamageReactionBattle.Prepared -or $trace.DamageReactionBattle.CompletedControlPlays -ne 7 -or
    @($trace.DamageReactionBattle.Transitions | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0 -or
    @($trace.DamageReactionBattle.Transitions | Where-Object { -not $_.Preview }).Count -eq 0 -or
    @($trace.DamageReactionBattle.Transitions | Where-Object Preview).Count -eq 0)) {
    throw 'Damage reaction full-battle controls or callback evidence are incomplete.'
}
if ($OriginalDeathwishAttack -and ($trace.ModifierScenario -cne 'original-deathwish-attack' -or
    -not $trace.OriginalDeathwishAttack.Prepared -or $trace.OriginalDeathwishAttack.CompletedControlPlays -ne 7 -or
    @($trace.OriginalDeathwishAttack.Transitions | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0 -or
    @($trace.OriginalDeathwishAttack.Transitions | Where-Object { -not $_.Preview }).Count -eq 0 -or
    @($trace.OriginalDeathwishAttack.Transitions | Where-Object Preview).Count -eq 0)) {
    throw 'Original DeathwishAttack control plays or callback evidence are incomplete.'
}
if ($HalfHealthBattle -and ($trace.ModifierScenario -cne 'half-health-battle' -or
    -not $trace.HalfHealthBattle.Prepared -or $trace.HalfHealthBattle.CompletedControlPlays -ne 5 -or
    @($trace.HalfHealthBattle.Transitions | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0 -or
    @($trace.HalfHealthBattle.Transitions | Where-Object { -not $_.Preview }).Count -eq 0 -or
    @($trace.HalfHealthBattle.Transitions | Where-Object Preview).Count -eq 0)) {
    throw 'Half-health full-battle controls or real/preview callback evidence are incomplete.'
}
if ($ChooseDiscardOthers -and ($trace.ModifierScenario -ne 'card-effect-choose-discard-others' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CHOOSE-DISCARD-AUTOSELECT card=\d+ cost=2' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 1)) {
    throw 'Original FoundryLine did not preserve the selected cost-2 card in the native battle.'
}
if ($ChooseDiscardOthersPolicy -and ($trace.ModifierScenario -ne 'card-effect-choose-discard-others-policy' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CHOOSE-DISCARD-AUTOSELECT card=\d+ cost=2' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 1 -or $trace.Actions.Count -le 1)) {
    throw 'Original FoundryLine did not continue into the high-action native policy battle.'
}
if ($ChooseDiscardRefine -and ($trace.ModifierScenario -ne 'card-effect-choose-discard-refine' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CHOOSE-DISCARD-REFINE card=\d+ bonus=3' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CHOOSE-DISCARD-AUTOSELECT card=\d+ cost=2' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 1)) {
    throw 'Original FoundryLine did not consume the Refine-3 ScrapMetal card in the native battle.'
}
if ($ChooseDiscardPersistent -and ($trace.ModifierScenario -ne 'card-effect-choose-discard-persistent' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CHOOSE-DISCARD-REFINE card=\d+ bonus=3' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CHOOSE-DISCARD-AUTOSELECT card=\d+ cost=0' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 1)) {
    throw 'Original FoundryLine did not keep the Persistent ScrapMetal card in the native battle.'
}
if ($OriginalSmeltEmberRelic -or $OriginalSmeltEmberRelicZero -or $OriginalSmeltEmberRelicBulk) {
    $expectedScenario = if ($OriginalSmeltEmberRelicBulk) { 'original-smelt-ember-relic-bulk' } elseif ($OriginalSmeltEmberRelicZero) { 'original-smelt-ember-relic-zero' } else { 'original-smelt-ember-relic' }
    $first = @($trace.Actions)[0]
    $before = $first.Before.Spawn.Train.Context
    $after = $first.Actual.Spawn.Train.Context
    $smeltRelic = @($before.Relics | Where-Object DataId -EQ 'a034e00f-3a12-4c19-b626-4b8fd17c412a')
    $consumed = if ($OriginalSmeltEmberRelicBulk) { 4 } else { 1 }
    $cost = if ($OriginalSmeltEmberRelicBulk) { 3 } elseif ($OriginalSmeltEmberRelicZero) { 0 } else { 2 }
    if ($trace.ModifierScenario -ne $expectedScenario -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-SMELT-RELIC-ACQUIRED unchanged EmberFoundryCrucible additionalEmber=1' -Quiet) -or
        @($trace.Actions | Where-Object ScenarioAction).Count -ne 1 -or $smeltRelic.Count -ne 1 -or
        @($smeltRelic[0].ResourceEffects).Count -ne 1 -or $smeltRelic[0].ResourceEffects[0].Amount -ne 1 -or
        $after.QueryFrame.ForgePoints -ne ($before.QueryFrame.ForgePoints + $cost) -or
        $after.QueryFrame.Energy -ne ($before.QueryFrame.Energy - 1 + $cost + $consumed)) {
        throw 'Original EmberFoundryCrucible did not grant its expected per-card smelt Ember in native combat.'
    }
}
if ($OriginalTinkermasterMix -or $OriginalProgressPacemakerMix) {
    $progress = [bool] $OriginalProgressPacemakerMix
    $expectedScenario = if ($progress) { 'original-progress-pacemaker-mix' } else { 'original-tinkermaster-mix' }
    $expectedId = if ($progress) { '4446fd0c-f7c3-4a9d-96c3-bd12e4426a76' } else { 'db2193eb-a476-4cc4-9a26-2d0e35f46b74' }
    $draftLines = @(Select-String -LiteralPath $unityLog -Pattern 'MIX-DRAFT index=')
    $offerCounts = @($draftLines | ForEach-Object {
        if ($_.Line -match ' choices=(\S+) selected=') { $Matches[1].Split(',').Length } else { 0 }
    })
    $mixActions = @($trace.Actions | Where-Object { @($_.Action.MixSelections).Count -gt 0 })
    $owner = @(if ($mixActions.Count -gt 0) {
        $mixActions[0].Before.Spawn.Train.Context.Relics | Where-Object DataId -EQ $expectedId
    })
    $effect = if ($owner.Count -eq 1) { @($owner[0].ResourceEffects)[0] } else { $null }
    if ($trace.ModifierScenario -ne $expectedScenario -or
        -not (Select-String -LiteralPath $unityLog -Pattern "ORIGINAL-MIX-RELIC-ACQUIRED unchanged $(if ($progress) { 'ProgressPacemaker' } else { 'TinkermasterTools' })" -Quiet) -or
        $mixActions.Count -ne 2 -or $owner.Count -ne 1 -or $effect -eq $null -or
        $effect.ParamInt -ne $(if ($progress) { 0 } else { 1 }) -or
        $effect.ParamInt2 -ne $(if ($progress) { 1 } else { 0 }) -or
        $effect.ParamMinInt -ne $(if ($progress) { 2 } else { 0 }) -or
        $draftLines.Count -ne $(if ($progress) { 6 } else { 4 }) -or
        @($offerCounts | Where-Object { $_ -ne $(if ($progress) { 2 } else { 3 }) }).Count -gt 0 -or
        @($mixActions | Where-Object { @($_.Action.MixSelections).Count -ne $(if ($progress) { 3 } else { 2 }) }).Count -gt 0) {
        throw 'Original Mix relic did not produce the expected native draft amounts and repetitions.'
    }
}
if ($OriginalConserveEmber) {
    $conservation = @($trace.EnergyConservationQueries)
    $carried = @($conservation | Where-Object { $_.Completed -and -not $_.Preview -and $_.RemainingPlayerEnergy -gt 0 })
    $paid = @($trace.Actions | Where-Object { $_.Before.Energy -gt $_.Actual.Energy })
    if ($trace.ModifierScenario -ne 'original-conserve-ember-relic' -or
        $carried.Count -lt 2 -or $paid.Count -eq 0 -or
        @($conservation | Where-Object { -not $_.Completed -or $_.RemovedEnergy -ne 0 -or
            $_.PlayerEnergyBefore -ne $_.PlayerEnergyAfter }).Count -ne 0 -or
        @($trace.Turns | Where-Object { $_.Before.Spawn.Turn -lt 2 }).Count -lt 2) {
        throw 'Original ConserveEmber must preserve positive energy across turns and spend retained energy in a complete battle.'
    }
    Write-Output "NATIVE-CONSERVE-EMBER PASS: $($carried.Count) positive carry queries, $($paid.Count) paid plays."
}
if ($OriginalCardTypeCostRelic -or $CardTypeCostUpgradeOrder) {
    $plays = @($trace.Actions | Select-Object -First 2)
    $expectedIds = @('21038774-c0a4-413c-ab7e-27e458228e5f', '62cc5532-5fa0-4e66-9fec-85be573af359')
    $expectedCostScenario = if ($CardTypeCostUpgradeOrder -eq 'DiscountFirst') { 'card-type-cost-discount-first' } elseif ($CardTypeCostUpgradeOrder -eq 'UpgradeFirst') { 'card-type-cost-upgrade-first' } else { 'original-card-type-cost-relic' }
    if ($trace.ModifierScenario -ne $expectedCostScenario -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CARD-TYPE-COST-ACQUIRED unchanged CheaperBlightScourge Blight=-99 Junk=-99' -Quiet) -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CARD-TYPE-COST-PREPARED blight=\d+ cost=0 junk=\d+ cost=0' -Quiet) -or
        $plays.Count -ne 2 -or @($trace.RelicCardModifiers).Count -lt 10) {
        throw 'Original CheaperBlightScourge native setup or manager evidence is missing.'
    }
    if ($CardTypeCostUpgradeOrder) {
        $blightResets = @($trace.RelicCardModifiers | Where-Object { $_.ResetTemporary -and $_.Before.DataId -eq $expectedIds[0] })
        $expectedMarkerCount = if ($CardTypeCostUpgradeOrder -eq 'DiscountFirst') { 1 } else { 0 }
        if ($blightResets.Count -eq 0 -or @($blightResets | Where-Object {
            @($_.Actual.Temporary.Upgrades | Where-Object DataId -EQ 'fc119000-0000-4000-8000-000000000191').Count -ne $expectedMarkerCount
        }).Count -gt 0) { throw 'Native cost/upgrade ordering did not produce the expected marker acceptance.' }
        Write-Output "NATIVE-CARD-TYPE-COST-ORDER PASS: $CardTypeCostUpgradeOrder resets=$($blightResets.Count) markerCount=$expectedMarkerCount."
    }
    for ($index = 0; $index -lt 2; $index++) {
        $play = $plays[$index]
        $card = @($play.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $play.Action.CardInstanceId)
        if (-not $play.ScenarioAction -or $card.Count -ne 1 -or $card[0].DataId -ne $expectedIds[$index] -or
            $play.Before.Energy -ne $play.Actual.Energy) {
            throw 'Original Blight/Junk cards did not play free in their expected order.'
        }
    }
}
if ($RemoveAllStatusEffects -and ($trace.Schema -ne 164 -or $trace.ModifierScenario -ne 'remove-all-status-effects' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'REMOVE-ALL-STATUS-SEEDED card=.* hidden=' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'REMOVE-ALL-STATUS-FULL-PLAY supported=True' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'REMOVE-ALL-STATUS-HALF-PLAY supported=True' -Quiet) -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 2)) {
    throw 'Native remove-all status effects did not exercise both full and half removal.'
}
if ($DragonHoard -and ($trace.Schema -ne 162 -or $trace.ModifierScenario -ne 'dragon-hoard' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'DRAGON-HOARD-PREPARED native Alchemy start=2 cap=' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'DRAGON-HOARD-CANDIDATE supported=True before=2 after=4' -Quiet) -or
    @($trace.Actions).Count -eq 0)) {
    throw "Dragon's Hoard native setup did not complete a supported Alchemy play."
}
if ($TrainHeal -and ($trace.ModifierScenario -ne 'train-heal' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'TRAIN-HEAL-PREPARED PayOff card=.* hoard=2' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'TRAIN-HEAL-CANDIDATE supported=True before=\d+ after=\d+' -Quiet) -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 1)) {
    throw 'Native PayOff train-heal action was not captured.'
}
if ($Overheal -and ($trace.ModifierScenario -ne 'overheal' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'OVERHEAL-PREPARED steward=\d+ tidal=\d+ fae=\d+' -Quiet) -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 2)) {
    throw 'Original room and targeted overheal actions were not captured.'
}
if ($Corruption -and ($trace.ModifierScenario -ne 'corruption' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CORRUPTION-PREPARED steward=\d+ unearthed=\d+ echoes=\d+ room=0 current=\d+ max=\d+' -Quiet) -or
    @(Select-String -LiteralPath $unityLog -Pattern 'CORRUPTION-CANDIDATE spell=\d+ supported=True current=\d+->\d+ max=\d+->\d+').Count -ne 2 -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 2)) {
    throw 'Original Unearthed Remains and Echoes of the Past actions were not captured.'
}
if ($CorruptionUnitTrigger) {
    $healedActions = @($trace.Actions | Where-Object {
        $entry = $_
        $before = $entry.Before.Spawn.Train
        $after = $entry.Actual.Spawn.Train
        $card = @($before.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId)
        $oldUnit = @($before.Rooms.Units | Where-Object AssetKey -EQ 'MonsterGlugsider')
        $newUnit = @($after.Rooms.Units | Where-Object Id -EQ $oldUnit[0].Id)
        $oldRoom = @($before.Context.RoomCapacities | Where-Object RoomIndex -EQ 0)
        $newRoom = @($after.Context.RoomCapacities | Where-Object RoomIndex -EQ 0)
        $card.Count -eq 1 -and $card[0].DataId -eq '17fb5276-2311-44c9-b662-b73581d9af56' -and
            $oldUnit.Count -eq 1 -and $newUnit.Count -eq 1 -and
            $oldUnit[0].Health -gt 0 -and $oldUnit[0].Health -lt $oldUnit[0].MaxHealth -and
            $newUnit[0].Health -eq [Math]::Min($oldUnit[0].MaxHealth, $oldUnit[0].Health + 10) -and
            $oldRoom.Count -eq 1 -and $newRoom.Count -eq 1 -and
            $oldRoom[0].Corruption -eq 0 -and $newRoom[0].Corruption -eq 1 -and
            $newRoom[0].MaxCorruption -eq ($oldRoom[0].MaxCorruption + 1)
    })
    if ($trace.ModifierScenario -ne 'corruption-unit-trigger' -or $healedActions.Count -ne 1 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'CORRUPTION-UNIT-DEFINITION cost=1 hp=100 heal=10' -Quiet)) {
        throw 'Original wounded Glugsider did not heal on the Unearthed Remains corruption addition.'
    }
    Write-Output 'NATIVE-CORRUPTION-UNIT-TRIGGER PASS: wounded original Glugsider healed on corruption addition.'
}
if ($CorruptionCarverTrigger) {
    $carverActions = @($trace.Actions | Where-Object { $_.ScenarioAction })
    $upgradedActions = @($carverActions | Where-Object {
        $entry = $_
        $before = $entry.Before.Spawn.Train
        $after = $entry.Actual.Spawn.Train
        $card = @($before.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId)
        $oldUnit = @($before.Rooms.Units | Where-Object AssetKey -EQ 'MonsterShardsoulCarver')
        if ($card.Count -ne 1 -or $oldUnit.Count -ne 1) { return $false }
        $newUnit = @($after.Rooms.Units | Where-Object Id -EQ $oldUnit[0].Id)
        if ($newUnit.Count -ne 1) { return $false }
        $oldArmor = @($oldUnit[0].Statuses | Where-Object Id -EQ 'armor')
        $newArmor = @($newUnit[0].Statuses | Where-Object Id -EQ 'armor')
        $oldStacks = if ($oldArmor.Count -eq 0) { 0 } else { $oldArmor[0].Stacks }
        $added = @($newUnit[0].Modifiers.Upgrades | Where-Object { $_.DataId -notin @($oldUnit[0].Modifiers.Upgrades.DataId) })
        $card[0].DataId -eq '17fb5276-2311-44c9-b662-b73581d9af56' -and
            $newUnit[0].BaseAttack -eq ($oldUnit[0].BaseAttack + 3) -and
            $newArmor.Count -eq 1 -and $newArmor[0].Stacks -eq ($oldStacks + 3) -and
            $added.Count -eq 1 -and $added[0].Stats.Damage -eq 3
    })
    if ($trace.ModifierScenario -ne 'corruption-carver-trigger' -or
        $carverActions.Count -ne 2 -or $upgradedActions.Count -ne 1 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'CORRUPTION-CARVER-DEFINITION cost=1 attack=20 hp=30 upgrade=Plus3Attack armor=3' -Quiet)) {
        throw 'Original Shardsoul Carver did not receive its corruption-triggered attack upgrade and Armor.'
    }
    Write-Output 'NATIVE-CORRUPTION-CARVER-TRIGGER PASS: original Carver gained temporary +3 attack and +3 Armor.'
}
if ($CorruptionKeeperTrigger -and -not $TowerCorruptionCallbacks) {
    $keeperActions = @($trace.Actions | Where-Object { $_.ScenarioAction })
    $roomUpgrade = @($keeperActions | Where-Object {
        $entry = $_
        $before = $entry.Before.Spawn.Train
        $after = $entry.Actual.Spawn.Train
        $card = @($before.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId)
        $keeper = @($before.Rooms.Units | Where-Object AssetKey -EQ 'MonsterKeeperOfEchoes')
        $teammate = @($before.Rooms.Units | Where-Object { $_.AssetKey -like 'TrainSteward*' })
        if ($card.Count -ne 1 -or $keeper.Count -ne 1 -or $teammate.Count -ne 1) { return $false }
        $trigger = @($keeper[0].Triggers | Where-Object Kind -EQ 'CorruptionAdded')
        if ($trigger.Count -ne 1) { return $false }
        $upgradeId = $trigger[0].Effects[0].UnitUpgrade.Upgrade.DataId
        if (-not $upgradeId) { return $false }
        $oldUnits = @($keeper[0], $teammate[0])
        $newUnits = @($oldUnits | ForEach-Object {
            $id = $_.Id
            $after.Rooms.Units | Where-Object Id -EQ $id
        })
        $card[0].DataId -eq '17fb5276-2311-44c9-b662-b73581d9af56' -and
            $newUnits.Count -eq 2 -and
            @($oldUnits | Where-Object { @($_.Modifiers.Upgrades | Where-Object DataId -EQ $upgradeId).Count -ne 0 }).Count -eq 0 -and
            @($newUnits | Where-Object { @($_.Modifiers.Upgrades | Where-Object DataId -EQ $upgradeId).Count -ne 1 }).Count -eq 0
    })
    if ($trace.ModifierScenario -ne 'corruption-keeper-trigger' -or
        $keeperActions.Count -ne 2 -or $roomUpgrade.Count -ne 1 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'CORRUPTION-KEEPER-DEFINITION cost=2 attack=5 hp=20 upgrade=WurmTransfuserTrigger' -Quiet)) {
        throw 'Original Keeper of Echoes did not upgrade both same-room units on corruption addition.'
    }
    Write-Output 'NATIVE-CORRUPTION-KEEPER-TRIGGER PASS: original Keeper upgraded itself and Train Steward.'
}
if ($CorruptionRelicTrigger) {
    $relicActions = @($trace.Actions | Where-Object ScenarioAction)
    $poisonActions = @($relicActions | Where-Object {
        $entry = $_
        $before = $entry.Before.Spawn.Train
        $after = $entry.Actual.Spawn.Train
        $card = @($before.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId)
        $oldRoom = @($before.Rooms | Where-Object RoomIndex -EQ 0)
        $newRoom = @($after.Rooms | Where-Object RoomIndex -EQ 0)
        if ($card.Count -ne 1 -or $oldRoom.Count -ne 1 -or $newRoom.Count -ne 1 -or
            $card[0].DataId -ne '17fb5276-2311-44c9-b662-b73581d9af56') { return $false }
        $oldEnemies = @($oldRoom[0].Units | Where-Object Team -EQ 0)
        $newEnemies = @($newRoom[0].Units | Where-Object Team -EQ 0)
        $oldPoison = 0
        $newPoison = 0
        foreach ($unit in $oldEnemies) {
            foreach ($status in $unit.Statuses) { if ($status.Id -eq 'corrupt_poison') { $oldPoison += $status.Stacks } }
        }
        foreach ($unit in $newEnemies) {
            foreach ($status in $unit.Statuses) { if ($status.Id -eq 'corrupt_poison') { $newPoison += $status.Stacks } }
        }
        $oldEnemies.Count -ge 2 -and $newEnemies.Count -eq $oldEnemies.Count -and
            $newPoison -eq ($oldPoison + 2) -and
            @($before.Context.Relics | Where-Object DataId -EQ 'f302d4a1-13ba-4907-a26d-f0d8eead6f2e').Count -eq 1 -and
            @($before.Context.RoomCapacities | Where-Object RoomIndex -EQ 0)[0].Corruption -eq 0 -and
            @($after.Context.RoomCapacities | Where-Object RoomIndex -EQ 0)[0].Corruption -eq 1
    })
    if ($trace.ModifierScenario -ne 'corruption-relic-trigger' -or $relicActions.Count -ne 2 -or
        $poisonActions.Count -ne 1 -or -not (Select-String -LiteralPath $unityLog -Pattern 'CORRUPTION-RELIC-ACQUIRED unchanged DamageOnCorruptPlay' -Quiet)) {
        throw 'Original DamageOnCorruptPlay did not add two total corrupt_poison stacks to room enemies.'
    }
    Write-Output 'NATIVE-CORRUPTION-RELIC-TRIGGER PASS: original relic added two corrupt_poison stacks to room enemies.'
}
if ($PermanentCorruption -and ($trace.ModifierScenario -ne 'permanent-corruption' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'PERMANENT-CORRUPTION-PREPARED card=\d+ room=0 current=\d+ max=\d+ permanent=\d+' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'PERMANENT-CORRUPTION-CANDIDATE supported=True current=\d+->\d+ permanent=\d+->\d+' -Quiet) -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 1)) {
    throw 'Original Eternal Kinstone action was not captured.'
}
if ($MoonPhaseCard -and ($trace.ModifierScenario -ne 'moon-phase-card' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'MOON-PHASE-CARD-PREPARED steward=\d+ moonrise=\d+ phase=New tracking=True' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'MOON-PHASE-CARD-CANDIDATE supported=True phase=New->Full energy=\d+->\d+ fullmoon=1' -Quiet) -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 1)) {
    throw 'Original Moonrise phase-shift action was not captured.'
}
if ($MoonPhaseAdvance -and ($trace.ModifierScenario -ne 'moon-phase-advance' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'MOON-PHASE-ADVANCE-PREPARED steward=\d+ moonrise=\d+ fae=\d+ phase=New tracking=True' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'MOON-PHASE-ADVANCE-CANDIDATE supported=True phase=Full->New newmoon=1' -Quiet) -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 1)) {
    throw 'Original Fae Meddler moon-phase advance was not captured.'
}
if ($MoonPhaseCallbacks -and ($trace.ModifierScenario -ne 'moon-phase-callbacks' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'MOON-PHASE-CALLBACKS-PREPARED acolyte=\d+ moonrise=\d+ fae=\d+ phase=New tracking=True' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'MOON-PHASE-CALLBACKS-CANDIDATE supported=True phase=Full->New' -Quiet) -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 1)) {
    throw 'Original Selene Acolyte moon-phase callbacks were not captured.'
}
if ($ConditionalNoPlayerStatus -and ($trace.ModifierScenario -ne 'conditional-no-player-status' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'NO-PLAYER-STATUS-PREPARED original=R4_Heavy_ArmorIfUnblocked_Ver2 firstWaveGroups=\d+' -Quiet))) {
    throw 'Original conditional Armor enemy was not prepared.'
}
if ($SelfAttackStatus -and ($trace.ModifierScenario -ne 'self-attack-status' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'SELF-ATTACK-STATUS-PREPARED original=MonsterWeldling firstWaveGroups=\d+' -Quiet))) {
    throw 'Original Weldling status enemy was not prepared.'
}
if ($ConditionalPyreDamage -and ($trace.ModifierScenario -ne 'conditional-pyre-damage' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CONDITIONAL-PYRE-DAMAGE-PREPARED original=HeavyT3_PyreDamageIfUnblocked firstWaveGroups=\d+' -Quiet))) {
    throw 'Original conditional Pyre damage enemy was not prepared.'
}
if ($ConditionalPyreLethal -and ($trace.ModifierScenario -ne 'conditional-pyre-damage-lethal' -or
    $trace.NativeWon -or @($trace.Turns).Count -ne 2 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'CONDITIONAL-PYRE-DAMAGE-PREPARED original=HeavyT3_PyreDamageIfUnblocked firstWaveGroups=\d+' -Quiet))) {
    throw 'Original conditional Pyre lethal boundary was not captured.'
}
if ($TrainHealPerEmberX -and ($trace.ModifierScenario -ne 'train-heal-per-ember-x' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'EMBER-TRAIN-HEAL-X-PREPARED original upgrade; two original Stewards, two original Vent cards with \+2 X; Pyre missing 12 HP.' -Quiet))) {
    throw 'Original X-cost Pyre healing controls were not prepared.'
}
if ($SoulSiphon -and ($trace.ModifierScenario -ne 'soul-siphon' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'SOUL-SIPHON-STATUS stage=' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'SOUL-SIPHON-CANDIDATE supported=True current=\d+->\d+ scorch=1' -Quiet) -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 1)) {
    throw 'Original Soul Siphon action or Scorch status was not captured.'
}
if ($StatusUpgrade -and ($trace.ModifierScenario -ne 'status-upgrade' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'STATUS-UPGRADE-PREPARED originalAbility=.* blessing=2' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'STATUS-UPGRADE-ABILITY supported=True' -Quiet) -or
    @($trace.Actions | Where-Object { $_.ScenarioAction }).Count -ne 1)) {
    throw 'Original Solgard status-upgrade ability was not captured.'
}
if (($CardRecursion -or $CardRecursionDiscard -or $CardRecursionChoose -or $CardRecursionChooseToHand -or $CardRecursionChooseFilter -or $CardRecursionUpgrade -or $CardRecursionUpgradeToHand -or $CardRecursionUpgradeChoose -or $CardRecursionUpgradeFilterChoose -or $CardRecursionUpgradeReplacementChoose) -and ($trace.ModifierScenario -ne $(if ($CardRecursionDiscard) { 'card-effect-recursion-discard-choice' } elseif ($CardRecursionUpgradeReplacementChoose) { 'card-effect-recursion-upgrade-replacement-choice' } elseif ($CardRecursionUpgradeFilterChoose) { 'card-effect-recursion-upgrade-filter-choice' } elseif ($CardRecursionUpgradeChoose) { 'card-effect-recursion-upgrade-choice' } elseif ($CardRecursionUpgradeToHand) { 'card-effect-recursion-upgrade-hand' } elseif ($CardRecursionUpgrade) { 'card-effect-recursion-upgrade' } elseif ($CardRecursionChooseFilter) { 'card-effect-recursion-filter-choice' } elseif ($CardRecursionChooseToHand) { 'card-effect-recursion-choose-to-hand' } elseif ($CardRecursionChoose) { 'card-effect-recursion-choice' } else { 'card-effect-recursion' }) -or
    -not (Select-String -LiteralPath $unityLog -Pattern $(if ($CardRecursionDiscard) { 'CARD-RECURSION-PREPARED WurmkinEtchings discardSpellCopies=6 .*selection=ChooseToHand from Discard' } elseif ($CardRecursionUpgradeReplacementChoose) { 'CARD-RECURSION-PREPARED WurmkinEtchings exhaustedSpellCopies=6 .*temporaryUpgrade=\+3Damage replaces=PojuRecursionPriorUpgrade' } elseif ($CardRecursionUpgradeFilterChoose) { 'CARD-RECURSION-PREPARED WurmkinEtchings exhaustedSpellCopies=5 excludedCandidates=1 totalCandidates=6 .*temporaryUpgrade=\+3Damage' } elseif ($CardRecursionChooseFilter) { 'CARD-RECURSION-PREPARED WurmkinEtchings exhaustedSpellCopies=5 excludedCandidates=1 totalCandidates=6' } elseif ($CardRecursionUpgradeToHand) { 'CARD-RECURSION-PREPARED WurmkinEtchings exhaustedSpellCopies=6 .*temporaryUpgrade=\+3Damage requiresRoomInHand=True disallowOverflowToDrawPile=True hand=\d+/\d+ handFillers=\d+' } elseif ($CardRecursionUpgrade -or $CardRecursionUpgradeChoose) { 'CARD-RECURSION-PREPARED WurmkinEtchings exhaustedSpellCopies=6 .*temporaryUpgrade=\+3Damage' } else { 'CARD-RECURSION-PREPARED WurmkinEtchings exhaustedSpellCopies=6' }) -Quiet))) {
    throw 'Card recursion native setup did not run.'
}
if (($CardRecursionDiscard -or $CardRecursionChoose -or $CardRecursionChooseToHand -or $CardRecursionChooseFilter -or $CardRecursionUpgradeChoose -or $CardRecursionUpgradeFilterChoose -or $CardRecursionUpgradeReplacementChoose) -and -not (Select-String -LiteralPath $unityLog -Pattern 'CARD-RECURSION-CHOOSE-AUTOSELECT card=' -Quiet)) {
    throw 'Card recursion did not complete its native chosen-card interaction.'
}
if ($SpawnOrStatus -and ($trace.ModifierScenario -ne 'spawn-or-status' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ABILITY-ACTIVATION-PREPARED .*spawnOrStatus=True' -Quiet) -or
    @($trace.Actions | Where-Object { $_.Action.ActivatorUnitId -gt 0 }).Count -eq 0)) {
    throw 'Spawn-or-status native setup or ability activation did not run.'
}
if ($Mageblade) {
    $magebladeProof = @(
        foreach ($stage in $trace.Stages) {
            if ($null -eq $stage.Actual -or $null -eq $stage.Actual.Context) { continue }
            foreach ($unit in $stage.Actual.Units) {
                $magebladeStatuses = @($unit.Statuses | Where-Object { $_.Id -eq 'mageblade' -and $_.Stacks -gt 0 })
                $power = @($stage.Actual.Context.MagicPower | Where-Object {
                    $_.RoomIndex -eq $stage.Actual.RoomIndex -and $_.Team -eq 1 -and $_.Value -gt 0
                })
                if ($magebladeStatuses.Count -gt 0 -and $unit.Modifiers.MagebladeDamagePerMagicPower -gt 0 -and $power.Count -gt 0) {
                    [pscustomobject]@{ Room = $stage.Actual.RoomIndex; Stacks = $magebladeStatuses[0].Stacks; Power = $power[0].Value; Cache = $unit.Modifiers.MagebladeDamagePerMagicPower }
                }
            }
        }
    )
    if ($trace.Schema -ne 127 -or $trace.ModifierScenario -ne 'mageblade' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'MAGEBLADE-PREPARED' -Quiet) -or $magebladeProof.Count -eq 0) {
        throw 'Mageblade native battle did not capture a cached Mageblade unit in a positive-magic-power room.'
    }
    Write-Output "MAGEBLADE-NATIVE-CAPTURE PASS: $($magebladeProof.Count) stages with stacks=$($magebladeProof[0].Stacks), roomPower=$($magebladeProof[0].Power), cachedCoefficient=$($magebladeProof[0].Cache)."
}
if ($OriginalCardPlayMagicPower -and ($trace.Schema -ne 128 -or
    $trace.ModifierScenario -ne 'original-card-play-magic-power' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CARD-PLAY-MAGIC-POWER-ACQUIRED unchanged relic=' -Quiet) -or
    @($trace.Actions).Count -eq 0)) {
    throw 'Original card-play magic-power relic was not exercised in the expected full-battle capture.'
}
if ($OriginalTwoChargesOnCardConsumed -and (
    $trace.Schema -ne 195 -or
    -not $trace.OriginalTwoChargesOnCardConsumedPrepared -or
    $trace.ModifierScenario -ne 'original-two-charges-on-card-consumed' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-TWO-CHARGES-ACQUIRED unchanged relic=2ChargesOnCardConsumed' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-TWO-CHARGES-PREPARED carrier=' -Quiet) -or
    $trace.OriginalTwoChargesOnCardConsumedCoverage.Error -or
    -not $trace.OriginalTwoChargesOnCardConsumedCoverage.ControlCompleted -or
    -not $trace.OriginalTwoChargesOnCardConsumedCoverage.CarrierCompleted -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2)) {
    throw 'Original 2ChargesOnCardConsumed failed its non-Exhaust control or corruption positive in the expected full-battle capture.'
}
if ($OriginalChanceForSpellWeakness -and (
    $trace.Schema -ne 196 -or
    -not $trace.OriginalChanceForSpellWeaknessPrepared -or
    $trace.ModifierScenario -ne 'original-chance-for-spell-weakness' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CHANCE-SPELL-WEAKNESS-ACQUIRED unchanged owner' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CHANCE-SPELL-WEAKNESS-PREPARED unchanged 50% owner' -Quiet) -or
    @($trace.RelicAfterSpawnChanceTests | Where-Object { $_.Trigger -eq 'AfterSpawnEnchant' -and $_.Team -eq 'Heroes' -and -not $_.IsDestroyed -and -not $_.Untouchable }).Count -lt 2 -or
    @($trace.RelicAfterSpawnChanceTests | Where-Object { $_.Trigger -eq 'AfterSpawnEnchant' -and $_.Team -eq 'Heroes' -and -not $_.IsDestroyed -and -not $_.Untouchable -and $_.Result }).Count -eq 0 -or
    @($trace.RelicAfterSpawnChanceTests | Where-Object { $_.Trigger -eq 'AfterSpawnEnchant' -and $_.Team -eq 'Heroes' -and -not $_.IsDestroyed -and -not $_.Untouchable -and -not $_.Result }).Count -eq 0 -or
    @($trace.RelicAfterSpawnChanceApplications | Where-Object { -not $_.Completed -or $_.SpellWeaknessAfter -ne ($_.SpellWeaknessBefore + 1) }).Count -gt 0)) {
    throw 'ChanceForSpellWeakness lacks its unchanged owner, natural hit/miss rolls or completed +1 status applications.'
}
if ($OriginalChanceToCleanse -and (
    $trace.Schema -ne 198 -or
    -not $trace.OriginalChanceToCleansePrepared -or
    $trace.ModifierScenario -ne 'original-chance-to-cleanse' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CHANCE-TO-CLEANSE-ACQUIRED unchanged owner' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CHANCE-TO-CLEANSE-PREPARED unchanged 50% owner' -Quiet) -or
    @($trace.RelicAfterSpawnChanceTests | Where-Object { $_.Trigger -eq 'AfterSpawnEnchant' -and $_.Team -eq 'Heroes' -and -not $_.IsDestroyed -and -not $_.Untouchable }).Count -lt 2 -or
    @($trace.RelicAfterSpawnChanceTests | Where-Object { $_.Trigger -eq 'AfterSpawnEnchant' -and $_.Team -eq 'Heroes' -and -not $_.IsDestroyed -and -not $_.Untouchable -and $_.Result }).Count -eq 0 -or
    @($trace.RelicAfterSpawnChanceTests | Where-Object { $_.Trigger -eq 'AfterSpawnEnchant' -and $_.Team -eq 'Heroes' -and -not $_.IsDestroyed -and -not $_.Untouchable -and -not $_.Result }).Count -eq 0 -or
    @($trace.RelicAfterSpawnChanceApplications | Where-Object { -not $_.Completed }).Count -gt 0)) {
    throw 'ChanceToCleanse lacks its unchanged owner, natural 50% hit/miss rolls or completed native applications.'
}
if ($OriginalExtraFeedTrigger -and (
    $trace.Schema -ne 199 -or
    -not $trace.OriginalExtraFeedTriggerPrepared -or
    $trace.ModifierScenario -ne 'original-extra-feed-trigger' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-EXTRA-FEED-TRIGGER-ACQUIRED unchanged owner' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-EXTRA-FEED-TRIGGER-PREPARED owner unchanged' -Quiet) -or
    $trace.OriginalExtraFeedTriggerEvidence.PlayerUnitId -eq 0 -or
    $trace.OriginalExtraFeedTriggerEvidence.PlayerOnFeedCount -ne 2 -or
    $trace.OriginalExtraFeedTriggerEvidence.PlayerOnDeathCount -ne 1
)) {
    throw 'ExtraFeedTrigger lacks its unchanged owner or native OnFeed/OnDeath count controls.'
}
if ($OriginalSummonWithAvarice -and (
    $trace.Schema -ne 197 -or
    -not $trace.OriginalSummonWithAvaricePrepared -or
    $trace.ModifierScenario -ne 'original-summon-with-avarice' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-SUMMON-AVARICE-ACQUIRED unchanged owner' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-SUMMON-AVARICE-PREPARED unchanged Monster-only owner' -Quiet) -or
    @($trace.RelicSpawnStatuses).Count -eq 0
)) {
    throw 'SummonWithAvarice lacks its unchanged owner, prepared spawn capture or natural character-birth witnesses.'
}
if ($OriginalCardDrawOnCardPlay -and ($trace.Schema -ne 160 -or
    $trace.ModifierScenario -ne 'original-card-draw-on-card-play' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CARD-DRAW-RELICS-ACQUIRED unchanged relics=' -Quiet) -or
    @($trace.Actions).Count -eq 0)) {
    throw 'Original card-draw-on-play relic was not exercised in the expected full-battle capture.'
}
if ($OriginalCarriageJack -and (
    $trace.Schema -ne 165 -or
    -not $trace.OriginalCarriageJackPrepared -or
    $trace.ModifierScenario -ne 'original-carriage-jack' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CARRIAGE-JACK-ACQUIRED unchanged relic=CarriageJack' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CARRIAGE-JACK-PREPARED attachment=IncreaseRoomCapacity' -Quiet) -or
    $trace.OriginalCarriageJackCoverage.Error -or
    -not $trace.OriginalCarriageJackCoverage.NormalCompleted -or
    -not $trace.OriginalCarriageJackCoverage.AttachmentCompleted -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2)) {
    throw 'Original CarriageJack failed its ordinary-card and room-attachment controls in the expected full-battle capture.'
}
if ($OriginalFirstRoomAttachment -and (
    $trace.Schema -ne 167 -or
    -not $trace.OriginalFirstRoomAttachmentPrepared -or
    $trace.ModifierScenario -ne 'original-first-room-attachment' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-FIRST-ROOM-ATTACHMENT-ACQUIRED unchanged relic=FirstRoomCardOnAllFloors' -Quiet) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-FIRST-ROOM-ATTACHMENT-PREPARED card=IncreaseRoomCapacity' -Quiet) -or
    $trace.OriginalFirstRoomAttachmentCoverage.Error -or
    -not $trace.OriginalFirstRoomAttachmentCoverage.NormalCompleted -or
    -not $trace.OriginalFirstRoomAttachmentCoverage.FirstAttachmentCompleted -or
    -not $trace.OriginalFirstRoomAttachmentCoverage.SecondAttachmentCompleted -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 3)) {
    throw 'Original FirstRoomCardOnAllFloors failed its negative, first-attachment and later-attachment controls in the expected full-battle capture.'
}
if ($OriginalStartRoomAttachment -or $OriginalStartRoomAttachmentFloor2 -or $OriginalStartRoomAttachmentFloor3) {
    $expectedStartRoomSchema = if ($OriginalStartRoomAttachmentFloor3) { 187 } elseif ($OriginalStartRoomAttachmentFloor2) { 186 } else { 168 }
    $expectedStartRoomModifier = if ($OriginalStartRoomAttachmentFloor3) { 'original-start-room-attachment-floor3' } elseif ($OriginalStartRoomAttachmentFloor2) { 'original-start-room-attachment-floor2' } else { 'original-start-room-attachment' }
    $expectedStartRoomRelic = if ($OriginalStartRoomAttachmentFloor3) { 'TrainRoomInstallFloor3AtStartOfCombat' } elseif ($OriginalStartRoomAttachmentFloor2) { 'TrainRoomInstallFloor2AtStartOfCombat' } else { 'TrainRoomInstallFloor1AtStartOfCombat' }
    $expectedStartRoomRelicId = if ($OriginalStartRoomAttachmentFloor3) { 'c474dd00-3725-46d6-b074-0be7f7687cdd' } elseif ($OriginalStartRoomAttachmentFloor2) { 'b037ec04-6164-4cd8-8b9d-3bc420c29351' } else { '2c97e1b3-d4bb-4133-9572-e582805c106f' }
    $expectedStartRoomIndex = if ($OriginalStartRoomAttachmentFloor3) { 2 } elseif ($OriginalStartRoomAttachmentFloor2) { 1 } else { 0 }
    $expectedStartRoomAffectsHeroes = -not $OriginalStartRoomAttachmentFloor3
    if ($trace.Schema -ne $expectedStartRoomSchema -or
        -not $trace.OriginalStartRoomAttachmentPrepared -or
        $trace.ModifierScenario -ne $expectedStartRoomModifier -or
        -not (Select-String -LiteralPath $unityLog -Pattern "ORIGINAL-START-ROOM-ATTACHMENT-ACQUIRED unchanged relic=$expectedStartRoomRelic id=$expectedStartRoomRelicId room=$expectedStartRoomIndex" -Quiet) -or
        $trace.OriginalStartRoomAttachmentCoverage.Error -or
        -not $trace.OriginalStartRoomAttachmentCoverage.Prepared -or
        $trace.OriginalStartRoomAttachmentCoverage.RelicId -ne $expectedStartRoomRelicId -or
        $trace.OriginalStartRoomAttachmentCoverage.RelicKey -ne $expectedStartRoomRelic -or
        $trace.OriginalStartRoomAttachmentCoverage.RoomIndex -ne $expectedStartRoomIndex -or
        $trace.OriginalStartRoomAttachmentCoverage.AttachmentType -ne 0 -or
        $trace.OriginalStartRoomAttachmentCoverage.AffectsHeroes -ne $expectedStartRoomAffectsHeroes -or
        -not $trace.OriginalStartRoomAttachmentCoverage.AffectsMonsters -or
        $trace.OriginalStartRoomAttachmentCoverage.AttachmentsAddedFromCards -ne 0 -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        -not $trace.NativeWon) {
        throw 'The selected original start-of-combat attachment relic did not complete its clean full battle setup.'
    }
}
if ($OriginalInstalledInfernoRooms) {
    $inferno = $trace.OriginalInstalledInfernoRooms
    $rooms = @($inferno.Rooms)
    $effects = @($inferno.Before.Effects)
    $upgradeId = '96547940-8feb-4f73-b147-c763a64161c2'
    if ($trace.ModifierScenario -cne 'original-installed-inferno-rooms' -or -not $trace.OriginalStartRoomAttachmentPrepared -or
        $inferno.Before.Id -cne 'a5b3592e-e0ee-457d-8cd4-9fa102dfdc32' -or $rooms.Count -ne 3 -or $effects.Count -ne 3 -or
        ($rooms.RoomIndex -join ',') -cne '0,1,2' -or ($effects.RoomIndex -join ',') -cne '0,1,2' -or
        @($rooms.Guid | Sort-Object -Unique).Count -ne 3 -or @($rooms | Where-Object {
            $_.AttachType -ne 0 -or $_.UpgradeId -cne $upgradeId -or $_.AttachmentsAddedFromCards -ne 0 -or
            $_.Projection.DataId -cne $upgradeId -or $_.Projection.AttachmentId -cne $_.Guid -or
            -not $_.Projection.AffectsHeroes -or -not $_.Projection.AffectsMonsters
        }).Count -ne 0 -or ($inferno.Before | ConvertTo-Json -Depth 16 -Compress) -cne ($inferno.After | ConvertTo-Json -Depth 16 -Compress)) {
        throw 'The original mutator did not install its three unchanged cardless Inferno rooms.'
    }
    $damageSeen = $false
    foreach ($step in @($trace.RoomPreCombatRecords | Where-Object { $_.Completed -and $_.Turn -gt 0 })) {
        $beforeRoom = $step.Before.Rooms | Where-Object RoomIndex -EQ $step.RoomIndex
        $afterRoom = $step.After.Rooms | Where-Object RoomIndex -EQ $step.RoomIndex
        foreach ($enemy in @($beforeRoom.Units | Where-Object Team -EQ 0)) {
            $after = $afterRoom.Units | Where-Object Id -EQ $enemy.Id
            if (-not $after -or $after.Health -lt $enemy.Health -or
                [int]($after.Statuses | Where-Object Id -EQ 'armor').Stacks -lt [int]($enemy.Statuses | Where-Object Id -EQ 'armor').Stacks) {
                $damageSeen = $true
            }
        }
    }
    if (-not $damageSeen) { throw 'The original Inferno rooms did not record a settled damage application to an enemy.' }
    Write-Output 'ORIGINAL-INSTALLED-INFERNO NATIVE all three cardless rooms and enemy pre-combat damage observed.'
}
if ($UnplayedCardTrigger) {
    $triggerCardIds = @(
        '186180e9-94e9-47d0-b69c-865b9a6d27a4',
        '2785cc8e-d0e8-46c0-84ab-9c1d602525d4',
        '3b603b7f-300c-4022-9fc2-275448446e58',
        '913694e9-bace-4480-8691-24f699ae583e',
        'fbf74ec4-2781-4b99-b6f7-b7d75236da60'
    )
    $triggerTurns = @($trace.Turns | Where-Object {
        $handCardIds = @($_.Before.Spawn.Train.Context.Cards.Hand | ForEach-Object { $_.DataId })
        @($triggerCardIds | Where-Object { $_ -notin $handCardIds }).Count -eq 0
    })
    $matchedTriggerTurns = @($triggerTurns | Where-Object { $_.Predicted.Supported -and $null -eq $_.Difference })
    if ($trace.Schema -ne 161 -or $trace.ModifierScenario -ne 'unplayed-card-trigger' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'UNPLAYED-CARD-TRIGGER-PREPARED originals=5 totalDamage=15' -Quiet) -or
        $matchedTriggerTurns.Count -eq 0 -or $matchedTriggerTurns[0].Before.Spawn.Turn -ne 0 -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or -not $trace.NativeWon) {
        throw 'The five original Pyre-damage trigger cards did not match the modeled EndTurn in a complete battle.'
    }
}
if ($UnplayedCardEffects) {
    $effectCardIds = @(
        '17fef621-2bb7-4847-b41d-52a89795c784',
        '4d1f27af-3122-4a08-87e3-5ef5a14ced94'
    )
    $effectTurns = @($trace.Turns | Where-Object {
        $handCardIds = @($_.Before.Spawn.Train.Context.Cards.Hand | ForEach-Object { $_.DataId })
        @($effectCardIds | Where-Object { $_ -notin $handCardIds }).Count -eq 0
    })
    $matchedEffectTurns = @($effectTurns | Where-Object { $_.Predicted.Supported -and $null -eq $_.Difference })
    if ($trace.Schema -ne 163 -or $trace.ModifierScenario -ne 'unplayed-card-effects' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'UNPLAYED-CARD-EFFECTS-PREPARED originals=2 cards=TitanCurse,Scourge_SoulSavior soulSaviorCopyable=true' -Quiet) -or
        $matchedEffectTurns.Count -eq 0 -or $matchedEffectTurns[0].Before.Spawn.Turn -ne 0 -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or -not $trace.NativeWon) {
        throw 'The original TitanCurse and Scourge_SoulSavior triggers did not match modeled EndTurn in a complete battle.'
    }
}
if ($OriginalRoomEntryStatusRelics -and ($trace.Schema -ne 132 -or
    $trace.ModifierScenario -ne 'original-room-entry-status-relics' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-ROOM-ENTRY-STATUS-RELICS-ACQUIRED unchanged' -Quiet) -or
    @($trace.TrainPhases).Count -eq 0 -or @($trace.Actions).Count -eq 0)) {
    throw 'Original room-entry status relics were not exercised in the expected full-battle capture.'
}
if ($OriginalMoonPhaseEnergyRelic) {
    $moonEnergyCallbacks = @($trace.RelicResourceOperations | Where-Object { $_.Kind -eq 'MoonPhaseEnergy' })
    $fullMoonCallbacks = @($moonEnergyCallbacks | Where-Object { $_.Before.MoonPhase -eq 'Full' })
    $newMoonCallbacks = @($moonEnergyCallbacks | Where-Object { $_.Before.MoonPhase -eq 'New' })
    if ($trace.Schema -ne 146 -or $trace.ModifierScenario -ne 'original-moon-phase-energy-relic' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-MOON-PHASE-ENERGY-RELIC-PREPARED isolated native tracking enabled' -Quiet) -or
        @($trace.Turns).Count -lt 2 -or $moonEnergyCallbacks.Count -ne 6 -or
        @($moonEnergyCallbacks | Where-Object { $_.OwnerDataId -ne '70096a91-220a-4ab3-b8d0-b8fe8f3a819c' -or $_.EffectIndex -ne 0 }).Count -gt 0 -or
        $fullMoonCallbacks.Count -ne 3 -or $newMoonCallbacks.Count -ne 3 -or
        @($fullMoonCallbacks | Where-Object { $_.Notifications -ne 1 -or $_.After.Energy -ne [Math]::Min($_.Before.Resources.MaxEnergy, $_.Before.Energy + 1) }).Count -gt 0 -or
        @($newMoonCallbacks | Where-Object { $_.Notifications -ne 0 -or $_.After.Energy -ne $_.Before.Energy }).Count -gt 0) {
        throw 'Original moon-phase energy relic lacks the expected Full/New native callback witnesses.'
    }
}
if ($OriginalMoonPhaseHealRelic) {
    $nativeMoonHealOperations = @($trace.RelicMoonPhaseHealOperations | Where-Object { $_.OwnerDataId -eq '6d977136-5aac-44fd-9843-54cf2a0bd01d' })
    if ($trace.Schema -ne 166 -or $trace.ModifierScenario -ne 'original-moon-phase-heal-relic' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-MOON-PHASE-HEAL-RELIC-PREPARED unchanged owner' -Quiet) -or
        @($trace.Actions).Count -lt 5 -or $nativeMoonHealOperations.Count -lt 3 -or
        @($nativeMoonHealOperations | Where-Object { $_.EffectIndex -ne 0 -or $_.SourceTeam -ne 'Monsters' -or
            $_.TargetMode -ne 'WeakestAllRooms' -or $_.HealthAmount -ne 10 -or $_.MoonPhaseMask -ne -1 -or $_.After -eq $null }).Count -gt 0 -or
        @($nativeMoonHealOperations | Where-Object { $_.Phase -eq 'Full' }).Count -eq 0 -or
        @($nativeMoonHealOperations | Where-Object { $_.Phase -eq 'New' }).Count -eq 0) {
        throw 'Original MooncycleRestoreFriendlyHealth lacks both phase callbacks or its unchanged payload witness.'
    }
}
if ($OriginalMoonPhaseStatusRelic) {
    $moonStatusCallbacks = @($trace.RelicMoonPhaseStatusOperations | Where-Object { $_.OwnerDataId -eq 'e013b17d-753b-47b8-a837-02af85addb4b' })
    if ($trace.Schema -ne 190 -or $trace.ModifierScenario -ne 'original-moon-phase-status-relic' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-MOON-PHASE-STATUS-RELIC-PREPARED unchanged owner' -Quiet) -or
        @($trace.Actions).Count -lt 4 -or $moonStatusCallbacks.Count -lt 2 -or
        @($moonStatusCallbacks | Where-Object { $_.EffectIndex -ne 0 -or $_.SourceTeam -ne 'Monsters' -or
            $_.TargetMode -ne 'Tower' -or $_.RequiredSubtype -ne 'SubtypesData_Silent' -or
            $_.DoNotAnimateCamera -ne $true -or $_.MoonPhaseMask -ne 1 -or
            $_.StatusIds.Count -ne 1 -or $_.StatusIds[0] -ne 'armor' -or
            $_.StatusStacks.Count -ne 1 -or $_.StatusStacks[0] -ne 10 -or $_.After -eq $null }).Count -gt 0 -or
        @($moonStatusCallbacks | Where-Object { $_.Phase -eq 'Full' }).Count -eq 0 -or
        @($moonStatusCallbacks | Where-Object { $_.Phase -eq 'New' }).Count -eq 0) {
        throw 'Original MoonPhaseAddArmorToSilent lacks both Full/New callback witnesses or its unchanged owner payload.'
    }
}
if ($OriginalUpgradeCountRelics) {
    if ($trace.ModifierScenario -ne 'original-upgrade-count-relics' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-UPGRADE-COUNT-RELICS-PREPARED 36 detached refreshes' -Quiet) -or
        @($trace.RelicCardModifiers).Count -lt 38 -or @($trace.Actions).Count -lt 2 -or
        @($trace.RelicCardModifiers | Where-Object { $_.Difference -ne $null }).Count -gt 0) {
        throw 'Original upgrade-count relics lack native manager and played-card witnesses.'
    }
}
if ($OriginalHealingPowerRelic) {
    if ($trace.ModifierScenario -ne 'original-healing-power-relic' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-HEALING-POWER-PREPARED 15 detached refreshes' -Quiet) -or
        @($trace.RelicCardModifiers).Count -lt 16 -or
        @($trace.RelicCardModifiers | Where-Object { $_.Difference -ne $null }).Count -gt 0) {
        throw 'Original healing-power relic lacks native manager observations.'
    }
}
if ($OriginalStartCombatEnergyRelic) {
    $callbacks = @($trace.RelicResourceOperations | Where-Object Kind -eq 'StartCombatEnergy')
    if ($trace.ModifierScenario -ne 'original-start-combat-energy-relic' -or $callbacks.Count -ne 1 -or
        $callbacks[0].Before.Turn -ne 1 -or $callbacks[0].Deployment -or $callbacks[0].Notifications -ne 0 -or
        $callbacks[0].After.Energy -ne [Math]::Min($callbacks[0].Before.Resources.MaxEnergy, $callbacks[0].Before.Energy + 2)) {
        throw 'Original start-combat energy relic lacks its unique turn-one callback.'
    }
}
if ($OriginalStartCombatHoardRelic) {
    $callbacks = @($trace.RelicResourceOperations | Where-Object Kind -eq 'StartCombatHoard')
    if ($trace.Schema -ne 201 -or $trace.ModifierScenario -ne 'original-start-combat-hoard-relic' -or $callbacks.Count -ne 1 -or
        -not $callbacks[0].Deployment -or $callbacks[0].Notifications -ne 0 -or
        $callbacks[0].After.Hoard -ne ($callbacks[0].Before.Hoard + 1) -or
        $callbacks[0].CardRefreshes -ne 1 -or $callbacks[0].MonsterRefreshes -ne 1) {
        throw 'Original ModifyDragonsHoardBattleStart lacks its unique deployment callback and dependent resource refreshes.'
    }
}
if ($OriginalForgeConservationRelic) {
    $forgeCallbacks = @($trace.ForgeCombatEndOperations)
    $naturalForge = @($forgeCallbacks | Where-Object Kind -eq 'natural')
    if ($trace.ModifierScenario -ne 'original-forge-conservation-relic' -or $forgeCallbacks.Count -ne 6 -or
        $naturalForge.Count -ne 1 -or $naturalForge[0].Before.QueryFrame.ForgePoints -ne 17 -or
        $naturalForge[0].After.QueryFrame.ForgePoints -ne 10 -or $naturalForge[0].Notifications -ne 1) {
        throw 'Original SteelStockpile lacks its natural battle-end 17-to-10 conservation witness.'
    }
}
if ($OriginalOpeningCorruptionRelics) {
    if ($trace.ModifierScenario -ne 'original-opening-corruption-relics' -or @($trace.OpeningCorruptionOperations).Count -ne 3 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-OPENING-CORRUPTION-PREPARED three natural deployment callbacks' -Quiet)) {
        throw 'Original opening-corruption relics lack their natural ordered deployment callbacks.'
    }
}
if ($OriginalSpellPlayThresholdRelics) {
    if ($trace.ModifierScenario -ne 'original-spell-play-threshold-relics' -or
        @($trace.Actions).Count -eq 0 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-SPELL-PLAY-THRESHOLDS-PREPARED' -Quiet)) {
        throw 'Original spell threshold relics lack the unchanged owners and consuming/non-consuming carrier setup.'
    }
}
if ($OriginalCombatTriggerRelics) {
    if ($trace.ModifierScenario -ne 'original-combat-trigger-relics' -or
        @($trace.RelicSpawnStatuses).Count -eq 0 -or @($trace.Actions).Count -eq 0 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-COMBAT-TRIGGERS-PREPARED' -Quiet)) {
        throw 'Original Shroom Decay lacks its unchanged owner, birth records and carrier setup.'
    }
}
if ($OriginalStealthSlay) {
    if ($trace.ModifierScenario -ne 'original-stealth-slay' -or
        @($trace.RelicSpawnStatuses).Count -eq 0 -or @($trace.Actions).Count -eq 0 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-STEALTH-SLAY-PREPARED' -Quiet)) {
        throw 'Original stealth-on-slay relic lacks its unchanged owner, birth records and carrier setup.'
    }
}
if ($OriginalConduitRelics) {
    if ($trace.ModifierScenario -ne 'original-conduit-relics' -or
        @($trace.RelicSpawnStatuses).Count -eq 0 -or @($trace.Actions).Count -eq 0 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CONDUIT-RELICS-PREPARED three unchanged owners' -Quiet)) {
        throw 'Original Conduit relics lack their unchanged owners, birth records and carrier setup.'
    }
}
if ($OriginalEquipmentGrowthRelics) {
    if ($trace.ModifierScenario -ne 'original-equipment-growth-relics' -or
        @($trace.RelicSpawnStatuses).Count -eq 0 -or @($trace.Actions).Count -eq 0 -or
        @($trace.OriginalEquipmentGrowthEncounterComplete).Count -ne 1 -or
        -not $trace.OriginalEquipmentGrowthEncounterComplete[0].Completed -or
        $null -eq $trace.OriginalEquipmentGrowthEncounterComplete[0].Before -or
        $null -eq $trace.OriginalEquipmentGrowthEncounterComplete[0].After -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-EQUIPMENT-GROWTH-PREPARED four unchanged owners' -Quiet)) {
        throw 'Original equipment growth relics lack unchanged owners, birth records, carrier setup or encounter-complete settlement.'
    }
}
if ($CampaignRelicCalibration) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $campaignPath = Join-Path $profile 'campaign-relic-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $campaignPath)) { throw 'Missing current campaign relic calibration.' }
    $campaignDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($campaignPath)
    try {
        $campaignRoot = $campaignDocument.RootElement
        if ($campaignRoot.GetProperty('Schema').GetInt32() -ne 1 -or
            $campaignRoot.GetProperty('Owners').GetArrayLength() -ne 6 -or
            -not $campaignRoot.GetProperty('Before').ContentEquals($campaignRoot.GetProperty('After')) -or
            $campaignRoot.GetProperty('Slots').GetArrayLength() -ne 80 -or
            $campaignRoot.GetProperty('Merchant').GetArrayLength() -ne 108 -or
            $campaignRoot.GetProperty('Trial').GetArrayLength() -ne 66 -or
            $campaignRoot.GetProperty('Hoard').GetArrayLength() -ne 6) {
            throw 'Campaign original-owner matrix or recorded state restoration is incomplete.'
        }
    } finally { $campaignDocument.Dispose() }
}
if ($CampaignDraftEnhancerCountCalibration) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $countDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'campaign-draft-enhancer-count-calibration.mt2f'))
    try {
        $countRoot = $countDocument.RootElement
        if ($countRoot.GetProperty('Schema').GetInt32() -ne 1 -or
            $countRoot.GetProperty('Consumers').GetArrayLength() -ne 5 -or
            $countRoot.GetProperty('RuleMatrix').GetArrayLength() -ne 30 -or
            -not $countRoot.GetProperty('Before').ContentEquals($countRoot.GetProperty('After'))) {
            throw 'Original draft-enhancer-count consumer/reset evidence or recorded restoration is incomplete.'
        }
    } finally { $countDocument.Dispose() }
}
if ($CampaignDeckCopyCalibration) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $copyDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'campaign-deck-copy-calibration.mt2f'))
    try {
        $copyRoot = $copyDocument.RootElement
        if ($copyRoot.GetProperty('Rows').GetArrayLength() -ne 72 -or
            -not $copyRoot.GetProperty('Before').ContentEquals($copyRoot.GetProperty('After'))) { throw 'Original permanent deck-copy matrix or recorded restoration is incomplete.' }
    } finally { $copyDocument.Dispose() }
}
if ($CampaignPurgeGoldCalibration) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $purgeDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'campaign-purge-gold-calibration.mt2f'))
    try {
        $purgeRoot = $purgeDocument.RootElement
        if ($purgeRoot.GetProperty('Rows').GetArrayLength() -ne 144 -or
            -not $purgeRoot.GetProperty('Before').ContentEquals($purgeRoot.GetProperty('After'))) {
            throw 'Original purge-gold consumer controls or recorded restoration are incomplete.'
        }
    } finally { $purgeDocument.Dispose() }
}
if ($CampaignBattleResourceCalibration) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $battleResourcePath = Join-Path $profile 'campaign-battle-resource-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $battleResourcePath)) { throw 'Missing current end-battle resource calibration.' }
    $battleResourceDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($battleResourcePath)
    try {
        $battleResourceRoot = $battleResourceDocument.RootElement
        $resourceRows = if ($battleResourceRoot.GetProperty('GameVersion').GetString() -ceq '2.3.1') { 864 } else { 756 }
        if ($battleResourceRoot.GetProperty('Schema').GetInt32() -ne 1 -or
            $battleResourceRoot.GetProperty('Owners').GetArrayLength() -ne 2 -or
            $battleResourceRoot.GetProperty('Rows').GetArrayLength() -ne $resourceRows -or
            -not $battleResourceRoot.GetProperty('Before').ContentEquals($battleResourceRoot.GetProperty('After'))) {
            throw 'End-battle original-owner matrix or recorded state restoration is incomplete.'
        }
    } finally { $battleResourceDocument.Dispose() }
}
if ($CampaignPostBattleCalibration) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $postBattlePath = Join-Path $profile 'campaign-post-battle-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $postBattlePath)) { throw 'Missing current post-battle reward calibration.' }
    $postBattleDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($postBattlePath)
    try {
        $postBattleRoot = $postBattleDocument.RootElement
        if ($postBattleRoot.GetProperty('Schema').GetInt32() -ne 1 -or
            $postBattleRoot.GetProperty('Owners').GetArrayLength() -ne 2 -or
            $postBattleRoot.GetProperty('Rows').GetArrayLength() -ne 108 -or
            -not $postBattleRoot.GetProperty('Before').ContentEquals($postBattleRoot.GetProperty('After'))) {
            throw 'Post-battle original-owner matrix or recorded state restoration is incomplete.'
        }
    } finally { $postBattleDocument.Dispose() }
}
if ($OriginalRelicCountAttack -and ($trace.ModifierScenario -ne 'original-relic-count-attack' -or
    @($trace.RelicCountAttackControls).Count -ne 45 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-RELIC-COUNT-PREPARED actual foreign/active starter' -Quiet))) {
    throw 'Original relic-count attack owner lacks native classification controls.'
}
if ($OriginalBigDamageFromManyMorsels -and ($trace.ModifierScenario -ne 'original-big-damage-many-morsels' -or
    @($trace.RelicSpawnStatuses | Where-Object { $null -ne $_.BeforeTrain -and $null -ne $_.AfterTrain }).Count -lt 2 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-BIG-DAMAGE-PREPARED seeded Snack count=19' -Quiet))) {
    throw 'BigDamageFromManyMorsels lacks isolated threshold controls or complete-train birth captures.'
}
if ($OriginalEarlyDiscardEnergy -and ($trace.Schema -ne 170 -or $trace.ModifierScenario -ne 'hand-removal' -or
    -not $trace.OriginalEarlyDiscardEnergyPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-EMBER-EARLY-DISCARD-PREPARED' -Quiet))) {
    throw 'EmberOnEarlyDiscard lacks the isolated card-triggered discard scenario.'
}
if ($OriginalCheaperSpellCost -and ($trace.Schema -ne 171 -or
    $trace.ModifierScenario -ne 'original-reduce-spell-cost-cheaper' -or
    -not $trace.OriginalCheaperSpellCostPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CHEAPER-SPELL-RELIC-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -lt 2)) {
    throw 'ReduceSpellCostOfCheaper lacks strict-cost, filter and cleanup actions in the isolated battle.'
}
if ($OriginalFirstCardCost -and ($trace.Schema -ne 205 -or
    $trace.ModifierScenario -ne 'original-reduce-first-spell-cost-per-deck-size' -or
    -not $trace.OriginalFirstCardCostPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-FIRST-CARD-COST-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -lt 3)) {
    throw 'ReduceFirstSpellCostPerDeckSize lacks first-play cleanup, end-turn reset and retained next-turn Spell witnesses.'
}
if ($OriginalRebalanceValor -and ($trace.Schema -ne 206 -or
    $trace.ModifierScenario -ne 'original-rebalance-valor' -or
    -not $trace.OriginalRebalanceValorPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-REBALANCE-VALOR-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -lt 1 -or
    @($trace.OriginalRebalanceValorObservations).Count -lt 1)) {
    throw 'RebalanceValor lacks the original +1 Armor-per-stack carrier witness.'
}
if ($OriginalNefariousOverflow -and ($trace.Schema -ne 172 -or
    $trace.ModifierScenario -ne 'original-nefarious-overflow' -or
    -not $trace.OriginalNefariousOverflowPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-NEFARIOUS-OVERFLOW-PREPARED' -Quiet))) {
    throw 'NefariousOverflow lacks its original relic and isolated Unstable explosion witness.'
}
if ($OriginalUncontrolledGroup) {
    $growthCallbacks = @($trace.UncontrolledGroupGrowthCallbacks | Where-Object {
        $_.Stage -eq 'OnMonsterTeamTurnBegin' -and $_.UnstableBefore -eq 5 -and $_.UnstableAfter -eq 10
    })
    if ($trace.Schema -ne 191 -or -not $trace.OriginalUncontrolledGroupPrepared -or
        $trace.ModifierScenario -ne 'original-uncontrolled-group' -or $growthCallbacks.Count -lt 1) {
        throw 'UncontrolledGroup lacks its unchanged relic and native five-stack growth callback witness.'
    }
}
if ($OriginalCopyFirstSpellPlayed -and ($trace.Schema -ne 173 -or
    $trace.ModifierScenario -ne 'original-copy-first-spell-played' -or
    -not $trace.OriginalCopyFirstSpellPlayedPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-COPY-FIRST-SPELL-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -lt 2)) {
    throw 'CopyFirstSpellPlayed lacks its first direct spell and same-turn spell witness.'
}
if ($OriginalCopyFirstConsumePlayed -and ($trace.Schema -ne 180 -or
    $trace.ModifierScenario -ne 'original-copy-first-consume-played' -or
    -not $trace.OriginalCopyFirstConsumePlayedPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-COPY-FIRST-CONSUME-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -lt 2)) {
    throw 'CopyFirstConsumePlayed lacks its consumed direct Spell and same-battle copy control.'
}
if ($OriginalCopyConsumedCard -and ($trace.Schema -ne 181 -or
    $trace.ModifierScenario -ne 'original-copy-consumed-card' -or
    -not $trace.OriginalCopyConsumedCardPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-COPY-CONSUMED-CARD-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -lt 2)) {
    throw 'CopyConsumedCard lacks its direct Consume Spell and same-battle copy control.'
}
if ($OriginalMothersRemnant3Relic -and ($trace.OriginalMothersRemnant3Schema -ne 216 -or
    $trace.ModifierScenario -ne 'original-mothers-remnant3' -or
    -not $trace.OriginalMothersRemnant3Prepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-MOTHERS-REMNANT3-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -lt 2)) {
    throw 'MothersRemnant3 lacks its unchanged owner and same-turn permanent-copy control.'
}
if ($OriginalTribouletRelic -and ($trace.Schema -ne 217 -or $trace.OriginalTribouletSchema -ne 217 -or
    $trace.ModifierScenario -ne 'original-balatro-event-triboulet' -or
    -not $trace.OriginalTribouletPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-TRIBOULET-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -lt 1)) {
    throw 'Triboulet lacks its unchanged owner, Rare deck seed, or cardless Monster-spawn witness.'
}
if ($OriginalStartTurnPropagationRelic -and ($trace.Schema -ne 231 -or $trace.OriginalStartTurnPropagationSchema -ne 231 -or
    $trace.ModifierScenario -ne 'original-start-turn-propagation' -or -not $trace.OriginalStartTurnPropagationPrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalStartTurnPropagationCaptureFailures -ne 0 -or $trace.OriginalStartTurnPropagationMismatches -ne 0 -or
    $trace.OriginalStartTurnPropagationUnsupported -ne 0 -or $trace.OriginalStartTurnPropagationPending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2 -or
    @($trace.RelicStartTurnPropagationApplications).Count -lt 2 -or
    @($trace.RelicStartTurnPropagationTests | Where-Object EmptyControl).Count -ne 1)) {
    throw 'Original StartOfTurnPropagate acceptance failed.'
}
if ($OriginalSuppressExhaustRelic -and ($trace.Schema -ne 234 -or $trace.OriginalSuppressExhaustSchema -ne 234 -or
    $trace.ModifierScenario -ne 'original-suppress-exhaust' -or -not $trace.OriginalSuppressExhaustPrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalSuppressExhaustCaptureFailures -ne 0 -or $trace.OriginalSuppressExhaustMismatches -ne 0 -or
    $trace.OriginalSuppressExhaustUnsupported -ne 0 -or $trace.OriginalSuppressExhaustPending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 8 -or @($trace.RelicSuppressExhaustRecords).Count -lt 16)) {
    throw 'Original ChanceToNotConsume acceptance failed.'
}
if ($OriginalWolosBloodletterRelic -and ($trace.Schema -ne 236 -or -not $trace.OriginalWolosBloodletterPrepared -or
    $trace.ModifierScenario -ne 'original-wolos-bloodletter' -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalWolosBloodletterCaptureFailures -ne 0 -or $trace.OriginalWolosBloodletterMismatches -ne 0 -or
    $trace.OriginalWolosBloodletterUnsupported -ne 0 -or $trace.OriginalWolosBloodletterPending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 5 -or @($trace.RelicWolosBloodletterRecords).Count -lt 12)) {
    throw 'Original Wolos Bloodletter acceptance failed.'
}
if ($OriginalCorruptedAngelsRelic -and ($trace.Schema -ne 246 -or -not $trace.OriginalCorruptedAngelsPrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalCorruptedAngelsCaptureFailures -ne 0 -or $trace.OriginalCorruptedAngelsMismatches -ne 0 -or
    $trace.OriginalCorruptedAngelsUnsupported -ne 0 -or $trace.OriginalCorruptedAngelsPending -ne 0 -or
    @($trace.RelicCorruptedAngelsRecords | Where-Object { $_.Role -eq 'natural' -and $_.Returned }).Count -eq 0 -or
    @($trace.RelicCorruptedAngelsRecords | Where-Object { $_.Depth -eq 0 -and $_.Role -ne 'natural' }).Count -ne 8 -or
    @($trace.RelicCorruptedAngelsRecords | Where-Object { $_.Role -eq 'recursive-candidate' -and $_.Depth -eq 3 }).Count -ne 1)) {
    throw 'Original Corrupted Angels positive/control evidence is incomplete or divergent.'
}
if ($OriginalPerkeoRelic -and ($trace.Schema -ne 245 -or -not $trace.OriginalPerkeoPrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalPerkeoCaptureFailures -ne 0 -or $trace.OriginalPerkeoMismatches -ne 0 -or
    $trace.OriginalPerkeoUnsupported -ne 0 -or $trace.OriginalPerkeoPending -ne 0 -or
    @($trace.RelicStartBattleGeneration).Count -ne 1 -or @($trace.RelicPerkeoConversions).Count -ne 1 -or
    @($trace.RelicPerkeoUnplayed | Where-Object { @($_.UnupgradedControls).Count -gt 0 }).Count -eq 0)) {
    throw 'Original Perkeo native generation/conversion/control evidence is incomplete or divergent.'
}
if ($OriginalOpeningDeckSpawnRelic -and ($trace.Schema -ne 244 -or -not $trace.OriginalOpeningDeckSpawnPrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalOpeningDeckSpawnCaptureFailures -ne 0 -or $trace.OriginalOpeningDeckSpawnMismatches -ne 0 -or
    $trace.OriginalOpeningDeckSpawnUnsupported -ne 0 -or $trace.OriginalOpeningDeckSpawnPending -ne 0 -or
    @($trace.RelicOpeningDeckSpawnApplications).Count -ne 3 -or
    @($trace.RelicOpeningDeckSpawnTests | Where-Object { $_.Isolated -and -not $_.Returned -and $_.CacheBefore.Count -gt 0 }).Count -eq 0)) {
    throw 'Original opening deck-spawn native evidence is incomplete or divergent.'
}
if ($MagneticRelay -and (-not $trace.MagneticRelayPrepared -or -not $trace.NativeWon -or @($trace.MagneticRelayRecords).Count -ne 4 -or
    @($trace.MagneticRelayRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Magnetic Relay native evidence is incomplete.'
}
if ($TranscendImp -and (-not $trace.TranscendImpPrepared -or -not $trace.NativeWon -or @($trace.TranscendImpRecords).Count -ne 3 -or
    @($trace.TranscendImpRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Transcend Imp native evidence is incomplete.'
}
if ($FusedWeaponry -and (-not $trace.EquipmentMergePrepared -or -not $trace.NativeWon -or @($trace.EquipmentMergeRecords).Count -ne 3 -or
    @($trace.EquipmentMergeRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Fused Weaponry native evidence is incomplete.'
}
if ($SmallBox -and (-not $trace.SmallBoxPrepared -or -not $trace.NativeWon -or @($trace.SmallBoxRecords).Count -ne 3 -or
    @($trace.SmallBoxRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Small Box native evidence is incomplete.'
}
if ($EclipseChamber -and (-not $trace.EclipseChamberPrepared -or -not $trace.NativeWon -or
    $(if ($RollingAdvice) { @($trace.EclipseChamberRecords | Where-Object Characters).Count -lt 1 }
      else { @($trace.EclipseChamberRecords | Where-Object Characters).Count -ne 2 }) -or
    @($trace.EclipseChamberRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Eclipse Chamber native evidence is incomplete.'
}
if ($EclipseChamberMovement -and (-not $trace.EclipseChamberMovement -or
    (-not $RollingAdvice -and @($trace.Actions).Count -ne $(if ($EclipseChamberEnemyMovement) { 13 } else { 12 })) -or
    [bool]$trace.EclipseChamberEnemyMovement -ne [bool]$EclipseChamberEnemyMovement -or
    [bool]$trace.EclipseChamberEnemyCallbacks -ne [bool]$EclipseChamberEnemyCallbacks -or
    [bool]$trace.EclipseChamberEnemyConduit -ne [bool]$EclipseChamberEnemyConduit -or
    [bool]$trace.EclipseChamberMixedConduit -ne [bool]$EclipseChamberMixedConduit)) {
    throw 'Eclipse movement capture lacks the complete paid original movement chain.'
}
if ($OriginalMonsterHandCosts -and (-not $trace.OriginalMonsterHandCostsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6 -or
    @($trace.OriginalMonsterHandCostsSamples).Count -ne 7 -or @($trace.OriginalMonsterHandCostsDeploymentQueries).Count -ne 8 -or -not $trace.OriginalMonsterHandCostsQueriesUnchanged)) {
    throw 'Original Monster hand cost fixture lacks cost/filter controls or restored deployment eligibility queries.'
}
if ($OriginalMoonCardUpgrades -and (-not $trace.OriginalMoonCardUpgradesPrepared -or -not $trace.NativeWon -or
    [bool]$trace.OriginalMoonCardUpgradesRoomMask -ne [bool]$OriginalMoonCardUpgradesRoomMask -or
    [bool]$trace.OriginalMoonCardUpgradesLunacy -ne [bool]$OriginalMoonCardUpgradesLunacy -or
    [bool]$trace.OriginalMoonCardUpgradesCostRelic -ne [bool]$OriginalMoonCardUpgradesCostRelic -or
    [bool]$trace.OriginalMoonCardUpgradesAttackRelic -ne [bool]$OriginalMoonCardUpgradesAttackRelic -or
    [bool]$trace.OriginalMoonCardUpgradesHealingRelic -ne [bool]$OriginalMoonCardUpgradesHealingRelic -or
    [bool]$trace.OriginalMoonCardUpgradesThresholdRelic -ne [bool]$OriginalMoonCardUpgradesThresholdRelic -or
    [bool]$trace.OriginalMoonCardUpgradesPhaseHealRelic -ne [bool]$OriginalMoonCardUpgradesPhaseHealRelic -or
    [bool]$trace.OriginalMoonCardUpgradesPhaseEnergyRelic -ne [bool]$OriginalMoonCardUpgradesPhaseEnergyRelic -or
    [bool]$trace.OriginalMoonCardUpgradesHandPowerRelic -ne [bool]$OriginalMoonCardUpgradesHandPowerRelic -or
    [bool]$trace.OriginalMoonCardUpgradesStatusRelic -ne [bool]$OriginalMoonCardUpgradesStatusRelic -or
    [bool]$trace.OriginalMoonCardUpgradesLiveRelics -ne [bool]$OriginalMoonCardUpgradesLiveRelics -or
    (-not $RollingAdvice -and @($trace.Actions).Count -ne $(if ($OriginalMoonCardUpgradesCostRelic -or $OriginalMoonCardUpgradesThresholdRelic) { 22 } elseif ($OriginalMoonCardUpgradesLunacy) { 20 } elseif ($OriginalMoonCardUpgradesRoomMask) { 16 } else { 15 })) -or
    @($trace.OriginalMoonCardUpgradesHands).Count -lt 2 -or @($trace.OriginalMoonCardUpgradesHands | Where-Object { -not $_.Completed }).Count -ne 0)) {
    throw 'Original moon card upgrades require ten original casts, complete hand callbacks and a native win.'
}
if ($OriginalDiscardDraw -and (-not $trace.OriginalDiscardDrawPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 11 -or
    @($trace.OriginalDiscardDrawCounts).Count -ne 3 -or @($trace.OriginalDiscardDrawDiscards | Where-Object WasPlayed).Count -ne 3)) {
    throw 'Original discard draw coverage incomplete.'
}
if ($OriginalSpellCompositions -and (-not $trace.OriginalSpellCompositionsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 10)) {
    throw 'Original spell compositions coverage incomplete.'
}
if ($OriginalDevoteTreasure -and (-not $trace.OriginalDevoteTreasurePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 8 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Treasure Devote lacks five operations, native victory or exact successors.'
}
if ($PyreSpikesMode -and (-not $trace.PyreSpikesPrepared -or $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    @($trace.Actions).Count -ne 0 -or $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Pyre spikes terminal loss differs or has incomplete native observations.'
}
if ($OriginalRoomHealthAttack -and (-not $trace.OriginalRoomHealthAttackPrepared -or -not $trace.NativeWon -or
    @($trace.Actions).Count -ne @($trace.OriginalRoomHealthAttackInputs).Count -or @($trace.Actions).Count -lt 30 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original room-health aura battle lacks inputs, victory or exact successors.'
}
if ($OriginalSummonChoice -and (-not $trace.OriginalSummonChoicePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 49 -or
    @($trace.OriginalSummonChoiceDrafts).Count -ne 12 -or $trace.OriginalSummonChoiceDefinitions.Profile -cne 'installed-control' -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original summon-choice battle lacks native choices, birth successors or victory.'
}
if ($OriginalPunishedSkills -and (-not $trace.OriginalPunishedSkillsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 26 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Punished skills battle lacks inputs, victory or exact successors.'
}
if ($OriginalSpiteEquipment -and (-not $trace.OriginalSpiteEquipmentPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 22 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Spite equipment battle lacks all five skill uses, victory or exact successors.'
}
if ($OriginalPunishedSpike -and (-not $trace.OriginalPunishedSpikePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 22 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Punished Spike/chained battle lacks all inputs, victory or exact successors.'
}
if ($OriginalPunishedSpells -and (-not $trace.OriginalPunishedSpellsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 29 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Punished spell batch lacks all inputs, native victory or exact successors.'
}
if ($OriginalMissingHealthStatus -and (-not $trace.OriginalMissingHealthStatusPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 28 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original missing-health status battle lacks all four skill uses, inputs or exact successors.'
}
if ($OriginalPunishedUnits -and (-not $trace.OriginalPunishedUnitsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 25 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Punished-unit batch lacks complete inputs, victory or exact successors.'
}
if ($OriginalHalo -and (-not $trace.OriginalHaloPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 25 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Zealots Halo native battle is incomplete or differs.'
}
if ($OriginalPenitent -and (-not $trace.OriginalPenitentPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 25 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Penitent Sanctuary native battle is incomplete or differs.'
}
if ($OriginalCloister -and (-not $trace.OriginalCloisterPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 16 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Cloister native full battle is incomplete or differs.'
}
if ($OriginalSpare -and (-not $trace.OriginalSparePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 19 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original OnSpare native battle failed.'
}
if ($OriginalExaltation -and (-not $trace.OriginalExaltationPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 22 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Exaltation native battle failed.'
}
if ($OriginalUpgradeEnchantment -and (-not $trace.OriginalUpgradeEnchantmentPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 12 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original upgrade enchantments lack stacking/mute/movement/death controls, native victory or exact successors.'
}
if ($OriginalFriendlyDamageStatus -and (-not $trace.OriginalFriendlyDamageStatusPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 14 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original friendly-damage statuses lack armor/shield/zero/Tenacious controls, native victory or exact successors.'
}
if ($OriginalMissingHealthUpgrade -and (-not $trace.OriginalMissingHealthUpgradePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 8 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original missing-health upgrades lack heal/damage controls, repeated growth, native victory or exact successors.'
}
if ($OriginalDevotionUpgrade -and (-not $trace.OriginalDevotionUpgradePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 7 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Devotion upgrades lack zero/one/two-level summons, native victory or exact successors.'
}
if ($OriginalDragThemDown -and (-not $trace.OriginalDragThemDownPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 7 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Drag Them Down lacks positive/empty/lethal plays, native victory or exact successors.'
}
if ($OriginalWickedFervor -and (-not $trace.OriginalWickedFervorPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 4 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Wicked Fervor lacks positive/zero discard plays, native victory or exact successors.'
}
if ($OriginalJuiceUpgrades -and (-not $trace.OriginalJuiceUpgradesPrepared -or -not $trace.TerminalEffectsSettled -or @($trace.Actions).Count -ne 12 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Original Juice upgrades lack nine spell plays, a settled terminal outcome or exact successors.'
}
if ($JuiceUpgradeMechanism -and (-not $trace.JuiceUpgradePrepared -or -not $trace.TerminalEffectsSettled -or @($trace.Actions).Count -ne 8 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Juice source upgrades lack six two-card draws, settled terminal state or exact successors.'
}
if ($PyreDamageTakenMechanism -and (-not $trace.PyreDamageTakenPrepared -or -not $trace.TerminalEffectsSettled -or @($trace.Actions).Count -ne 7 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Extra Pyre damage lacks seven defense controls, settled terminal state or exact successors.'
}
if ($PileSpawnUpgradeMechanism -and (-not $trace.PileSpawnUpgradePrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Pile birth upgrades lack three controls, settled victory or exact successors.'
}
if ($SpawnStatusScalingMechanism -and (-not $trace.SpawnStatusScalingPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Birth status scaling lack three controls, settled victory or exact successors.'
}
if ($BeforeDrawOrdering -and (-not $trace.BeforeDrawOrderPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
    @($trace.Actions).Count -lt 6 -or @($trace.Actions | Select-Object -First 6 | Where-Object { $_.Before.Spawn.Turn -ne 0 }).Count -ne 0 -or
    (-not $PlayerAdvisor -and @($trace.Actions).Count -ne 6) -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Before-draw ordering lacks six controls, settled victory or exact successors.'
}
if ($BeforeDrawOrdering -and $PlayerAdvisor) {
    $firstTurn = @($trace.Turns)[0]
    $planRun = @($trace.PlannerRuns)[0]
    $planRoot = $planRun.Root
    $expectedEnergy = if ($BeforeDrawOrder -eq 'heal-first') { 3 } else { 4 }
    $champions = @($planRoot.Spawn.Train.Rooms | ForEach-Object { $_.Units } |
        Where-Object { $_.Subtypes -contains 'SubtypesData_Champion_83f21cbe-9d9b-4566-a2c3-ca559ab8ff34' })
    if ($trace.GameVersion -cne '2.3.1' -or $trace.GameModuleMvid -cne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $trace.BeforeDrawOrderHealFirst -ne ($BeforeDrawOrder -eq 'heal-first') -or
        $null -eq $firstTurn -or $null -eq $planRoot -or $firstTurn.Actual.Spawn.Turn -ne 1 -or
        $planRoot.Spawn.Turn -ne 1 -or $firstTurn.Actual.Energy -ne $expectedEnergy -or
        $planRoot.Energy -ne $expectedEnergy -or $champions.Count -ne 3 -or
        @($champions | Where-Object { $_.Health -ne $_.MaxHealth }).Count -ne 0) {
        throw 'Real player advisor did not receive the native ordered first-turn root.'
    }
    Write-Output "BEFORE-DRAW-PLAYER-ROOT PASS order=$BeforeDrawOrder energy=$expectedEnergy champions=$($champions.Count) planSteps=$(@($planRun.Steps).Count)"
}
if (($OccupiedFloorDrawMechanism -or $RelentlessDrawMechanism) -and (-not $trace.OccupiedFloorDrawPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or @($trace.Actions).Count -ne $(if ($RelentlessDrawMechanism -and $RelentlessDrawTier -eq 3) { 10 } else { 4 }) -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Occupied-floor draw lacks declared controls, settled victory or exact successors.'
}
if ($TurnEnergyMechanism -and (-not $trace.TurnEnergyPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 4 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'Dynamic turn energy lack four controls, settled victory or exact successors.'
}
if ($OriginalArbitraryVerdict) {
    if (-not $trace.OriginalArbitraryVerdictPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 7 -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0) {
        throw 'Original percentage health lacks seven native plays, victory or matching successors.'
    }
    $componentPath = Join-Path (Split-Path $tracePath -Parent) 'health-percent.mt2f'
    if (-not (Test-Path -LiteralPath $componentPath)) { throw 'Percentage health native component missing.' }
    $component = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($componentPath)
    try {
        $captured = $component.RootElement.ToObjectGraph()
        if ($captured.Schema -ne 1 -or $captured.Boundary -ne 'NativeSetHealthPercent' -or $captured.GameVersion -ne '2.3.1' -or
            $captured.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or @($captured.Samples).Count -ne 320 -or
            -not $captured.NativeCompleted -or -not $captured.PrimaryRestored -or -not $captured.GameplayRngRestored) {
            throw 'Incomplete percentage health native component.'
        }
    } finally { $component.Dispose() }
}
if ($OnCastGroupsBattle -and (-not $trace.OnCastGroupsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 10 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0)) {
    throw 'OnCast groups lack all eight control plays, a native victory or complete matching successors.'
}
if ($OriginalPositiveStatus -and (-not $trace.OriginalPositiveStatusPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 10 -or
    @($trace.OriginalPositiveStatusQueries).Count -ne 4 -or -not $trace.OriginalPositiveStatusQueriesUnchanged -or
    @($trace.OriginalPositiveStatusEffects).Count -lt 5 -or @($trace.OriginalPositiveStatusEffects | Where-Object { -not $_.Completed }).Count -ne 0)) {
    throw 'Original positive status coverage incomplete.'
}
if ($OriginalScaledMoonPhase -and (-not $trace.OriginalScaledMoonPhasePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6 -or
    @($trace.OriginalScaledMoonPhaseCounts).Count -ne 3 -or @($trace.OriginalScaledMoonPhaseQueries).Count -ne 12 -or
    @($trace.OriginalScaledMoonPhaseStatusSamples).Count -ne 3 -or @($trace.OriginalScaledMoonPhasePhases).Count -ne 3 -or
    @($trace.OriginalScaledMoonPhaseQueries | Where-Object { -not $_.StateUnchanged }).Count -ne 0 -or
    @($trace.OriginalScaledMoonPhasePhases | Where-Object { -not $_.Completed }).Count -ne 0)) {
    throw 'Original Lunacy witness lacks positive/zero/large X advances, matched/unmatched status controls or complete phase boundaries.'
}
if ($OriginalDrawUpgradeScaling -and (-not $trace.OriginalDrawUpgradeScalingPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6 -or
    @($trace.OriginalDrawUpgradeScalingSamples).Count -ne 3 -or @($trace.OriginalDrawUpgradeScalingQueries).Count -ne 3 -or
    @($trace.OriginalDrawUpgradeScalingQueries | Where-Object { -not $_.StateUnchanged -or -not $_.Returned }).Count -ne 0)) {
    throw 'Original Prism Retrieval witness lacks positive/zero/large X, actual upgrade callbacks or unchanged fresh-upgrade queries.'
}
if ($OriginalConsumedUpgrade -and (-not $trace.OriginalConsumedUpgradePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6 -or
    @($trace.OriginalConsumedUpgradeSamples).Count -ne 2 -or @($trace.OriginalConsumedUpgradeQueries).Count -ne 5 -or
    @($trace.OriginalConsumedUpgradeQueries | Where-Object { -not $_.StateUnchanged -or -not $_.Returned }).Count -ne 0)) {
    throw 'Original Sacrificial Ressurection witness lacks three/zero consumed hands, fresh per-recipient upgrades or restored native controls.'
}
if ($OriginalStatusCompositions -and (-not $trace.OriginalStatusCompositionsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 10)) {
    throw 'Original status-composition witness lacks all seven original spell plays and a completed native battle.'
}
if ($OriginalGraftedEquipment -and (-not $trace.OriginalGraftedEquipmentPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 14 -or
    @($trace.OriginalGraftedEquipmentResets).Count -ne 10 -or -not $trace.OriginalGraftedEquipmentControlsUnchanged)) {
    throw 'Original grafted equipment witness lacks all five definitions, replacement/removal/death or unchanged detached reset controls.'
}
if ($OriginalSelfAttack -and (-not $trace.OriginalSelfAttackPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 11)) {
    throw 'Original Animus of Speed witness lacks four targeted ability activations or a completed native battle.'
}
if ($OriginalHealingCleanse -and (-not $trace.OriginalHealingCleansePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 19)) {
    throw 'Original healing/cleanse witness lacks its original cards and positive state controls or a completed native battle.'
}
if ($OriginalOnKill -and (-not $trace.OriginalOnKillPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 13)) {
    throw 'Original Bloody Moon witness lacks seven original plays and lethal/nonlethal/shield/Undying controls or a completed native battle.'
}
if ($OriginalOnKillGeneration -and (-not $trace.OriginalOnKillGenerationPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 14)) {
    throw 'Original Antumbra Assault witness lacks seven original plays, native pool RNG/full-hand controls or a completed native battle.'
}
if ($OriginalMorselEaten -and (-not $trace.OriginalMorselEatenPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 8 -or
    $trace.OriginalOpeningMorselsCaptureFailures -ne 0 -or $trace.OriginalOpeningMorselsMismatches -ne 0 -or
    $trace.OriginalOpeningMorselsUnsupported -ne 0 -or $trace.OriginalOpeningMorselsPending -ne 0 -or
    ($trace.NativeMorselFeeding | ForEach-Object { $_.ExpectedEaten } | Measure-Object -Sum).Sum -ne 5)) {
    throw 'Original Morsel witness lacks all five original summons and exact native feeding transitions.'
}
if ($OriginalUnitBuffs -and (-not $trace.OriginalUnitBuffsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 12)) {
    throw 'Original unit buff witness lacks eight original spells and positive upgrade/status controls.'
}
if ($OriginalKillCopy -and (-not $trace.OriginalKillCopyPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 12)) {
    throw 'Original Surgical Strike witness lacks original and copied plays with target-team and lethal controls.'
}
if ($OriginalFuel -and (-not $trace.OriginalFuelPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 13)) {
    throw 'Original fuel witness lacks unchanged Construct, forced empty/last fuel, feeding and refill controls.'
}
if ($OriginalCardDrawPotion -and ($trace.Schema -ne 247 -or $trace.ModifierScenario -ne 'original-card-draw-potion' -or
    -not $trace.OriginalCardDrawPotionPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3)) {
    throw 'Original Card Draw Potion witness lacks its unchanged direct play and native next-turn draw.'
}
if ($OriginalAcceleratedIncubation -and ($trace.ModifierScenario -ne 'original-accelerated-incubation' -or
    -not $trace.NativeWon -or @($trace.Actions).Count -lt 3)) {
    throw 'Original Accelerated Incubation witness lacks two control unit plays and the direct Spell play.'
}
if ($OriginalEagerConscript -and ($trace.Schema -ne 249 -or $trace.ModifierScenario -ne 'original-eager-conscript' -or
    -not $trace.OriginalEagerConscriptPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -lt 3)) {
    throw 'Original Eager Conscript witness lacks its control unit and both direct Spell plays.'
}
if ($OriginalSpawningPods -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-spawning-pods' -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne 3)) {
    throw 'Original Spawning Pods witness lacks its controlled Horde target and direct card play.'
}
if ($OriginalMindsOfTheirOwn -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-minds-of-their-own' -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne 3)) {
    throw 'Original Minds of Their Own witness lacks its equipped unit and direct card play.'
}
if ($OriginalMetallurgy -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-metallurgy' -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne 2)) {
    throw 'Original Metallurgy witness lacks its friendly armor target, native chooser and direct card play.'
}
if ($OriginalFertileGround -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-fertile-ground' -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Original Fertile Ground witness lacks its Horde setup, exhausted Spell scaling input and direct card play.'
}
if ($OriginalCoverOfNight -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-cover-of-night' -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Original Cover of Night witness lacks its two floor controls, phase setup and direct card play.'
}
if ($OriginalWaxenSpike -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-waxen-spike' -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne 3)) {
    throw 'Original Waxen Spike witness lacks its target/control units and direct X-cost play.'
}
if ($OriginalImpPressive -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-imp-pressive' -or
    -not $trace.OriginalImpPressivePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3)) {
    throw 'Original ImpPressive witness lacks its native Imp, protected floor and direct card play.'
}
if ($OriginalTomeOfEvergrowth -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-tome-of-evergrowth' -or
    -not $trace.OriginalTomeOfEvergrowthPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3)) {
    throw 'Original Tome of Evergrowth witness lacks its two floor controls and direct ability-setting play.'
}
if ($OriginalTomeOfTheLostPath -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-tome-of-the-lost-path' -or
    -not $trace.OriginalTomeOfTheLostPathPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3)) {
    throw 'Original Tome of the Lost Path witness lacks its two floor controls and direct ability-setting play.'
}
if ($OriginalMakeItRain -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-make-it-rain' -or
    -not $trace.OriginalMakeItRainPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3)) {
    throw 'Original Make It Rain witness lacks its two floor controls and direct damage/reward play.'
}
if ($OriginalDeathroar -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-deathroar' -or
    -not $trace.OriginalDeathroarPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Original Deathroar witness lacks its three controlled Stewards and direct damage/status-transfer play.'
}
if ($OriginalGreenRecruit) {
    $greenRecruitSchema = if ($SettleCardAnimations) { 106 } elseif ($SettleDeathDissolves) { 105 } else { 103 }
    if ($trace.Schema -ne $greenRecruitSchema -or $trace.ModifierScenario -ne 'original-green-recruit' -or
        -not $trace.OriginalGreenRecruitPrepared -or -not $trace.NativeWon) {
        throw 'Original Green Recruit witness did not complete its native Monster deployment.'
    }
}
if ($OriginalPrimordium -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-primordium' -or
    -not $trace.OriginalPrimordiumPrepared -or -not $trace.NativeWon)) {
    throw 'Original Primordium witness did not complete its native Champion deployment.'
}
if ($OriginalCheeryDeathcap -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-cheery-deathcap' -or
    -not $trace.OriginalCheeryDeathcapPrepared -or -not $trace.NativeWon)) {
    throw 'Original Cheery Deathcap witness did not complete its native Monster deployment.'
}
if ($OriginalEnthusiasticFan -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-enthusiastic-fan' -or
    -not $trace.OriginalEnthusiasticFanPrepared -or -not $trace.NativeWon)) {
    throw 'Original Enthusiastic Fan witness did not complete its native Monster deployment.'
}
if ($OriginalSecretIngredient -and ($trace.Schema -ne 103 -or $trace.ModifierScenario -ne 'original-secret-ingredient-mix' -or
    -not $trace.OriginalSecretIngredientPrepared -or -not $trace.NativeWon)) {
    throw 'Original Secret Ingredient witness did not prepare and complete its native Mix play.'
}
if ($OriginalCopyMorselTwice -and ($trace.Schema -ne 250 -or $trace.ModifierScenario -ne 'original-copy-morsel-twice' -or
    -not $trace.OriginalCopyMorselTwicePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -lt 3)) {
    throw 'Original Copy Morsel Twice witness lacks its control units and direct Spell play.'
}
if ($OriginalLazarusLeagueSpike -and ($trace.Schema -ne 251 -or $trace.ModifierScenario -ne 'original-lazarus-league-spike' -or
    -not $trace.OriginalLazarusLeagueSpikePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -lt 3)) {
    throw 'Original Lazarus League Spike witness lacks its control units and direct Spell play.'
}
if ($OriginalTomeOfContracts -and ($trace.Schema -ne 248 -or $trace.ModifierScenario -ne 'original-tome-of-contracts' -or
    -not $trace.OriginalTomeOfContractsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -lt 3)) {
    throw 'Original Tome of Contracts witness lacks two control unit plays and the direct Spell play.'
}
if ($OriginalSupportUnits -and (-not $trace.OriginalSupportUnitsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 36)) {
    throw 'Original support unit witness lacks twenty unchanged units and positive native death-resource callback controls.'
}
if ($OriginalDivineDancer -and ($trace.ModifierScenario -ne 'original-divine-dancer' -or -not $trace.OriginalSupportUnitsPrepared -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Isolated Divine Dancer witness lacks three anchor controls and one direct original-unit play.'
}
if ($OriginalIsolatedUnitBatch -and ($trace.ModifierScenario -ne 'original-isolated-unit-batch' -or -not $trace.OriginalSupportUnitsPrepared -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Isolated Branded Warrior witness lacks three anchor controls and one direct unit play.'
}
if ($OriginalIsolatedColdstrikeSiren -and ($trace.ModifierScenario -ne 'original-isolated-coldstrike-siren' -or -not $trace.OriginalSupportUnitsPrepared -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Isolated Coldstrike Siren witness lacks three anchor controls and one direct unit play.'
}
$isolatedEnergyActionCount = if ([int]$trace.OriginalIsolatedEnergyControlId -gt 0) { 1 } else { 0 }
if ($OriginalIsolatedUnitId -and ($trace.ModifierScenario -ne ('original-isolated-unit:' + $OriginalIsolatedUnitId) -or -not $trace.OriginalSupportUnitsPrepared -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne (4 + $isolatedEnergyActionCount))) {
    throw 'Isolated original unit witness lacks three anchor controls and one direct unit play.'
}
if ($OriginalIsolatedUnitIds.Count -gt 0 -and ($trace.ModifierScenario -ne ('original-isolated-unit-batch:' + ($OriginalIsolatedUnitIds -join ',')) -or
    -not $trace.OriginalSupportUnitsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne (3 + $OriginalIsolatedUnitIds.Count + $isolatedEnergyActionCount))) {
    throw 'Isolated original unit batch witness lacks three anchor controls and every requested direct unit play.'
}
if ($OriginalAttackOverrides -and (-not $trace.OriginalAttackOverridesPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 29)) {
    throw 'Original attack override witness lacks unchanged equipment and positive priority/removal damage controls.'
}
if ($OriginalReactiveUnits -and (-not $trace.OriginalReactiveUnitsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 24)) {
    throw 'Original reactive unit witness lacks ten unchanged units and positive OnHit/Incant controls.'
}
if ($OriginalBaseChampions -and (-not $trace.OriginalBaseChampionsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 24)) {
    throw 'Original base champion witness lacks eighteen unchanged base summons and three capacity controls.'
}
if ($OriginalStatusUnits -and (-not $trace.OriginalStatusUnitsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 21)) {
    throw 'Original status unit witness lacks eleven unchanged births and positive combat controls.'
}
if ($OriginalEquipmentCards -and (-not $trace.OriginalEquipmentCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 26)) {
    throw 'Original equipment witness lacks seventeen unchanged cards, attack triggers, host death and positive battle callbacks.'
}
$stasisAbilityActionCount = if ($OriginalIsolatedEquipmentIds.Count -eq 1 -and
    $OriginalIsolatedEquipmentIds[0] -eq '764f9b75-daf1-4deb-a6a2-f09964fb5296') { 1 } else { 0 }
if ($OriginalIsolatedEquipmentIds.Count -gt 0 -and ($trace.ModifierScenario -ne ('original-isolated-equipment:' + ($OriginalIsolatedEquipmentIds -join ',')) -or
    -not $trace.OriginalEquipmentCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne (4 + $OriginalIsolatedEquipmentIds.Count + $stasisAbilityActionCount))) {
    throw 'Isolated original equipment batch lacks three hosts, its energy control and every requested original equipment play.'
}
if ($OriginalSupportSpells -and (-not $trace.OriginalSupportSpellsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 27)) {
    throw 'Original support spell witness lacks thirteen unchanged originals and positive resource/healing controls.'
}
$returnedCorruptRecastCount = if ($OriginalIsolatedSpellIds.Count -gt 0 -and
    $OriginalIsolatedSpellIds[0] -eq 'bae01a8c-25dd-4a08-b08a-5f17a5f3f52a' -and
    $OriginalIsolatedSpellIds -contains '6a3633b6-4ecc-43b1-bb56-548f56cf1d60') { 1 } else { 0 }
$isolatedRoomAbilityCount = @($trace.Actions | Where-Object { $null -ne $_.Action.ActivatorRoomIndex -or $_.Action.ActivatorUnitId -ne 0 }).Count
if ($OriginalUnitAbilityId -and ($trace.OriginalUnitAbilityId -ne $OriginalUnitAbilityId -or
    @($trace.Actions | Where-Object { $_.Action.ActivatorUnitId -gt 0 }).Count -ne 1)) {
    throw 'Original unit skill witness requires exactly one positive native activation.'
}
if ($OriginalIsolatedSpellIds.Count -gt 0 -and ($trace.ModifierScenario -ne ('original-isolated-spells:' + ($OriginalIsolatedSpellIds -join ',')) -or
    -not $trace.OriginalSupportSpellsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne (4 + $OriginalIsolatedSpellIds.Count + $returnedCorruptRecastCount + $isolatedRoomAbilityCount))) {
    throw 'Isolated spell batch lacks three hosts, energy and every requested original spell play.'
}
if ($OriginalIsolatedSpellRelicIds.Count -gt 0 -and
    ($trace.OriginalOpeningRelicRosterOwners.DataId -join ',') -cne ($OriginalIsolatedSpellRelicIds -join ',')) {
    throw 'The isolated spell battle lacks its original relic roster at deployment.'
}
if ($OriginalHallowedHallsDraftRelic) {
    $cast = @($trace.Actions | Where-Object {
        $row = $_
        @($row.Before.Spawn.Train.Context.Cards.Hand | Where-Object {
            $_.InstanceId -eq $row.Action.CardInstanceId -and $_.DataId -eq $OriginalIsolatedSpellIds[0]
        }).Count -eq 1
    })
    if ($trace.GameVersion -ne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $cast.Count -ne 1 -or @($cast[0].Before.Spawn.Train.Context.Relics | Where-Object {
            $_.DataId -eq '656861c9-a96d-4c99-988c-390b75e5d8d4' -and $_.AssetKey -eq 'AlliedClassRelic' -and
            @($_.EffectTypes).Count -eq 1 -and $_.EffectTypes[0] -eq 'RelicEffectOverrideCardDraftClassType'
        }).Count -ne 1) {
        throw 'Missing the pinned original Hallowed Halls cast with AlliedClassRelic.'
    }
}
if ($OriginalEchoVaultSilver) {
    if ($trace.GameVersion -ne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d') {
        throw 'Echo Vault/Silver witness is not from the pinned original game.'
    }
    $silver = @($trace.Actions[0].Before.Spawn.Train.Context.Relics | Where-Object {
        $_.DataId -eq '1a69fbff-9f1d-4c98-92ff-a63e0ac520c5' -and
        $_.AssetKey -eq 'SilverIncreasedEmber' -and @($_.EffectTypes).Count -eq 2 -and
        $_.EffectTypes[0] -eq 'RelicEffectModifyEnergy' -and
        $_.EffectTypes[1] -eq 'RelicEffectModifyEnergyDuringDeployment'
    })
    $torchEcho = @($trace.Actions | Where-Object {
        $row = $_
        $row.Action.RoomIndex -eq 0 -and
        @($row.Before.Spawn.Train.Context.Cards.Hand | Where-Object {
            $_.InstanceId -eq $row.Action.CardInstanceId -and
            $_.DataId -eq 'f1dbd7d5-74fc-4507-aba1-dc1a8ec9393b'
        }).Count -eq 1 -and
        @($row.Actual.Spawn.Train.Context.RoomCapacities[0].Attachments | Where-Object {
            $_.Echo.CopyCardId -gt 0 -and $_.Echo.OriginalCardId -eq $row.Action.CardInstanceId
        }).Count -eq 1
    })
    $echoPreCombat = @($trace.RoomPreCombatRecords | Where-Object {
        $row = $_
        $row.Completed -and
        @( $row.Before.Context.RoomCapacities | Where-Object { $_.RoomIndex -eq 0 } |
            ForEach-Object { $_.Attachments } | Where-Object { $_.Echo.CopyCardId -gt 0 } ).Count -gt 0
    })
    if ($silver.Count -ne 1 -or $torchEcho.Count -ne 1 -or $echoPreCombat.Count -eq 0) {
        throw 'Echo Vault/Silver lacks the exact relic, remembered original Torch or native pre-combat replay.'
    }
}
if ($OriginalRearrangeSpells -and (-not $trace.OriginalRearrangeSpellsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 19)) {
    throw 'Original rearrange spell witness lacks eleven unchanged originals and positive composition controls.'
}
if ($OriginalMovementSpells -and (-not $trace.OriginalMovementSpellsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 13)) {
    throw 'Original movement spell witness lacks nine unchanged originals and tracked floor/order controls.'
}
if ($OriginalScaledDamage -and (-not $trace.OriginalScaledDamagePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 22)) {
    throw 'Original scaled damage witness lacks eleven unchanged originals and positive scaling controls.'
}
if ($OriginalHostileStatuses -and (-not $trace.OriginalHostileStatusesPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 18)) {
    throw 'Original hostile status witness lacks eleven original spells and positive status/Corruption controls.'
}
if ($OriginalResourceSpells -and (-not $trace.OriginalResourceSpellsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 13)) {
    throw 'Original resource spell witness lacks five originals and resource scaling/spending/X controls.'
}
if ($OriginalBasicDamage -and (-not $trace.OriginalBasicDamagePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 11)) {
    throw 'Original basic damage witness lacks six unchanged spells and positive damage controls.'
}
if ($OriginalFriendlyStatuses -and (-not $trace.OriginalFriendlyStatusesPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 16)) {
    throw 'Original friendly status witness lacks twelve unchanged spells and positive target controls.'
}
if ($OriginalKillResource -and (-not $trace.OriginalKillResourcesPrepared -or $trace.OriginalKillResource -ne $OriginalKillResource -or
    -not $trace.NativeWon -or @($trace.Actions).Count -ne $(if ($OriginalKillResource -eq 'Greed') { 8 } else { 13 }))) {
    throw 'Original kill resource witness lacks original spells and lethal/nonlethal resource controls.'
}
if ($OriginalPileStatus -and (-not $trace.OriginalPileStatusPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 5 -or
    @($trace.OriginalPileStatusQueries).Count -ne 24 -or -not $trace.OriginalPileStatusQueriesUnchanged -or
    @($trace.OriginalPileStatusQueries | Where-Object { -not $_.StateUnchanged }).Count -ne 0 -or @($trace.OriginalPileStatusSamples).Count -ne 2)) {
    throw 'Original Dig Deep witness lacks restored visible-deck thresholds, status controls or new/existing Horde plays.'
}
if ($OriginalScaledBuff -and (-not $trace.OriginalScaledBuffPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6 -or
    @($trace.OriginalScaledBuffSamples).Count -ne 3 -or @($trace.OriginalScaledBuffQueries).Count -ne 6 -or
    @($trace.OriginalScaledBuffQueries | Where-Object { -not $_.StateUnchanged }).Count -ne 0)) {
    throw 'Original Pyre Plating witness lacks positive/zero/large X, attack buff callbacks or unchanged override queries.'
}
if ($OriginalPileRecursion -and (-not $trace.OriginalPileRecursionPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 4 -or
    @($trace.OriginalPileRecursionQueries).Count -ne 4 -or -not $trace.OriginalPileRecursionQueriesUnchanged -or
    @($trace.OriginalPileRecursionQueries | Where-Object { -not $_.StateUnchanged }).Count -ne 0 -or @($trace.OriginalPileRecursionSamples).Count -ne 2 -or
    @($trace.OriginalPileRecursionSamples | Where-Object { -not $_.Completed }).Count -ne 0)) {
    throw 'Original Unearth Treasure witness lacks restored thresholds or completed positive/below-threshold recursion.'
}
if ($OriginalPileDraw -and (-not $trace.OriginalPileDrawPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3 -or
    @($trace.OriginalPileDrawQueries).Count -ne 5 -or -not $trace.OriginalPileDrawQueriesUnchanged -or
    @($trace.OriginalPileDrawQueries | Where-Object { -not $_.StateUnchanged }).Count -ne 0 -or @($trace.OriginalPileDrawAdjustments).Count -ne 1)) {
    throw 'Original Mulch witness lacks restored visible-deck thresholds or actual future-draw adjustment.'
}
if ($OriginalCardDrawPotion -and (@($trace.CardCycles | Where-Object { $_.Kind -eq 'Draw' -and $_.Before.DrawModifier -eq 3 -and $_.Actual.Hand.Count -eq 8 -and $_.Actual.DrawModifier -eq 0 }).Count -ne 1)) {
    throw 'Original Card Draw Potion witness lacks one native eight-card draw and modifier reset.'
}
if ($OriginalEffectApplications -and (-not $trace.OriginalEffectApplicationsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 8 -or
    @($trace.OriginalEffectApplicationsCounts).Count -ne 3 -or @($trace.OriginalEffectApplicationsSamples).Count -ne 4 -or
    @($trace.OriginalEffectApplicationsCounts | Where-Object { -not $_.StateUnchanged -or $_.ActualCount -ne $_.DirectCount }).Count -ne 0 -or
    @($trace.OriginalEffectApplicationsSamples | Where-Object { -not $_.Completed }).Count -ne 0)) {
    throw 'Original effect applications witness lacks zero/one/three X, restored queries or completed damage applications.'
}
if ($OriginalStatusRemovalScaling -and (-not $trace.OriginalStatusRemovalScalingPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6 -or
    @($trace.OriginalStatusRemovalScalingSamples).Count -ne 3 -or @($trace.OriginalStatusRemovalScalingQueries).Count -ne 12 -or
    @($trace.OriginalStatusRemovalScalingQueries | Where-Object { -not $_.StateUnchanged }).Count -ne 0)) {
    throw 'Original status-removal scaling witness is incomplete or native queries changed shared context.'
}
if ($OriginalScaledEnergy -and (-not $trace.OriginalScaledEnergyPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 5 -or
    @($trace.OriginalScaledEnergySamples | Where-Object WasPlayed).Count -ne 2 -or
    @($trace.OriginalScaledEnergySamples | Where-Object { -not $_.WasPlayed }).Count -lt 1 -or
    @($trace.OriginalScaledEnergySamples | Where-Object { -not $_.Completed }).Count -ne 0)) {
    throw 'Original scaled energy witness is incomplete.'
}
if ($OriginalSpecificCardDamage -and (-not $trace.OriginalSpecificCardDamagePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 5 -or
    @($trace.OriginalSpecificCardDamageQueries).Count -ne 12 -or -not $trace.OriginalSpecificCardDamageQueriesUnchanged -or
    @($trace.OriginalSpecificCardDamageSamples).Count -lt 2 -or @($trace.OriginalSpecificCardDamageQueries | Where-Object { -not $_.StateUnchanged }).Count -ne 0)) {
    throw 'Original specific-card damage witness is incomplete or native queries changed shared state.'
}
if ($OriginalStatusStackDamage -and (-not $trace.OriginalStatusStackDamagePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 7 -or
    @($trace.OriginalStatusStackDamageSamples).Count -ne 3 -or @($trace.OriginalStatusStackDamageSamples | Where-Object { -not $_.StateUnchanged }).Count -ne 0)) {
    throw 'Original status-stack damage witness is incomplete or native trait changed shared state.'
}
if ($OriginalCorruptRestricted -and (-not $trace.OriginalCorruptRestrictedPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 7 -or
    @($trace.OriginalCorruptRestrictedQueries).Count -ne 12 -or @($trace.OriginalCorruptRestrictedPrePlays).Count -ne 3 -or -not $trace.OriginalCorruptRestrictedQueriesUnchanged)) {
    throw 'Original Corrupt Restricted fixture lacks restored thresholds or positive pre-effect consumption.'
}
if ($OriginalOverflowCards -and (-not $trace.OriginalOverflowCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 8)) {
    throw 'Original overflow fixture lacks nonlethal and both positive Hero-team spill controls.'
}
if ($OriginalPermafrostCards -and (-not $trace.OriginalPermafrostCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6 -or
    @($trace.OriginalPermafrostCardsDraws | Where-Object Control).Count -ne 6 -or -not $trace.OriginalPermafrostCardsQueriesUnchanged)) {
    throw 'Original Permafrost fixture lacks automatic Freeze, retention, repeated callbacks or redraw plays.'
}
if ($HoldoverCalibration -and (-not $trace.HoldoverCalibrationPrepared -or -not $trace.HoldoverControlsUnchanged -or
    @($trace.HoldoverCallbacks | Where-Object Control).Count -ne 48 -or
    @($trace.HoldoverCallbacks | Where-Object { $null -eq $_.Before -or $null -eq $_.After }).Count -ne 0 -or
    @($trace.HoldoverCallbacks | Where-Object { -not $_.Control -and $_.Kind -eq 'PreDraw' -and
        @($_.Before.MaskDescriptor.BaseTraits | Where-Object { $_.RuntimeType -eq 'CardTraitRetain' -and $_.HoldoverPending }).Count -gt 0 }).Count -eq 0)) {
    throw 'Holdover calibration lacks complete restored controls or a positive natural pre-draw callback.'
}
if ($OriginalUnplayableCards -and (-not $trace.OriginalUnplayableCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3 -or
    @($trace.OriginalUnplayableCardsQueries).Count -ne 12 -or -not $trace.OriginalUnplayableCardsQueriesUnchanged)) {
    throw 'Original Unplayable fixture lacks restored rejection queries, retention or Refine smelt.'
}
if ($OriginalLimitedRange -and (-not $trace.OriginalLimitedRangePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 3 -or
    @($trace.OriginalLimitedRangeQueries).Count -ne 12 -or -not $trace.OriginalLimitedRangeQueriesUnchanged)) {
    throw 'Original Limited Range fixture lacks top/Pyre plays or restored native range queries.'
}
if ($OriginalHandCosts -and (-not $trace.OriginalHandCostsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 15 -or @($trace.OriginalHandCostsSamples).Count -ne 16)) {
    throw 'Original hand cost fixture did not finish its stacking, type, numeric-order and removal controls.'
}
if ($OriginalUnpurgableCards -and (-not $trace.OriginalUnpurgableCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 7)) {
    throw 'Original Unpurgable fixture did not finish its battle purge/play/unplayed controls.'
}
if ($OriginalRoomStatusDamage -and (-not $trace.OriginalRoomStatusDamagePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 14)) {
    throw 'Original room-status damage fixture did not finish its zero/positive and team/floor controls.'
}
if ($OriginalCorruptionDamage -and (-not $trace.OriginalCorruptionDamagePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 10)) {
    throw 'Original corruption-damage fixture did not finish its accumulation/fill-to-max and selected-floor controls.'
}
if ($OriginalXStatusCards -and (-not $trace.OriginalXStatusCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 10)) {
    throw 'Original X-status cards scenario lacks its positive/zero X plays or completed win.'
}
if ($OriginalXBanishedSpike -and (-not $trace.OriginalXBanishedSpikePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Original Spike of the Banished scenario lacks its positive/zero X plays or completed win.'
}
if ($OriginalXLunaSpike -and (-not $trace.OriginalXLunaSpikePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Original Spike of the Luna Coven scenario lacks its positive/zero X plays or completed win.'
}
if ($OriginalXStygianSpike -and (-not $trace.OriginalXStygianSpikePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Original Spike of the Stygian scenario lacks its positive/zero X plays or completed win.'
}
if ($OriginalXWurmkinSpike -and (-not $trace.OriginalXWurmkinSpikePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 4)) {
    throw 'Original Wurmkin Spike scenario lacks its positive/zero X plays or completed win.'
}
if ($OriginalMineCollapse -and (-not $trace.OriginalMineCollapsePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 8)) {
    throw 'Original Mine Collapse scenario lacks its lethal/refund/zero-X plays or completed win.'
}
if ($OriginalImpOlate -and (-not $trace.OriginalImpOlatePrepared -or $trace.OriginalImpOlateImpWitnessId -le 0 -or
        -not $trace.NativeWon -or @($trace.Actions).Count -ne 2)) {
    throw 'Original Imp Olate scenario lacks its native Imp witness, protector/card play or completed win.'
}
if ($OriginalPyreshot -and (-not $trace.OriginalPyreshotPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 2)) {
    throw 'Original Pyreshot scenario lacks its protector/card play or completed win.'
}
if ($OriginalRetch -and (-not $trace.OriginalRetchPrepared -or $trace.OriginalRetchEatenWitnessId -le 0 -or
        -not $trace.NativeWon -or @($trace.Actions).Count -ne 2)) {
    throw 'Original Retch scenario lacks its Eaten Monster witness, protector/card play or completed win.'
}
if ($OriginalXDamageCards -and (-not $trace.OriginalXDamageCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 9)) {
    throw 'Original X-damage cards scenario lacks its original zero/positive plays or completed win.'
}
if ($OriginalStrongMagicCards -and (-not $trace.OriginalStrongMagicCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 8)) {
    throw 'Original strong-magic cards scenario lacks its original plays or completed win.'
}
if ($OriginalConsumeCards -and (-not $trace.OriginalConsumeCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 10)) {
    throw 'Original Consume cards scenario lacks its original plays or completed win.'
}
if ($InfernoRoom -and (-not $trace.InfernoRoomPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 5 -or @($trace.RoomPreCombatRecords).Count -lt 3)) {
    throw 'Inferno Room requires original pre-combat damage pulses, replacement/restoration and five actual plays in a native win.'
}
if ($OriginalPiercingCards -and (-not $trace.OriginalPiercingCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6)) {
    throw 'Original piercing cards require the unchanged three spells, ordinary shield control and six actual plays in a native win.'
}
if ($MushyRoom -and (-not $trace.MushyRoomPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 5 -or @($trace.RoomPostCombatRecords).Count -lt 2)) {
    throw 'Mushy Room requires original enemy status pulses, replacement/restoration and five actual plays in a native win.'
}
if ($GrowRoom -and (-not $trace.GrowRoomPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 5 -or @($trace.RoomPostCombatRecords).Count -lt 2)) {
    throw 'Grow Room requires original room pulses, replacement/restoration, floor controls and five actual plays in a native win.'
}
if ($Planetarium -and (-not $trace.PlanetariumPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 10)) {
    throw 'Planetarium requires original rooms, later birth, floor/damage controls, replacement/restoration and ten actual plays in a native win.'
}
if ($Memorial -and (-not $trace.MemorialPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 8)) {
    throw 'Memorial requires native Endless death/redraw/rebirth, replacement, ordinary second death and eight actual plays in a win.'
}
if ($ZoneOfSilence -and (-not $trace.ZoneOfSilencePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 5)) {
    throw 'Zone of Silence requires enemy birth, original room replacement/reactivation and five actual actions in a native win.'
}
if ($StewardsQuarters -and (-not $trace.StewardsQuartersPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 7)) {
    throw 'Stewards Quarters requires original room, replacement/restoration and subtype/floor/birth controls in a native win.'
}
if ($EngineUpgrade -and (-not $trace.EngineUpgradePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6)) {
    throw 'Engine Upgrade requires both original rooms and both successive replacements in a native win.'
}
if ($Goldmance -and (-not $trace.GoldmancePrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 7)) {
    throw 'Goldmance requires all four units, two original ability activations and Hoard adjustment in a native win.'
}
if ($OriginalDeckSpell -and (-not $trace.OriginalDeckSpellPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6)) {
    throw 'Original Great Decay requires all six unit/spell plays and a native win.'
}
if ($OriginalDeepOffering -and (-not $trace.OriginalDeepOfferingPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalDeepOfferingCardIds).Count -ne 3)) {
    throw 'Original Deep Offering requires one matched play, a controlled discard/draw witness and a native win.'
}
if ($OriginalMolded -and (-not $trace.OriginalMoldedPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalMoldedCardIds).Count -ne 4)) {
    throw 'Original Molded requires one matched play, controlled Exhaust targets and a native win.'
}
if ($OriginalBrokenMemories -and (-not $trace.OriginalBrokenMemoriesPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalBrokenMemoriesCardIds).Count -ne 4)) {
    throw 'Original Broken Memories requires one matched play, controlled Exhaust targets and a native win.'
}
if ($OriginalWickedBlaze -and (-not $trace.OriginalWickedBlazePrepared -or -not $trace.NativeWon -or
    @($trace.OriginalWickedBlazeCardIds).Count -ne 4)) {
    throw 'Original Wicked Blaze requires one matched play, controlled Exhaust targets and a native win.'
}
if ($OriginalOfferingToken -and ($trace.Schema -ne 255 -or -not $trace.OriginalOfferingTokenPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalOfferingTokenCardIds).Count -ne 4)) {
    throw 'Original Offering Token requires one matched play, controlled draw/discard cards and a native win.'
}
if ($OriginalMoonRitual -and ($trace.Schema -ne 256 -or -not $trace.OriginalMoonRitualPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalMoonRitualCardIds).Count -ne 2)) {
    throw 'Original Moon Ritual requires one matched play, a controlled Monster target and a native win.'
}
if ($OriginalSelfPurgeEnergyGain -and ($trace.Schema -ne 257 -or -not $trace.OriginalSelfPurgeEnergyGainPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalSelfPurgeEnergyGainCardIds).Count -ne 3)) {
    throw 'Original Self-Purge Energy Gain requires one matched play, a controlled draw card and a native win.'
}
if ($OriginalSmeltedTreasure -and ($trace.Schema -ne 258 -or -not $trace.OriginalSmeltedTreasurePrepared -or -not $trace.NativeWon -or
    @($trace.OriginalSmeltedTreasureCardIds).Count -ne 2)) {
    throw 'Original Smelted Treasure requires one matched play, a controlled friendly target and a native win.'
}
if ($OriginalPyreGro -and ($trace.Schema -ne 259 -or -not $trace.OriginalPyreGroPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalPyreGroCardIds).Count -ne 2)) {
    throw 'Original PyreGro requires one matched play, scheduled draw/energy effects and a native win.'
}
if ($OriginalDeadlyVariant -and ($trace.Schema -ne 260 -or -not $trace.OriginalDeadlyVariantPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalDeadlyVariantCardIds).Count -ne 2)) {
    throw 'Original Deadly Variant requires one matched play, a controlled Debuff target and a native win.'
}
if ($OriginalDrain -and ($trace.Schema -ne 261 -or -not $trace.OriginalDrainPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalDrainCardIds).Count -ne 3)) {
    throw 'Original Drain requires one matched play, a controlled Debuff target and eligible discard card.'
}
if ($OriginalStarterFrostbiteDiscard -and ($trace.Schema -ne 262 -or -not $trace.OriginalStarterFrostbiteDiscardPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalStarterFrostbiteDiscardCardIds).Count -ne 3)) {
    throw 'Original Starter Frostbite Discard requires one matched play, an enemy-front Poison target and eligible discard card.'
}
if ($OriginalFeedingFrenzy -and ($trace.Schema -ne 263 -or -not $trace.OriginalFeedingFrenzyPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalFeedingFrenzyCardIds).Count -ne 3)) {
    throw 'Original Feeding Frenzy requires one matched play, a single enemy-room Dazed target and one discard-hand card.'
}
if ($OriginalTitansGratitude -and ($trace.Schema -ne 264 -or -not $trace.OriginalTitansGratitudePrepared -or -not $trace.NativeWon -or
    @($trace.OriginalTitansGratitudeCardIds).Count -ne 3)) {
    throw 'Original Titan''s Gratitude requires one matched play, a single enemy-front 60-damage target and one discard candidate.'
}
if ($OriginalPerfectInsanity -and ($trace.Schema -ne 265 -or -not $trace.OriginalPerfectInsanityPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalPerfectInsanityCardIds).Count -ne 2)) {
    throw 'Original Perfect Insanity requires one matched play, six selected-room corruption and a durable upgrade target.'
}
if ($OriginalStarterReform -and ($trace.Schema -ne 266 -or -not $trace.OriginalStarterReformPrepared -or -not $trace.NativeWon -or
    @($trace.OriginalStarterReformCardIds).Count -ne 3)) {
    throw 'Original Starter Reform requires one matched play and a sole controlled Exhausted Monster candidate.'
}
if ($OriginalRapidRaise -and ($trace.Schema -ne 267 -or -not $trace.OriginalRapidRaisePrepared -or -not $trace.NativeWon -or
    @($trace.OriginalRapidRaiseCardIds).Count -ne 4)) {
    throw 'Original Rapid Raise requires one matched play and exactly two controlled Exhausted Monster candidates.'
}
if ($OriginalStatusCards -and (-not $trace.OriginalStatusCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 6)) {
    throw 'Original status cards require all six unit/spell plays and a native win.'
}
if ($OriginalForgeCards -and (-not $trace.OriginalForgeCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 8)) {
    throw 'Original forge cards require all eight unit/spell plays and a native win.'
}
if ($OriginalRoomCards -and (-not $trace.OriginalRoomCardsPrepared -or -not $trace.NativeWon -or @($trace.Actions).Count -ne 10)) {
    throw 'Original room-card native evidence is incomplete.'
}
if ($Mixalot -and (-not $trace.MixalotPrepared -or -not $trace.NativeWon -or @($trace.MixalotRecords).Count -ne 4 -or
    @($trace.MixalotRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Mixalot native evidence is incomplete.'
}
if ($AdaptiveMutation -and (-not $trace.AdaptiveMutationPrepared -or -not $trace.NativeWon -or @($trace.AdaptiveMutationRecords).Count -ne 3 -or
    @($trace.AdaptiveMutationRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Adaptive Mutation native evidence is incomplete.'
}
if ($Preserve -and (-not $trace.PreservePrepared -or -not $trace.NativeWon -or @($trace.PreserveRecords).Count -ne 3 -or
    @($trace.PreserveRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Preserve native evidence is incomplete.'
}
if (($CardDuplicate -or $StardustInvocation) -and (-not $trace.CardDuplicatePrepared -or -not $trace.NativeWon -or @($trace.CardDuplicateRecords).Count -ne 2 -or
    @($trace.CardDuplicateRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Card duplication native evidence is incomplete.'
}
if ($ArmamentDrive -and (-not $trace.ArmamentDrivePrepared -or -not $trace.NativeWon -or
    @($trace.CardGenerations).Count -ne 4 -or @($trace.CardGenerations | Where-Object Difference -NE $null).Count -ne 0)) {
    throw 'Armament Drive native evidence is incomplete or mismatched.'
}
if ($RunCardGeneration -and (-not $trace.RunCardGenerationPrepared -or -not $trace.NativeWon -or
    @($trace.CardGenerations).Count -lt 8 -or @($trace.CardGenerations | Where-Object Difference -NE $null).Count -ne 0)) {
    throw 'Run-card generation native evidence is incomplete or mismatched.'
}
if ($RestorationDetonation -and (-not $trace.RestorationDetonationPrepared -or -not $trace.NativeWon -or
    @($trace.RestorationDetonationRecords).Count -ne 4 -or
    @($trace.RestorationDetonationRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Restoration Detonation requires four completed original casts.'
}
if ($SoldierOfFortune -and (-not $trace.SoldierOfFortunePrepared -or -not $trace.NativeWon -or
    -not $trace.SoldierOfFortuneEmptyTargetTest -or @($trace.SoldierOfFortuneGoldTests).Count -ne 4 -or
    @($trace.SoldierOfFortuneGoldTests | Where-Object { $_.Returned -ne ($_.Gold -ge 30) }).Count -ne 0 -or
    @($trace.SoldierOfFortuneNullRecords).Count -ne 3 -or
    @($trace.SoldierOfFortuneNullRecords | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -ne 0)) {
    throw 'Soldier of Fortune requires paid draws, insufficient-gold tests and completed empty-target no-ops.'
}
if ($ForcedFeeding -and (-not $trace.ForcedFeedingDeploymentRejected -or
    $trace.ForcedFeedingCaptureFailures -ne 0 -or $trace.ForcedFeedingMismatches -ne 0 -or
    $trace.ForcedFeedingUnsupported -ne 0 -or $trace.ForcedFeedingPending -ne 0 -or
    @($trace.ForcedFeedingRecords | Where-Object { $_.Meals -gt 0 }).Count -lt 2 -or
    @($trace.ForcedFeedingRecords | Where-Object { $_.Meals -eq 0 }).Count -lt 1)) {
    throw 'Forced feeding native evidence is incomplete or divergent.'
}
if ($ShroudSpikeFeeding -and (-not $trace.ShroudSpikeFeeding -or
    @($trace.ForcedFeedingRecords | Where-Object { $_.Meals -gt 0 -and $_.TriggerCount -eq 6 }).Count -eq 0 -or
    @($trace.ForcedFeedingRecords | Where-Object { $_.Meals -gt 0 -and $_.TriggerCount -eq 0 }).Count -eq 0)) {
    throw 'Shroud Spike needs both a paid six-trigger meal and a zero-cost consumed meal.'
}
if ($OriginalOpeningForsakenTrial -and (-not $trace.OriginalOpeningForsakenTrial -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    @($trace.RelicOpeningMorselApplications).Count -ne 2)) {
    throw 'Original Forsaken trial needs both unchanged ordered enemy-spawn effects and a settled native win.'
}
if ($OriginalOpeningSpikeRocksTrial -and (-not $trace.OriginalOpeningSpikeRocksTrial -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalOpeningMorselsCaptureFailures -ne 0 -or $trace.OriginalOpeningMorselsMismatches -ne 0 -or
    $trace.OriginalOpeningMorselsUnsupported -ne 0 -or $trace.OriginalOpeningMorselsPending -ne 0 -or
    @($trace.RelicOpeningMorselApplications).Count -ne 3)) {
    throw 'Original SpikeRocksT2 trial needs all three unchanged ordered enemy-spawn effects and a settled native win.'
}
if ($OriginalOpeningMorselsRelic -and ($trace.Schema -ne 243 -or -not $trace.OriginalOpeningMorselsPrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalOpeningMorselsCaptureFailures -ne 0 -or $trace.OriginalOpeningMorselsMismatches -ne 0 -or
    $trace.OriginalOpeningMorselsUnsupported -ne 0 -or $trace.OriginalOpeningMorselsPending -ne 0 -or
    @($trace.RelicOpeningMorselApplications).Count -ne 3 -or
    @($trace.NativeMorselFeeding | Where-Object { $_.ExpectedEaten -gt 0 }).Count -eq 0)) {
    throw 'Original opening Morsels native evidence is incomplete or divergent.'
}
if ($OriginalDecayDeathRelic) {
    $decayCurrent = $trace.GameModuleMvid -eq 'bf93f060-beda-46b1-b808-95ebf1e9a99d'
    $decayEvidencePresent = if ($decayCurrent) { $trace.OriginalDecayDeathHeroTargetControlsCompleted -and
        @($trace.RelicDecayDeathApplications).Count -ge 3 -and @($trace.Actions).Count -gt 0 }
        else { @($trace.RelicDecayDeathApplications).Count -ge 2 -and @($trace.Actions).Count -eq 6 }
    if ($trace.Schema -ne 242 -or -not $trace.OriginalDecayDeathPrepared -or
        $trace.ModifierScenario -ne 'original-decay-death' -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
        $trace.OriginalDecayDeathCaptureFailures -ne 0 -or $trace.OriginalDecayDeathMismatches -ne 0 -or
        $trace.OriginalDecayDeathUnsupported -ne 0 -or $trace.OriginalDecayDeathPending -ne 0 -or -not $decayEvidencePresent) {
        throw 'Original Decay-death native evidence is incomplete or divergent.'
    }
}
if ($OriginalBoneDogRelic -and ($trace.Schema -ne 241 -or -not $trace.OriginalBoneDogPrepared -or
    $trace.ModifierScenario -ne 'original-bone-dog' -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalBoneDogCaptureFailures -ne 0 -or $trace.OriginalBoneDogMismatches -ne 0 -or
    $trace.OriginalBoneDogUnsupported -ne 0 -or $trace.OriginalBoneDogPending -ne 0 -or
    @($trace.RelicBoneDogRecords).Count -lt 2 -or @($trace.Actions).Count -ne 1)) {
    throw 'Original Bone Dog native evidence is incomplete or divergent.'
}
if ($OriginalGrosMichelRelic -and ($trace.Schema -ne 240 -or -not $trace.OriginalGrosMichelPrepared -or
    $trace.ModifierScenario -ne 'original-gros-michel' -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalGrosMichelCaptureFailures -ne 0 -or $trace.OriginalGrosMichelMismatches -ne 0 -or
    $trace.OriginalGrosMichelUnsupported -ne 0 -or $trace.OriginalGrosMichelPending -ne 0 -or
    @($trace.RelicGrosMichelRecords).Count -lt 12 -or @($trace.Actions).Count -ne 3)) {
    throw 'Original Gros Michel native evidence is incomplete or divergent.'
}
if ($OriginalSpawnRetreatRelic -and ($trace.Schema -ne 239 -or -not $trace.OriginalSpawnRetreatPrepared -or
    $trace.ModifierScenario -ne 'original-spawn-retreat' -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalSpawnRetreatCaptureFailures -ne 0 -or $trace.OriginalSpawnRetreatMismatches -ne 0 -or
    $trace.OriginalSpawnRetreatUnsupported -ne 0 -or $trace.OriginalSpawnRetreatPending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2 -or @($trace.RelicSpawnRetreatRecords).Count -lt 20)) {
    throw 'Original spawn retreat acceptance failed.'
}
if ($OriginalWhelpCooldownRelic -and ($trace.Schema -ne 238 -or -not $trace.OriginalWhelpCooldownPrepared -or
    $trace.ModifierScenario -ne 'original-whelp-spawn-cooldown' -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalWhelpCooldownCaptureFailures -ne 0 -or $trace.OriginalWhelpCooldownMismatches -ne 0 -or
    $trace.OriginalWhelpCooldownUnsupported -ne 0 -or $trace.OriginalWhelpCooldownPending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 6 -or @($trace.RelicWhelpCooldownRecords).Count -lt 20)) {
    throw 'Original Whelp spawn cooldown acceptance failed.'
}
if ($OriginalCardTypeSequenceRelic -and ($trace.Schema -ne 237 -or -not $trace.OriginalCardTypeSequencePrepared -or
    $trace.ModifierScenario -ne 'original-card-type-sequence' -or -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalCardTypeSequenceCaptureFailures -ne 0 -or $trace.OriginalCardTypeSequenceMismatches -ne 0 -or
    $trace.OriginalCardTypeSequenceUnsupported -ne 0 -or $trace.OriginalCardTypeSequencePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 10 -or @($trace.RelicCardTypeSequenceRecords).Count -lt 20)) {
    throw 'Original three-card-type sequence acceptance failed.'
}
if ($OriginalExpensiveCardUpgradeRelic -and ($trace.Schema -ne 235 -or $trace.OriginalExpensiveCardUpgradeSchema -ne 235 -or
    $trace.ModifierScenario -ne 'original-expensive-card-upgrade' -or -not $trace.OriginalExpensiveCardUpgradePrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalExpensiveCardUpgradeCaptureFailures -ne 0 -or $trace.OriginalExpensiveCardUpgradeMismatches -ne 0 -or
    $trace.OriginalExpensiveCardUpgradeUnsupported -ne 0 -or $trace.OriginalExpensiveCardUpgradePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 4 -or @($trace.RelicExpensiveCardUpgradeRecords).Count -lt 15)) {
    throw 'Original expensive-card Permafrost acceptance failed.'
}
if ($OriginalRandomDrawCostRelic -and ($trace.Schema -ne 233 -or $trace.OriginalRandomDrawCostSchema -ne 233 -or
    $trace.ModifierScenario -ne 'original-random-draw-cost' -or -not $trace.OriginalRandomDrawCostPrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalRandomDrawCostCaptureFailures -ne 0 -or $trace.OriginalRandomDrawCostMismatches -ne 0 -or
    $trace.OriginalRandomDrawCostUnsupported -ne 0 -or $trace.OriginalRandomDrawCostPending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2 -or @($trace.RelicRandomDrawCostRecords).Count -lt 16)) {
    throw 'Original RandomCardCostOnDraw acceptance failed.'
}
if ($OriginalMooncycleFaeRelic -and ($trace.Schema -ne 232 -or $trace.OriginalMooncycleFaeSchema -ne 232 -or
    $trace.ModifierScenario -ne 'original-mooncycle-fae' -or -not $trace.OriginalMooncycleFaePrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalMooncycleFaeCaptureFailures -ne 0 -or $trace.OriginalMooncycleFaeMismatches -ne 0 -or
    $trace.OriginalMooncycleFaeUnsupported -ne 0 -or $trace.OriginalMooncycleFaePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 3 -or
    @($trace.RelicMooncycleFaeApplications).Count -lt 2 -or
    @($trace.RelicMooncycleFaeTests | Where-Object EmptyControl).Count -ne 1)) {
    throw 'Original MooncycleFaeAddMagicPower acceptance failed.'
}
if ($OriginalRandomHandUpgradeRelic -and ($trace.Schema -ne 230 -or $trace.OriginalRandomHandUpgradeSchema -ne 230 -or
    $trace.ModifierScenario -ne 'original-random-hand-upgrade' -or -not $trace.OriginalRandomHandUpgradePrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalRandomHandUpgradeCaptureFailures -ne 0 -or $trace.OriginalRandomHandUpgradeMismatches -ne 0 -or
    $trace.OriginalRandomHandUpgradeUnsupported -ne 0 -or $trace.OriginalRandomHandUpgradePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 6 -or
    @($trace.RelicRandomHandUpgradeRecords | Where-Object Phase -eq 'ApplyPlay').Count -ne 2 -or
    @($trace.RelicRandomHandUpgradeRecords | Where-Object Phase -eq 'ApplyDiscard').Count -ne 2)) {
    throw 'Original random hand-upgrade acceptance failed.'
}
if ($OriginalRandomFreezeRelic -and ($trace.Schema -ne 229 -or $trace.OriginalRandomFreezeSchema -ne 229 -or
    $trace.ModifierScenario -ne 'original-random-freeze' -or -not $trace.OriginalRandomFreezePrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalRandomFreezeCaptureFailures -ne 0 -or $trace.OriginalRandomFreezeMismatches -ne 0 -or
    $trace.OriginalRandomFreezeUnsupported -ne 0 -or $trace.OriginalRandomFreezePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2 -or
    @($trace.RelicRandomFreezeApplications).Count -ne 2 -or
    @($trace.RelicRandomFreezeTests | Where-Object { -not $_.Result }).Count -lt 1)) {
    throw 'Original random-freeze acceptance failed.'
}
if ($OriginalFreezeReduceCostRelic -and ($trace.Schema -ne 228 -or $trace.OriginalFreezeCostSchema -ne 228 -or
    $trace.ModifierScenario -ne 'original-freeze-reduce-cost' -or -not $trace.OriginalFreezeCostPrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalFreezeCostCaptureFailures -ne 0 -or $trace.OriginalFreezeCostMismatches -ne 0 -or
    $trace.OriginalFreezeCostUnsupported -ne 0 -or $trace.OriginalFreezeCostPending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 3 -or
    @($trace.RelicFreezeCostApplications | Where-Object Room -eq 0).Count -lt 2)) {
    throw 'Original freeze-cost acceptance failed.'
}
if ($OriginalChanceToSilenceRelic -and ($trace.Schema -ne 227 -or $trace.OriginalSpawnSilenceSchema -ne 227 -or
    $trace.ModifierScenario -ne 'original-chance-to-silence' -or -not $trace.OriginalSpawnSilencePrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalSpawnSilenceCaptureFailures -ne 0 -or $trace.OriginalSpawnSilenceMismatches -ne 0 -or
    $trace.OriginalSpawnSilenceUnsupported -ne 0 -or $trace.OriginalSpawnSilencePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2 -or
    @($trace.RelicSpawnSilenceApplications).Count -lt 2)) {
    throw 'Original spawn-silence acceptance failed.'
}
if ($OriginalKillAttackRelic -and ($trace.Schema -ne 226 -or $trace.OriginalKillAttackSchema -ne 226 -or
    $trace.ModifierScenario -ne 'original-kill-attack' -or -not $trace.OriginalKillAttackPrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalKillAttackCaptureFailures -ne 0 -or $trace.OriginalKillAttackMismatches -ne 0 -or
    $trace.OriginalKillAttackUnsupported -ne 0 -or $trace.OriginalKillAttackPending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2 -or
    @($trace.RelicKillAttackApplications).Count -lt 2)) {
    throw 'Original kill-attack acceptance failed.'
}
if ($OriginalHealDamageRelic -and ($trace.Schema -ne 225 -or $trace.OriginalHealDamageSchema -ne 225 -or
    $trace.ModifierScenario -ne 'original-heal-to-damage' -or -not $trace.OriginalHealDamagePrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalHealDamageCaptureFailures -ne 0 -or $trace.OriginalHealDamageMismatches -ne 0 -or
    $trace.OriginalHealDamageUnsupported -ne 0 -or $trace.OriginalHealDamagePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 9 -or
    @($trace.RelicHealDamageApplications).Count -ne 4)) {
    throw 'Original heal-to-damage acceptance failed.'
}
if ($OriginalBurnoutDamageRelic -and ($trace.Schema -ne 224 -or $trace.OriginalBurnoutDamageSchema -ne 224 -or
    $trace.ModifierScenario -ne 'original-burnout-death-damage' -or -not $trace.OriginalBurnoutDamagePrepared -or
    -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
    $trace.OriginalBurnoutDamageCaptureFailures -ne 0 -or $trace.OriginalBurnoutDamageMismatches -ne 0 -or
    $trace.OriginalBurnoutDamageUnsupported -ne 0 -or $trace.OriginalBurnoutDamagePending -ne 0 -or
    @($trace.RelicBurnoutDamageApplications | Where-Object EffectIndex -eq 0).Count -lt 1 -or
    @($trace.RelicBurnoutDamageApplications | Where-Object EffectIndex -eq 1).Count -lt 1)) {
    throw 'Original burnout/death damage acceptance failed.'
}
if ($OriginalRandomRoomCapacityMutator) {
    $callbacks = @($trace.OriginalRandomRoomCapacityCallbacks)
    $controls = @($trace.Actions | Where-Object ScenarioAction)
    $witness = $trace.OriginalRandomRoomCapacityWitness
    if (-not $trace.OriginalRandomRoomCapacityPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $controls.Count -ne 3 -or -not $witness.NativeBlocked -or -not $witness.NativeOtherFits -or
        $controls[0].Action.CardInstanceId -ne $witness.FirstCardId -or $controls[0].Action.RoomIndex -ne $witness.ReducedFloor -or
        $controls[1].Action.CardInstanceId -ne $witness.BlockedCardId -or $controls[1].Action.RoomIndex -ne $witness.AlternateFloor -or
        @($callbacks | Where-Object { -not $_.Completed }).Count -ne 0 -or
        @($callbacks | Where-Object { $_.Kind -eq 'Apply' -and $_.Before.Turn -eq 0 }).Count -ne 1 -or
        @($callbacks | Where-Object { $_.Kind -eq 'Apply' -and $_.Before.Turn -ne 0 }).Count -ne 0 -or
        @($callbacks | Where-Object { $_.Kind -eq 'Test' -and $_.Passed -and $_.Before.Turn -eq 0 }).Count -ne 1 -or
        @($callbacks | Where-Object { $_.Kind -eq 'Test' -and -not $_.Passed -and $_.Before.Turn -gt 0 }).Count -lt 1 -or
        ($trace.OriginalRandomRoomCapacityDefinition | ConvertTo-Json -Compress -Depth 6) -cne
        ($trace.OriginalRandomRoomCapacityDefinitionAfter | ConvertTo-Json -Compress -Depth 6)) {
        throw 'Random room capacity lacks its unchanged mutator, natural opening application, deployment capacity witness or exact battle successors.'
    }
    Write-Output "ORIGINAL-RANDOM-ROOM-CAPACITY PASS: floor $($witness.ReducedFloor) $($witness.OriginalMaximum) -> $($witness.Maximum), a rejected unit deployed on floor $($witness.AlternateFloor), and no later-turn application."
}
if ($OriginalAfterDrawSpawn) {
    $spawnCallbacks = @($trace.OriginalAfterDrawSpawnCallbacks)
    if (-not $trace.OriginalAfterDrawSpawnPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $spawnCallbacks.Count -lt 2 -or -not $spawnCallbacks[0].Deployment -or
        @($spawnCallbacks | Where-Object { -not $_.Deployment }).Count -eq 0 -or
        @($spawnCallbacks | Where-Object { $null -eq $_.After }).Count -ne 0) {
        throw 'The original after-draw spawn did not settle in deployment and a later turn.'
    }
    Write-Output "ORIGINAL-AFTER-DRAW-SPAWN PASS: $OriginalAfterDrawSpawn settled $($spawnCallbacks.Count) callbacks."
}
if ($OriginalHoldoverGrant) {
    if (-not $trace.OriginalHoldoverGrantPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.GameVersion -ne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $trace.OriginalHoldoverGrantTorch -le 0 -or
        @($trace.OriginalHoldoverGrantCallbacks | Where-Object { $null -eq $_.After }).Count -ne 0) {
        throw 'Original Holdover hand grant lacked a settled native battle.'
    }
    Write-Output "ORIGINAL-HOLDOVER-GRANT PASS: $(@($trace.OriginalHoldoverGrantCallbacks).Count) native callbacks."
}
if ($OriginalThikBattle) {
    $thikCards = $trace.OriginalThikCards
    $thikControls = @($trace.Actions | Where-Object ScenarioAction)
    if (-not $trace.OriginalThikPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.OriginalThikDefinition.Tier -ne $OriginalThikTier -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        ($trace.OriginalThikCallbacks.Delta -join ',') -cne '1,0,-1' -or $thikControls.Count -ne 5 -or
        $thikControls[0].Action.CardInstanceId -ne $thikCards.GeneratorId -or
        $thikControls[1].Action.CardInstanceId -ne $thikCards.PurgeCardId) {
        throw 'Original Thik battle did not settle all controlled native actions and successors.'
    }
    Write-Output "ORIGINAL-THIK-BATTLE PASS: tier $OriginalThikTier added one permanent card, purged a temporary card, and removed one permanent card."
}
if ($OriginalElleTier) {
    $definition = $trace.OriginalElleDefinition
    $acquisition = $trace.OriginalElleAcquisition
    $witness = $trace.OriginalElleWitness
    $controls = @($trace.Actions | Where-Object ScenarioAction)
    if (-not $trace.OriginalEllePrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $definition.Tier -ne $OriginalElleTier -or @($acquisition.UpgradedIds).Count -ne ($OriginalElleTier + 1) -or
        $witness.CarrierId -notin $acquisition.UpgradedIds -or $controls.Count -ne 4 -or
        $controls[3].Action.CardInstanceId -ne $witness.CarrierId -or
        ($acquisition.After | ConvertTo-Json -Compress -Depth 8) -cne ($acquisition.AfterReattach | ConvertTo-Json -Compress -Depth 8) -or
        ($definition | ConvertTo-Json -Compress -Depth 8) -cne
        ($trace.OriginalElleDefinitionAfter | ConvertTo-Json -Compress -Depth 8)) {
        throw 'Elle lacks the expected permanent original upgrades, native carrier play or exact battle successors.'
    }
    Write-Output "ORIGINAL-ELLE PASS: tier $OriginalElleTier upgraded $(@($acquisition.UpgradedIds).Count) owned cards, preserved Rewards RNG on reattach, and played an upgraded Torch."
}
if ($OriginalMollisCycleOfLife) {
    $definition = $trace.OriginalMollisCycleOfLifeDefinition
    $installed = $trace.OriginalMollisCycleOfLifeInstalledUpgrade
    $plays = @($trace.Actions | Where-Object { $_.Action.CardInstanceId -eq $trace.OriginalMollisCycleOfLifeCardId })
    if (-not $trace.OriginalMollisCycleOfLifePrepared -or -not $trace.TerminalEffectsSettled -or
        $definition.SoulKey -cne 'MollisT3' -or -not $installed.AvoidClobbering -or
        $installed.AddedTraits[0].RuntimeType -cne 'CardTraitJuice4' -or $plays.Count -ne 1 -or
        ($definition | ConvertTo-Json -Compress -Depth 24) -cne
        ($trace.OriginalMollisCycleOfLifeDefinitionAfter | ConvertTo-Json -Compress -Depth 24)) {
        throw 'Original Mollis lacks its unchanged Soul assignment and single settled Cycle of Life cast.'
    }
    $play = $plays[0]
    $before = $play.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $play.Action.TargetUnitId
    $after = $play.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $play.Action.TargetUnitId
    $spikesBefore = ($before.Statuses | Where-Object Id -EQ 'spikes').Stacks
    $spikesAfter = ($after.Statuses | Where-Object Id -EQ 'spikes').Stacks
    $armorBefore = ($before.Statuses | Where-Object Id -EQ 'armor').Stacks
    $armorAfter = ($after.Statuses | Where-Object Id -EQ 'armor').Stacks
    if (-not $before -or -not $after -or $play.Before.Energy - $play.Actual.Energy -ne 3 -or
        $after.Health - $before.Health -ne 10 -or $after.MaxHealth - $before.MaxHealth -ne 10 -or
        [int]$spikesAfter - [int]$spikesBefore -ne 32 -or [int]$armorAfter - [int]$armorBefore -ne 12) {
        throw 'Original Mollis Cycle of Life did not realize the native temporary health, Spikes and OnCast Armor deltas.'
    }
    Write-Output 'ORIGINAL-MOLLIS-CYCLE NATIVE: +10 HP/max HP, +32 Spikes and +12 Armor on one legal friendly cast.'
}
if ($OriginalGoldieTier) {
    $definition = $trace.OriginalGoldieDefinition
    $witness = $trace.OriginalGoldieWitness
    $callbacks = @($trace.OriginalGoldieCallbacks)
    $controls = @($trace.Actions | Where-Object ScenarioAction)
    $rewards = @($callbacks | Where-Object { $_.Kind -eq 'PlayedDiscard' -and $_.WasPlayed })
    $onCast = @($callbacks | Where-Object Kind -eq 'OnCastReward')
    $expectedGold = 30 * $OriginalGoldieTier
    if (-not $trace.OriginalGoldiePrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $definition.Tier -ne $OriginalGoldieTier -or $controls.Count -ne 4 -or $controls[3].Action.CardInstanceId -ne $witness.VentId -or
        -not $witness.FirstNormalDecision.InHand -or $witness.FirstNormalDecision.Energy -ne 3 -or
        -not $witness.RetainReturn.InHand -or $witness.RetainReturn.Turn -ne 2 -or
        $rewards.Count -ne 1 -or $rewards[0].Before.UnmodifiedPlayedCost -ne 3 -or
        ($rewards[0].After.Gold - $rewards[0].Before.Gold) -ne $expectedGold -or
        $onCast.Count -ne 1 -or $onCast[0].After.Gold -ne $onCast[0].Before.Gold -or
        @($callbacks | Where-Object { -not $_.Completed }).Count -ne 0 -or
        ($definition | ConvertTo-Json -Compress -Depth 8) -cne
        ($trace.OriginalGoldieDefinitionAfter | ConvertTo-Json -Compress -Depth 8)) {
        throw 'Goldie lacks its unchanged original soul, three-Ember native payout, next-turn Retain or exact battle successors.'
    }
    Write-Output "ORIGINAL-GOLDIE PASS: tier $OriginalGoldieTier paid $($rewards[0].Before.UnmodifiedPlayedCost) Ember, collected $expectedGold gold, and returned Vent next turn."
}
if ($OriginalBeeziebubTier) {
    $definition = $trace.OriginalBeeziebubDefinition
    $witness = $trace.OriginalBeeziebubWitness
    $callbacks = @($trace.OriginalBeeziebubCallbacks)
    $controls = @($trace.Actions | Where-Object ScenarioAction)
    $cast = @($callbacks | Where-Object Kind -eq 'OnCast')
    $draw = @($callbacks | Where-Object { $_.Kind -eq 'DrawOnPlay' -and $_.WasPlayed })
    $purge = @($callbacks | Where-Object { $_.Kind -eq 'SelfPurge' -and $_.WasPlayed -and -not $_.IsRecast })
    if (-not $trace.OriginalBeeziebubPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $definition.Tier -ne $OriginalBeeziebubTier -or $controls.Count -ne 4 -or $controls[3].Action.CardInstanceId -ne $witness.SpellId -or
        $cast.Count -ne 1 -or $draw.Count -ne 1 -or $purge.Count -ne 1 -or
        @($callbacks | Where-Object { -not $_.Completed }).Count -ne 0 -or
        ($definition | ConvertTo-Json -Compress -Depth 8) -cne
        ($trace.OriginalBeeziebubDefinitionAfter | ConvertTo-Json -Compress -Depth 8)) {
        throw 'Beeziebub lacks its unchanged original soul, real card callbacks or exact battle successors.'
    }
    $drawn = @($draw[0].After.Hand | Where-Object { $_.Id -notin $draw[0].Before.Hand.Id })
    if ($cast[0].After.PyreHP -ge $cast[0].Before.PyreHP -or $cast[0].After.PyreHP -le 0 -or
        $drawn.Count -ne $definition.DrawCount -or $purge[0].After.InSavedDeck -or $purge[0].After.Purged -le 0 -or
        ($definition.DrawUpgrade -and @($drawn | Where-Object { $definition.DrawUpgrade.Id -in $_.TempUpgradeIds }).Count -lt 1)) {
        throw 'The unchanged Beeziebub card did not realize Pyre damage, drawing, its draw upgrade or purge.'
    }
    Write-Output "ORIGINAL-BEEZIEBUB PASS: tier $OriginalBeeziebubTier, drew $($drawn.Count), Pyre HP $($cast[0].Before.PyreHP)->$($cast[0].After.PyreHP), native self-purge."
}
if ($OriginalSmallDeckDamage) {
    $definition = $trace.OriginalSmallDeckDamageDefinition
    $witness = $trace.OriginalSmallDeckDamageWitness
    $controls = @($trace.Actions | Where-Object ScenarioAction)
    $callbacks = @($trace.OriginalSmallDeckDamageCallbacks)
    $tests = @($callbacks | Where-Object Kind -eq 'Test')
    $applications = @($callbacks | Where-Object Kind -eq 'Apply')
    if (-not $trace.OriginalSmallDeckDamagePrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        -not $definition.ControlledAcquisition -or ('Threshold' + $definition.Threshold) -ne $OriginalSmallDeckDamage -or
        $controls.Count -ne 3 -or ($controls.Action.CardInstanceId -join ',') -ne ($witness.CardIds -join ',') -or
        ($controls.Action.RoomIndex -join ',') -ne ($witness.Floors -join ',') -or
        $tests.Count -ne 1 -or $applications.Count -ne 1 -or -not $tests[0].Passed -or
        @($callbacks | Where-Object { -not $_.Completed -or $_.Before.Turn -ne 0 -or -not $_.Before.Placement -or $_.Before.Preview }).Count -ne 0 -or
        ($definition | ConvertTo-Json -Compress -Depth 6) -cne
        ($trace.OriginalSmallDeckDamageDefinitionAfter | ConvertTo-Json -Compress -Depth 6)) {
        throw 'Small-deck damage lacks the unchanged original, native opening application or exact battle successors.'
    }
    $application = $applications[0]
    $expectedDamage = [Math]::Max(0, $definition.Threshold - $application.Before.DrawPileCount) * $definition.PerCard
    $firstPyre = @($controls[0].Before.Spawn.Train.Rooms.Units | Where-Object IsPyre)
    if ($expectedDamage -le 0 -or @($application.DamageCalls).Count -ne 1 -or
        $application.DamageCalls[0].Amount -ne (-$expectedDamage) -or -not $application.DamageCalls[0].TriggerDamageTakenRelicEffects -or
        $application.After.SaveHP -ne ($application.Before.SaveHP - $expectedDamage) -or $application.After.SaveHP -le 0 -or
        $witness.FirstDecision.PyreHP -ne $application.After.SaveHP -or $firstPyre.Count -ne 1 -or
        $firstPyre[0].Health -ne $application.After.SaveHP) {
        throw 'Small-deck damage did not preserve the surviving post-damage Pyre at the first battle decision.'
    }
    Write-Output "ORIGINAL-SMALL-DECK-DAMAGE PASS: $OriginalSmallDeckDamage, native draw pile $($application.Before.DrawPileCount), damage $expectedDamage, settled Pyre HP $($application.After.SaveHP)."
}
if ($OriginalTurnEndBump) {
    $definition = $trace.OriginalTurnEndBumpDefinition
    $witness = $trace.OriginalTurnEndBumpWitness
    $controls = @($trace.Actions | Where-Object ScenarioAction)
    $callbacks = @($trace.OriginalTurnEndBumpCallbacks)
    $applications = @($callbacks | Where-Object Kind -eq 'Apply')
    $moved = @(foreach ($application in $applications) {
        $changed = foreach ($actor in $application.Before.Actors | Where-Object { $_.CardId -in $witness.CardIds }) {
            $after = @($application.After.Actors | Where-Object Id -eq $actor.Id)
            if ($after.Count -eq 1 -and $after[0].Room -ne $actor.Room) { $actor.Id }
        }
        if ($changed.Count -gt 0) { $application }
    })
    if (-not $trace.OriginalTurnEndBumpPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $definition.Key -cne $OriginalTurnEndBump -or $controls.Count -ne 3 -or
        ($controls.Action.CardInstanceId -join ',') -ne ($witness.CardIds -join ',') -or
        ($controls.Action.RoomIndex -join ',') -ne ($witness.Floors -join ',') -or
        @($callbacks | Where-Object { -not $_.Completed -or $_.Before.Turn -eq 0 -or ($_.Kind -eq 'Test' -and -not $_.Passed) }).Count -ne 0 -or
        @($applications.Bumps | Where-Object { -not $_.Completed -or $_.Amount -ne $definition.Amount }).Count -ne 0 -or
        @($moved.Before.Turn | Sort-Object -Unique).Count -lt 2 -or
        ($definition | ConvertTo-Json -Compress -Depth 6) -cne
        ($trace.OriginalTurnEndBumpDefinitionAfter | ConvertTo-Json -Compress -Depth 6)) {
        throw 'Turn-end movement lacks unchanged mutator definition, repeated native moves, or exact battle successors.'
    }
    foreach ($application in $applications) {
        $bumps = @($application.Bumps)
        if ($bumps.Count -eq 0) { continue }
        $rooms = @($bumps.Room)
        $expectedOrder = if ($definition.Amount -gt 0) { $rooms | Sort-Object -Descending } else { $rooms | Sort-Object }
        $targets = @($bumps.Targets)
        if (($rooms -join ',') -ne ($expectedOrder -join ',') -or
            $targets.Count -ne @($targets | Sort-Object -Unique).Count) {
            throw 'Native turn-end movement did not visit the expected floor order or targeted a unit twice.'
        }
    }
    Write-Output "ORIGINAL-TURN-END-BUMP PASS: $OriginalTurnEndBump matched $($applications.Count) end-combat callbacks and $($moved.Count) callbacks with actual floor movement."
}
if ($OriginalShowtimeTier) {
    $definition = $trace.OriginalShowtimeDefinition
    $witness = $trace.OriginalShowtimeWitness
    $controls = @($trace.Actions | Where-Object ScenarioAction)
    $opening = @($trace.OriginalShowtimeOpeningCallbacks)
    $postCombat = @($trace.OriginalShowtimePostCombat)
    $frontOnly = @(foreach ($callback in $postCombat) {
        if ($callback.Before.Turn -le 0 -or $callback.Before.Room -ne $witness.Room) { continue }
        $frontBefore = @($callback.Before.Actors | Where-Object CardId -eq $witness.FrontCardId)
        $rearBefore = @($callback.Before.Actors | Where-Object CardId -eq $witness.RearCardId)
        $frontAfter = @($callback.After.Actors | Where-Object CardId -eq $witness.FrontCardId)
        $rearAfter = @($callback.After.Actors | Where-Object CardId -eq $witness.RearCardId)
        if ($frontBefore.Count -eq 1 -and $rearBefore.Count -eq 1 -and $frontAfter.Count -eq 1 -and $rearAfter.Count -eq 1 -and
            $frontAfter[0].UpgradeCount -eq $frontBefore[0].UpgradeCount + 1 -and
            $rearAfter[0].UpgradeCount -eq $rearBefore[0].UpgradeCount) { $callback }
    })
    if (-not $trace.OriginalShowtimePrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $definition.Tier -ne $OriginalShowtimeTier -or $controls.Count -ne 4 -or
        $controls[0].Action.CardInstanceId -ne $witness.FrontCardId -or $controls[1].Action.CardInstanceId -ne $witness.RearCardId -or
        $controls[0].Action.RoomIndex -ne $witness.Room -or $controls[1].Action.RoomIndex -ne $witness.Room -or
        ($witness.FrontSize + $witness.RearSize) -le $witness.OriginalCapacity -or
        @($opening | Where-Object { -not $_.Completed }).Count -ne 0 -or
        @($opening | Where-Object Kind -eq 'Apply').Count -ne 1 -or
        @($opening | Where-Object { $_.Kind -eq 'Test' -and $_.Passed -and $_.Before.Turn -eq 0 }).Count -ne 1 -or
        @($opening | Where-Object { $_.Kind -eq 'Test' -and -not $_.Passed -and $_.Before.Turn -gt 0 }).Count -lt 1 -or
        @($postCombat | Where-Object { -not $_.Completed }).Count -ne 0 -or $frontOnly.Count -lt 2 -or
        ($definition | ConvertTo-Json -Compress -Depth 8) -cne
        ($trace.OriginalShowtimeDefinitionAfter | ConvertTo-Json -Compress -Depth 8)) {
        throw 'Showtime lacks its original opening attachment, front-only upgrades across turns, or exact battle successors.'
    }
    Write-Output "ORIGINAL-SHOWTIME PASS: tier $OriginalShowtimeTier expanded floor $($witness.Room) $($witness.OriginalCapacity) -> $($witness.ExpandedCapacity); $($frontOnly.Count) front-only post-combat upgrades."
}
if ($OriginalMagicPowerPerGold) {
    $callbacks = @($trace.OriginalMagicPowerPerGoldCallbacks)
    $opening = @($callbacks | Where-Object { $_.Kind -eq 'Apply' -and $_.Before.Turn -eq 0 })
    $nextTurn = @($callbacks | Where-Object { $_.Kind -eq 'Apply' -and $_.Before.Turn -eq 1 })
    $payment = $trace.OriginalMagicPowerPerGoldAfterPayment
    $controls = @($trace.Actions | Where-Object ScenarioAction)
    if (-not $trace.OriginalMagicPowerPerGoldPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $controls.Count -ne 4 -or $controls[3].Action.CardInstanceId -ne $payment.Permanent.Id -or
        $opening.Count -ne 1 -or $nextTurn.Count -ne 1 -or $opening[0].After.Gold -ne 100 -or $payment.Gold -ne 50 -or
        $payment.Turn -ne 0 -or $nextTurn[0].After.Gold -ne 50 -or
        @($opening[0].After.Permanent.Upgrades).Count -ne 1 -or $opening[0].After.Permanent.Upgrades[0].Damage -ne 1 -or
        @($payment.Permanent.Upgrades).Count -ne 1 -or $payment.Permanent.Upgrades[0].Damage -ne 1 -or
        @($nextTurn[0].After.Permanent.Upgrades).Count -ne 1 -or $nextTurn[0].After.Permanent.Upgrades[0].Damage -ne 0 -or
        @($nextTurn[0].After.Generated.Upgrades).Count -ne 0 -or -not $nextTurn[0].After.Generated.Eligible -or
        $nextTurn[0].After.Generated.InDeck -or $nextTurn[0].After.Generated.TrackedByRelic -or
        @($callbacks | Where-Object { -not $_.Completed -or ($_.Kind -eq 'Test' -and -not $_.Passed) }).Count -ne 0 -or
        ($trace.OriginalMagicPowerPerGoldDefinition | ConvertTo-Json -Compress -Depth 6) -cne
        ($trace.OriginalMagicPowerPerGoldDefinitionAfter | ConvertTo-Json -Compress -Depth 6)) {
        throw 'Gold-to-power calibration lacks the native 100 to 50 gold bracket transition, unchanged mutator or exact battle successors.'
    }
    Write-Output 'ORIGINAL-MAGIC-POWER-PER-GOLD PASS: 100 to 50 gold payment preserved power midturn; next BeforeDraw refreshed only the permanent card.'
}
if ($OriginalPyreCapacityCarryover) {
    $callbacks = @($trace.OriginalPyreCapacityCarryoverCallbacks)
    $controls = @($trace.Actions | Where-Object ScenarioAction)
    $definition = $trace.OriginalPyreCapacityCarryoverDefinition
    $witness = $trace.OriginalPyreCapacityCarryoverWitness
    if (-not $trace.OriginalPyreCapacityCarryoverPrepared -or -not $trace.TerminalEffectsSettled -or -not $trace.NativeWon -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $definition.Mode -cne $OriginalPyreCapacityCarryover -or $controls.Count -ne 3 -or
        -not $witness.NativeFits -or -not $witness.NativeControlBlocked -or $witness.CardSize -le $witness.OriginalMaximum -or
        $controls[0].Action.CardInstanceId -ne $witness.CardId -or $controls[0].Action.RoomIndex -ne $witness.ExpandedFloor -or
        @($callbacks | Where-Object { -not $_.Completed -or $_.Owner -ne $definition.Id }).Count -ne 0 -or
        @($callbacks | Where-Object { $_.Kind -eq 'Apply' -and $_.Before.Turn -eq 0 -and -not $_.Before.Applied -and $_.After.Applied }).Count -ne 1 -or
        @($callbacks | Where-Object Kind -eq 'Apply').Count -ne 1 -or
        @($callbacks | Where-Object { $_.Kind -eq 'Test' -and $_.Passed -and $_.Before.Turn -eq 0 }).Count -ne 1 -or
        @($callbacks | Where-Object { $_.Kind -eq 'Test' -and -not $_.Passed -and $_.Before.Turn -gt 0 }).Count -lt 1 -or
        ($definition | ConvertTo-Json -Compress -Depth 6) -cne
        ($trace.OriginalPyreCapacityCarryoverDefinitionAfter | ConvertTo-Json -Compress -Depth 6)) {
        throw 'Pyre capacity carryover lacks its original selection, settled opening application, deployment witness or exact battle successors.'
    }
    Write-Output "ORIGINAL-PYRE-CAPACITY-CARRYOVER PASS: $OriginalPyreCapacityCarryover deployed size $($witness.CardSize) on floor $($witness.ExpandedFloor) with prior maximum $($witness.OriginalMaximum)."
}
if ($OriginalMoreCapacityRelic -and ($trace.Schema -ne 223 -or $trace.OriginalMoreCapacitySchema -ne 223 -or
    $trace.ModifierScenario -ne 'original-more-capacity' -or -not $trace.OriginalMoreCapacityPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-MORE-CAPACITY-PREPARED' -Quiet) -or
    $trace.OriginalMoreCapacityCaptureFailures -ne 0 -or $trace.OriginalMoreCapacityMismatches -ne 0 -or
    $trace.OriginalMoreCapacityUnsupported -ne 0 -or $trace.OriginalMoreCapacityPending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 7 -or
    @($trace.OriginalMoreCapacityRecords | Where-Object Kind -eq 'Apply').Count -ne 1 -or
    @($trace.OriginalMoreCapacityRecords | Where-Object { $_.Kind -eq 'Test' -and -not $_.Result }).Count -lt 1)) {
    throw 'MoreCapacity lacks its unchanged owner, natural deployment callback or seven middle-floor capacity witnesses.'
}
if ($OriginalEatenDamageRelic -and ($trace.Schema -ne 222 -or $trace.OriginalEatenDamageSchema -ne 222 -or
    $trace.ModifierScenario -ne 'original-eaten-damage' -or -not $trace.OriginalEatenDamagePrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-EATEN-DAMAGE-PREPARED' -Quiet) -or
    $trace.OriginalEatenDamageCaptureFailures -ne 0 -or $trace.OriginalEatenDamageMismatches -ne 0 -or
    $trace.OriginalEatenDamageUnsupported -ne 0 -or $trace.OriginalEatenDamagePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 10 -or
    @($trace.RelicEatenDamageApplications).Count -ne 5 -or
    @($trace.RelicEatenDamageTests | Where-Object { -not $_.Result }).Count -lt 4)) {
    throw 'DamageOnEaten lacks unchanged owner, weakest-enemy damage/death callbacks or trigger/team/empty-room/reset controls.'
}
if ($OriginalConsumeDamageRelic -and ($trace.Schema -ne 221 -or $trace.OriginalConsumeDamageSchema -ne 221 -or
    $trace.ModifierScenario -ne 'original-consume-damage' -or -not $trace.OriginalConsumeDamagePrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CONSUME-DAMAGE-PREPARED' -Quiet) -or
    $trace.OriginalConsumeDamageCaptureFailures -ne 0 -or $trace.OriginalConsumeDamageMismatches -ne 0 -or
    $trace.OriginalConsumeDamageUnsupported -ne 0 -or $trace.OriginalConsumeDamagePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 8 -or
    @($trace.RelicConsumeDamageApplications).Count -ne 4 -or
    @($trace.RelicConsumeDamageTests | Where-Object { -not $_.Result }).Count -lt 4)) {
    throw 'DamageOnConsume lacks unchanged owner, front-enemy damage/death callbacks or non-Consume/empty-room/reset controls.'
}
if ($OriginalCardPlayDamageRelic -and ($trace.Schema -ne 220 -or $trace.OriginalCardPlayDamageSchema -ne 220 -or
    $trace.ModifierScenario -ne 'original-card-play-damage' -or -not $trace.OriginalCardPlayDamagePrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CARD-PLAY-DAMAGE-PREPARED' -Quiet) -or
    $trace.OriginalCardPlayDamageCaptureFailures -ne 0 -or $trace.OriginalCardPlayDamageMismatches -ne 0 -or
    $trace.OriginalCardPlayDamageUnsupported -ne 0 -or $trace.OriginalCardPlayDamagePending -ne 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 7 -or
    @($trace.RelicCardPlayDamageApplications).Count -ne 4 -or
    @($trace.RelicCardPlayDamageTests | Where-Object { -not $_.Result }).Count -lt 3)) {
    throw 'DamageOnCardPlayed lacks unchanged owner, random enemy damage/death callbacks, Monster/empty-room/reset controls, or matching native RNG.'
}
if ($OriginalDeckTurnDrawRelic -and ($trace.Schema -ne 219 -or $trace.OriginalDeckTurnDrawSchema -ne 219 -or
    $trace.ModifierScenario -ne 'original-deck-turn-draw' -or -not $trace.OriginalDeckTurnDrawPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-DECK-TURN-DRAW-PREPARED' -Quiet) -or
    $trace.OriginalDeckTurnDrawCaptureFailures -ne 0 -or $trace.OriginalDeckTurnDrawMismatches -ne 0 -or
    $trace.OriginalDeckTurnDrawUnsupported -ne 0 -or $trace.OriginalDeckTurnDrawPending -ne 0 -or
    @($trace.RelicDeckTurnDrawTests | Where-Object Phase -eq 'threshold-control').Count -ne 7 -or
    @($trace.RelicDeckTurnDrawApplications).Count -lt 2 -or
    @($trace.RelicDeckTurnDrawApplications | Where-Object { $_.NativeCount -ne 2 -or $_.Placement }).Count -ne 0)) {
    throw 'DrawCardPerDeckSize lacks native threshold controls, restored deck, or repeated natural +2 after-draw callbacks.'
}
if ($OriginalCooldownOnDamageRelic -and ($trace.Schema -ne 218 -or $trace.OriginalCooldownOnDamageSchema -ne 218 -or
    $trace.ModifierScenario -ne 'original-cooldown-on-damage-dh' -or
    -not $trace.OriginalCooldownOnDamagePrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-COOLDOWN-ON-DAMAGE-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 3 -or
    $trace.OriginalCooldownOnDamageCaptureFailures -ne 0 -or $trace.OriginalCooldownOnDamageMismatches -ne 0 -or
    $trace.OriginalCooldownOnDamageUnsupported -ne 0 -or $trace.OriginalCooldownOnDamagePending -ne 0 -or
    @($trace.RelicCooldownOnDamageApplications).Count -ne 1 -or
    $trace.RelicCooldownOnDamageApplications[0].CooldownBefore -ne 3 -or
    $trace.RelicCooldownOnDamageApplications[0].CooldownAfter -ne 2 -or
    @($trace.RelicCooldownOnDamageTests | Where-Object { $_.CardDataId -eq 'fc119000-0000-4000-8000-000000000553' -and $_.Result }).Count -ne 1 -or
    @($trace.RelicCooldownOnDamageTests | Where-Object { $_.CardDataId -eq 'fc119000-0000-4000-8000-000000000554' -and $_.Result }).Count -ne 0)) {
    throw 'CooldownOnDamage lacks its unchanged owner, friendly-damage callback, no-damage control, or exact 3-to-2 cooldown witness.'
}
if ($OriginalMonsterSpellTargeting -and ($trace.Schema -ne 188 -or
    $trace.ModifierScenario -ne 'original-monster-spell-targeting' -or
    -not $trace.OriginalMonsterSpellTargetingPrepared -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-MONSTER-SPELL-TARGETING-PREPARED' -Quiet) -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 1)) {
    throw 'SingleToTeamMonsterSpellTargeting lacks its direct Monster-target spell witness.'
}
if ($OriginalDamageOnFloorTransition -and ($trace.Schema -ne 182 -or
    $trace.ModifierScenario -ne 'bump' -or
    -not $trace.OriginalDamageOnFloorTransitionPrepared -or
    @($trace.BumpOperations).Count -ne 22 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-FLOOR-TRANSITION-DAMAGE-ACQUIRED' -Quiet))) {
    throw 'DamageOnFloorTransition lacks its exact owner capture or complete paid Bump witness set.'
}
if ($OriginalPyregelOnAscend -and ($trace.Schema -ne 185 -or
    $trace.ModifierScenario -ne 'bump' -or
    -not $trace.OriginalPyregelOnAscendPrepared -or
    @($trace.BumpOperations).Count -ne 22 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-PYREGEL-ON-ASCEND-ACQUIRED' -Quiet))) {
    throw 'PyregelOnAscend_DH lacks its exact owner capture or complete paid Bump witness set.'
}
if ($OriginalFunguyDeckScaling) {
    $pileStartRecords = @($trace.RelicPileStartTurn)
    if ($trace.Schema -ne 174 -or $trace.ModifierScenario -ne 'original-funguy-deck-scaling' -or
        -not $trace.OriginalFunguyDeckScalingPrepared -or $pileStartRecords.Count -lt 2 -or
        @($pileStartRecords | Where-Object {
            -not $_.Completed -or $null -ne $_.UnsupportedReason -or $null -ne $_.Difference -or
            $_.VisibleDeckCount -ne 40 -or $_.ApplicationsPerRoom -ne 2
        }).Count -gt 0 -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-FUNGUY-DECK-PREPARED deck=40 threshold=20' -Quiet)) {
        throw 'StartOfTurnAddFunguysPerDeckSize lacks the native 40-card repeated callback witness.'
    }
}
if ($OriginalCardDrawOnHeal -and ($trace.Schema -ne 175 -or
    $trace.ModifierScenario -ne 'original-card-draw-on-heal' -or
    -not $trace.OriginalCardDrawOnHealPrepared -or
    @($trace.RelicUnitResources | Where-Object Trigger -EQ 'OnHeal').Count -lt 4 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CARD-DRAW-ON-HEAL-PREPARED two same-turn allied heals, a next-turn allied heal, and an enemy-heal control' -Quiet))) {
    throw 'CardDrawOnHeal lacks repeated allied heal callbacks or its enemy-heal control.'
}
if ($OriginalBrokenRailRelic -and ($trace.Schema -ne 176 -or
    $trace.ModifierScenario -ne 'original-broken-rail' -or
    -not $trace.OriginalBrokenRailPrepared -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 1 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-BROKEN-RAIL-PREPARED points=3 native ordinary monster, 80 HP, 20 attack' -Quiet))) {
    throw 'BrokenRail lacks its prepared +2 HP per forge point native monster summon witness.'
}
if ($OriginalHephsBlueprints -and ($trace.Schema -ne 200 -or
    $trace.ModifierScenario -ne 'original-hephs-blueprints' -or
    -not $trace.OriginalHephsBlueprintsPrepared -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 2 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-HEPHS-BLUEPRINTS-PREPARED points=3 equipment-filter control monster then eligible equipment' -Quiet))) {
    throw 'HephsBlueprints lacks its Equipment-filter control and eligible three-point native equipment play.'
}
if ($OriginalPriorityRelicBattle) {
    $evidence = $trace.OriginalPriorityRelicBattle
    if ($null -eq $evidence -or @($evidence.RelicIds).Count -ne 5 -or @($evidence.Defenders).Count -ne 3 -or
        $trace.GameVersion -ne '2.3.1' -or $trace.GameModuleMvid -ne 'bf93f060-beda-46b1-b808-95ebf1e9a99d' -or
        -not $trace.NativeWon -or -not $trace.TerminalEffectsSettled -or
        $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0) {
        throw 'The five original priority relics lacked a complete native 2.3.1 battle.'
    }
    $expectedCardIds = @($evidence.Defenders) + @($evidence.ForgeCard, $evidence.Equipment, $evidence.Starter, $evidence.Vent)
    $scenarioActions = @($trace.Actions | Where-Object ScenarioAction)
    $observedCardIds = @($scenarioActions | ForEach-Object { $_.Action.CardInstanceId })
    if (($observedCardIds -join ',') -cne ($expectedCardIds -join ',')) {
        throw 'The priority relic battle lacked the original deployment, forge, starter or X-cost plays.'
    }
    $owners = @($scenarioActions[0].Before.Spawn.Train.Context.Relics | Where-Object { $_.DataId -in $evidence.RelicIds })
    $orderedEffects = @($owners | ForEach-Object { $_.EffectTypes })
    $expectedEffects = @('RelicEffectAddTempUpgrade') * 4 + @('RelicEffectModifyForgeUpgrade')
    if ((@($owners | ForEach-Object DataId) -join ',') -cne ($evidence.RelicIds -join ',') -or
        ($orderedEffects -join ',') -cne ($expectedEffects -join ',')) {
        throw 'The first native decision did not capture the ordered roster of all five original relics.'
    }
    $forgeAction = $scenarioActions[3]
    $equipmentAction = $scenarioActions[4]
    if ($forgeAction.Before.ForgePoints -ne 0 -or $forgeAction.Actual.ForgePoints -ne 2 -or
        $equipmentAction.Before.ForgePoints -ne 2 -or $equipmentAction.Actual.ForgePoints -ne 0) {
        throw 'The native Startup Forge points were not earned and spent by the recorded original actions.'
    }
    Write-Output 'ORIGINAL-PRIORITY-RELIC-BATTLE PASS: five in-play original relics and seven ordered native actions.'
}
if ($OriginalRageOnBurnoutStackLoss -and ($trace.Schema -ne 177 -or
    $trace.ModifierScenario -ne 'original-rage-on-burnout-stack-loss' -or
    -not $trace.OriginalRageOnBurnoutStackLossPrepared -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 1 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-RAGE-ON-BURNOUT-STACK-LOSS-PREPARED one native Steward starts with Ephemeral' -Quiet))) {
    throw 'RageOnBurnoutStackLoss lacks its real native Ephemeral-removal action witness.'
}
if ($OriginalPyreRevenge -and ($trace.Schema -ne 178 -or
    $trace.ModifierScenario -ne 'original-pyre-revenge' -or
    -not $trace.NativeWon -or -not $trace.OriginalPyreRevengePrepared -or
    -not $trace.OriginalPyreRevengeInstallation.Completed -or
    @($trace.TriggeredStatuses | Where-Object { $_.ActorId -eq $trace.OriginalPyreRevengeInstallation.UnitId -and $_.Kind -eq 'OnHit' }).Count -eq 0 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-PYRE-REVENGE-PREPARED one unchanged OnHit trigger installed on the live Pyre' -Quiet))) {
    throw 'PyreRevengeAddPyregel lacks its live Pyre trigger installation or OnHit effect witness.'
}
$extractCallbacks = @($trace.OriginalExtractForEmberAndEchosCallbacks | Where-Object {
    $_.CardInstanceId -eq $trace.OriginalExtractForEmberAndEchosCarrierId
})
$extractActions = @($trace.Actions | Where-Object {
    $_.ScenarioAction -and $_.Action.CardInstanceId -eq $trace.OriginalExtractForEmberAndEchosCarrierId
})
if ($OriginalExtractForEmberAndEchos -and ($trace.Schema -ne 179 -or
    $trace.ModifierScenario -ne 'original-extract-for-ember-and-echos' -or
    -not $trace.NativeWon -or -not $trace.OriginalExtractForEmberAndEchosPrepared -or
    -not $trace.OriginalExtractForEmberAndEchosCarrierId -or
    $extractActions.Count -eq 0 -or $extractCallbacks.Count -lt 2 -or
    $extractCallbacks[0].Kind -ne 'Energy' -or $extractCallbacks[1].Kind -ne 'Corruption' -or
    @($trace.OriginalExtractForEmberAndEchosCallbacks | Where-Object { $_.CardInstanceId -eq $trace.OriginalExtractForEmberAndEchosCarrierId -and
        (-not $_.Completed -or $_.Amount -ne 1) }).Count -gt 0 -or
    $extractCallbacks[0].RoomIndex -ne $extractActions[0].Action.RoomIndex -or
    $extractCallbacks[1].RoomIndex -ne $extractActions[0].Action.RoomIndex -or
    @($trace.OriginalExtractForEmberAndEchosCallbacks | Where-Object { -not $_.Completed }).Count -gt 0 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-EXTRACT-EMBER-AND-ECHOS-PREPARED.*paramInt=0 paramBool=false cost=2' -Quiet))) {
    throw 'ExtractForEmberAndEchos lacks its live Corrupt Restricted card-play effect witnesses.'
}
if (($OriginalNullRelic -or $OriginalNullRelicBaseline) -and ($null -eq $trace.OriginalNullRelic -or
    $trace.OriginalNullRelic.Present -ne $(if ($OriginalNullRelicBaseline) { 0 } else { 1 }) -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-NULL-RELIC-ACQUIRED baseline=' -Quiet))) {
    throw 'Original null relic lacks native acquisition/removal evidence.'
}
if ($OriginalUnitPhaseUpgradeRelics -and ($trace.ModifierScenario -ne 'original-unit-phase-upgrade-relics' -or
    @($trace.RelicPhaseUpgrades).Count -lt 5 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-UNIT-PHASE-UPGRADES-PREPARED two unchanged' -Quiet))) {
    throw 'Original phase-upgrade owners lack actual native effects.'
}
if ($OriginalSoloUnitUpgradeRelic -and ($trace.Schema -ne 183 -or
    $trace.ModifierScenario -ne 'original-add-stats-to-solo-units' -or
    $trace.OriginalSoloUnitUpgrade.OwnerId -ne '724a1c19-192f-48c1-8099-8ae3ecb9c1e5' -or
    @($trace.RelicSoloUnitUpgrades).Count -lt 2 -or
    @($trace.RelicSoloUnitUpgradeTests | Where-Object { $_.Phase -eq 'TestEffectStartOfBattle' -and $_.Returned -eq $false }).Count -eq 0 -or
    @($trace.RelicSoloUnitUpgradeTests | Where-Object { $_.Phase -eq 'TestEffectTurnPhaseTiming' -and $_.Returned -eq $true }).Count -lt 2 -or
    @($trace.RelicSoloUnitUpgrades | Where-Object { -not $_.Completed -or $null -eq $_.Actual }).Count -gt 0 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-SOLO-UNIT-UPGRADE-PREPARED native single=' -Quiet))) {
    throw 'AddStatsToSoloUnits lacks native solo, multi-unit and empty-floor callback evidence.'
}
if ($OriginalFrontRoomHealthUpgradeRelic -and ($trace.Schema -ne 207 -or
    $trace.ModifierScenario -ne 'original-front-room-health-upgrade' -or
    $trace.OriginalFrontRoomHealthUpgrade.OwnerId -ne 'cb2c9d18-9a05-4523-acdc-6e4af73152aa' -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    @($trace.RelicFrontRoomHealthUpgrades).Count -lt 2 -or
    @($trace.RelicFrontRoomHealthUpgradeTests | Where-Object { $_.Phase -eq 'TestEffectStartOfTurn' -and $_.Returned -eq $true }).Count -lt 1 -or
    @($trace.RelicFrontRoomHealthUpgrades | Where-Object { -not $_.Completed -or $null -eq $_.Actual -or $null -eq $_.ActualRooms }).Count -gt 0 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-FRONT-ROOM-HEALTH-PREPARED native \+15 max/current HP per turn' -Quiet))) {
    throw 'Front-room max-health relic lacks repeated native callback and floor-front controls.'
}
if ($OriginalChampionStartTurnHealRelic -and ($trace.OriginalChampionStartTurnHealSchema -ne 208 -or
    $trace.ModifierScenario -ne 'original-champion-start-turn-heal' -or
    $trace.OriginalChampionStartTurnHeal.OwnerId -ne 'dbd5aec6-5046-4df2-ae61-4b646b8d1702' -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    $trace.RelicStartTurnHealCaptureFailures -ne 0 -or $trace.RelicStartTurnHealMismatches -ne 0 -or
    $trace.RelicStartTurnHealUnsupported -ne 0 -or $trace.RelicStartTurnHealPending -ne 0 -or
    @($trace.RelicStartTurnHealResets).Count -ne 1 -or
    @($trace.RelicStartTurnHealResets | Where-Object { -not $_.Completed -or $_.BeforeCounter -ne 4 -or $_.AfterCounter -ne 0 }).Count -gt 0 -or
    @($trace.RelicStartTurnHealOperations).Count -lt 1 -or
    @($trace.RelicStartTurnHealOperations | Where-Object { -not $_.Completed -or $null -eq $_.Actual }).Count -gt 0 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 6 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CHAMPION-START-TURN-HEAL-PREPARED unchanged \+ full-health behavior' -Quiet))) {
    throw 'ChampsHealBeginningOfTurn lacks counter reset, Tower-wide Champion healing and non-Champ native controls.'
}
if ($OriginalNimsOathRelic -and ($trace.Schema -ne 210 -or
    $trace.OriginalNimsOathSchema -ne 210 -or $trace.ModifierScenario -ne 'original-nims-oath' -or
    $trace.OriginalNimsOath.OwnerId -ne '727e69a6-3a8c-4029-895c-99e9dac0bc0a' -or
    $trace.OriginalNimsOath.AssetKey -ne 'Inkbound_NimsOath' -or
    $trace.OriginalNimsOath.TriggerMetadata.RuntimeCallbackSupported -ne $false -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    @($trace.RelicNimsOathRoomTests).Count -lt 2 -or
    @($trace.RelicNimsOathRoomTests | Where-Object Result).Count -eq 0 -or
    @($trace.RelicNimsOathRoomTests | Where-Object { -not $_.Result }).Count -eq 0 -or
    @($trace.RelicNimsOathTimingTests | Where-Object { $_.Turn -eq 0 -and -not $_.Result }).Count -ne 1 -or
    @($trace.RelicNimsOathTimingTests | Where-Object Result).Count -eq 0 -or
    @($trace.RelicNimsOathApplications).Count -lt 4 -or
    @($trace.RelicNimsOathApplications | Where-Object { -not $_.Completed -or $null -eq $_.After -or
        -not $_.ModelSupported -or $null -ne $_.Error -or $null -ne $_.Difference -or
        @($_.Ranges | Where-Object Rng -eq 'Battle').Count -ne 1 }).Count -gt 0 -or
    @($trace.RelicNimsOathApplications | Where-Object { @($_.ModelCandidateRooms).Count -ge 2 }).Count -eq 0 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-NIMS-OATH-ACQUIRED unchanged owner=727e69a6-3a8c-4029-895c-99e9dac0bc0a' -Quiet))) {
    throw 'Inkbound_NimsOath lacks TestEffects controls, exact random-room Dazed applications or the bounded OnKill metadata boundary.'
}
if ($OriginalJudgesScalesRelic -and ($trace.Schema -ne 211 -or
    $trace.OriginalJudgesScalesSchema -ne 211 -or $trace.ModifierScenario -ne 'original-judges-scales' -or
    $trace.OriginalJudgesScales.OwnerId -ne '3511a804-42be-465c-9d40-56b988c8a940' -or
    $trace.OriginalJudgesScales.EffectType -ne 'RelicEffectChooseDiscardsDrawReplacementsOnPostOpeningDraw' -or
    $trace.OriginalJudgesScales.DisallowedInPlacementPhase -ne $false -or
    $trace.OriginalJudgesScales.ParamInt2 -ne 2 -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    @($trace.RelicJudgesScalesTests | Where-Object { $_.Result -and $_.Turn -eq 0 -and $_.Placement -and
        @($_.EligibleCardIds).Count -gt 0 }).Count -eq 0 -or
    @($trace.RelicJudgesScalesApplications).Count -ne 1 -or
    @($trace.RelicJudgesScalesApplications | Where-Object { -not $_.Completed -or $null -eq $_.After -or
        -not $_.Placement -or -not $_.Cancelled -or $_.SuppressedFollowupSelections -ne 1 -or
        -not $_.ModelSupported -or $null -ne $_.Error -or $null -ne $_.Difference -or $_.Choices.Count -ne 1 }).Count -gt 0 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-JUDGES-SCALES-ACQUIRED unchanged owner=3511a804-42be-465c-9d40-56b988c8a940' -Quiet))) {
    throw 'JudgesScales lacks an eligible deployment hand, native discard/cancel/replacement evidence or exact model replay.'
}
if ($OriginalNoUpgradeCardCostRelic -and ($trace.Schema -ne 212 -or
    $trace.OriginalNoUpgradeCardCostSchema -ne 212 -or
    $trace.ModifierScenario -ne 'original-reduce-cost-unit-no-upgrade' -or
    $trace.OriginalNoUpgradeCardCost.Definition.OwnerId -ne 'f03c7664-0485-4bcf-8bb9-f76321e090c3' -or
    $trace.OriginalNoUpgradeCardCost.Definition.AssetKey -ne 'ReduceCostUnitIfNoUpgrade' -or
    $trace.OriginalNoUpgradeCardCost.Definition.EffectType -ne 'RelicEffectModifyCardCostIfNoUpgrades' -or
    $trace.OriginalNoUpgradeCardCost.Definition.ParamInt -ne -1 -or
    $trace.OriginalNoUpgradeCardCost.Definition.ParamCardType -ne 'Monster' -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or
    $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    @($trace.OriginalNoUpgradeCardCost.Callbacks).Count -lt 4 -or
    @($trace.OriginalNoUpgradeCardCost.Callbacks | Where-Object { -not $_.ModelSupported -or
        $null -eq $_.After -or $null -ne $_.Error -or $null -ne $_.Difference }).Count -gt 0 -or
    @($trace.OriginalNoUpgradeCardCost.Callbacks | Where-Object { $_.Kind -eq 'OnCardAdded' -and
        $_.Before.DataId -eq 'fc119000-0000-4000-8000-00000000052001' -and $_.Returned -eq $true -and $_.UpgradeAdded }).Count -eq 0 -or
    @($trace.OriginalNoUpgradeCardCost.Callbacks | Where-Object { $_.Kind -eq 'OnPermanentCardUpgradeApplied' -and
        $_.Before.DataId -eq 'fc119000-0000-4000-8000-00000000052001' -and $_.ModelSupported }).Count -eq 0 -or
    @($trace.RelicCardModifiers | Where-Object { $_.Before.DataId -in @(
        'fc119000-0000-4000-8000-00000000052001', 'fc119000-0000-4000-8000-00000000052002',
        'fc119000-0000-4000-8000-00000000052003') }).Count -ne 6 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-NO-UPGRADE-COST-PREPARED' -Quiet))) {
    throw 'ReduceCostUnitIfNoUpgrade lacks native card-modifier and callback lifecycle evidence.'
}
if ($OriginalPyreHealthCardCostRelic -and ($trace.OriginalPyreCardCostSchema -ne 209 -or
    $trace.ModifierScenario -ne 'original-pyre-health-card-cost' -or
    $trace.OriginalPyreCardCost.OwnerId -ne '7f4c8a90-2518-4a41-8c8c-0f5ca0b0a475' -or
    $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
    @($trace.OriginalPyreCardCost.Eligibility).Count -ne 3 -or
    @($trace.OriginalPyreCardCost.Results).Count -ne 3 -or
    @($trace.OriginalPyreCardCost.QueuedHits).Count -ne 1 -or
    @($trace.Actions | Where-Object ScenarioAction).Count -ne 3 -or
    @($trace.Actions | Where-Object { $_.ScenarioAction -and $_.Before.Spawn.Train.Context.IsolatedBattlePreview -ne $true }).Count -ne 0 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-PYRE-CARD-COST-PREPARED' -Quiet))) {
    throw 'PyreHealthForEmberCardCost lacks native affordable, health-paid, X-cost and OnHit callback evidence.'
}
if ($OriginalTurnDrawRelics -and ($trace.ModifierScenario -ne 'original-turn-draw-relics' -or
    @($trace.RelicTurnDraw).Count -lt 8 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-TURN-DRAW-PREPARED native full/partial/zero' -Quiet))) {
    throw 'Original turn draw owners lack native full-health controls and post-opening consumer.'
}
if ($OriginalOpeningDrawRelics -and ($trace.ModifierScenario -ne 'original-opening-draw-relics' -or
    @($trace.RelicOpeningDraw).Count -lt 5 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-OPENING-DRAW-PREPARED natural primary selections' -Quiet))) {
    throw 'Original opening draw owners lack natural primary and controlled fallback callbacks.'
}
if ($OriginalUnitResourceRelics -and ($trace.ModifierScenario -ne 'original-unit-resource-relics' -or
    @($trace.RelicUnitResources).Count -lt 10 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-UNIT-RESOURCES-PREPARED three unchanged owners' -Quiet))) {
    throw 'Original unit resource owners lack actual native callbacks.'
}
if ($OriginalAfterDrawGenerationRelics -and ($trace.ModifierScenario -ne 'original-after-draw-generation-relics' -or
    @($trace.RelicAfterDrawGeneration).Count -lt 8 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-AFTER-DRAW-GENERATION-PREPARED four unchanged owners' -Quiet))) {
    throw 'Original after-draw generation lacks unchanged owners or actual Test/Apply consumers.'
}
if ($OriginalAddSnackOnKill -and ($trace.Schema -ne 192 -or $trace.ModifierScenario -ne 'original-add-snack-on-kill' -or
    -not $trace.OriginalAddSnackOnKillPrepared -or @($trace.RelicUnitTriggerCardGeneration).Count -lt 1 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-ADD-SNACK-ON-KILL-PREPARED unchanged relic' -Quiet))) {
    throw 'Original AddSnackOnKill lacks an unchanged owner or native unit-death callback.'
}
if ($OriginalFinalEndingArtifact -and ($trace.Schema -ne 193 -or $trace.ModifierScenario -ne 'original-final-ending-artifact' -or
    -not $trace.OriginalFinalEndingArtifactPrepared -or @($trace.RelicChampionCardAfterDraw).Count -lt 1 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-FINAL-ENDING-ARTIFACT-PREPARED unchanged owner' -Quiet))) {
    throw 'Original FinalEndingArtifact lacks its unchanged owner or natural post-draw callback.'
}
if ($OriginalBalatroEventYorick -and ($trace.Schema -ne 194 -or $trace.ModifierScenario -ne 'original-balatro-event-yorick' -or
    -not $trace.OriginalBalatroEventYorickPrepared -or @($trace.RelicCardPlayGoldOnExhaust).Count -lt 1 -or
    @($trace.RelicCardPlayGoldOnExhaustTests).Count -lt 3 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-BALATRO-EVENT-YORICK-PREPARED unchanged owner' -Quiet))) {
    throw 'BalatroEventYorick lacks its unchanged owner, native Test controls or natural gold callback.'
}
if ($OriginalBalatroEventCavendish -and ($trace.Schema -ne 204 -or $trace.ModifierScenario -ne 'original-balatro-event-cavendish' -or
    -not $trace.OriginalBalatroEventCavendishPrepared -or @($trace.RelicCardModifiers).Count -lt 6 -or
    -not $trace.OriginalBalatroEventCavendishEndCombatRestored -or @($trace.OriginalBalatroEventCavendishEndCombat).Count -ne 2 -or
    -not $trace.OriginalBalatroEventCavendishCardlessCallbacksRestored -or @($trace.OriginalBalatroEventCavendishCardlessCallbacks).Count -ne 2 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-BALATRO-EVENT-CAVENDISH-PREPARED unchanged 3x unmodified Monster attack' -Quiet))) {
    throw 'BalatroEventCavendish lacks unchanged-owner manager, end-combat miss/hit or modifier-reset observations.'
}
if ($OriginalGarfieldBoxRandomCard -and ($trace.ModifierScenario -ne 'original-garfield-box-random-card-per-turn' -or
    $trace.Schema -ne 189 -or -not $trace.OriginalGarfieldBoxRandomCardPrepared -or
    @($trace.RelicPrecachedPlayerClanGeneration).Count -lt 2 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-GARFIELD-BOX-RANDOM-CARD-PREPARED unchanged owner' -Quiet))) {
    throw 'GarfieldBoxRandomCardPerTurn lacks unchanged owner or completed post-draw native callbacks.'
}
if ($OriginalHealthChoiceRelic -and ($trace.ModifierScenario -ne 'original-health-choice-relic' -or
    @($trace.RelicSpawnStatuses).Count -eq 0 -or @($trace.TriggeredStatuses).Count -lt 4 -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-HEALTH-CHOICE-PREPARED unchanged HairOfTheHybrid' -Quiet))) {
    throw 'Original health-choice relic lacks unchanged owner, birth or equipment callback evidence.'
}
if ($CampaignDraftCalibration) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $draftPath = Join-Path $profile 'campaign-draft-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $draftPath)) { throw 'Missing current campaign draft calibration.' }
    $draftDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($draftPath)
    try {
        $draftRoot = $draftDocument.RootElement
        if ($draftRoot.GetProperty('Schema').GetInt32() -ne 1 -or
            $draftRoot.GetProperty('Owners').GetArrayLength() -ne 4 -or
            -not $draftRoot.GetProperty('Before').ContentEquals($draftRoot.GetProperty('After')) -or
            $draftRoot.GetProperty('Drafts').GetArrayLength() -ne 840 -or
            $draftRoot.GetProperty('Health').GetArrayLength() -ne 3 -or
            $draftRoot.GetProperty('StartingUpgrades').GetProperty('Pool').GetArrayLength() -eq 0 -or
            $draftRoot.GetProperty('StartingUpgrades').GetProperty('Rows').GetArrayLength() -lt 4) {
            throw 'Campaign draft original-owner matrix, UpgradedDrafts evidence or recorded state restoration is incomplete.'
        }
    } finally { $draftDocument.Dispose() }
}
if ($OriginalPurgeToExhaustRelic) {
    $purgeOwnerId = '10648aee-8577-49b6-8659-318a7f922d5a'
    $purgeBattleSpellId = 'fc119000-0000-4000-8000-0000000002a1'
    $purgeRows = @($trace.RelicCardModifiers | Where-Object {
        $ownerId = $purgeOwnerId
        @($_.Relics | Where-Object { $_.DataId -eq $ownerId }).Count -gt 0
    })
    $playedPurgeSpell = @($trace.Actions | Where-Object {
        $record = $_
        if (-not $record.ScenarioAction) { return $false }
        @($record.Before.Spawn.Train.Context.Cards.Hand | Where-Object { $_.DataId -eq $purgeBattleSpellId }).Count -gt 0
    })
    if ($trace.Schema -ne 184 -or $trace.ModifierScenario -ne 'original-purge-to-exhaust-relic' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-PURGE-TO-EXHAUST-ACQUIRED unchanged PurgeToExhaust SelfPurge=>Exhaust for spells/equipment' -Quiet) -or
        $purgeRows.Count -lt 18 -or $playedPurgeSpell.Count -ne 1) {
        throw 'PurgeToExhaust native owner, repeated manager controls or played battle spell evidence is missing.'
    }
    Write-Output "NATIVE-PURGE-TO-EXHAUST SETUP PASS: $($purgeRows.Count) manager rows; converted battle spell played."
}
if ($OriginalCardAttackRelic) {
    $attackRecords = @($trace.RelicCardModifiers | Where-Object { $_.Before.DataId -in @('fc119000-0000-4000-8000-000000000201', 'fc119000-0000-4000-8000-000000000202') })
    if ($trace.Schema -ne 147 -or $trace.ModifierScenario -ne 'original-card-attack-relic' -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-CARD-ATTACK-RELIC-PREPARED native Whelp and Dragon' -Quiet) -or
        @($trace.Actions).Count -eq 0 -or $attackRecords.Count -lt 4 -or
        @($attackRecords | Where-Object { $_.Difference -ne $null }).Count -gt 0) {
        throw 'Original Whelp/Dragon card-attack relic was not exercised against native cards and effects.'
    }
}
if ($OriginalUnitUpgradeTriggerRelic -and ($trace.Schema -ne 133 -or
    $trace.ModifierScenario -ne 'original-unit-upgrade-trigger-relic' -or
    -not (Select-String -LiteralPath $unityLog -Pattern 'ORIGINAL-UNIT-UPGRADE-TRIGGER-RELIC-PREPARED' -Quiet) -or
    @($trace.Actions).Count -eq 0)) {
    throw 'Original unit-upgrade trigger relic was not exercised in the expected full-battle capture.'
}
if ($RoomHealthMechanismBatch) {
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $roomHealthBatchPath = Join-Path $profile 'room-health-mechanism-batch.mt2f'
    if (!(Test-Path -LiteralPath $roomHealthBatchPath)) { throw 'Missing generated room-health native batch.' }
    $roomHealthBatchDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($roomHealthBatchPath)
    try {
        $roomHealthBatchRoot = $roomHealthBatchDocument.RootElement
        $roomHealthDefinitionCount = $roomHealthBatchRoot.GetProperty('Definitions').GetArrayLength()
        $roomHealthSampleCount = $roomHealthBatchRoot.GetProperty('Samples').GetArrayLength()
        if ($roomHealthBatchRoot.GetProperty('Scope').GetString() -ne 'DefinitionDrivenRoomHealthQueries' -or
            $roomHealthBatchRoot.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $roomHealthDefinitionCount -lt 50 -or $roomHealthSampleCount -ne $roomHealthDefinitionCount * 720 -or
            -not $roomHealthBatchRoot.GetProperty('DecisionUnchanged').GetBoolean() -or
            -not $roomHealthBatchRoot.GetProperty('DefinitionsUnchanged').GetBoolean() -or
            -not $roomHealthBatchRoot.GetProperty('Before').ContentEquals($roomHealthBatchRoot.GetProperty('After')) -or
            -not $roomHealthBatchRoot.GetProperty('OriginalDefinitions').ContentEquals($roomHealthBatchRoot.GetProperty('OriginalDefinitionsAfter')) -or
            -not $roomHealthBatchRoot.GetProperty('RngBefore').ContentEquals($roomHealthBatchRoot.GetProperty('RngAfter')) -or
            $roomHealthBatchRoot.GetProperty('FrameBefore').GetInt32() -ne $roomHealthBatchRoot.GetProperty('FrameAfter').GetInt32() -or
            $roomHealthBatchRoot.GetProperty('QueueBefore').GetInt32() -ne 0 -or $roomHealthBatchRoot.GetProperty('QueueAfter').GetInt32() -ne 0) {
            throw 'Generated room-health native input matrix or source/state/RNG/queue restoration is incomplete.'
        }
        Write-Output ("NATIVE-ROOM-HEALTH-MECHANISM-BATCH PASS: {0} queries, {1} configurations in {2:F3}s; query component only." -f
            $roomHealthSampleCount, $roomHealthDefinitionCount, $roomHealthBatchRoot.GetProperty('Seconds').GetDouble())
    } finally { $roomHealthBatchDocument.Dispose() }
}
if ($SummonChoiceCalibration) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $summonChoiceDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'summon-choice-calibration.mt2f'))
    try {
        $summonChoiceRoot = $summonChoiceDocument.RootElement
        $summonChoiceFrames = @($summonChoiceRoot.GetProperty('Frames').EnumerateArray())
        if ($summonChoiceRoot.GetProperty('Scope').GetString() -ne 'SummonChoiceOffersOnly' -or
            $summonChoiceRoot.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $summonChoiceRoot.GetProperty('Definitions').GetArrayLength() -ne 12 -or
            $summonChoiceFrames.Count -ne 13 -or @($trace.Actions).Count -ne 12) {
            throw 'Summon choice component definitions or source decision frames are incomplete.'
        }
        foreach ($summonChoiceFrame in $summonChoiceFrames) {
            if (-not $summonChoiceFrame.GetProperty('DecisionUnchanged').GetBoolean() -or
                $summonChoiceFrame.GetProperty('FrameBefore').GetInt32() -ne $summonChoiceFrame.GetProperty('FrameAfter').GetInt32() -or
                -not $summonChoiceFrame.GetProperty('RngBefore').ContentEquals($summonChoiceFrame.GetProperty('RngAfter')) -or
                $summonChoiceFrame.GetProperty('Samples').GetArrayLength() -ne 864) {
                throw 'Summon choice calibration changed native decision/RNG/frame or omitted controls.'
            }
        }
        Write-Output 'NATIVE-SUMMON-CHOICE-OFFERS PASS: 11232 native comparisons; unchanged decision/RNG/frame, explicit platform input controls; offer stage only.'
    } finally { $summonChoiceDocument.Dispose() }
}
if ($CardCatalog) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $cardCatalogDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'card-catalog.mt2f'))
    try {
        $cardCatalogRoot = $cardCatalogDocument.RootElement
        $cardCatalogEntries = @($cardCatalogRoot.GetProperty('Cards').EnumerateArray())
        if ($cardCatalogRoot.GetProperty('Schema').GetInt32() -ne 1 -or
            $cardCatalogRoot.GetProperty('Scope').GetString() -ne 'AllGameData' -or
            $cardCatalogRoot.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            -not $cardCatalogRoot.GetProperty('BranchCardMasksEnabled').GetBoolean() -or
            -not $cardCatalogRoot.GetProperty('DecisionUnchanged').GetBoolean() -or
            $cardCatalogRoot.GetProperty('FrameBefore').GetInt32() -ne $cardCatalogRoot.GetProperty('FrameAfter').GetInt32() -or
            -not $cardCatalogRoot.GetProperty('RngBefore').ContentEquals($cardCatalogRoot.GetProperty('RngAfter')) -or
            $cardCatalogEntries.Count -eq 0 -or
            $cardCatalogRoot.GetProperty('NativeDefinitionCount').GetInt32() -ne $cardCatalogEntries.Count -or
            @($cardCatalogEntries | Where-Object { -not $_.GetProperty('Id').GetString() }).Count -gt 0 -or
            @($cardCatalogEntries | ForEach-Object { $_.GetProperty('Id').GetString() } | Sort-Object -Unique).Count -ne $cardCatalogEntries.Count) {
            throw 'Original card catalog is incomplete or changed native decision/RNG/frame.'
        }
        Write-Output "NATIVE-CARD-CATALOG PASS: $($cardCatalogEntries.Count) unique definitions with native logbook/ability roles and model projections; unchanged decision/RNG/frame."
    } finally { $cardCatalogDocument.Dispose() }
}
if ($RelicCatalog) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $catalogArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'relic-catalog.mt2f'))
    try {
        $catalog = $catalogArchive.RootElement
        $catalogRecords = @($catalog.GetProperty('Relics').EnumerateArray())
        if ($catalog.GetProperty('Schema').GetInt32() -ne 9 -or
            $catalog.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $catalog.GetProperty('FrameBefore').GetInt32() -ne $catalog.GetProperty('FrameAfter').GetInt32() -or
            -not $catalog.GetProperty('RngBefore').ContentEquals($catalog.GetProperty('RngAfter')) -or
            $catalogRecords.Count -eq 0 -or
            @($catalogRecords | ForEach-Object { $_.GetProperty('Collection').GetString() } | Sort-Object -Unique).Count -ne 8) {
            throw 'Relic definition catalog is incomplete or changed native RNG/frame.'
        }
        Write-Output "NATIVE-RELIC-CATALOG PASS: $($catalogRecords.Count) definitions from eight original collections; unchanged gameplay/test RNG and frame."
    } finally { $catalogArchive.Dispose() }
}
if ($TraitComposition) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $traitArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'card-trait-composition-calibration.mt2f'))
    try {
        $traitData = $traitArchive.RootElement
        if ($traitData.GetProperty('Schema').GetInt32() -ne 1 -or
            -not $traitData.GetProperty('ContextUnchanged').GetBoolean() -or
            $traitData.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $traitData.GetProperty('FrameBefore').GetInt32() -ne $traitData.GetProperty('FrameAfter').GetInt32() -or
            -not $traitData.GetProperty('RngBefore').ContentEquals($traitData.GetProperty('RngAfter')) -or
            $traitData.GetProperty('Rows').GetArrayLength() -ne 2134) { throw 'Incomplete or mutating trait composition calibration.' }
        Write-Output 'NATIVE-TRAIT-COMPOSITION-CAPTURE PASS: 2134 original/owned/controlled refresh observations; unchanged context/RNG/frame.'
    } finally { $traitArchive.Dispose() }
}
if ($CardStatusComposition) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $statusArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'card-status-composition-calibration.mt2f'))
    try {
        $statusData = $statusArchive.RootElement
        if ($statusData.GetProperty('Schema').GetInt32() -ne 1 -or
            -not $statusData.GetProperty('ContextUnchanged').GetBoolean() -or
            $statusData.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $statusData.GetProperty('FrameBefore').GetInt32() -ne $statusData.GetProperty('FrameAfter').GetInt32() -or
            -not $statusData.GetProperty('RngBefore').ContentEquals($statusData.GetProperty('RngAfter')) -or
            $statusData.GetProperty('Rows').GetArrayLength() -ne 1039) { throw 'Incomplete or mutating card status composition calibration.' }
        Write-Output 'NATIVE-CARD-STATUS-COMPOSITION-CAPTURE PASS: 1039 original-owned/controlled status queries; unchanged context/RNG/frame.'
    } finally { $statusArchive.Dispose() }
}
if ($RelicCardUpgrades) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $relicUpgradeArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'relic-card-upgrade-calibration.mt2f'))
    try {
        $relicUpgradeData = $relicUpgradeArchive.RootElement
        if ($relicUpgradeData.GetProperty('Schema').GetInt32() -ne 1 -or
            -not $relicUpgradeData.GetProperty('ContextUnchanged').GetBoolean() -or
            $relicUpgradeData.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $relicUpgradeData.GetProperty('FrameBefore').GetInt32() -ne $relicUpgradeData.GetProperty('FrameAfter').GetInt32() -or
            -not $relicUpgradeData.GetProperty('RngBefore').ContentEquals($relicUpgradeData.GetProperty('RngAfter')) -or
            $relicUpgradeData.GetProperty('Rows').GetArrayLength() -ne 432 -or
            $relicUpgradeData.GetProperty('OriginalRelicAssets').GetArrayLength() -ne 11 -or
            $relicUpgradeData.GetProperty('OwnedCardCount').GetInt32() -ne 15) { throw 'Incomplete or mutating relic card upgrade calibration.' }
        Write-Output 'NATIVE-RELIC-CARD-UPGRADE-CAPTURE PASS: 432 original-effect operations,11 original relics,15 owned cards; unchanged context/RNG/frame.'
    } finally { $relicUpgradeArchive.Dispose() }
}
if ($BattleRelicUpgrades) {
    $modifierRows = @($trace.RelicCardModifiers)
    $rejectedDispatches = if ($RelicCardStatusUpgrades -or $RelicCardUnhealedHealthUpgrades -or $RelicCardPiercingUpgrades -or $RelicCardAbilityUpgrades -or $RelicCardTriggerUpgrades -or $RelicCardCastTriggerUpgrades -or $RelicCardCastTriggerUnitUpgrades -or $RelicCardReplacementUpgrades -or $RelicCardHealthUpgrades -or $OriginalDeployableRelic) {
        @($modifierRows | ForEach-Object Dispatches | Where-Object { -not $_.Returned -and -not $_.UpgradeAdded }).Count
    } else {
        @($modifierRows | ForEach-Object Dispatches | Where-Object { $_.Returned -and -not $_.UpgradeAdded }).Count
    }
    if (-not $trace.RelicCardModifiersEnabled -or $modifierRows.Count -eq 0 -or
        @($modifierRows | Where-Object { $null -eq $_.Actual -or $_.Difference }).Count -gt 0 -or
        @($modifierRows | Where-Object { -not $_.ResetTemporary }).Count -eq 0 -or
        $rejectedDispatches -eq 0 -or
        @($modifierRows | ForEach-Object Dispatches | Where-Object UpgradeAdded).Count -eq 0) {
        throw 'Incomplete native relic manager card modifier acceptance.'
    }
    if ($RelicCardStatusUpgrades -or $RelicCardUnhealedHealthUpgrades -or $RelicCardPiercingUpgrades -or $RelicCardSelfPurgeUpgrades -or $RelicCardExhaustUpgrades -or $RelicCardEphemeralUpgrades -or $RelicCardAbilityUpgrades -or $RelicCardTriggerUpgrades -or $RelicCardCastTriggerUpgrades -or $RelicCardCastTriggerUnitUpgrades -or $RelicCardReplacementUpgrades) {
        Write-Output "NATIVE-RELIC-CARD-UPGRADE-CAPTURE PASS: $($modifierRows.Count) actual manager calls, temporary upgrade payload, reset and failed-eligibility paths."
    } else {
        Write-Output "NATIVE-RELIC-CARD-MODIFIER-CAPTURE PASS: $($modifierRows.Count) actual manager calls, original eligibility, reset/repeat/unique rejection and notifications."
    }
}
if ($ConditionalBattleRelicUpgrades -and $trace.ModifierScenario -ne 'conditional-relic-card-upgrades') {
    throw 'Conditional relic card upgrade scenario was not recorded.'
}
if ($RelicCardStatusUpgrades -and $trace.ModifierScenario -ne 'relic-card-status-upgrades') {
    throw 'Relic card status upgrade scenario was not recorded.'
}
if ($RelicCardPiercingUpgrades -and $trace.ModifierScenario -ne 'relic-card-piercing-upgrades') {
    throw 'Relic card piercing upgrade scenario was not recorded.'
}
if ($RelicCardSelfPurgeUpgrades -and $trace.ModifierScenario -ne 'relic-card-self-purge-upgrades') {
    throw 'Relic card self-purge upgrade scenario was not recorded.'
}
if ($RelicCardExhaustUpgrades -and $trace.ModifierScenario -ne 'relic-card-exhaust-upgrades') {
    throw 'Relic card exhaust upgrade scenario was not recorded.'
}
if ($RelicCardEphemeralUpgrades -and $trace.ModifierScenario -ne 'relic-card-ephemeral-upgrades') {
    throw 'Relic card Ephemeral upgrade scenario was not recorded.'
}
if ($RelicCardHealthUpgrades -and $trace.ModifierScenario -ne 'relic-card-health-upgrades') {
    throw 'Relic card health upgrade scenario was not recorded.'
}
if ($RelicCardUnhealedHealthUpgrades -and $trace.ModifierScenario -ne 'relic-card-unhealed-upgrades') {
    throw 'Relic card unhealed-health upgrade scenario was not recorded.'
}
if ($RelicCardAbilityUpgrades -and $trace.ModifierScenario -ne 'relic-card-ability-upgrades') {
    throw 'Relic card ability upgrade scenario was not recorded.'
}
if ($RelicCardTriggerUpgrades -and $trace.ModifierScenario -ne 'relic-card-trigger-upgrades') {
    throw 'Relic card trigger upgrade scenario was not recorded.'
}
if ($RelicCardCastTriggerUpgrades -and $trace.ModifierScenario -ne 'relic-card-cast-trigger-upgrades') {
    throw 'Relic card OnCast trigger upgrade scenario was not recorded.'
}
if ($RelicCardCastTriggerUpgrades) {
    dotnet run --project (Join-Path $workspace 'src\ModelChecks\ModelChecks.csproj') -c Release -- --relic-card-modifiers-only $tracePath
    if ($LASTEXITCODE -ne 0) { throw 'Native OnCast card play replay did not pass its focused model check.' }
}
if ($RelicCardCastTriggerUnitUpgrades -and $trace.ModifierScenario -ne 'relic-card-cast-trigger-unit-upgrades') {
    throw 'Relic Monster-card OnCast trigger upgrade scenario was not recorded.'
}
if ($RelicCardCastTriggerUnitUpgrades) {
    dotnet run --project (Join-Path $workspace 'src\ModelChecks\ModelChecks.csproj') -c Release -- --relic-card-modifiers-only $tracePath
    if ($LASTEXITCODE -ne 0) { throw 'Native Monster-card OnCast replay did not pass its focused model check.' }
}
if ($RelicCardReplacementUpgrades -and $trace.ModifierScenario -ne 'relic-card-replacement-upgrades') {
    throw 'Relic card replacement upgrade scenario was not recorded.'
}
if ($BranchCardMasks) {
    $branchRows = @($trace.BranchCardMasks)
    if (-not $trace.BranchCardMasksEnabled -or $branchRows.Count -eq 0 -or
        @($branchRows | Where-Object { @($_.Views).Count -ne @($_.Context.CardRegistry).Count -or
            @($_.Context.CardRegistry | Where-Object { $null -eq $_.MaskDescriptor -or $_.MaskDescriptor.Definition.DataId -ne $_.DataId }).Count -gt 0 }).Count -gt 0) {
        throw 'Branch card mask oracle or owned descriptors are incomplete.'
    }
    Write-Output "NATIVE-BRANCH-CARD-MASK-CAPTURE PASS: $($branchRows.Count) complete decision contexts with independent native views."
}
if ($OwnedCardMasks) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $ownedArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'card-owned-mask-calibration.mt2f'))
    try {
        $ownedData = $ownedArchive.RootElement
        if ($ownedData.GetProperty('Schema').GetInt32() -ne 1 -or
            -not $ownedData.GetProperty('ContextUnchanged').GetBoolean() -or
            $ownedData.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $ownedData.GetProperty('FrameBefore').GetInt32() -ne $ownedData.GetProperty('FrameAfter').GetInt32() -or
            -not $ownedData.GetProperty('RngBefore').ContentEquals($ownedData.GetProperty('RngAfter')) -or
            $ownedData.GetProperty('Rows').GetArrayLength() -ne 416 -or
            $ownedData.GetProperty('Masks').GetArrayLength() -ne 62 -or
            -not $ownedData.GetProperty('ParameterTraitPresent').GetBoolean()) { throw 'Incomplete or mutating owned card mask calibration.' }
        Write-Output 'NATIVE-OWNED-CARD-MASK-CAPTURE PASS: 416 owned/controlled carried views and 62 original masks; unchanged context/RNG/frame.'
    } finally { $ownedArchive.Dispose() }
}
if ($PermanentTraits) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $permanentArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'permanent-trait-calibration.mt2f'))
    try {
        $permanentData = $permanentArchive.RootElement
        if (-not $permanentData.GetProperty('ContextUnchanged').GetBoolean() -or
            $permanentData.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $permanentData.GetProperty('FrameBefore').GetInt32() -ne $permanentData.GetProperty('FrameAfter').GetInt32() -or
            -not $permanentData.GetProperty('RngBefore').ContentEquals($permanentData.GetProperty('RngAfter')) -or
            $permanentData.GetProperty('Rows').GetArrayLength() -ne 176) { throw 'Incomplete or mutating permanent trait calibration.' }
        Write-Output 'NATIVE-PERMANENT-TRAITS-CAPTURE PASS: 176 native operations; unchanged decision/RNG/frame.'
    } finally { $permanentArchive.Dispose() }
}
if ($HoldoverVariants) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $holdoverArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'holdover-variants-calibration.mt2f'))
    try {
        $holdoverData = $holdoverArchive.RootElement
        if ($holdoverData.GetProperty('Schema').GetInt32() -ne 1 -or
            -not $holdoverData.GetProperty('ContextUnchanged').GetBoolean() -or
            $holdoverData.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $holdoverData.GetProperty('FrameBefore').GetInt32() -ne $holdoverData.GetProperty('FrameAfter').GetInt32() -or
            -not $holdoverData.GetProperty('RngBefore').ContentEquals($holdoverData.GetProperty('RngAfter')) -or
            $holdoverData.GetProperty('Rows').GetArrayLength() -ne 100) { throw 'Incomplete or mutating Holdover variant calibration.' }
        Write-Output 'NATIVE-HOLDOVER-VARIANTS-CAPTURE PASS: 100 native operations; unchanged decision/RNG/frame.'
    } finally { $holdoverArchive.Dispose() }
}
if ($CardUpgradeLifecycle) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $lifecycleArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'card-upgrade-lifecycle-calibration.mt2f'))
    try {
        $lifecycleData = $lifecycleArchive.RootElement
        if ($lifecycleData.GetProperty('Schema').GetInt32() -ne 1 -or
            -not $lifecycleData.GetProperty('ContextUnchanged').GetBoolean() -or
            $lifecycleData.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $lifecycleData.GetProperty('FrameBefore').GetInt32() -ne $lifecycleData.GetProperty('FrameAfter').GetInt32() -or
            -not $lifecycleData.GetProperty('RngBefore').ContentEquals($lifecycleData.GetProperty('RngAfter')) -or
            $lifecycleData.GetProperty('OriginalRelicAssets').GetArrayLength() -ne 11 -or
            $lifecycleData.GetProperty('Rows').GetArrayLength() -ne 212) { throw 'Incomplete or mutating card upgrade lifecycle calibration.' }
        Write-Output 'NATIVE-CARD-UPGRADE-LIFECYCLE-CAPTURE PASS: 212 native operations across 11 original relic payloads and controlled lifecycle/magic power sequences; unchanged context/RNG/frame.'
    } finally { $lifecycleArchive.Dispose() }
}
if ($ModifierOverflow) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $overflowArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'card-modifier-overflow-calibration.mt2f'))
    try {
        $overflowData = $overflowArchive.RootElement
        if (-not $overflowData.GetProperty('ContextUnchanged').GetBoolean() -or
            $overflowData.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            $overflowData.GetProperty('FrameBefore').GetInt32() -ne $overflowData.GetProperty('FrameAfter').GetInt32() -or
            -not $overflowData.GetProperty('RngBefore').ContentEquals($overflowData.GetProperty('RngAfter')) -or
            $overflowData.GetProperty('Samples').GetArrayLength() -ne 2240) { throw 'Incomplete or mutating modifier overflow calibration.' }
        Write-Output 'NATIVE-MODIFIER-OVERFLOW-CAPTURE PASS: 2240 original numeric queries; unchanged context/RNG/frame.'
    } finally { $overflowArchive.Dispose() }
}
if ($UpgradeMasks) {
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $maskArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'card-upgrade-mask-calibration.mt2f'))
    try {
        $maskCalibration = $maskArchive.RootElement
        if ($maskCalibration.GetProperty('Schema').GetInt32() -ne 2 -or
            $maskCalibration.GetProperty('GameModuleMvid').GetString() -ne $trace.GameModuleMvid -or
            -not $maskCalibration.GetProperty('ContextUnchanged').GetBoolean() -or
            $maskCalibration.GetProperty('FrameBefore').GetInt32() -ne $maskCalibration.GetProperty('FrameAfter').GetInt32() -or
            -not $maskCalibration.GetProperty('RngBefore').ContentEquals($maskCalibration.GetProperty('RngAfter')) -or
            $maskCalibration.GetProperty('Rows').GetArrayLength() -eq 0 -or
            $maskCalibration.GetProperty('CardData').GetArrayLength() -eq 0 -or
            $maskCalibration.GetProperty('CardStates').GetArrayLength() -eq 0 -or
            $maskCalibration.GetProperty('Characters').GetArrayLength() -eq 0 -or
            $maskCalibration.GetProperty('EdgeCases').GetArrayLength() -lt 50) {
            throw 'Card upgrade mask calibration is incomplete or changed native state.'
        }
        Write-Output "NATIVE-UPGRADE-MASK-CAPTURE PASS: $($maskCalibration.GetProperty('Rows').GetArrayLength()) original masks, $($maskCalibration.GetProperty('CardData').GetArrayLength()) original card definitions, owned cards and live characters; unchanged native context/RNG/frame."
    } finally { $maskArchive.Dispose() }
}
if ($PersistentEnchantments) {
    $persistentScenario = $environment['MT2_PROBE_MODIFIERS']
    $persistentFrames = @($trace.Actions | ForEach-Object { $_.Actual.Spawn.Train.Context.Enchantments })
    $persistentRules = @($persistentFrames | ForEach-Object { $_.Rooms.Units.Triggers.Effects.Enchantment } | Where-Object { $null -ne $_ -and $_.Bound })
    if ($trace.Schema -ne $(if ($SettleCardAnimations) { 106 } elseif ($SettleDeathDissolves) { 105 } else { 104 }) -or $trace.ModifierScenario -ne $persistentScenario -or
        -not (Select-String -LiteralPath $unityLog -Pattern 'PERSISTENT-ENCHANTMENT-PREPARED' -Quiet) -or
        $persistentFrames.Count -ne @($trace.Actions).Count -or @($trace.Turns).Count -lt 3 -or
        $persistentRules.Count -lt 2 -or @($persistentRules | Where-Object { @($_.State.PrimaryTargets).Count -gt 0 }).Count -eq 0) {
        throw 'Persistent enchantment scenario did not retain bound, nonempty aura state through the paid multi-turn battle.'
    }
    if ($PersistentEnchantmentDeaths -and @($persistentFrames | ForEach-Object { $_.RetainedUnits } | Where-Object {
        $_.Unit.Health -eq 0 -and $_.Unit.DeathState.IsDestroyed -and
        @($_.Unit.Triggers.Effects.Enchantment | Where-Object { $null -ne $_ -and -not $_.Bound -and @($_.State.PrimaryTargets).Count -gt 0 }).Count -gt 0
    }).Count -eq 0) { throw 'Persistent enchantment death scenario did not destroy and release an aura source with retained effect maps.' }
    if ($PersistentEnchantmentRevivals -and (@($trace.Revivals).Count -lt 4 -or @($trace.RevivalOperations).Count -ne 0 -or
        @($trace.Revivals | Where-Object { $_.AutomaticQueueDeferrals -ne 0 -or -not $_.Completed -or $_.Error }).Count -gt 0)) {
        throw 'Persistent aura revival must include four natural complete revivals without setup operations or queue deferrals.'
    }
    if ($PersistentEnchantmentRandomPools) {
        $randomPoolIds = @($persistentRules | ForEach-Object { $_.State.CachedStatus.Id } | Sort-Object -Unique)
        $randomPreviews = @($trace.PreviewRngIsolation | Where-Object {
            ($_.BattleBefore.Values -join ',') -ne ($_.TestObserved.Values -join ',')
        })
        if (@($persistentRules | Where-Object { @($_.StatusPool).Count -ne 3 }).Count -gt 0 -or
            $randomPoolIds.Count -ne 3 -or $randomPreviews.Count -eq 0 -or
            @($trace.PreviewRngIsolation | Where-Object { -not $_.Completed -or
                ($_.BattleBefore.Values -join ',') -ne ($_.BattleAfter.Values -join ',') -or
                ($_.TestBefore.Values -join ',') -ne ($_.TestAfter.Values -join ',') }).Count -gt 0) {
            throw 'Random persistent auras require three selected pool entries and actual isolated preview RNG draws.'
        }
    }
}
$modifierActions = @($trace.Actions | Where-Object {
    $actionEntry = $_
    $playedCard = $actionEntry.Before.Spawn.Train.Context.Cards.Hand |
        Where-Object InstanceId -EQ $actionEntry.Action.CardInstanceId
    $definition = $actionEntry.Before.PlayRules.Cards | Where-Object DataId -EQ $playedCard.DataId
    @($definition.Effects | Where-Object { $_.Type -eq 'UnitUpgrade' -or $_.Type -eq 'HandUpgrade' }).Count -gt 0
})
$equipmentBuffActions = @($trace.Actions | Where-Object {
    $actionEntry = $_
    $playedCard = $actionEntry.Before.Spawn.Train.Context.Cards.Hand |
        Where-Object InstanceId -EQ $actionEntry.Action.CardInstanceId
    $definition = $actionEntry.Before.PlayRules.Cards | Where-Object DataId -EQ $playedCard.DataId
    @($definition.Effects | Where-Object Type -EQ 'BuffEquipment').Count -gt 0
})
if ($EquipmentBuff) {
    $equipmentBuffCoverage = $equipmentBuffActions.Count -gt 0 -and @($equipmentBuffActions | Where-Object {
        $entry = $_
        $card = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
        $definition = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $card.DataId
        $effect = $definition.Effects | Where-Object Type -EQ 'BuffEquipment' | Select-Object -First 1
        $beforeUnit = $entry.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
        $afterUnit = $entry.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
        $equipmentIds = @($beforeUnit.EquipmentCards)
        $allEquipmentChanged = $equipmentIds.Count -ge 2 -and @($equipmentIds | Where-Object {
            $equipmentId = $_
            $afterCard = $entry.Actual.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $equipmentId
            @($afterCard.Permanent.Upgrades | Where-Object { $_.DataId -eq $effect.Upgrade.DataId }).Count -eq 0
        }).Count -eq 0
        $expectedAttackGain = $effect.Upgrade.Stats.Damage * $equipmentIds.Count
        $expectedMaxHealthGain = ($effect.Upgrade.Stats.Health + $effect.Upgrade.UnhealedHealth) * $equipmentIds.Count
        $unitUpgradeChanged = $afterUnit.Attack - $beforeUnit.Attack -eq $expectedAttackGain -and
            $afterUnit.MaxHealth - $beforeUnit.MaxHealth -eq $expectedMaxHealthGain
        -not $_.Difference -and $_.Predicted.Supported -and $allEquipmentChanged -and $unitUpgradeChanged
    }).Count -gt 0
    if (-not $equipmentBuffCoverage) { throw 'BuffEquipment did not upgrade its host and every attached equipment card in a matched native action.' }
}
$modifierCoverage = (-not ($DynamicUpgrades -or $SacrificeUpgrades -or $HandUpgrades -or $TargetedHandUpgrades)) -or $modifierActions.Count -gt 0
$sacrificeEffectActions = @($trace.Actions | Where-Object {
    $actionEntry = $_
    $playedCard = $actionEntry.Before.Spawn.Train.Context.Cards.Hand |
        Where-Object InstanceId -EQ $actionEntry.Action.CardInstanceId
    $definition = $actionEntry.Before.PlayRules.Cards | Where-Object DataId -EQ $playedCard.DataId
    @($definition.Effects | Where-Object Type -EQ 'Sacrifice').Count -gt 0
})
$sacrificeEffectCoverage = -not $SacrificeEffects -or @($sacrificeEffectActions | Where-Object {
    $actionEntry = $_
    $room = $actionEntry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $actionEntry.Action.RoomIndex
    $actionEntry.Action.TargetUnitId -gt 0 -and @($room.Units | Where-Object Id -EQ $actionEntry.Action.TargetUnitId).Count -eq 0
}).Count -gt 0
$setHealthActions = @($trace.Actions | Where-Object {
    $entry = $_
    $playedCard = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $playedCard.DataId -eq '4c0f6e0e-ac05-4e0c-a478-590ac06d646f'
})
$setHealthCoverage = -not $SetHealth -or @($setHealthActions | Where-Object {
    $entry = $_
    $beforeUnit = $entry.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
    $afterUnit = $entry.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
    $beforeUnit.Health -gt 1 -and $afterUnit.Health -eq 1 -and -not $entry.Difference -and $entry.Predicted.Supported
}).Count -gt 0
$transferAttackActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $definition = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $played.DataId
    @($definition.Effects | Where-Object Type -EQ 'TransferAttackFromUnit').Count -gt 0
})
$transferAttackCoverage = -not $TransferAttack -or @($transferAttackActions | Where-Object {
    $entry = $_
    $beforeRoom = $entry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
    $afterRoom = $entry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
    $source = $beforeRoom.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
    $recipient = $beforeRoom.Units | Where-Object {
        $_.Team -eq $source.Team -and @($_.Statuses | Where-Object Id -EQ 'untouchable').Count -eq 0
    } | Select-Object -First 1
    $afterRecipient = $afterRoom.Units | Where-Object Id -EQ $recipient.Id
    $beforeSpawner = $entry.Before.Spawn.Train.Context.CardInstances |
        Where-Object InstanceId -EQ $recipient.SpawnerCardId
    $afterSpawner = $entry.Actual.Spawn.Train.Context.CardInstances |
        Where-Object InstanceId -EQ $recipient.SpawnerCardId
    $source -and $recipient -and $recipient.Id -ne $source.Id -and $source.Attack -gt 0 -and
        $afterRecipient.Attack -eq $recipient.Attack + 2 * $source.Attack -and
        @($afterSpawner.Temporary.Upgrades).Count -eq @($beforeSpawner.Temporary.Upgrades).Count + 1 -and
        -not $entry.Difference -and $entry.Predicted.Supported
}).Count -gt 0
$brainTransferActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '560b9623-f130-4848-9f9f-56cc6e8bf19e'
})
$brainTransferCoverage = -not $BrainTransfer -or @($brainTransferActions | Where-Object {
    $entry = $_
    $beforeRoom = $entry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ 0
    $afterRoom = $entry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ 0
    $source = $beforeRoom.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
    $recipient = $beforeRoom.Units | Where-Object { $_.Team -eq 1 -and $_.Id -ne $source.Id } | Select-Object -First 1
    $afterRecipient = $afterRoom.Units | Where-Object Id -EQ $recipient.Id
    $beforeSpawner = $entry.Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $recipient.SpawnerCardId
    $afterSpawner = $entry.Actual.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $recipient.SpawnerCardId
    $source.AssetKey -eq 'MonsterQueensImp' -and $recipient.AssetKey -eq 'TrainStewardBig' -and
        @($source.Statuses | Where-Object { $_.Id -eq 'buff' -and $_.Stacks -eq 3 }).Count -eq 1 -and
        @($source.Statuses | Where-Object { $_.Id -eq 'scorch' -and $_.Stacks -eq 2 }).Count -eq 1 -and
        @($afterRoom.Units | Where-Object Id -EQ $source.Id).Count -eq 0 -and
        @($afterRecipient.Statuses | Where-Object { $_.Id -eq 'buff' -and $_.Stacks -eq 3 }).Count -eq 1 -and
        @($afterRecipient.Statuses | Where-Object { $_.Id -eq 'scorch' -and $_.Stacks -eq 2 }).Count -eq 1 -and
        $afterRecipient.Attack -eq $recipient.Attack + $source.Attack -and
        @($afterSpawner.Temporary.Upgrades).Count -eq @($beforeSpawner.Temporary.Upgrades).Count + 1 -and
        -not $entry.Difference -and $entry.Predicted.Supported
}).Count -gt 0
$deepOfferingActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '37eaa51b-62cf-4cbc-971f-6d208fd07366'
})
$deepOfferingCoverage = -not $OriginalDeepOffering -or @($deepOfferingActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$moldedActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'dea99a2f-48c9-4246-ad44-01e84f46171e'
})
$moldedCoverage = -not $OriginalMolded -or @($moldedActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$brokenMemoriesActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'f954f70d-e83b-4c64-9827-89e5770a56ef'
})
$brokenMemoriesCoverage = -not $OriginalBrokenMemories -or @($brokenMemoriesActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$wickedBlazeActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'd930a4fe-1419-4c21-9ef2-fda4e25ee90b'
})
$wickedBlazeCoverage = -not $OriginalWickedBlaze -or @($wickedBlazeActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$offeringTokenActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'e2d5dbd1-3930-4a41-9631-bef04cbc3fa4'
})
$offeringTokenCoverage = -not $OriginalOfferingToken -or @($offeringTokenActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalOfferingTokenDiscardDrawn -and ($offeringTokenActions.Count -ne 1 -or
    $offeringTokenActions[0].Action.RecursionSelections.Count -ne 1 -or
    $offeringTokenActions[0].Action.RecursionSelections[0].EffectIndex -ne 1 -or
    $offeringTokenActions[0].Action.RecursionSelections[0].CardInstanceIds.Count -ne 1 -or
    $offeringTokenActions[0].Action.RecursionSelections[0].CardInstanceIds[0] -ne $trace.OriginalOfferingTokenCardIds[3])) {
    throw 'The original Offering Token did not discard the card drawn by its first effect.'
}
$moonRitualActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'b1fe0ba1-fcce-4764-9f4c-54b77d20b665'
})
$moonRitualCoverage = -not $OriginalMoonRitual -or @($moonRitualActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$selfPurgeEnergyGainActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'd0e1fe8a-fb2a-44e0-9d9b-a3ddd7475c34'
})
$selfPurgeEnergyGainCoverage = -not $OriginalSelfPurgeEnergyGain -or @($selfPurgeEnergyGainActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$smeltedTreasureActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'a1049085-eba0-4118-9546-ca20d680c2b8'
})
$smeltedTreasureCoverage = -not $OriginalSmeltedTreasure -or @($smeltedTreasureActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$pyreGroActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '2ba0f9eb-744e-4b3c-af4e-3ad39ae8a74f'
})
$pyreGroCoverage = -not $OriginalPyreGro -or @($pyreGroActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$deadlyVariantActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '5efb679b-6035-4d64-ab80-f29daad1fdf4'
})
$deadlyVariantCoverage = -not $OriginalDeadlyVariant -or @($deadlyVariantActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$drainActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '6fe6bf99-7e77-4191-9136-fbbecc223bdf'
})
$drainCoverage = -not $OriginalDrain -or @($drainActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$starterFrostbiteDiscardActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '6b91f902-deb4-4519-863b-0c8a7f5d871c'
})
$starterFrostbiteDiscardCoverage = -not $OriginalStarterFrostbiteDiscard -or @($starterFrostbiteDiscardActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$feedingFrenzyActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '9ed18c87-630e-4f91-a4b6-e6126e51c3b4'
})
$feedingFrenzyCoverage = -not $OriginalFeedingFrenzy -or @($feedingFrenzyActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$titansGratitudeActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '9de23f57-7471-4c57-9b2e-b47f17e5f278'
})
$titansGratitudeCoverage = -not $OriginalTitansGratitude -or @($titansGratitudeActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
$frostChannelingActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'a82b7b1b-31f1-4634-9cf3-197d17d61ba3'
})
$frostChannelingCoverage = -not $FrostChanneling -or @($frostChannelingActions | Where-Object {
    $entry = $_
    $beforeRoom = $entry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
    $afterRoom = $entry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
    $enemy = $beforeRoom.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
    $friend = $beforeRoom.Units | Where-Object {
        $_.Team -eq 1 -and @($_.Statuses | Where-Object { $_.Id -eq 'poison' -and $_.Stacks -eq 8 }).Count -eq 1
    } | Select-Object -First 1
    $afterEnemy = $afterRoom.Units | Where-Object Id -EQ $enemy.Id
    $afterFriend = $afterRoom.Units | Where-Object Id -EQ $friend.Id
    $definition = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ 'a82b7b1b-31f1-4634-9cf3-197d17d61ba3'
    $enemy.Team -eq 0 -and $friend -and
        @($enemy.Statuses | Where-Object { $_.Id -eq 'poison' -and $_.Stacks -eq 8 }).Count -eq 1 -and
        @($afterEnemy.Statuses | Where-Object { $_.Id -eq 'poison' -and $_.Stacks -eq 32 }).Count -eq 1 -and
        @($afterFriend.Statuses | Where-Object { $_.Id -eq 'poison' -and $_.Stacks -gt 0 }).Count -eq 0 -and
        (@($definition.Effects | ForEach-Object Type) -join ',') -eq 'TransferAllStatuses,MultiplyStatus' -and
        -not $entry.Difference -and $entry.Predicted.Supported
}).Count -gt 0
$transferAbilityActions = @($trace.Actions | Where-Object { $_.Action.ActivatorUnitId -gt 0 })
$transferAbilityCoverage = -not $TransferAttackAbility -or @($transferAbilityActions | Where-Object {
    $entry = $_
    $actorId = $entry.Action.ActivatorUnitId
    $beforeActor = $entry.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $actorId
    $afterActor = $entry.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $actorId
    $beforeSpawner = $entry.Before.Spawn.Train.Context.CardInstances |
        Where-Object InstanceId -EQ $beforeActor.SpawnerCardId
    $afterSpawner = $entry.Actual.Spawn.Train.Context.CardInstances |
        Where-Object InstanceId -EQ $beforeActor.SpawnerCardId
    $beforeActor.Attack -gt 0 -and $afterActor.Attack -eq 3 * $beforeActor.Attack -and
        @($afterActor.Modifiers.Upgrades).Count -eq @($beforeActor.Modifiers.Upgrades).Count + 1 -and
        @($afterSpawner.Temporary.Upgrades).Count -eq @($beforeSpawner.Temporary.Upgrades).Count + 1 -and
        -not $entry.Difference -and $entry.Predicted.Supported
}).Count -gt 0
$damageByUnitsKilledCardIds = if ($DamageByUnitsKilledHigherRanks) {
    @('fb0d1638-347d-4b4a-98c9-96bff42a968e', 'c807999e-f9b9-423e-9af1-d52666127082')
} else { @('d9c0c510-ccb5-4a89-9f3b-99799e765540') }
$damageByUnitsKilledActions = @($trace.Actions | Where-Object {
    $entry = $_
    $playedCard = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $playedCard.DataId -in $damageByUnitsKilledCardIds
})
$damageByUnitsKilledMatchedIds = @($damageByUnitsKilledActions | Where-Object {
    $entry = $_
    $beforeRoom = $entry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
    $afterRoom = $entry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
    $imps = @($beforeRoom.Units | Where-Object {
        $_.Team -eq 1 -and $_.Subtypes -contains 'SubtypesData_Imp_0f9b989f-15b5-4b16-8378-5d8ed8691e7c'
    })
    $enemyDamage = @($beforeRoom.Units | Where-Object {
        $enemy = $_
        $enemy.Team -eq 0 -and @($afterRoom.Units | Where-Object Id -EQ $enemy.Id |
            Where-Object { $_.Health -ge $enemy.Health }).Count -eq 0
    })
    $imps.Count -gt 0 -and @($imps | Where-Object {
        $imp = $_
        @($afterRoom.Units | Where-Object Id -EQ $imp.Id).Count -eq 0
    }).Count -eq $imps.Count -and $enemyDamage.Count -gt 0 -and
        -not $entry.Difference -and $entry.Predicted.Supported
} | ForEach-Object {
    $entry = $_
    ($entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId).DataId
} | Sort-Object -Unique)
$damageByUnitsKilledCoverage = -not $DamageByUnitsKilled -or
    $damageByUnitsKilledMatchedIds.Count -eq $damageByUnitsKilledCardIds.Count
$cardEffectKillActions = @($trace.Actions | Where-Object {
    $actionEntry = $_
    $playedCard = $actionEntry.Before.Spawn.Train.Context.Cards.Hand |
        Where-Object InstanceId -EQ $actionEntry.Action.CardInstanceId
    $definition = $actionEntry.Before.PlayRules.Cards | Where-Object DataId -EQ $playedCard.DataId
    @($definition.Effects | Where-Object Type -EQ 'Kill').Count -eq 2
})
$cardEffectKillCoverage = -not ($CardEffectKill -or $CardEffectKillSubtype) -or @($cardEffectKillActions | Where-Object {
    $actionEntry = $_
    $beforeRoom = $actionEntry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $actionEntry.Action.RoomIndex
    $actualRoom = $actionEntry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $actionEntry.Action.RoomIndex
    $enemyDeaths = @($beforeRoom.Units | Where-Object {
        $beforeUnit = $_
        $beforeUnit.Team -eq 0 -and -not $beforeUnit.IsPyre -and
            @($actualRoom.Units | Where-Object Id -EQ $beforeUnit.Id).Count -eq 0
    }).Count
    $playerDeaths = @($beforeRoom.Units | Where-Object {
        $beforeUnit = $_
        $beforeUnit.Team -eq 1 -and -not $beforeUnit.IsPyre -and
            @($actualRoom.Units | Where-Object Id -EQ $beforeUnit.Id).Count -eq 0
    }).Count
    $enemyDeaths -gt 0 -and $playerDeaths -gt 0
}).Count -gt 0
$cardEffectKillSubtypeCoverage = -not $CardEffectKillSubtype -or @($cardEffectKillActions | Where-Object {
    $actionEntry = $_
    $playedCard = $actionEntry.Before.Spawn.Train.Context.Cards.Hand |
        Where-Object InstanceId -EQ $actionEntry.Action.CardInstanceId
    $definition = $actionEntry.Before.PlayRules.Cards | Where-Object DataId -EQ $playedCard.DataId
    $subtypedKills = @($definition.Effects | Where-Object { $_.Type -EQ 'Kill' -and $_.TargetSubtype })
    $beforeRoom = $actionEntry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $actionEntry.Action.RoomIndex
    $actualRoom = $actionEntry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $actionEntry.Action.RoomIndex
    @($subtypedKills | Where-Object {
        $subtype = $_.TargetSubtype
        @($beforeRoom.Units | Where-Object {
            $beforeUnit = $_
            $beforeUnit.Subtypes -contains $subtype -and
                @($actualRoom.Units | Where-Object Id -EQ $beforeUnit.Id).Count -eq 0
        }).Count -gt 0
    }).Count -gt 0
}).Count -gt 0
$cardRecursionActions = @($trace.Actions | Where-Object {
    $actionEntry = $_
    $playedCard = $actionEntry.Before.Spawn.Train.Context.Cards.Hand |
        Where-Object InstanceId -EQ $actionEntry.Action.CardInstanceId
    $definition = $actionEntry.Before.PlayRules.Cards | Where-Object DataId -EQ $playedCard.DataId
    @($definition.Effects | Where-Object Type -EQ 'Recursion').Count -gt 0
})
$cardRecursionCoverage = -not ($CardRecursion -or $CardRecursionDiscard -or $CardRecursionChoose -or $CardRecursionChooseToHand -or $CardRecursionChooseFilter -or $CardRecursionUpgrade -or $CardRecursionUpgradeToHand -or $CardRecursionUpgradeChoose -or $CardRecursionUpgradeFilterChoose -or $CardRecursionUpgradeReplacementChoose)
if ($CardRecursion) {
    $cardRecursionCoverage = @($cardRecursionActions | Where-Object {
    $actionEntry = $_
    $candidateIds = @($actionEntry.Before.OtherPiles | Where-Object Name -EQ 'Exhausted' |
        ForEach-Object Cards | Where-Object DataId -EQ 'fb0683b1-20ac-4dd2-b580-14b502e182f4' |
        ForEach-Object InstanceId)
    $afterDrawIds = @($actionEntry.Actual.Spawn.Train.Context.Cards.Draw | ForEach-Object InstanceId)
    $returned = @($candidateIds | Where-Object { $afterDrawIds -contains $_ })
    -not $_.Difference -and $_.Predicted.Supported -and $returned.Count -eq 5
    }).Count -gt 0
}
if ($CardRecursionChoose) {
    $cardRecursionCoverage = @($cardRecursionActions | Where-Object {
        $actionEntry = $_
        $candidateIds = @($actionEntry.Before.OtherPiles | Where-Object Name -EQ 'Exhausted' |
            ForEach-Object Cards | Where-Object DataId -EQ 'fb0683b1-20ac-4dd2-b580-14b502e182f4' |
            ForEach-Object InstanceId)
        $selectedIds = @($actionEntry.Action.RecursionSelections | ForEach-Object CardInstanceIds | ForEach-Object { $_ })
        $afterDrawIds = @($actionEntry.Actual.Spawn.Train.Context.Cards.Draw | ForEach-Object InstanceId)
        $returned = @($candidateIds | Where-Object { $afterDrawIds -contains $_ })
        -not $_.Difference -and $_.Predicted.Supported -and $selectedIds.Count -eq 1 -and
            $candidateIds -contains $selectedIds[0] -and $returned.Count -eq 1 -and $returned[0] -eq $selectedIds[0]
    }).Count -gt 0
}
if ($CardRecursionDiscard) {
    $cardRecursionCoverage = @($cardRecursionActions | Where-Object {
        $actionEntry = $_
        $candidateIds = @($actionEntry.Before.Spawn.Train.Context.Cards.Discard |
            Where-Object DataId -EQ 'fb0683b1-20ac-4dd2-b580-14b502e182f4' | ForEach-Object InstanceId)
        $selectedIds = @($actionEntry.Action.RecursionSelections | ForEach-Object CardInstanceIds | ForEach-Object { $_ })
        $afterHandIds = @($actionEntry.Actual.Spawn.Train.Context.Cards.Hand | ForEach-Object InstanceId)
        $afterDiscardIds = @($actionEntry.Actual.Spawn.Train.Context.Cards.Discard | ForEach-Object InstanceId)
        -not $_.Difference -and $_.Predicted.Supported -and $selectedIds.Count -eq 1 -and
            $candidateIds -contains $selectedIds[0] -and $afterHandIds -contains $selectedIds[0] -and
            $afterDiscardIds -notcontains $selectedIds[0]
    }).Count -gt 0
}
if ($CardRecursionChooseToHand) {
    $cardRecursionCoverage = @($cardRecursionActions | Where-Object {
        $actionEntry = $_
        $candidateIds = @($actionEntry.Before.OtherPiles | Where-Object Name -EQ 'Exhausted' |
            ForEach-Object Cards | Where-Object DataId -EQ 'fb0683b1-20ac-4dd2-b580-14b502e182f4' |
            ForEach-Object InstanceId)
        $selectedIds = @($actionEntry.Action.RecursionSelections | ForEach-Object CardInstanceIds | ForEach-Object { $_ })
        $afterHandIds = @($actionEntry.Actual.Spawn.Train.Context.Cards.Hand | ForEach-Object InstanceId)
        $returned = @($candidateIds | Where-Object { $afterHandIds -contains $_ })
        -not $_.Difference -and $_.Predicted.Supported -and $selectedIds.Count -eq 1 -and
            $candidateIds -contains $selectedIds[0] -and $returned.Count -eq 1 -and $returned[0] -eq $selectedIds[0]
    }).Count -gt 0
}
if ($CardRecursionChooseFilter) {
    $cardRecursionCoverage = @($cardRecursionActions | Where-Object {
        $actionEntry = $_
        $candidateIds = @($actionEntry.Before.OtherPiles | Where-Object Name -EQ 'Exhausted' |
            ForEach-Object Cards | Where-Object DataId -EQ 'fb0683b1-20ac-4dd2-b580-14b502e182f4' |
            ForEach-Object InstanceId)
        $selectedIds = @($actionEntry.Action.RecursionSelections | ForEach-Object CardInstanceIds | ForEach-Object { $_ })
        $afterDrawIds = @($actionEntry.Actual.Spawn.Train.Context.Cards.Draw | ForEach-Object InstanceId)
        $returned = @($candidateIds | Where-Object { $afterDrawIds -contains $_ })
        -not $_.Difference -and $_.Predicted.Supported -and $selectedIds.Count -eq 1 -and
            $candidateIds -contains $selectedIds[0] -and $returned.Count -eq 1 -and $returned[0] -eq $selectedIds[0]
    }).Count -gt 0
}
if ($CardRecursionUpgrade -or $CardRecursionUpgradeToHand -or $CardRecursionUpgradeChoose -or $CardRecursionUpgradeFilterChoose -or $CardRecursionUpgradeReplacementChoose) {
    $cardRecursionCoverage = @($cardRecursionActions | Where-Object {
        $actionEntry = $_
        $candidateIds = @($actionEntry.Before.OtherPiles | Where-Object Name -EQ 'Exhausted' |
            ForEach-Object Cards | Where-Object DataId -EQ 'fb0683b1-20ac-4dd2-b580-14b502e182f4' |
            ForEach-Object InstanceId)
        $handIds = @($actionEntry.Actual.Spawn.Train.Context.Cards.Hand | ForEach-Object InstanceId)
        $drawIds = @($actionEntry.Actual.Spawn.Train.Context.Cards.Draw | ForEach-Object InstanceId)
        $returnedHand = @($candidateIds | Where-Object { $handIds -contains $_ })
        $returnedDraw = @($candidateIds | Where-Object { $drawIds -contains $_ })
        $returned = if ($CardRecursionUpgradeToHand) { @($returnedHand + $returnedDraw | Sort-Object -Unique) } else { $returnedDraw }
        $expectedReturned = if ($CardRecursionUpgradeToHand) { 2 } else { 1 }
        $destinationCoverage = if ($CardRecursionUpgradeToHand) {
            $actionEntry.Before.Spawn.Train.Context.Cards.Hand.Count -eq $actionEntry.Before.Spawn.Train.Context.MaxHandSize -and
                $returnedHand.Count -eq 1 -and $returnedDraw.Count -eq 1
        } else { $returnedHand.Count -eq 0 -and $returnedDraw.Count -eq 1 }
        $selectedIds = @($actionEntry.Action.RecursionSelections | ForEach-Object CardInstanceIds | ForEach-Object { $_ })
        $upgraded = @($actionEntry.Actual.Spawn.Train.Context.CardRegistry | Where-Object {
            $_.InstanceId -in $returned -and @($_.Temporary.Upgrades | Where-Object {
                $_.DataId -eq 'f2f8c03b-327d-4f3d-8cc1-f9b2a20e4ff6' -and $_.Stats.Damage -eq 3
            }).Count -eq 1
        })
        $allUpgradeIds = @($actionEntry.Actual.Spawn.Train.Context.CardRegistry | Where-Object {
            $_.Temporary.Upgrades.DataId -contains 'f2f8c03b-327d-4f3d-8cc1-f9b2a20e4ff6'
        } | ForEach-Object InstanceId)
        -not $_.Difference -and $_.Predicted.Supported -and $returned.Count -eq $expectedReturned -and $destinationCoverage -and
            (-not ($CardRecursionUpgradeChoose -or $CardRecursionUpgradeFilterChoose -or $CardRecursionUpgradeReplacementChoose) -or ($selectedIds.Count -eq 1 -and $selectedIds[0] -eq $returned[0])) -and
            $upgraded.Count -eq $expectedReturned -and $allUpgradeIds.Count -eq $expectedReturned -and
            (@($allUpgradeIds | Sort-Object) -join ',') -eq (@($returned | Sort-Object) -join ',')
    }).Count -gt 0
}
$healActions = @($trace.Actions | Where-Object {
    $entry = $_
    $card = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $definition = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $card.DataId
    @($definition.Effects | Where-Object Type -EQ 'Heal').Count -gt 0
})
$healingCoverage = -not ($Healing -or $HealingTriggers)
if ($Healing -or $HealingTriggers) {
    $healingCoverage = $healActions.Count -gt 0 -and @($healActions | Where-Object {
        $entry = $_
        $beforeUnit = $entry.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
        $afterUnit = $entry.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
        $null -ne $afterUnit -and $afterUnit.Health -gt $beforeUnit.Health
    }).Count -gt 0
}
$onHealCoverage = -not $HealingTriggers
if ($HealingTriggers) {
    $onHealCoverage = @($healActions | Where-Object {
        $entry = $_
        $target = $entry.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
        @($target.Statuses | Where-Object Id -EQ 'heal immunity').Count -gt 0 -and
            $entry.Actual.Spawn.Train.Context.Gold - $entry.Before.Spawn.Train.Context.Gold -eq 15
    }).Count -gt 0
}
$roomSpellCoverage = -not $RoomSpells
if ($RoomSpells) {
    $multiHeal = @($healActions | Where-Object {
        $entry = $_
        $beforeRoom = $entry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
        $afterRoom = $entry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
        @($beforeRoom.Units | Where-Object {
            $beforeUnit = $_
            $afterUnit = $afterRoom.Units | Where-Object Id -EQ $beforeUnit.Id
            $beforeUnit.Team -eq 1 -and $null -ne $afterUnit -and $afterUnit.MaxHealth -eq $beforeUnit.MaxHealth + 4 -and
                $afterUnit.Health -eq $afterUnit.MaxHealth
        }).Count -ge 2
    }).Count -gt 0
    $multiDamage = @($healActions | Where-Object {
        $entry = $_
        $beforeRoom = $entry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
        $afterRoom = $entry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
        @($beforeRoom.Units | Where-Object {
            $beforeUnit = $_
            $afterUnit = $afterRoom.Units | Where-Object Id -EQ $beforeUnit.Id
            $beforeUnit.Team -eq 0 -and ($null -eq $afterUnit -or $afterUnit.Health -lt $beforeUnit.Health)
        }).Count -ge 2
    }).Count -gt 0
    $roomSpellCoverage = $multiHeal -and $multiDamage
}
$damagePerHpMode = $damagePerHpModes.Count -gt 0
$damagePerHpCoverage = -not $damagePerHpMode
if ($damagePerHpMode) {
    $damagePerHpActions = @($trace.Actions | Where-Object {
        $entry = $_
        $card = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
        $rule = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $card.DataId
        $effect = @($rule.Effects | Where-Object Type -EQ 'DamagePerHp')
        if ($effect.Count -ne 1 -or $entry.Action.TargetUnitId -le 0) { return $false }
        $selected = $entry.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $entry.Action.TargetUnitId
        if ($null -eq $selected) { return $false }
        $armor = @($selected.Statuses | Where-Object { $_.Id -eq 'armor' -and $_.Stacks -gt 0 }).Count -gt 0
        $lastAttacker = $selected.LastAttackerId -gt 0
        $effect[0].DamagePerHpIncludeArmor -eq [bool]$DamagePerHpArmor -and
            $effect[0].DamagePerHpLastAttacker -eq [bool]$DamagePerHpLastAttacker -and
            (-not $DamagePerHpArmor -or $armor) -and (-not $DamagePerHpLastAttacker -or $lastAttacker)
    })
    $damagePerHpCoverage = $trace.ModifierScenario -eq $damagePerHpModes[0] -and $damagePerHpActions.Count -gt 0
}
$damagePerHpAbilityCoverage = -not $DamagePerHpAbility
if ($DamagePerHpAbility) {
    $positiveAbilityHits = @($trace.Actions | Where-Object {
        $entry = $_
        $action = $entry.Action
        if ($action.ActivatorUnitId -le 0) { return $false }
        $actor = @($entry.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $action.ActivatorUnitId)[0]
        if ($null -eq $actor -or $actor.LastAttackerId -le 0) { return $false }
        $rule = @($entry.Before.PlayRules.Cards | Where-Object DataId -EQ $actor.Ability.DataId)[0]
        $effect = @($rule.Effects | Where-Object Type -EQ 'DamagePerHp')
        $attacker = @($entry.Before.Spawn.Train.Rooms.Units | Where-Object Id -EQ $actor.LastAttackerId)[0]
        $afterAttacker = @($entry.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $actor.LastAttackerId)[0]
        $effect.Count -eq 1 -and $effect[0].DamagePerHpLastAttacker -and
            $effect[0].Target -eq 'FrontInRoom' -and $null -ne $attacker -and $attacker.Team -eq 0 -and
            ($null -eq $afterAttacker -or $afterAttacker.Health -lt $attacker.Health)
    })
    $damagePerHpAbilityCoverage = $trace.ModifierScenario -eq 'damage-per-hp-ability' -and $positiveAbilityHits.Count -gt 0
}
$damageOverflowCoverage = -not $DamageOverflow
if ($DamageOverflow) {
    $overflowActions = @($trace.Actions | Where-Object {
        $entry = $_
        if ($entry.Action.TargetUnitId -le 0) { return $false }
        $card = @($entry.Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $entry.Action.CardInstanceId)[0]
        $trait = @($card.MaskDescriptor.BaseTraits | Where-Object RuntimeType -EQ 'CardTraitDamageOverflow')[0]
        if ($null -eq $trait -or $trait.ParamInt -ne 0) { return $false }
        $room = @($entry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex)[0]
        $target = @($room.Units | Where-Object Id -EQ $entry.Action.TargetUnitId)[0]
        if ($null -eq $target -or $target.Health -ge 20) { return $false }
        $siblings = @($room.Units | Where-Object { $_.Team -eq $target.Team -and $_.Id -ne $target.Id })
        if ($siblings.Count -eq 0) { return $false }
        $afterRoom = @($entry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex)[0]
        @($siblings | Where-Object {
            $sibling = $_
            $after = @($afterRoom.Units | Where-Object Id -EQ $sibling.Id)[0]
            $null -eq $after -or $after.Health -lt $sibling.Health
        }).Count -gt 0
    })
    $damageOverflowCoverage = $trace.ModifierScenario -eq 'damage-overflow' -and $overflowActions.Count -gt 0
}
$terminalSpellCoverage = -not ($TerminalSpells -or $PostKillSpells) -or @($trace.Actions | Where-Object ActualOutcome -EQ 3).Count -gt 0
$postKillCoverage = -not $PostKillSpells
$randomCoverage = -not $RandomSpells -or @($trace.Actions | Where-Object {
    $entry = $_
    $card = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $rule = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $card.DataId
    @($rule.Effects | Where-Object Target -EQ 'RandomInRoom').Count -gt 0 -and
        (ConvertTo-Json -InputObject $entry.Before.Spawn.Train.Context.BattleRng -Compress) -cne
        (ConvertTo-Json -InputObject $entry.Actual.Spawn.Train.Context.BattleRng -Compress)
}).Count -gt 0
$randomStatusCoverage = -not $RandomStatus -or @($trace.Actions | Where-Object {
    $entry = $_
    $card = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $rule = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $card.DataId
    @($rule.Effects | Where-Object { $_.Type -eq 'AddStatus' -and $_.Statuses.Count -gt 1 }).Count -gt 0 -and
        $entry.ActualOutcome -eq 3 -and @($entry.Before.Spawn.Train.Rooms.Units | Where-Object {
            @($_.Statuses | Where-Object Id -EQ 'immune').Count -gt 0 -and -not $_.IsPyre
        }).Count -gt 0
}).Count -gt 0
$crossRoomCoverage = -not ($CrossRoomSpells -or $CrossRoomTargets) -or @($trace.Actions | Where-Object {
    $entry = $_
    (-not $CrossRoomSpells -or $entry.ActualOutcome -eq 3) -and @($entry.Before.Spawn.Train.Rooms | Where-Object {
        $oldRoom = $_
        $newRoom = $entry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $oldRoom.RoomIndex
        $oldRoom.RoomIndex -ne $entry.Action.RoomIndex -and @($oldRoom.Units | Where-Object {
            $old = $_
            $next = $newRoom.Units | Where-Object Id -EQ $old.Id
            $old.Team -eq 1 -and -not $old.IsPyre -and $null -ne $next -and
                $next.MaxHealth -eq $old.MaxHealth + 6 -and $next.Health -eq $next.MaxHealth
        }).Count -gt 0
    }).Count -gt 0
}).Count -gt 0
$attackCoverage = -not $AttackBuffs
if ($AttackBuffs) {
    $attackActions = @($trace.Actions | Where-Object {
        $entry = $_
        $card = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
        $rule = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $card.DataId
        $rule.Effects[0].Type -eq 'BuffAttack' -and $rule.Effects[0].Target -eq 'Tower'
    })
    $remoteAttack = $false
    $incapableAttack = $false
    $zeroAttack = $false
    foreach ($entry in $attackActions) {
        foreach ($room in $entry.Before.Spawn.Train.Rooms) {
            foreach ($old in $room.Units) {
                $next = $entry.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $old.Id
                if ($old.IsPyre -or $null -eq $next) { continue }
                if ($old.Team -eq 0 -and -not $old.CanAttack -and $next.Modifiers.DamageBuff -eq $old.Modifiers.DamageBuff) { $incapableAttack = $true }
                if ($old.CanAttack -and $old.BaseAttack -eq 0 -and $next.BaseAttack -gt 0) { $zeroAttack = $true }
                if ($room.RoomIndex -ne $entry.Action.RoomIndex -and $old.Team -eq 1 -and $old.CanAttack -and
                    ($next.Modifiers.DamageBuff - $old.Modifiers.DamageBuff) -in @(3, 4)) { $remoteAttack = $true }
            }
        }
    }
    $attackCoverage = $attackActions.Count -gt 0 -and $remoteAttack -and $incapableAttack -and $zeroAttack
}
$maxHealthCoverage = -not ($MaxHealthSpells -or $MaxHealthLethal)
if ($MaxHealthSpells -or $MaxHealthLethal) {
    $maxHealthActions = @($trace.Actions | Where-Object {
        $entry = $_
        $card = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
        $rule = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $card.DataId
        @($rule.Effects | Where-Object Type -EQ 'BuffHealth').Count -gt 0
    })
    $maxHealthRemote = $false
    $maxHealthDeath = $false
    $maxHealthSpawner = $false
    $maxHealthNoTrigger = $false
    foreach ($entry in $maxHealthActions) {
        foreach ($room in $entry.Before.Spawn.Train.Rooms) {
            foreach ($old in $room.Units) {
                $next = $entry.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $old.Id
                if ($old.IsPyre) { continue }
                if ($old.Team -eq 0 -and $null -eq $next) { $maxHealthDeath = $true }
                if ($old.Team -ne 1 -or $null -eq $next) { continue }
                if ($room.RoomIndex -ne $entry.Action.RoomIndex -and $next.MaxHealth -gt $old.MaxHealth) { $maxHealthRemote = $true }
                $oldCard = $entry.Before.Spawn.Train.Context.CardRegistry | Where-Object InstanceId -EQ $old.SpawnerCardId
                $nextCard = $entry.Actual.Spawn.Train.Context.CardRegistry | Where-Object InstanceId -EQ $old.SpawnerCardId
                if ($nextCard.Temporary.Offsets.Health - $oldCard.Temporary.Offsets.Health -eq $(if ($MaxHealthLethal) { 4 } else { 2 })) {
                    $maxHealthSpawner = $true
                }
                $maxHealthHealingTriggers = @($next.Triggers | Where-Object Kind -EQ 'OnHeal')
                if ($maxHealthHealingTriggers.Count -gt 0 -and @($maxHealthHealingTriggers | Where-Object HasTriggered -EQ $true).Count -eq 0) { $maxHealthNoTrigger = $true }
            }
        }
    }
    $maxHealthCoverage = $maxHealthActions.Count -gt 0 -and $maxHealthRemote -and $maxHealthDeath -and $maxHealthSpawner -and $maxHealthNoTrigger -and
        (-not $MaxHealthLethal -or @($maxHealthActions | Where-Object ActualOutcome -EQ 3).Count -gt 0)
}
if ($PostKillSpells) {
    $postKillCoverage = @($trace.Actions | Where-Object {
        $entry = $_
        if ($entry.ActualOutcome -ne 3) { return $false }
        $beforeRoom = $entry.Before.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
        $afterRoom = $entry.Actual.Spawn.Train.Rooms | Where-Object RoomIndex -EQ $entry.Action.RoomIndex
        $entry.Actual.Spawn.Train.Context.AllScenarioBossesDead -eq $true -and @($beforeRoom.Units | Where-Object {
            $old = $_
            $next = $afterRoom.Units | Where-Object Id -EQ $old.Id
            $card = $entry.Actual.Spawn.Train.Context.CardRegistry | Where-Object InstanceId -EQ $old.SpawnerCardId
            $old.Team -eq 1 -and $null -ne $next -and $next.MaxHealth -eq $old.MaxHealth + 4 -and
                $next.Health -eq $next.MaxHealth -and
                @($card.Permanent.Upgrades | Where-Object AssetKey -EQ 'PojuPostKillPermanent').Count -gt 0
        }).Count -ge 2
    }).Count -gt 0
}
if ($HandUpgrades -or $TargetedHandUpgrades) {
    $modifierCoverage = $modifierCoverage -and @($modifierActions | Where-Object {
        @($_.Actual.Spawn.Train.Context.CardInstances.Permanent.Upgrades | Where-Object AssetKey -Like 'PojuHand*').Count -gt 0
    }).Count -gt 0
} elseif ($SacrificeUpgrades) {
    $modifierCoverage = $modifierCoverage -and @($modifierActions | Where-Object {
        $modifierAction = $_
        @($modifierAction.Actual.Spawn.Train.Rooms.Units | Where-Object Id -EQ $modifierAction.Action.TargetUnitId).Count -eq 0
    }).Count -gt 0
} elseif ($DynamicUpgrades) {
    $modifierCoverage = $modifierCoverage -and @($modifierActions | Where-Object {
        @($_.Actual.Spawn.Train.Rooms.Units.Modifiers.Upgrades | Where-Object AssetKey -Like 'PojuProbe*').Count -gt 0
    }).Count -gt 0
}
if ($PermanentConsumeHandUpgrades -or $PermanentConsumeOverTemporary) {
    $modifierCoverage = $modifierCoverage -and @($trace.Actions | Where-Object {
        $actionEntry = $_
        $cardId = $actionEntry.Action.CardInstanceId
        $card = $actionEntry.Actual.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $cardId
        $exhausted = $actionEntry.Actual.OtherPiles | Where-Object Name -EQ 'Exhausted' | ForEach-Object Cards |
            Where-Object InstanceId -EQ $cardId
        $null -ne $card -and
            (($PermanentConsumeOverTemporary -and $card.ExhaustState.BaseTraits.Count -eq 0 -and
                $null -ne $card.ExhaustState.UpgradeTrait -and $card.ExhaustState.UpgradeTrait.IsExhausted -and
                @($card.Temporary.Upgrades | Where-Object AssetKey -EQ 'PojuHandTemporaryConsume').Count -gt 0) -or
             (-not $PermanentConsumeOverTemporary -and $card.ExhaustState.BaseTraits.Count -gt 0)) -and
            @($card.Permanent.Upgrades | Where-Object AssetKey -EQ 'PojuHandPermanentConsume').Count -gt 0 -and
            @($exhausted).Count -gt 0
    }).Count -gt 0
}
$numericRangeCoverage = -not ($NumericRanges -or $NumericRangesLethal) -or (@($trace.NumericRanges | Where-Object Phase -EQ 'Cast').Count -gt 0 -and
    @($trace.NumericRanges | Where-Object Phase -EQ 'Test').Count -gt 0 -and @($trace.NumericRanges | Where-Object Phase -EQ 'Apply').Count -gt 0)
$targetFilterCoverage = -not $TargetFilters -or (@($trace.FilteredTargets | Where-Object Mode -EQ 'DropTargetCharacter').Count -gt 0 -and @($trace.FilteredTargets | Where-Object Mode -EQ 'Tower').Count -gt 0)
$drawCoverage = -not $Drawing -or (@($trace.CardCycles | Where-Object Kind -EQ 'SpellDraw').Count -gt 0 -and
    @($trace.NumericRanges | Where-Object Phase -EQ 'Cast').Count -gt 0 -and @($trace.NumericRanges | Where-Object Phase -EQ 'Test').Count -gt 0 -and
    @($trace.NumericRanges | Where-Object Phase -EQ 'Apply').Count -gt 0)
$handRemovalCoverage = -not ($HandRemoval -or $HandRemovalLethal) -or (@($trace.HandRemovals | Where-Object Mode -EQ 0).Count -gt 0 -and
    @($trace.HandRemovals | Where-Object Mode -EQ 1).Count -gt 0 -and @($trace.HandRemovals | Where-Object Difference -NE $null).Count -eq 0)
$randomDiscardCoverage = -not $RandomDiscard -or (@($trace.RandomDiscards).Count -gt 0 -and
    @($trace.RandomDiscards | Where-Object { $_.Difference -ne $null -or $null -eq $_.Actual -or $_.Predicted.RemovedCards.Count -eq 0 }).Count -eq 0)
$generationCoverage = -not ($Generation -or $GenerationLethal) -or (@($trace.CardGenerations | ForEach-Object { $_.Rule.Destination } | Sort-Object -Unique).Count -eq 5 -and
    @($trace.CardGenerations | Where-Object { $_.Predicted.AddedCards.Count -gt 0 }).Count -gt 0 -and
    @($trace.CardGenerations | Where-Object Difference -NE $null).Count -eq 0)
if ($Generation -and -not $GenerationLethal) {
    $generationCoverage = $generationCoverage -and @($trace.CardGenerations | Where-Object Origin -EQ 'Unit').Count -gt 0
}
$permanentConsumeGenerationCoverage = -not $GenerationPermanentConsume
if ($GenerationPermanentConsume) {
    $permanentConsumeGenerationCoverage = @($trace.CardGenerations | Where-Object {
        $entry = $_
        if (-not $entry.Rule.CopyModifiers) { return $false }
        $source = $entry.Before.CardInstances | Where-Object InstanceId -EQ $entry.SourceCardId
        if (@($source.Permanent.Upgrades | Where-Object AssetKey -EQ 'PojuGenerationPermanentConsume').Count -eq 0) { return $false }
        foreach ($token in $entry.Predicted.AddedCards) {
            $copy = $entry.Actual.CardInstances | Where-Object InstanceId -EQ $token.InstanceId
            if ($null -ne $copy -and @($copy.Permanent.Upgrades | Where-Object AssetKey -EQ 'PojuGenerationPermanentConsume').Count -gt 0 -and
                @($copy.ExhaustState.BaseTraits | Where-Object { -not $_.IsExhausted -and $null -eq $_.ExhaustedCardId }).Count -gt 0) { return $true }
        }
        return $false
    }).Count -gt 0
}
$scalingCoverage = -not ($DamageScaling -or $DynamicStatistics)
if ($DamageScaling -or $DynamicStatistics) {
    $samples = @($trace.DamageScaling)
    $scalingCoverage = $samples.Count -gt 0 -and @($samples | Where-Object DamageSourceCardId -GT 0).Count -gt 0 -and
        @($samples | Where-Object DamageSourceCardId -EQ 0).Count -gt 0 -and
        @($samples | Where-Object { $_.CaptureError -or $_.Difference -or $null -eq $_.After }).Count -eq 0
}
if ($DynamicStatistics) {
    $queryTypes = @($samples | ForEach-Object { $_.Trait.Query.Type } | Sort-Object -Unique)
    foreach ($queryType in @('Gold', 'TurnCount', 'MoonPhase', 'ForgePoints', 'DragonsHoardAmount', 'EnergyRemainingEndOfTurn', 'PyreHeartResurrection')) {
        $scalingCoverage = $scalingCoverage -and $queryTypes.Contains($queryType)
    }
    $scalingCoverage = $scalingCoverage -and
        @($samples | Where-Object { $_.Before.Statistics.EnergyRemainingEndOfTurn -gt 0 }).Count -gt 0 -and
        @($samples | Where-Object { $_.Before.Gold -ne $_.Before.Statistics.GoldStartOfThisTurn }).Count -gt 0 -and
        @($samples | ForEach-Object { $_.Before.QueryFrame.MoonPhase } | Sort-Object -Unique).Count -eq 2
}
$statusScalingCoverage = -not $StatusScaling
if ($StatusScaling) {
    $statusSamples = @($trace.StatusScaling)
    $applications = @($trace.StatusApplications)
    $statusScalingCoverage = $statusSamples.Count -ge 60 -and $applications.Count -gt 0 -and
        @($statusSamples | ForEach-Object { $_.Trait.Filter } | Sort-Object -Unique).Count -eq 3 -and
        @($statusSamples | Where-Object ActualBonus -LT 0).Count -gt 0 -and
        @($statusSamples | Where-Object ActualBonus -GT 0).Count -gt 0 -and
        @($statusSamples | Where-Object { $_.Trait.Filter -eq 1 -and $_.ActualBonus -gt 0 }).Count -gt 0 -and
        @($statusSamples | Where-Object { $_.Trait.OnlyWhenSourceZero -and $_.SourceStacks -eq 0 -and $_.ActualBonus -gt 0 }).Count -gt 0 -and
        @($statusSamples | Where-Object { $_.Trait.OnlyWhenSourceZero -and $_.SourceStacks -ne 0 -and $_.ActualBonus -eq 0 }).Count -gt 0 -and
        @($statusSamples | ForEach-Object { $_.Before.QueryFrame.MoonPhase } | Sort-Object -Unique).Count -eq 2 -and
        @($statusSamples | Where-Object { $_.CaptureError -or $_.Difference -or $null -eq $_.After }).Count -eq 0 -and
        @($applications | Where-Object { $_.CaptureError -or $_.Difference -or $null -eq $_.After }).Count -eq 0 -and
        @($applications | Where-Object { @($_.After.Units.Statuses | Where-Object Stacks -EQ 9999).Count -gt 0 }).Count -gt 0
}
$unitUpgradeScalingCoverage = -not $UnitUpgradeScaling
if ($UnitUpgradeScaling) {
    $upgradeSamples = @($trace.UnitUpgradeScaling)
    $unitUpgradeScalingCoverage = $trace.UnitUpgradeScalingCalibrationContextUnchanged -and
        @($upgradeSamples | Where-Object Origin -EQ 'Calibration').Count -eq $(if ($RemovedStatusScaling) { 42 } else { 30 }) -and
        @($upgradeSamples | Where-Object Origin -EQ 'Live').Count -ge 35 -and
        @($upgradeSamples | ForEach-Object { $_.Trait.Stat } | Sort-Object -Unique).Count -eq 2 -and
        @($upgradeSamples | Where-Object TriggerKind -EQ 'OnSpawn').Count -gt 0 -and
        @($upgradeSamples | Where-Object TriggerKind -EQ 'OnHeal').Count -gt 0 -and
        @($upgradeSamples | Where-Object { $_.BeforeUpgrade.MagicPowerTraitScalingOnly }).Count -gt 0 -and
        @($upgradeSamples | Where-Object { $_.AfterUpgrade.Stats.Damage -lt $_.BeforeUpgrade.Stats.Damage }).Count -gt 0 -and
        @($upgradeSamples | Where-Object { $_.AfterUpgrade.Stats.Health -gt $_.BeforeUpgrade.Stats.Health }).Count -gt 0 -and
        @($upgradeSamples | Where-Object { $_.CaptureError -or $_.Difference -or $null -eq $_.After }).Count -eq 0
}
$unitTriggerUpgradeCoverage = -not $UnitTriggerUpgrades
if ($UnitTriggerUpgrades) {
    $triggerSamples = @($trace.UnitUpgradeScaling)
    $unitTriggerUpgradeCoverage = $triggerSamples.Count -ge 30 -and
        @($triggerSamples | Where-Object TriggerKind -EQ 'OnHeal').Count -gt 0 -and
        @($triggerSamples | Where-Object TriggerKind -EQ 'PostCombat').Count -gt 0 -and
        @($triggerSamples | Where-Object { $_.Trait.Restriction -eq 1 }).Count -gt 0 -and
        @($triggerSamples | Where-Object { $_.BeforeUpgrade.MagicPowerTraitScalingOnly }).Count -gt 0 -and
        @($triggerSamples | Where-Object { $_.Difference -or $_.CaptureError -or $null -eq $_.After }).Count -eq 0
}
$preHandDiscardCoverage = -not ($PreHandDiscard -or $PreHandDiscardLethal -or $CloneUpgradeRefresh)
if ($PreHandDiscard -or $PreHandDiscardLethal -or $CloneUpgradeRefresh) {
    $prePhases = @($trace.PreHandDiscards)
    $preHandDiscardCoverage = $prePhases.Count -gt 0 -and
        @($prePhases | Where-Object Team -EQ 1).Count -gt 0 -and @($prePhases | Where-Object Team -EQ 0).Count -gt 0 -and
        @($prePhases | Where-Object { $_.Difference -or $null -eq $_.Actual }).Count -eq 0 -and
        @($trace.UnitUpgradeScaling | Where-Object TriggerKind -EQ 'EndTurnPreHandDiscard').Count -ge 4 -and
        @($trace.UnitUpgradeScaling | Where-Object { $_.Difference -or $_.CaptureError -or $null -eq $_.After }).Count -eq 0 -and
        @($trace.CardGenerations | Where-Object { $_.Origin -eq 'Unit' -and $_.Rule.Destination -eq 'HandPile' }).Count -gt 0
}
$preCombatCoverage = -not ($PreCombat -or $PreCombatLethal -or $TriggeredHealing -or $TriggeredDamage -or $DamageDeathQueue -or $TerminalDeathDamage)
if ($PreCombat -or $PreCombatLethal -or $TriggeredHealing -or $TriggeredDamage -or $DamageDeathQueue -or $TerminalDeathDamage) {
    $prePhases = @($trace.PreCombats)
    $preCombatCoverage = $prePhases.Count -gt 0 -and
        @($prePhases | Where-Object Team -EQ 1).Count -gt 0 -and @($prePhases | Where-Object Team -EQ 0).Count -gt 0 -and
        @($prePhases | Where-Object { $_.Difference -or $null -eq $_.Actual }).Count -eq 0 -and
        @($trace.UnitUpgradeScaling | Where-Object TriggerKind -EQ 'PreCombat').Count -ge 4 -and
        @($trace.UnitUpgradeScaling | Where-Object { $_.Difference -or $_.CaptureError -or $null -eq $_.After }).Count -eq 0 -and
        @($trace.CardGenerations | Where-Object { $_.Origin -eq 'Unit' -and $_.Rule.Destination -eq 'HandPile' }).Count -gt 0
}
$triggeredHealingCoverage = -not $TriggeredHealing
if ($TriggeredHealing) {
    $heals = @($trace.TriggeredHeals)
    $triggeredHealingCoverage = $heals.Count -gt 0 -and
        @($heals | Where-Object { $_.Difference -or -not $_.Completed -or -not $_.Sampled }).Count -eq 0 -and
        @($heals | Where-Object { $_.Effect.Target -eq 'RandomInRoom' -and $null -ne $_.Effect.Range }).Count -gt 0 -and
        @($heals | Where-Object { $_.Effect.Target -eq 'Room' -and $_.Targets.Count -eq 0 -and $null -ne $_.Effect.Range }).Count -gt 0 -and
        @($heals | Where-Object { $_.Targets.Count -ge 2 }).Count -gt 0 -and
        @($heals.Requests | Where-Object { $_.AfterHealth -gt $_.Health }).Count -gt 0 -and
        @($heals.Requests | Where-Object Amount -LT 0).Count -gt 0 -and
        @($heals.Requests | Where-Object Amount -EQ 0).Count -gt 0 -and
        @($trace.UnitUpgradeScaling | Where-Object { $_.TriggerKind -eq 'OnHeal' -and $_.BeforeUpgrade.AssetKey -eq 'PojuOnHealDeferredMaxHealth' }).Count -gt 0
}
$postCombatHealingCoverage = -not $PostCombatHealing
if ($PostCombatHealing) {
    $postPhases = @($trace.UnitPostCombats)
    $postCombatHealingCoverage = $postPhases.Count -gt 0 -and
        @($postPhases | Where-Object { $_.Difference -or $null -eq $_.Actual }).Count -eq 0 -and
        @($trace.TriggeredHeals | Where-Object TriggerKind -EQ 'PostCombatHealing').Count -gt 0 -and
        @($postPhases | Where-Object { $_.CannotAttackOrHeal.Count -gt 0 }).Count -gt 0 -and
        @($trace.UnitUpgradeScaling | Where-Object TriggerKind -EQ 'PostCombat').Count -gt 0
}
$triggeredDamageCoverage = -not $TriggeredDamage
if ($TriggeredDamage) {
    $damageRecords = @($trace.TriggeredDamage)
    $applications = @($damageRecords | Where-Object Stage -EQ 'Application')
    $triggeredDamageCoverage = $applications.Count -gt 0 -and
        @($damageRecords | Where-Object { $_.Difference -or -not $_.Completed -or -not $_.Sampled }).Count -eq 0 -and
        @($applications | Where-Object { $_.Effect.Target -eq 'RandomInRoom' -and $null -ne $_.Effect.Range }).Count -gt 0 -and
        @($applications | Where-Object { $_.Targets.Count -eq 0 -and $null -ne $_.Effect.Range }).Count -gt 0 -and
        @($applications | Where-Object { $_.Targets.Count -ge 2 }).Count -gt 0 -and
        @($applications | Where-Object { $null -ne $_.StatusMultiplier -and $_.MultiplierStacks -gt 0 }).Count -gt 0 -and
        @($applications | Where-Object TriggerKind -EQ 'OnDeath').Count -gt 0 -and
        @($damageRecords | Where-Object { $_.Stage -eq 'Test' -and $_.Amount -lt 0 -and -not $_.TestPassed }).Count -gt 0 -and
        @($applications.Requests | Where-Object { -not $_.AttackerPreserved -or -not $_.DefaultDamage }).Count -eq 0
}
$damageDeathQueueCoverage = -not ($DamageDeathQueue -or $TerminalDeathDamage)
if ($DamageDeathQueue -or $TerminalDeathDamage) {
    $deathDamage = @($trace.TriggeredDamage | Where-Object { $_.Stage -eq 'Application' -and $_.TriggerKind -eq 'OnDeath' })
    $damageDeathQueueCoverage = $deathDamage.Count -gt 0 -and @($trace.PreCombats).Count -ge 2 -and
        @($deathDamage.Requests | Where-Object { @($_.Before.Modifiers.Upgrades | Where-Object AssetKey -EQ 'PojuOnHealBeforeDeathArmor').Count -gt 0 }).Count -gt 0 -and
        @($trace.UnitUpgradeScaling | Where-Object { $_.TriggerKind -eq 'OnHeal' -and $_.BeforeUpgrade.AssetKey -eq 'PojuOnHealBeforeDeathArmor' }).Count -gt 0
}
$cloneUpgradeRefreshCoverage = -not $CloneUpgradeRefresh
$triggeredStatusCoverage = -not $TriggeredStatus
if ($TriggeredStatus) {
    $status = @($trace.TriggeredStatuses)
    $previewRng = @($trace.PreviewRngIsolation)
    $triggeredStatusCoverage = $previewRng.Count -gt 0 -and
        @($previewRng | Where-Object { -not $_.Completed -or ($_.BattleBefore | ConvertTo-Json -Compress) -ne ($_.BattleAfter | ConvertTo-Json -Compress) -or ($_.TestBefore | ConvertTo-Json -Compress) -ne ($_.TestAfter | ConvertTo-Json -Compress) }).Count -eq 0 -and
        $status.Count -gt 10 -and
        @($status | Where-Object { -not $_.Completed -or $null -eq $_.Actual -or $null -eq $_.ActualUnits -or $_.Interactions.Count -gt 0 }).Count -eq 0 -and
        @($status | Where-Object { $_.Targets.Count -eq 0 }).Count -gt 0 -and
        @($status | Where-Object { $_.Targets.Count -gt 1 }).Count -gt 0 -and
        @($status | Where-Object { $_.Effect.Action.Statuses.Count -gt 1 }).Count -gt 0 -and
        @($status | Where-Object { $_.Effect.StatusScaling.MissingHealth -and $_.Effect.StatusScaling.MagicPower }).Count -gt 0 -and
        @($status | Where-Object { @($_.BeforeUnits | Where-Object Health -EQ 0).Count -gt 0 }).Count -gt 0 -and
        @($trace.UnitTurns | Where-Object { $null -eq $_.Actual -or $null -ne $_.Difference -or -not $_.Predicted.Supported }).Count -eq 0
}
$statusCallbackCoverage = -not $StatusCallbacks
if ($StatusCallbacks) {
    $callbackFires = @($trace.StatusCallbackFires)
    $statusCallbackCoverage = $callbackFires.Count -gt 20 -and $callbackFires.Count -eq @($trace.StatusCallbacks).Count -and
        @($callbackFires | Where-Object { -not $_.Completed -or $null -eq $_.Actual -or $null -eq $_.ActualUnit -or $_.Interactions.Count -gt 0 }).Count -eq 0 -and
        @($callbackFires | Where-Object { $_.Kind -eq 'OnSilenceLost' -and $_.GoldAfter -gt $_.GoldBefore }).Count -gt 0 -and
        @($callbackFires | Where-Object { $_.Kind -eq 'OnStatusEffectChanged' -and $_.ParamString -eq 'armor' -and $_.ParamInt2 -eq 0 -and $_.GoldAfter -gt $_.GoldBefore }).Count -gt 0 -and
        @($callbackFires | Where-Object { $_.BeforeUnit.Health -eq 0 }).Count -gt 0 -and
        @($callbackFires | Where-Object { $_.BeforeUnit.Team -eq 0 -or $_.BeforeUnit.Team -eq 'Enemy' }).Count -gt 0
    foreach ($callbackKind in 'OnStatusEffectChanged','OnArmorAdded','OnPyregelAdded','OnValiant','OnSilence','OnSilenceLost','OnNewStatusEffectAdded') {
        $statusCallbackCoverage = $statusCallbackCoverage -and @($callbackFires | Where-Object { $_.Kind -eq $callbackKind }).Count -gt 0
    }
}
$attackTriggerCoverage = -not $AttackTriggers
if ($AttackTriggers) {
    $attackFires = @($trace.AttackTriggers | Where-Object Stage -EQ 'Fire')
    $attackTriggerCoverage = $attackFires.Count -gt 10 -and
        @($attackFires | Where-Object Kind -EQ 'OnAttackingBeforeDamage').Count -gt 0 -and
        @($attackFires | Where-Object Kind -EQ 'OnAttacking').Count -gt 0 -and
        @($attackFires | Where-Object { $_.Health -eq 0 -and -not $_.DeadBoss }).Count -gt 0 -and
        @($trace.AttackTriggers | Where-Object { $_.Stage -eq 'Queue' -and $_.QueueRunning }).Count -gt 0 -and
        @($trace.AttackTriggers | Where-Object { -not $_.Completed -or $null -eq $_.GoldAfter -or $null -eq $_.AfterTriggered -or $_.OverrideTargetId -le 0 -or $_.ParamInt -ne 0 }).Count -eq 0 -and
        @($trace.UnitTurns | Where-Object { $null -eq $_.Actual -or $null -ne $_.Difference -or -not $_.Predicted.Supported }).Count -eq 0 -and
        @($trace.UnitTurns | Where-Object { $_.AttackedTargetIds.Count -gt 1 }).Count -gt 0
}
$dyingUpgradeCoverage = -not $DyingUpgrades
if ($DyingUpgrades) {
    $dying = @($trace.DyingUpgrades | Where-Object { @($_.BeforeUnits | Where-Object Health -EQ 0).Count -gt 0 })
    $dyingUpgradeCoverage = $dying.Count -ge 6 -and
        @($dying | Where-Object Kind -EQ 'OnKill').Count -gt 0 -and
        @($dying | Where-Object Kind -EQ 'OnHit').Count -gt 0 -and
        @($dying | Where-Object Kind -EQ 'OnDeath').Count -gt 0 -and
        @($dying | Where-Object { $_.Effect.Type -eq 'RemoveUnitUpgrade' }).Count -gt 0 -and
        @($dying | Where-Object { $_.Effect.Type -ne 'RemoveUnitUpgrade' -and $_.Effect.Upgrade.Stats.Health -lt 0 -and
            $_.ActualUnits[0].MaxHealth -lt $_.BeforeUnits[0].MaxHealth }).Count -gt 0 -and
        @($dying | Where-Object { $_.Effect.Upgrade.UnhealedHealth -lt 0 }).Count -gt 0 -and
        @($trace.DyingUpgrades | Where-Object { -not $_.Completed -or $null -eq $_.Actual -or $null -eq $_.ActualUnits -or $_.Interactions.Count -gt 0 }).Count -eq 0 -and
        @($trace.UnitTurns | Where-Object { $null -eq $_.Actual -or $null -ne $_.Difference -or -not $_.Predicted.Supported }).Count -eq 0
}
$hitKillCoverage = -not $HitKill
if ($HitKill) {
    $fires = @($trace.HitKills | Where-Object Stage -EQ 'Fire')
    $hitKillCoverage = $fires.Count -ge 10 -and
        @($fires | Where-Object { $_.Kind -eq 'OnHit' -and $_.Health -gt 0 -and $_.ParamInt -eq 0 -and $_.GoldAfter -gt $_.GoldBefore }).Count -gt 0 -and
        @($fires | Where-Object { $_.Kind -eq 'OnHit' -and $_.Health -eq 0 -and -not $_.DeadBoss -and $_.GoldAfter -gt $_.GoldBefore }).Count -gt 0 -and
        @($fires | Where-Object { $_.Kind -eq 'OnHit' -and $_.ParamInt -ge 2 }).Count -gt 0 -and
        @($fires | Where-Object { $_.Kind -eq 'OnKill' -and $_.DyingId -gt 0 -and $_.GoldAfter -gt $_.GoldBefore }).Count -gt 0 -and
        @($trace.HitKills | Where-Object { $_.Stage -eq 'Queue' -and $_.QueueRunning }).Count -gt 0 -and
        @($trace.UnitTurns | Where-Object { $_.AttackedTargetIds.Count -gt 1 }).Count -gt 0 -and
        @($trace.HitKills | Where-Object { -not $_.Completed -or $null -eq $_.GoldAfter -or $null -eq $_.AfterTriggered }).Count -eq 0 -and
        @($trace.UnitTurns | Where-Object { $null -eq $_.Actual -or $null -ne $_.Difference -or -not $_.Predicted.Supported }).Count -eq 0
}
$terminalDeathDamageCoverage = -not $TerminalDeathDamage
if ($TerminalDeathDamage) {
    $terminalRecords = @($trace.TerminalDeaths | Where-Object Terminal)
    $postClearDeaths = @($trace.TerminalDeaths | Where-Object { $_.Before.KillCamActivated -and $_.Team -eq 1 })
    $terminalDeathDamageCoverage = $terminalRecords.Count -gt 0 -and $postClearDeaths.Count -gt 0 -and @($trace.KillCams).Count -gt 0 -and
        @($trace.KillCams | Where-Object { -not $_.Completed -or $null -eq $_.Actual }).Count -eq 0 -and
        @($trace.TerminalDeaths | Where-Object { -not $_.Completed -or -not $_.FinishedDying -or $null -eq $_.Actual -or $_.Sacrifice }).Count -eq 0 -and
        @($terminalRecords | Where-Object { -not $_.Actual.KillCamActivated -or $_.Actual.CardInstances.Count -ne 0 }).Count -eq 0 -and
        @($trace.TriggeredDamage.Requests | Where-Object { $_.Context.KillCamActivated -and $_.Context.CardInstances.Count -eq 0 -and $_.AfterHealth -eq 0 }).Count -gt 0
}
if ($CloneUpgradeRefresh) {
    $cloneUpgradeRefreshCoverage = @($trace.CardGenerations | Where-Object { $_.Origin -eq 'Unit' -and $_.Rule.CopyModifiers }).Count -ge 2 -and
        @($trace.CardGenerations | Where-Object { $_.Difference -or $null -eq $_.Actual }).Count -eq 0
}
$teamTurnBeginCoverage = -not $TeamTurnBegin
if ($TeamTurnBegin) {
    $teamSamples = @($trace.UnitUpgradeScaling | Where-Object TriggerKind -EQ 'OnTeamTurnBegin')
    $teamPhases = @($trace.TeamTurnBegins)
    $teamTurnBeginCoverage = $teamSamples.Count -ge 6 -and $teamPhases.Count -gt 0 -and
        @($teamPhases | Where-Object Team -EQ 0).Count -gt 0 -and @($teamPhases | Where-Object Team -EQ 1).Count -gt 0 -and
        @($teamPhases | Where-Object { $_.Difference -or $null -eq $_.Actual }).Count -eq 0 -and
        @($trace.UnitTurns).Count -gt 0 -and @($trace.UnitTurns | Where-Object { $_.Difference -or $null -eq $_.Actual }).Count -eq 0 -and
        @($trace.UnitUpgradeScaling | Where-Object { $_.Difference -or $_.CaptureError -or $null -eq $_.After }).Count -eq 0
}
$unitTurnBeginCoverage = -not $UnitTurnBegin
if ($UnitTurnBegin) {
    $turnSamples = @($trace.UnitUpgradeScaling)
    $unitTurnBeginCoverage = $turnSamples.Count -ge 12 -and
        @($turnSamples | Where-Object TriggerKind -NE 'OnTurnBegin').Count -eq 0 -and
        @($turnSamples | Where-Object { $_.Trait.Restriction -eq 1 }).Count -gt 0 -and
        @($turnSamples | Where-Object { $_.Trait.Query.Type -eq 'TurnCount' -and $_.AfterUpgrade.Stats.Damage -gt $_.BeforeUpgrade.Stats.Damage }).Count -gt 0 -and
        @($turnSamples | Where-Object { $_.Difference -or $_.CaptureError -or $null -eq $_.After }).Count -eq 0 -and
        @($trace.UnitTurns).Count -gt 0 -and @($trace.UnitTurns | Where-Object { $_.Difference -or $null -eq $_.Actual }).Count -eq 0
}
$spawnTriggerCoverage = -not ($SpawnTriggers -or $SpawnTriggersLethal)
if ($SpawnTriggers -or $SpawnTriggersLethal) {
    $spawnSamples = @($trace.UnitUpgradeScaling)
    $spawnTriggerCoverage = @($spawnSamples | Where-Object TriggerKind -EQ 'OnSpawn').Count -ge 8 -and
        @($spawnSamples | Where-Object { $_.TriggerKind -eq 'OnSpawn' -and $_.Trait.Query.Type -eq 'AnyMonsterSpawned' -and $_.AfterUpgrade.Stats.Health -gt $_.BeforeUpgrade.Stats.Health }).Count -gt 0 -and
        @($spawnSamples | Where-Object { $_.Difference -or $_.CaptureError -or $null -eq $_.After }).Count -eq 0 -and
        @($trace.CardGenerations | Where-Object { $_.Origin -eq 'Unit' -and $_.SourceCardId -gt 0 -and $_.Rule.Count -gt 0 }).Count -gt 0
    if (-not $SpawnTriggersLethal) {
        $spawnTriggerCoverage = $spawnTriggerCoverage -and @($spawnSamples | Where-Object TriggerKind -EQ 'OnUnscaledSpawn').Count -gt 0
    }
}
$energyCoverage = $true
if ($EnergyEffects -or $EnergyEffectsLethal) {
    $energySamples = @($trace.EnergyEffects)
    $energyCoverage = $energySamples.Count -gt 0 -and @($energySamples.Effect.Type | Sort-Object -Unique).Count -eq 5 -and
        @($energySamples | Where-Object { -not $_.Completed -or -not $_.Sampled }).Count -eq 0 -and
        @($energySamples | Where-Object Amount -EQ 0).Count -gt 0 -and @($energySamples | Where-Object Amount -LT 0).Count -gt 0
    if ($EnergyEffectsLethal) {
        $energyCoverage = $energyCoverage -and @($trace.Actions | Where-Object { $_.Actual.Spawn.Train.Context.AllScenarioBossesDead -eq $true }).Count -eq 1
    }
}
$forgePointsCoverage = -not $ForgePointsEffects
if ($ForgePointsEffects) {
    $forgePointActions = @($trace.Actions | Where-Object {
        $instance = @($_.Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $_.Action.CardInstanceId)[0]
        $instance.DataId -eq 'd14a50f3-728d-43e1-87f0-ef1b013f6678' -and $_.Predicted.Supported
    })
    $forgePointsCoverage = $forgePointActions.Count -gt 0 -and
        @($forgePointActions | Where-Object { $_.Before.ForgePoints -ne $_.Actual.ForgePoints }).Count -gt 0
    if (-not $forgePointsCoverage) { throw 'Forge Points effect did not change the native battle state through a card action.' }
}
$xCostCoverage = $true
if ($XCost -or $XCostLethal) {
    $xCasts = @($trace.Actions | Where-Object {
        $cardId = $_.Action.CardInstanceId
        $instance = $_.Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $cardId
        $definition = $_.Before.PlayRules.Cards | Where-Object DataId -EQ $instance.DataId
        $definition.CostType -eq 'ConsumeRemainingEnergy'
    })
    $xCostCoverage = $xCasts.Count -gt 0 -and @($xCasts | Where-Object { $_.Before.Energy -eq 0 }).Count -gt 0 -and
        @($xCasts | Where-Object { $_.Before.Energy -gt 0 }).Count -gt 0 -and
        @($trace.DamageScaling | Where-Object { $_.Difference -or $_.CaptureError -or $null -eq $_.After }).Count -eq 0 -and
        @($trace.DamageScaling.Trait.Query.Type | Sort-Object -Unique).Count -eq 2
    if ($XCostLethal) { $xCostCoverage = $xCostCoverage -and @($xCasts | Where-Object ActualOutcome -EQ 3).Count -eq 1 }
}
$bonusDrawCoverage = $true
if ($BonusDraw -or $BonusDrawLethal) {
    $bonusSamples = @($trace.BonusDrawEffects)
    $bonusDrawCoverage = $bonusSamples.Count -gt 0 -and @($bonusSamples | Where-Object { -not $_.Completed -or -not $_.Sampled -or $null -eq $_.After }).Count -eq 0 -and
        @($bonusSamples | Where-Object Amount -LT 0).Count -gt 0 -and @($bonusSamples | Where-Object Amount -EQ 0).Count -gt 0 -and
        @($bonusSamples | Where-Object { $_.Key -like 'unit:*' }).Count -gt 0 -and @($bonusSamples | Where-Object { $null -ne $_.Effect.Range }).Count -gt 0
    if ($BonusDrawLethal) { $bonusDrawCoverage = $bonusDrawCoverage -and @($trace.Actions | Where-Object ActualOutcome -EQ 3).Count -eq 1 }
}
$directUpgradeCoverage = -not $DirectUnitUpgrades -or (@($trace.DirectUnitUpgrades).Count -ge 21 -and @($trace.DirectUnitUpgrades | Where-Object { $null -eq $_.After -or $_.Difference -or $_.UnsupportedReason }).Count -eq 0)
$equipmentCoverage = -not $Equipment -or (@($trace.EquipmentOperations).Count -gt 3 -and
    @($trace.EquipmentOperations | Where-Object { -not $_.Completed -or $null -eq $_.After -or $_.Difference -or $_.UnsupportedReason }).Count -eq 0 -and
    @($trace.EquipmentOperations | Where-Object { $_.Remove -and $_.CardId -eq 0 }).Count -gt 0)
$capacityCoverage = $true
if ($RoomCapacity -or $RoomCapacityLethal) {
    $capacitySamples = @($trace.CapacityEffects)
    $capacityCoverage = $capacitySamples.Count -gt 0 -and @($capacitySamples | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -eq 0 -and
        @($capacitySamples | Where-Object { $_.Effect.Value -lt 0 }).Count -gt 0 -and @($capacitySamples | Where-Object { $_.Effect.Value -eq 0 }).Count -gt 0 -and
        @($capacitySamples | Where-Object SourceCardId -EQ 0).Count -gt 0 -and @($capacitySamples | Where-Object { $null -ne $_.Effect.Range }).Count -gt 0 -and
        @($trace.CapacityTests | Where-Object { -not $_.Actual }).Count -gt 0
    if ($RoomCapacityLethal) { $capacityCoverage = $capacityCoverage -and @($trace.Actions | Where-Object ActualOutcome -EQ 3).Count -eq 1 }
}
$roomCapacityAttachmentCoverage = -not $RoomCapacityAttachment
if ($RoomCapacityAttachment) {
    $attachment = $trace.RoomCapacityAttachmentCoverage
    $roomCapacityAttachmentCoverage = $trace.Schema -eq 139 -and $trace.ModifierScenario -eq 'room-capacity-attachment' -and
        $attachment.Prepared -and $attachment.Selected -and $attachment.Completed -and $null -eq $attachment.Error -and
        $attachment.AssetKey -eq 'IncreaseRoomCapacity' -and $attachment.AfterCapacity -eq ($attachment.BeforeCapacity + 4) -and
        $attachment.ActiveAttachmentCount -eq 1 -and $attachment.AttachedCardDataId -eq $attachment.CardDataId
    if (-not $roomCapacityAttachmentCoverage) { throw 'Native room-capacity attachment was not played and retained.' }
}
$companionCoverage = -not $CompanionBoss
if ($CompanionBoss) {
    $companionCoverage = @($trace.CompanionBossActions).Count -gt 0 -and @($trace.RelentlessTriggerRemovals).Count -eq 1 -and
        @($trace.RelentlessTriggerRemovals[0].Before.Triggers | Where-Object RemoveOnRelentlessChange -EQ $true).Count -eq 4 -and
        @($trace.RelentlessTriggerRemovals[0].Actual.Triggers | Where-Object RemoveOnRelentlessChange -EQ $true).Count -eq 0
    if (-not $companionCoverage) { throw 'The requested companion Boss transition/removal did not execute.' }
}
$sentryCoverage = -not ($Sentry -or $SentryLethal)
if ($Sentry -or $SentryLethal) {
    $sentryCoverage = @($trace.Sentries).Count -gt 0 -and @($trace.Sentries | Where-Object { $_.Target.IsBoss }).Count -gt 0
    if ($SentryLethal) {
        $sentryCoverage = $sentryCoverage -and @($trace.Sentries | Where-Object { $_.Target.Health -eq 0 -and $_.ActualTarget.Health -eq 0 }).Count -gt 0
    }
    if (-not $sentryCoverage) { throw 'The requested native Sentry callbacks and Boss target did not execute.' }
}
$abilityCoverage = -not $AbilityCooldown
if ($AbilityCooldown) {
    $abilitySamples = @($trace.AbilityCooldownEffects)
    $abilityCoverage = @($abilitySamples | Where-Object { $_.Effect.Type -eq 'ResetCooldown' }).Count -gt 0 -and
        @($abilitySamples | Where-Object { $_.Effect.Type -eq 'AdjustAbilityCooldown' }).Count -gt 0 -and
        @($abilitySamples | Where-Object { $_.Effect.Type -eq 'RemoveStatus' }).Count -gt 0 -and
        @($abilitySamples | Where-Object { @($_.Before.Units | Where-Object { $_.Ability.HasAbility }).Count -gt 0 }).Count -gt 0
    if (-not $abilityCoverage) { throw 'Requested native ability spawn/cooldown/availability effects did not execute.' }
}
$abilityCacheCoverage = -not $AbilityCache
if ($AbilityCache) {
    $cacheOps = @($trace.AbilityCardOperations)
    $cacheAccesses = @($trace.AbilityCardAccesses)
    $shared = @($cacheAccesses | Group-Object -Property { $_.DataId } | Where-Object {
        @($_.Group | ForEach-Object { $_.UnitId } | Sort-Object -Unique).Count -ge 2 -and
        @($_.Group | ForEach-Object { $_.CardId } | Sort-Object -Unique).Count -eq 1
    })
    $abilityCacheCoverage = @($cacheOps | Where-Object Created -EQ $true).Count -gt 0 -and
        @($cacheOps | Where-Object Created -EQ $false).Count -gt 0 -and $shared.Count -gt 0
    $abilityCacheCoverage = $abilityCacheCoverage -and
        @($cacheOps | Where-Object { $_.Created } | ForEach-Object { $_.Creation.DataId } | Sort-Object -Unique).Count -ge 2
    if (-not $abilityCacheCoverage) { throw 'Requested native cache creation, reuse and shared unit identity did not execute.' }
}
$lifecycleCoverage = -not $AbilityLifecycle
if ($AbilityLifecycle) {
    $lifecycle = @($trace.AbilityLifecycleOperations)
    $labels = @('remove-base', 'remove-missing-noop', 'null-definition-noop', 'ordinary-card-noop',
        'assign-base', 'reassign-base', 'zero-spawn', 'equipment-over-zero', 'equipment-replace-keeps-original',
        'restore-zero-with-activation-cooldown', 'equipment-again', 'direct-replace-clears-original',
        'equipment-before-permanent', 'permanent-equipment-restores-original', 'equipment-restricted-noop',
        'equipment-over-modified-duration', 'restore-raw-activation-cooldown', 'permanent-base',
        'permanent-missing-noop', 'explicit-assign-disabled', 'duplicate-permanent-base')
    $lifecycleCoverage = $lifecycle.Count -eq $labels.Count -and
        @($labels | Where-Object { $_ -notin $lifecycle.Label }).Count -eq 0 -and
        @($lifecycle | Where-Object { $null -eq $_.After -or $_.Difference -or $_.UnsupportedReason }).Count -eq 0
    $lastDisabled = @($lifecycle[-1].After.Context.PermanentlyDisabledAbilities)
    $lifecycleCoverage = $lifecycleCoverage -and $lastDisabled.Count -eq 3 -and $lastDisabled[1] -eq $lastDisabled[2]
    $laterSummons = @($trace.Actions | Where-Object { $_.Before.PlayRules.Cards.Effect -contains 'SpawnMonster' } |
        ForEach-Object { $r = $_; $r.Actual.Spawn.Train.Rooms.Units | Where-Object {
            $_.SpawnerCardId -eq $r.Action.CardInstanceId -and $_.AssetKey -like '*Steward*' -and $null -eq $_.Ability } })
    $lifecycleCoverage = $lifecycleCoverage -and $laterSummons.Count -gt 0
    if (-not $lifecycleCoverage) { throw 'Requested ability lifecycle operations, duplicate permanent disable list or naturally disabled summons did not execute.' }
}
$activationCoverage = -not ($AbilityActivation -or $AbilityActivationX -or $AbilityActivationLethal -or $DamagePerHpAbility)
if (-not $activationCoverage) {
    $activations = @($trace.Actions | Where-Object { $_.Action.ActivatorUnitId -gt 0 })
    $activationCoverage = $activations.Count -ge 2 -and
        @($activations | ForEach-Object { $_.Action.ActivatorUnitId } | Sort-Object -Unique).Count -ge 2 -and
        @($activations | ForEach-Object { $_.Action.CardInstanceId } | Sort-Object -Unique).Count -eq 1
    $selfHeals = @($activations | Where-Object {
        $actorId = $_.Action.ActivatorUnitId
        $priorActor = @($_.Before.Spawn.Train.Rooms.Units | Where-Object { $_.Id -eq $actorId })[0]
        $actualActor = @($_.Actual.Spawn.Train.Rooms.Units | Where-Object { $_.Id -eq $actorId })[0]
        $armor = @($priorActor.Statuses | Where-Object { $_.Id -eq 'armor' })[0]
        $damagedHealth = $priorActor.Health - [Math]::Max(0, 3 - [int]$armor.Stacks)
        $actualActor.Health -eq [Math]::Min($priorActor.MaxHealth, $damagedHealth + 1) -and $actualActor.Health -gt $damagedHealth -and
            @($actualActor.Triggers | Where-Object { $_.Kind -eq 'OnPreOwnAbilityActivated' -and $_.HasTriggered }).Count -gt 0 -and
            @($actualActor.Triggers | Where-Object { $_.Kind -eq 'OnOwnAbilityActivated' -and $_.HasTriggered }).Count -gt 0
    })
    $activationCoverage = $activationCoverage -and ($NullAbility -or $DamagePerHpAbility -or $selfHeals.Count -gt 0)
    if ($AbilityActivationX) {
        $activationCoverage = $activationCoverage -and
            @($activations | Where-Object { $_.Before.Energy -eq 0 }).Count -gt 0 -and
            @($activations | Where-Object { $_.Before.Energy -gt 0 -and $_.Actual.Energy -eq 0 }).Count -gt 0
    }
    if ($AbilityActivationLethal) {
        $activationCoverage = $activationCoverage -and @($activations | Where-Object { $_.ActualOutcome -eq 3 }).Count -eq 1 -and
            @($activations | Where-Object {
                @($_.Actual.Spawn.Train.Rooms.Units | Where-Object { $_.Team -eq 0 -and $_.Health -gt 0 }).Count -lt
                @($_.Before.Spawn.Train.Rooms.Units | Where-Object { $_.Team -eq 0 -and $_.Health -gt 0 }).Count
            }).Count -gt 0
    }
    if (-not $activationCoverage) { throw 'Requested native activation, shared card, own callbacks, self healing or payment/death coverage did not execute.' }
}
$teleportCoverage = -not $AbilityTeleport
$sameRoomTeleportMoves = 0
$crossRoomTeleportMoves = 0
if ($AbilityTeleport) {
    $teleportActivations = @($trace.Actions | Where-Object { $_.Action.ActivatorUnitId -gt 0 })
    foreach ($activation in $teleportActivations) {
        if ($activation.Action.TargetSpawnPointIndex -lt 0) { continue }
        $unitId = $activation.Action.ActivatorUnitId
        $actorRoom = @($activation.Before.Spawn.Train.Rooms | Where-Object { @($_.Units | Where-Object Id -EQ $unitId).Count -gt 0 })[0]
        $beforePoint = @($activation.Before.Spawn.Train.Context.SpawnPoints.Units | Where-Object UnitId -EQ $unitId)[0].Current
        $afterPoint = @($activation.Actual.Spawn.Train.Context.SpawnPoints.Units | Where-Object UnitId -EQ $unitId)[0].Current
        if ($null -eq $actorRoom -or $null -eq $beforePoint -or $null -eq $afterPoint) { continue }
        if ($actorRoom.RoomIndex -eq $activation.Action.RoomIndex) {
            if ($afterPoint.RoomIndex -eq $actorRoom.RoomIndex -and $afterPoint.Index -ne $beforePoint.Index) { $sameRoomTeleportMoves++ }
        } elseif ($afterPoint.RoomIndex -eq $activation.Action.RoomIndex -and $afterPoint.Index -eq $activation.Action.TargetSpawnPointIndex) {
            $crossRoomTeleportMoves++
        }
    }
    $teleportCoverage = $sameRoomTeleportMoves -gt 0 -and $crossRoomTeleportMoves -gt 0
    if (-not $teleportCoverage) { throw "Requested native unit teleport did not move a unit within and between rooms: same=$sameRoomTeleportMoves cross=$crossRoomTeleportMoves activations=$($teleportActivations.Count)." }
}
$abilityEffectsCoverage = -not $AbilityEffects
if ($AbilityEffects) {
    $effects = @($trace.AbilityEffectOperations)
    $abilityEffectsCoverage = $effects.Count -gt 0 -and @($effects | Where-Object { -not $_.Completed }).Count -eq 0 -and
        @($effects | Where-Object { $_.Effect.Type -eq 'SetUnitAbility' -and @($_.Targets).Count -ge 2 }).Count -gt 0 -and
        @($effects | Where-Object { $_.Effect.Type -eq 'SetUnitAbility' -and $_.RunningTriggerQueue }).Count -gt 0 -and
        @($effects | Where-Object { $_.Effect.Type -eq 'RemoveAbility' -and $_.HasRelicGate }).Count -gt 0
    $activations = @($trace.Actions | Where-Object { $_.Action.ActivatorUnitId -gt 0 })
    $replaced = @($activations | Where-Object {
        $actorId = $_.Action.ActivatorUnitId
        $prior = @($_.Before.Spawn.Train.Rooms.Units | Where-Object { $_.Id -eq $actorId })[0]
        $actual = @($_.Actual.Spawn.Train.Rooms.Units | Where-Object { $_.Id -eq $actorId })[0]
        $prior.Ability.DataId -eq 'c2f6ed7f-18ce-4070-b65f-7dd9f5160063' -and
            $actual.Ability.DataId -eq 'c2f6ed7f-18ce-4070-b65f-7dd9f5160071' -and $actual.Ability.Cooldown -eq 1
    })
    $removed = @($activations | Where-Object {
        $actorId = $_.Action.ActivatorUnitId
        $prior = @($_.Before.Spawn.Train.Rooms.Units | Where-Object { $_.Id -eq $actorId })[0]
        $actual = @($_.Actual.Spawn.Train.Rooms.Units | Where-Object { $_.Id -eq $actorId })[0]
        $prior.Ability.DataId -eq 'c2f6ed7f-18ce-4070-b65f-7dd9f5160071' -and $null -eq $actual.Ability
    })
    $disabled = @($activations[-1].Actual.Spawn.Train.Context.PermanentlyDisabledAbilities)
    $abilityEffectsCoverage = $abilityEffectsCoverage -and $activations.Count -eq 4 -and $replaced.Count -eq 2 -and $removed.Count -eq 2 -and
        $disabled.Count -eq 2 -and $disabled[0] -eq 'c2f6ed7f-18ce-4070-b65f-7dd9f5160072' -and $disabled[1] -eq $disabled[0]
    if (-not $abilityEffectsCoverage) { throw 'Requested multi-target ability effects, queued replacement or cached self replacement/removal did not execute.' }
}
$equipmentAbilityCoverage = -not $EquipmentAbilities
if ($TriggerRepeats) {
    $repeatBatches = @($trace.TriggerRepeatBatches)
    $repeatLabels = @('batch-first', 'batch-once-spent', 'batch-silenced', 'batch-fire-blocked',
        'zero-first', 'zero-after', 'negative-first', 'negative-after')
    if ($repeatBatches.Count -ne 8 -or @($repeatLabels | Where-Object { $_ -notin $repeatBatches.Label }).Count -gt 0 -or
        @($repeatBatches | Where-Object { $null -eq $_.After }).Count -gt 0) {
        throw 'Requested native trigger repeat batches did not complete.'
    }
}
if ($PhysicalSpawnPoints) {
    $physical = $trace.Stages[0].Before.Context.SpawnPoints
    if ($null -eq $physical -or @($physical.Groups).Count -eq 0 -or @($trace.PhysicalCompactions).Count -eq 0 -or
        @($trace.PhysicalCompactions | Where-Object { $null -ne $_.Error -or $null -eq $_.After }).Count -gt 0) {
        throw 'Requested complete battle physical point state was not captured.'
    }
}
if ($SpawnPoints) {
    $operations = @($trace.SpawnPointOperations)
    if ($operations.Count -ne 21 -or @($operations | Where-Object {
        -not $_.Completed -or $null -eq $_.After -or $null -ne $_.Difference -or @($_.Queries).Count -ne 3
    }).Count -gt 0) {
        throw 'Requested native physical spawn point operations did not complete.'
    }
}
if ($MultiSummon -and -not $MultiSummonFresh -and -not $MultiSummonAdditional -and -not $MultiSummonPool) {
    $births = @($trace.UnitBirths)
    $clones = @($trace.DetachedCardClones)
    if ($births.Count -lt 7 -or $clones.Count -lt 5 -or
        @($births | Where-Object { -not $_.Completed -or $null -ne $_.Difference }).Count -gt 0 -or
        @($clones | Where-Object { -not $_.Completed -or $null -ne $_.Difference }).Count -gt 0 -or
        @($births | Where-Object { $_.IsCardless -and $_.SpawnerCardId -gt 0 }).Count -lt 5) {
        throw 'Requested native repeated births, copied source references and cardless Rally did not complete.'
    }
}
if ($MultiSummonAdditional) {
    $kinds = @($trace.UnitBirths | ForEach-Object { $_.Definition.SpawnUnit.AssetKey } | Sort-Object -Unique)
    if ($kinds.Count -lt 2 -or @($trace.SpawnUpgrades).Count -lt 7) {
        throw 'Additional character births and extra upgrades were not exercised.'
    }
}
if ($MultiSummonPool) {
    if (@($trace.PoolSummonSelections).Count -lt 7 -or @($trace.PoolSummonSelections | Where-Object {
        -not $_.Completed -or $null -ne $_.Difference
    }).Count -gt 0) { throw 'Pooled character sampling and complete RNG contexts were not verified.' }
}
if ($MultiSummonFresh) {
    if (-not $missingFresh -and @($trace.FreshSpawners).Count -lt 7 -or @($trace.SpawnUpgrades).Count -lt 7 -or @($trace.GlobalStandbyChecks).Count -eq 0) {
        throw 'Fresh fallback setup, extra upgrades and global standby checks were not exercised.'
    }
    if ($missingFresh -and @($trace.UnitBirths | Where-Object { $_.SpawnerCardId -eq 0 -and $_.IsCardless }).Count -eq 0) {
        throw 'Known missing fallback sources and cardless births were not exercised.'
    }
    if ($MultiSummonFreshDeaths -and @($trace.GlobalStandbyChecks | Where-Object {
        @($_.Before.OtherPiles | ForEach-Object { $_.UnitConditions | Where-Object { $_.Ready } }).Count -gt 0
    }).Count -eq 0) { throw 'Fresh-source bound-unit deaths were not exercised.' }
}
if ($MultiSummonUpgrade) {
    $extra = @($trace.SpawnUpgrades)
    if ($extra.Count -lt 4 -or @($extra | Where-Object { -not $_.Completed -or $null -ne $_.Difference }).Count -gt 0 -or
        @($extra | Where-Object { $_.SourceAdded }).Count -eq 0) {
        throw 'Requested native extra spawn upgrades and source writes did not complete.'
    }
    if ($MultiSummonUpgradeUnique -and @($extra | Where-Object { -not $_.SourceAdded }).Count -eq 0) {
        throw 'Unique extra spawn upgrade did not exercise a rejected duplicate source write.'
    }
    if ($MultiSummonUpgradeRestricted -and @($extra | Where-Object {
        $old = @($_.Before.Units | Where-Object Id -eq $_.UnitId)
        $new = @($_.AfterDirect.Units | Where-Object Id -eq $_.UnitId)
        $_.SourceAdded -and $old.Count -eq 1 -and $new.Count -eq 1 -and $old[0].Size -eq $new[0].Size
    }).Count -eq 0) {
        throw 'Restricted extra spawn upgrade did not exercise a rejected unit change followed by a source write.'
    }
}
if ($MultiSummonZero) {
    $zeroDispatches = @($trace.RallyTriggers | Where-Object { $_.Label -eq 'multi-summon-zero-dispatch' })
    if ($zeroDispatches.Count -ne 1 -or $zeroDispatches[0].TriggerCount -ne 0 -or -not $zeroDispatches[0].Completed) {
        throw 'Requested native zero-count Rally dispatch did not execute.'
    }
}

if ($LethalRally) {
    $lethalSummons = @($trace.Actions | Where-Object { $_.ActualOutcome -eq 3 -and $_.Action.PlayerPosition -ge 0 })
    if ($lethalSummons.Count -ne 1 -or @($trace.RallyPhases | Where-Object { $_.Before.Context.AllScenarioBossesDead -eq $false -and
        $_.After.Context.AllScenarioBossesDead -eq $true }).Count -ne 1 -or @($trace.RallyTriggers | Where-Object {
        $_.Actor.EndsBattleOnDeath -and $_.AfterActor.DeathState.HasFinishedDying -and -not $_.AfterActor.DeathState.IsBeingRemoved }).Count -ne 1 -or
        $lethalSummons[0].Actual.Spawn.Train.Context.LastSpawnedUnitId -le 0) {
        throw 'Requested native lethal Rally, deferred Boss removal and terminal summon did not execute.'
    }
}
if ($RallyTriggers) {
    $rallyLabels = @('grow-first-player-by-two', 'zero-player-growth', 'remove-one-player-troop', 'first-enemy-horde', 'grow-enemy-by-two')
    if (@($trace.RallyOperations).Count -ne 5 -or @($rallyLabels | Where-Object { $_ -notin $trace.RallyOperations.Label }).Count -gt 0 -or
        @($trace.RallyPhases).Count -ne 10 -or @($trace.RallyTriggers).Count -ne 12 -or
        @($trace.RallyOperations | Where-Object { $null -eq $_.AfterApi -or $null -eq $_.After -or $_.QueueAfter -ne 0 }).Count -gt 0) {
        throw 'Requested native Rally and Horde birth/growth operations did not complete.'
    }
}
if ($DyingHordeUpgrades) {
    $operations = @($trace.DyingHordeUpgradeOperations)
    if ($operations.Count -ne 5 -or @($operations | Where-Object { $null -eq $_.After -or
        $null -eq $_.AfterActor -or $_.QueueAfter -ne 0 -or -not $_.HasFinishedDying -or
        -not $_.IsBeingRemoved -or -not $_.IsSacrifice }).Count -gt 0 -or @($trace.DyingUpgrades).Count -ne 7 -or
        @($trace.DyingUpgrades | Where-Object { -not $_.Completed -or $null -eq $_.Actual -or $null -eq $_.ActualUnits -or $_.Interactions.Count -gt 0 }).Count -gt 0) {
        throw 'Requested dying Horde upgrade/removal operations did not complete.'
    }
}
if ($HordeUpgrades) {
    $operations = @($trace.HordeUpgradeOperations)
    if ($operations.Count -ne 16 -or @($operations | Where-Object { $null -eq $_.AfterApi -or
        $null -eq $_.After -or $null -eq $_.AfterActor -or $_.QueueAfter -ne 0 }).Count -gt 0) {
        throw 'Requested ordered Horde runtime upgrade operations did not complete.'
    }
}
if ($HordeDeath) {
    $operations = @($trace.HordeDeathOperations)
    $labels = @('queued-final-player', 'dying-final-enemy', 'dying-final-player')
    if ($operations.Count -ne 3 -or @($labels | Where-Object { $_ -notin $operations.Label }).Count -gt 0 -or
        @($operations | Where-Object { $null -eq $_.After -or $null -eq $_.AfterActor -or $_.QueueAfter -ne 0 -or
            -not $_.HasFinishedDying -or -not $_.IsSacrifice -or -not $_.IsBeingRemoved }).Count -gt 0) {
        throw 'Requested queued and repeated Horde death operations did not complete.'
    }
}
if ($HordeRemoval) {
    $removals = @($trace.HordeRemovalOperations)
    if (@($trace.HordeRemovalCasts).Count -ne 1 -or $null -eq $trace.HordeRemovalCasts[0].After -or $removals.Count -ne 9 -or @($removals | Where-Object { $null -eq $_.After -or $null -eq $_.AfterDrain -or
        $null -eq $_.AfterActor -or $null -eq $_.AfterDrainActor -or $_.QueueAfterDrain -ne 0 }).Count -gt 0) {
        throw 'Requested native Horde final-removal operations did not complete.'
    }
}
if ($HarvestTriggers) {
    $operations = @($trace.HarvestOperations)
    $labels = @('enemy-horde-health-lethal', 'player-horde-health-lethal', 'enemy-horde-damage-lethal', 'player-horde-damage-lethal')
    if ($operations.Count -ne 4 -or @($labels | Where-Object { $_ -notin $operations.Label }).Count -gt 0 -or
        @($operations | Where-Object { $null -eq $_.After -or $null -eq $_.AfterActor -or $_.QueueAfter -ne 0 }).Count -gt 0) {
        throw 'Requested native Harvest deaths did not complete.'
    }
}
if ($HordeStatuses) {
    $hordeOperations = @($trace.HordeStatusOperations)
    $hordeLabels = @('cooldown-ready', 'troops-grow', 'zero-add', 'negative-add', 'troops-remove',
        'damage-casualty', 'troops-regrow', 'maxhp-casualty')
    if ($hordeOperations.Count -ne 8 -or @($hordeLabels | Where-Object { $_ -notin $hordeOperations.Label }).Count -gt 0 -or
        @($hordeOperations | Where-Object { $null -eq $_.After -or $null -eq $_.AfterDrain -or
            $_.QueueAfterDrain -ne 0 -or $_.RunningBeforeDrain -or $_.ActorPreviewBeforeDrain -or $_.SavePreviewBeforeDrain }).Count -gt 0) {
        throw 'Requested native Horde status operations did not complete.'
    }
}
if ($HordeMerge) {
    $mergeOperations = @($trace.HordeMergeOperations)
    $mergeLabels = @('preview-player-clone', 'preview-player-bump-merge-with-equipment',
        'preview-enemy-ordinary-merge', 'preview-enemy-self-merge',
        'player-clone-adds-one-without-birth', 'player-bump-merge-mixed-equipment',
        'enemy-clone-adds-one-without-birth', 'enemy-ordinary-merge-different-definition',
        'null-source-merge', 'null-target-merge', 'non-horde-source-merge', 'non-horde-target-merge',
        'enemy-self-merge-removes-positive-hp-recipient', 'cross-team-direct-merge',
        'immune-target-still-removes-source', 'immune-clone-no-growth', 'null-source-clone')
    if ($mergeOperations.Count -ne $mergeLabels.Count -or @($mergeLabels | Where-Object { $_ -notin $mergeOperations.Label }).Count -gt 0 -or
        @($trace.HordeMergeSelections).Count -ne 5 -or @($mergeOperations | Where-Object {
            $null -eq $_.AfterApi -or $null -eq $_.After -or $_.QueueAfter -ne 0 -or
            $_.QueueAfterApi -ne @($_.Queued).Count -or ($_.SourceId -gt 0 -and ($null -eq $_.SourceAfter -or $null -eq $_.SourceAfterDrain)) -or
            ($_.Before.Preview -and ($null -eq $_.PrimaryBeforePreview -or $null -eq $_.PrimaryAfterPreview))
        }).Count -gt 0) {
        throw 'Requested native Horde merge/clone operations did not complete.'
    }
}
if ($Bump) {
    $bumpOperations = @($trace.BumpOperations)
    $bumpLabels = @('player-up', 'player-down', 'player-partial-up-ignores-range', 'player-pyre-blocked',
        'player-zero', 'player-clamped-down', 'enemy-up', 'enemy-down', 'enemy-rooted', 'enemy-immobile-before-rooted',
        'enemy-loop-up-to-bottom', 'enemy-room-multiple-targets', 'enemy-to-top-before-merge',
        'player-cross-room-horde-merge', 'enemy-cross-room-horde-merge', 'enemy-into-pyre',
        'enemy-full-room-blocked', 'enemy-partial-full-room', 'enemy-relentless-up-destroys-room',
        'enemy-companion-relentless-up-refuses-ascension', 'enemy-outer-boss-move',
        'enemy-outer-boss-paired-relentless-move')
    if ($bumpOperations.Count -ne $bumpLabels.Count -or @($bumpLabels | Where-Object { $_ -notin $bumpOperations.Label }).Count -gt 0 -or
        @($bumpOperations | Where-Object { $null -eq $_.After -or $null -eq $_.TargetsAfter -or $_.QueueAfter -ne 0 }).Count -gt 0) {
        throw 'Requested native paid Bump operations did not complete.'
    }
}
if ($UnitClone) {
    $cloneLabels = @('null-source', 'invalid-room', 'ordinary-front', 'ordinary-back-cardless', 'wounded-buffed-excluded',
        'negative-damage-buff', 'equipped-source', 'runtime-equipment-ability', 'clone-of-clone', 'cardless-source',
        'full-room-card-allocation', 'selected-no-adjacent', 'horde-no-birth')
    $clones = @($trace.UnitCloneOperations)
    if ($clones.Count -ne $cloneLabels.Count -or @($cloneLabels | Where-Object { $_ -notin $clones.Label }).Count -gt 0 -or
        @($clones | Where-Object { $null -eq $_.AfterApi -or $null -eq $_.After -or $_.QueueAfter -ne 0 }).Count -gt 0) {
        throw 'Requested native ordinary clone boundaries did not complete.'
    }
}
if ($UnitCopy) {
    $copyLabels = @('zero-targeted', 'negative-room', 'single-targeted', 'multiple-targeted', 'clone-of-clone-ignores-range',
        'status-before-copy', 'ability-before-copy', 'equipped-source', 'cardless-source', 'room-multiple-targets',
        'full-room-two-card-allocations', 'selected-last-no-allocation', 'partial-room-many-targets', 'horde-no-birth')
    $copies = @($trace.UnitCopyOperations)
    if ($copies.Count -ne $copyLabels.Count -or @($copyLabels | Where-Object { $_ -notin $copies.Label }).Count -gt 0 -or
        @($copies | Where-Object { $null -eq $_.After }).Count -gt 0) {
        throw 'Requested native paid unit-copy operations did not complete.'
    }
}
if ($SpawnEnchant) {
    if (@($trace.SpawnEnchantments).Count -lt 3 -or @($trace.UnitBirths).Count -lt 3 -or
        @($trace.SpawnEnchantments | Where-Object { -not $_.Completed -or $null -eq $_.After -or $null -ne $_.Difference -or $null -ne $_.UnsupportedReason }).Count -gt 0) {
        throw 'Requested native spawning enchant phases did not complete.'
    }
}
if ($HeroCopy) {
    $heroCopyLabels = @('zero-targeted', 'negative-room', 'raw-source-no-stats', 'copy-live-stats', 'multiple-targeted',
        'clone-of-copy-ignores-range', 'status-before-copy', 'ability-before-copy', 'equipped-no-stats', 'equipped-live-stats',
        'room-multiple-targets', 'horde-selected-last', 'full-room-no-allocations', 'partial-room-many-targets',
        'mixed-mask-enemy-to-player', 'mixed-mask-player')
    $heroCopies = @($trace.HeroCopyOperations)
    if ($heroCopies.Count -ne $heroCopyLabels.Count -or @($heroCopyLabels | Where-Object { $_ -notin $heroCopies.Label }).Count -gt 0 -or
        @($heroCopies | Where-Object { $null -eq $_.After }).Count -gt 0) {
        throw 'Requested native hero and mixed-team copying operations did not complete.'
    }
}
$equipmentActivations = @()
if ($EquipmentAbilities) {
    $skillB = 'c2f6ed7f-18ce-4070-b65f-7dd9f5160074'
    $skillC = 'c2f6ed7f-18ce-4070-b65f-7dd9f5160075'
    $initial = @($trace.InitialAbilitySpawns)
    $initialCoverage = $initial.Count -eq 1 -and $null -ne $initial[0].Actual -and -not $initial[0].Difference -and $initial[0].Predicted.Supported
    if ($initialCoverage) {
        $sourceId = $initial[0].Action.CardInstanceId
        $source = $initial[0].Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $sourceId
        $born = $initial[0].Actual.Spawn.Train.Rooms.Units | Where-Object SpawnerCardId -EQ $sourceId
        $initialCoverage = $source.Permanent.Upgrades.AbilityUpgrade.Definition.DataId -contains $skillB -and
            $source.Temporary.Upgrades.AbilityUpgrade.Definition.DataId -contains $skillC -and
            $born.Ability.DataId -eq $skillC -and $born.Ability.Cooldown -eq 6 -and $born.Ability.CooldownAtSpawn -eq 2 -and -not $born.Ability.FromEquipment
    }
    $equipmentOps = @($trace.EquipmentOperations)
    $restoration = @($equipmentOps | Where-Object {
        $entry = $_
        $prior = $entry.Before.Units | Where-Object Id -EQ $entry.UnitId
        $actual = $entry.After.Units | Where-Object Id -EQ $entry.UnitId
        $entry.Remove -and $prior.Ability.DataId -eq $skillB -and $prior.Ability.FromEquipment -and $prior.Ability.PreviousDataId -eq $skillC -and
            $actual.Ability.DataId -eq $skillC -and $actual.Ability.Cooldown -eq 6 -and -not $actual.Ability.FromEquipment -and
            $null -eq $actual.Ability.PreviousDataId -and @($actual.Statuses | Where-Object { $_.Id -eq 'cooldown' -and $_.Stacks -eq 6 }).Count -eq 1
    })
    $equipmentCoverageBothContexts = @($equipmentOps | Where-Object DeferAbilityCallbacks -EQ $true).Count -gt 0 -and
        @($equipmentOps | Where-Object DeferAbilityCallbacks -EQ $false).Count -gt 0
    $direct = @($trace.DirectUnitUpgrades)
    $directLabels = @('ability-keep-existing', 'ability-remove-nonmatching', 'ability-direct-clears-equipment-history',
        'ability-remove-current', 'ability-add-to-empty', 'ability-remove-added', 'ability-explicit-reassign-disabled')
    $directCoverage = $direct.Count -eq $directLabels.Count -and @($directLabels | Where-Object { $_ -notin $direct.Label }).Count -eq 0 -and
        @($direct | Where-Object { $null -eq $_.After -or $_.Difference -or $_.UnsupportedReason }).Count -eq 0
    $equipmentActivations = @($trace.Actions | Where-Object {
        $entry = $_
        $entry.Action.ActivatorUnitId -gt 0 -and @($entry.Before.Spawn.Train.Rooms.Units | Where-Object {
            $_.Id -eq $entry.Action.ActivatorUnitId -and $_.Ability.FromEquipment -and $_.Ability.DataId -eq $skillB
        }).Count -eq 1
    })
    $keptBirths = @($trace.Actions | Where-Object {
        $entry = $_
        $source = $entry.Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
        $baseRule = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $source.DataId
        $baseRule.SpawnUnit.Ability.HasAbility -and @($source.Permanent.Upgrades | Where-Object {
            $_.DoNotReplaceExistingAbility -and $_.AbilityUpgrade.Definition.DataId -eq $skillB
        }).Count -gt 0 -and @($entry.Actual.Spawn.Train.Rooms.Units | Where-Object {
            $_.Id -ge $entry.Before.Spawn.NextUnitId -and $_.SpawnerCardId -eq $entry.Action.CardInstanceId -and $_.Ability.DataId -eq $baseRule.SpawnUnit.Ability.DataId
        }).Count -gt 0
    })
    $disabledBirths = @($trace.Actions | Where-Object {
        $entry = $_
        $source = $entry.Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
        $baseRule = $entry.Before.PlayRules.Cards | Where-Object DataId -EQ $source.DataId
        $source.Permanent.Upgrades.AbilityUpgrade.Definition.DataId -contains $skillC -and
            $baseRule.SpawnUnit.Ability.HasAbility -and
            $entry.Before.Spawn.Train.Context.PermanentlyDisabledAbilities -contains $skillC -and
            @($entry.Actual.Spawn.Train.Rooms.Units | Where-Object {
                $_.Id -ge $entry.Before.Spawn.NextUnitId -and $_.SpawnerCardId -eq $entry.Action.CardInstanceId -and $null -eq $_.Ability -and
                    @($_.Triggers | Where-Object { $_.Origin.UpgradeId -eq 'UnitAbilityCommonData' }).Count -eq 0
            }).Count -gt 0
    })
    $callbacks = @($trace.CharacterCallbackFires)
    $callbackKinds = @('OnPreOwnAbilityActivated', 'OnOwnAbilityActivated', 'OnUnitAbilityAvailable', 'OnUnitAbilityUnavailable')
    $callbackCoverage = @($callbackKinds | Where-Object { $_ -notin $callbacks.Kind }).Count -eq 0 -and
        @($callbacks | Where-Object { -not $_.Completed -or $null -eq $_.Actual -or $null -eq $_.ActualUnit }).Count -eq 0
    $equipmentAbilityCoverage = $initialCoverage -and $restoration.Count -gt 0 -and $equipmentCoverageBothContexts -and $directCoverage -and
        $equipmentActivations.Count -ge 2 -and $keptBirths.Count -gt 0 -and $disabledBirths.Count -gt 0 -and $callbackCoverage
    if (-not $equipmentAbilityCoverage) {
        throw "Equipment ability coverage incomplete: initial=$initialCoverage restorations=$($restoration.Count) contexts=$equipmentCoverageBothContexts direct=$directCoverage activations=$($equipmentActivations.Count) keptBirths=$($keptBirths.Count) disabledBirths=$($disabledBirths.Count) callbacks=$callbackCoverage"
    }
}
$triggeredSummonCoverage = -not $TriggeredSummons
$triggeredSummonBirths = 0
$triggeredSummonZeroBirths = 0
$triggeredSummonDyingSources = 0
if ($TriggeredSummons) {
    $summonRecords = @($trace.TriggeredSummons)
    foreach ($record in $summonRecords) {
        $born = $record.After.Context.NextUnitId - $record.Before.Context.NextUnitId
        $triggeredSummonBirths += $born
        if ($born -eq 0) { $triggeredSummonZeroBirths++ }
        if ($record.ActorBefore.Health -le 0) { $triggeredSummonDyingSources++ }
    }
    $complete = $summonRecords.Count -ge 2 -and @($summonRecords | Where-Object {
        -not $_.Completed -or $null -ne $_.Error -or -not $_.QueueRunning -or $null -eq $_.After -or $null -eq $_.RuleAfter
    }).Count -eq 0
    $deathPhases = @($trace.TriggeredSummonDamages | Where-Object { -not $_.QueueRunning -and @($_.PendingDeathsBefore).Count -gt 0 })
    $triggeredSummonCoverage = $complete -and $triggeredSummonBirths -ge 2 -and
        $(if ($TriggeredSummonsDeath) { $triggeredSummonDyingSources -ge 2 -and $deathPhases.Count -ge 2 } else { $triggeredSummonZeroBirths -ge 2 })
    if (-not $triggeredSummonCoverage) {
        throw "Triggered summon coverage incomplete: complete=$complete births=$triggeredSummonBirths zero=$triggeredSummonZeroBirths dying=$triggeredSummonDyingSources deathPhases=$($deathPhases.Count)"
    }
}
$triggeredEquipmentCoverage = -not $TriggeredSummonsEquipment
$triggeredEquipmentApplications = 0
$queuedEquipmentAttachments = 0
$ownedSummonApplications = 0
$ownedSummonBirths = 0
$ownedSummonDyingBirths = 0
$ownedSummonRevivedBirths = 0
$summonRevivalHostSamples = 0
$summonRevivalChildSamples = 0
if ($TriggeredSummonsEquipment) {
    $equipped = @($trace.TriggeredSummons | Where-Object {
        @($_.ActorBefore.EquipmentCards).Count -gt 0 -and $_.After.Context.NextUnitId -gt $_.Before.Context.NextUnitId
    })
    $triggeredEquipmentApplications = $equipped.Count
    $queuedEquipmentAttachments = @($trace.EquipmentOperations | Where-Object { -not $_.Remove -and $_.QueueRunning }).Count
    $triggeredEquipmentCoverage = $equipped.Count -gt 0 -and
        $(if ($TriggeredSummonsFresh) { $queuedEquipmentAttachments -eq 0 } else { $queuedEquipmentAttachments -ge 2 })
    if (-not $triggeredEquipmentCoverage) {
        throw "Triggered equipment coverage incomplete: applications=$triggeredEquipmentApplications queuedAttachments=$queuedEquipmentAttachments"
    }
}
if ($TriggeredSummonsEquipmentOwned) {
    $owned = @($trace.TriggeredSummons | Where-Object { $_.EquipmentCardId -gt 0 })
    $ownedSummonApplications = $owned.Count
    $ownedBirths = @($owned | Where-Object { $_.After.Context.NextUnitId -gt $_.Before.Context.NextUnitId })
    $ownedSummonBirths = $ownedBirths.Count
    $ownedSummonDyingBirths = @($ownedBirths | Where-Object { $_.ActorBefore.Health -le 0 }).Count
    $ownedSummonRevivedBirths = @($ownedBirths | Where-Object { $_.Kind -eq 'OnDeath' -and $_.ActorBefore.Health -gt 0 -and
        $_.ActorBefore.Id -in @($trace.Revivals.ActorId) }).Count
    if ($owned.Count -eq 0 -or $ownedBirths.Count -eq 0 -or @($owned | Where-Object {
        $_.SourceCardId -ne $_.ActorBefore.SpawnerCardId -or $_.SourceCardId -eq $_.EquipmentCardId -or
        $_.RuleBefore.HasParentCard -or $null -eq $_.Queued -or $_.EffectIndex -lt 0
    }).Count -gt 0 -or ($TriggeredSummonsDeath -and -not $TriggeredSummonsRevival -and $ownedSummonDyingBirths -eq 0) -or
        ($TriggeredSummonsRevival -and $ownedSummonRevivedBirths -eq 0)) {
        throw 'Equipment-owned native summon source, queue or live/death coverage incomplete.'
    }
}
if ($Revival) {
    $revivals = @($trace.Revivals)
    $operations = @($trace.RevivalOperations)
    if ($operations.Count -ne 7 -or $revivals.Count -lt 7 -or
        @($revivals | Where-Object QueueRunning).Count -lt 2 -or
        @($revivals | Where-Object { -not $_.Completed -or $null -eq $_.After -or $null -ne $_.Error }).Count -gt 0 -or
        @($operations | Where-Object { $null -eq $_.After -or $_.QueueAfter -ne 0 }).Count -gt 0) {
        throw 'Revival coverage requires seven native operations and both direct and queued revivals.'
    }
}
if ($TriggeredSummonsRevival) {
    $revivals = @($trace.Revivals)
    $equippedHostRevivals = @($revivals | Where-Object { @($_.AfterActor.EquipmentCards).Count -gt 0 -and
        @($_.AfterActor.Triggers | ForEach-Object { $_.Effects } | Where-Object { $null -ne $_.Summon }).Count -gt 0 })
    $childRevivals = @($revivals | Where-Object { @($_.AfterActor.Statuses | Where-Object Id -eq 'cardless').Count -gt 0 -and
        @($_.AfterActor.Triggers | ForEach-Object { $_.Effects } | Where-Object { $null -ne $_.Summon }).Count -eq 0 })
    $summonRevivalHostSamples = $equippedHostRevivals.Count
    $summonRevivalChildSamples = $childRevivals.Count
    if ($equippedHostRevivals.Count -lt 2 -or $childRevivals.Count -eq 0 -or $ownedSummonRevivedBirths -eq 0 -or
        @($revivals | Where-Object { -not $_.Completed -or $null -eq $_.After -or $null -ne $_.Error -or $_.AutomaticQueueDeferrals -ne 0 }).Count -gt 0) {
        throw 'Triggered summon revival requires equipped host/child revivals and live-source death births without queue deferrals.'
    }
}
$purifyCoverage = -not $Purify
if ($Purify) {
    $purifySamples = @($trace.TriggeredStatuses)
    $blockedPositive = 0; $blockedZero = 0; $blockedNegative = 0; $zeroPurifyClears = 0; $positivePurifyClears = 0
    foreach ($sample in $purifySamples) {
        $status = $sample.Effect.Action.Statuses[0]
        foreach ($unit in @($sample.BeforeUnits | Where-Object { $_.Id -in $sample.Targets })) {
            if (@($unit.Statuses | Where-Object { $_.Id -eq 'purify' -and $_.Stacks -gt 0 }).Count -gt 0) {
                if ($status.Stacks -gt 0) { $blockedPositive++ } elseif ($status.Stacks -eq 0) { $blockedZero++ } else { $blockedNegative++ }
            } elseif ($status.Id -eq 'purify' -and @($unit.Statuses | Where-Object { $_.Id -ne 'purify' -and $_.Stacks -gt 0 }).Count -gt 0) {
                if ($status.Stacks -eq 0) { $zeroPurifyClears++ } elseif ($status.Stacks -gt 0) { $positivePurifyClears++ }
            }
        }
    }
    $purifyRemovals = @($trace.AbilityCooldownEffects | Where-Object { $_.Effect.Type -eq 'RemoveStatus' -and $_.Effect.Statuses.Id -contains 'purify' })
    $purifyPaidActions = @($trace.Actions | Where-Object {
        $sample = $_
        $source = $sample.Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $sample.Action.CardInstanceId
        $rule = $sample.Before.PlayRules.Cards | Where-Object DataId -EQ $source.DataId
        $rule.Effects.Statuses.Id -contains 'purify'
    })
    $purifyCoverage = $trace.ModifierScenario -in @('purify', 'purify-queues') -and $blockedPositive -gt 0 -and $blockedZero -gt 0 -and $blockedNegative -gt 0 -and
        $zeroPurifyClears -gt 0 -and $positivePurifyClears -gt 0 -and $purifyRemovals.Count -gt 0 -and $purifyPaidActions.Count -gt 0 -and
        @($purifySamples | Where-Object { -not $_.Completed -or $null -eq $_.Actual -or @($_.Interactions).Count -gt 0 }).Count -eq 0 -and
        @($purifyRemovals | Where-Object { -not $_.Completed -or $null -eq $_.After }).Count -eq 0 -and
        @($trace.StatusCallbackFires).Count -gt 0 -and @($trace.StatusCallbackFires).Count -eq @($trace.StatusCallbacks).Count
    if (-not $purifyCoverage) {
        throw "Purify coverage incomplete: blocked=$blockedPositive/$blockedZero/$blockedNegative clears=$positivePurifyClears/$zeroPurifyClears removals=$($purifyRemovals.Count) paid=$($purifyPaidActions.Count)"
    }
}
$purifyQueueCoverage = -not $PurifyQueues
if ($PurifyQueues) {
    $admissions = @($trace.PurifyQueueAdmissions)
    $rejectedKinds = @($admissions | Where-Object { $_.Purified -and $_.Overload -eq 'Character' -and $_.QueueAfter -eq $_.QueueBefore } | ForEach-Object Kind | Sort-Object -Unique)
    $requiredKinds = @('OnSpawn', 'OnUnscaledSpawn', 'AfterSpawnEnchant', 'CardMonsterPlayed', 'OnSentry', 'OnDeath', 'OnAnyUnitDeathOnFloor')
    $purifyQueueCoverage = $admissions.Count -gt 0 -and @($admissions | Where-Object { -not $_.Completed -or @($_.Interactions).Count -gt 0 }).Count -eq 0 -and
        @($requiredKinds | Where-Object { $_ -notin $rejectedKinds }).Count -eq 0
    if (-not $purifyQueueCoverage) { throw "Purify queue coverage incomplete: rejected=$($rejectedKinds -join ',')" }
}
$incantCoverage = -not $Incant
if ($Incant) {
    $incantPhases = @($trace.IncantPhases)
    $incantFires = @($trace.IncantTriggers)
    $incantRequests = @($trace.PurifyQueueAdmissions | Where-Object { $_.Kind -eq 'CardSpellPlayed' })
    $incantRejected = @($incantRequests | Where-Object { $_.Purified -and $_.QueueBefore -eq $_.QueueAfter })
    $emptySpellPlays = 0; $silencedFires = 0; $visibleFires = 0
    foreach ($action in $trace.Actions) {
        $source = $action.Before.Spawn.Train.Context.CardInstances | Where-Object InstanceId -EQ $action.Action.CardInstanceId
        $rule = $action.Before.PlayRules.Cards | Where-Object DataId -EQ $source.DataId
        if ($rule.CardType -eq 'Spell' -and -not $rule.IsAnyAbility -and $rule.Effect -eq 'Null') { $emptySpellPlays++ }
    }
    foreach ($fire in $incantFires) {
        if (@($fire.Actor.Statuses | Where-Object { $_.Id -eq 'silenced' -and $_.Stacks -gt 0 }).Count -gt 0) { $silencedFires++ }
        elseif (@($fire.AfterActor.Triggers | Where-Object { $_.Kind -eq 'CardSpellPlayed' -and -not $_.IgnoreSilence -and $_.HasTriggered }).Count -gt 0) { $visibleFires++ }
    }
    $incantCoverage = $trace.ModifierScenario -eq $(if ($IncantRelics) { 'incant-relic-combined' } elseif ($IncantRelic) { 'incant-relic' } elseif ($IncantThresholds) { 'incant-thresholds' } else { 'incant' }) -and $incantPhases.Count -ge 10 -and $incantFires.Count -gt 5 -and
        @($incantPhases | Where-Object { -not $_.Completed -or $null -eq $_.After -or $null -ne $_.Difference }).Count -eq 0 -and
        @($incantFires | Where-Object { -not $_.Completed -or $null -eq $_.After -or $null -eq $_.AfterActor -or $null -ne $_.Difference }).Count -eq 0 -and
        @($incantFires | Where-Object { $_.Actor.Team -eq 1 }).Count -gt 0 -and @($incantFires | Where-Object { $_.Actor.Team -eq 0 }).Count -gt 0 -and
        $incantRejected.Count -gt 0 -and $emptySpellPlays -gt 0 -and $silencedFires -gt 0 -and $visibleFires -gt 0
    if (-not $incantCoverage) { throw "Incant coverage incomplete: phases=$($incantPhases.Count) fires=$($incantFires.Count) rejected=$($incantRejected.Count) empty=$emptySpellPlays silenced=$silencedFires visible=$visibleFires" }
}
if ($SpawnStatusRelics) {
    $births = @($trace.RelicSpawnStatuses)
    $spawnRelicPlayers = 0
    $spawnRelicEnemies = 0
    $spawnRelicFirsts = 0
    $spawnRelicSkips = 0
    $cardlessUpgradeApplied = 0
    $cardlessCloneSkipped = 0
    $mixedOrderWitnesses = 0
    $spawnRelicTurns = [Collections.Generic.HashSet[int]]::new()
    $cardlessUpgradeId = $null
    if ($SpawnStatusRelicsClones -and $births.Count -gt 0) {
        $cardlessUpgradeRelics = @($births[0].Before.Context.Relics | Where-Object AssetKey -EQ 'PyreHeartSon')
        if ($cardlessUpgradeRelics.Count -eq 1 -and $cardlessUpgradeRelics[0].CardModifiers.Count -eq 1 -and
            $cardlessUpgradeRelics[0].CardModifiers[0].ApplyToCardlessSpawns) {
            $cardlessUpgradeId = $cardlessUpgradeRelics[0].CardModifiers[0].Upgrade.DataId
        }
    }
    foreach ($birth in $births) {
        $actor = @($birth.After.Units | Where-Object { $_.Id -eq $birth.UnitId })
        $beforeActor = @($birth.Before.Units | Where-Object { $_.Id -eq $birth.UnitId })
        if ($actor.Count -ne 1) { throw 'Native relic birth actor is missing or duplicated.' }
        if ($beforeActor.Count -ne 1) { throw 'Native relic birth before-state actor is missing or duplicated.' }
        if ($SpawnStatusRelicsClones -and $cardlessUpgradeId -and
            @($beforeActor[0].Statuses | Where-Object Id -EQ 'cardless').Count -gt 0) {
            $beforeUpgradeCount = @($beforeActor[0].Modifiers.Upgrades | Where-Object DataId -EQ $cardlessUpgradeId).Count
            $afterUpgradeCount = @($actor[0].Modifiers.Upgrades | Where-Object DataId -EQ $cardlessUpgradeId).Count
            if ($beforeActor[0].Modifiers.IsClone) {
                if ($afterUpgradeCount -eq $beforeUpgradeCount) { $cardlessCloneSkipped++ }
            } elseif ($afterUpgradeCount -gt $beforeUpgradeCount) {
                $cardlessUpgradeApplied++
                if ($MixedCardlessRelicOrder -and @($actor[0].Statuses | Where-Object Id -EQ 'armor').Count -gt 0) { $mixedOrderWitnesses++ }
            }
        }
        if ($actor[0].IsPyre -and $OriginalSpawnCombatRelics) { continue }
        if ($actor[0].Team -eq 1) {
            $spawnRelicPlayers++
            $oldShield = @($birth.Before.Context.Relics | Where-Object AssetKey -EQ 'FirstUnitGainDamageShield')[0].SpawnStatuses[0].Conditions[0]
            $newShield = @($birth.After.Context.Relics | Where-Object AssetKey -EQ 'FirstUnitGainDamageShield')[0].SpawnStatuses[0].Conditions[0]
            if ($oldShield.DurationTriggerCount -eq 0 -and $newShield.DurationTriggerCount -eq 1) {
                $spawnRelicFirsts++
                [void]$spawnRelicTurns.Add($birth.Before.Context.QueryFrame.Turn)
            } elseif ($oldShield.DurationTriggerCount -eq 1 -and $newShield.DurationTriggerCount -eq 1) { $spawnRelicSkips++ }
        } else { $spawnRelicEnemies++ }
    }
    $expectedSpawnScenario = if ($OriginalSpawnCombatRelics) { 'spawn-status-relics-combat' } elseif ($OriginalChicotRelic) { 'spawn-status-relics-boss-mute' } elseif ($OriginalTunedGearRelic) { 'spawn-status-relics-tuned-gear' } elseif ($OriginalEggTransformation) { 'spawn-status-relics-egg-transformation' } elseif ($OriginalEggHatchRelic) { 'spawn-status-relics-egg-hatch' } elseif ($OriginalTeamSpawnStatusRelic) { 'spawn-status-relics-team-wide' } elseif ($OriginalStealthWaxersRelic) { 'spawn-status-relics-stealth-waxers' } elseif ($MixedCardlessRelicOrder) { 'spawn-status-relics-mixed-cardless-order' } elseif ($SpawnStatusRelicsClones) { 'spawn-status-relics-clones' } else { 'spawn-status-relics' }
    $expectedSpawnSchema = if ($OriginalChicotRelic) { 156 } elseif ($OriginalTunedGearRelic) { 155 } elseif ($OriginalTeamSpawnStatusRelic) { 144 } elseif ($OriginalStealthWaxersRelic) { 140 } elseif ($MixedCardlessRelicOrder) { 121 } elseif ($SpawnStatusRelicsClones) { 111 } else { 110 }
    $requiredSpawnRelics = @('SpawnWithArmor', 'FirstUnitGainDamageShield', 'FrostbiteOnEnemies')
    if ($MixedCardlessRelicOrder) { $requiredSpawnRelics = @('PyreHeartSon', 'FirstUnitGainDamageShield', 'FrostbiteOnEnemies') }
    if ($OriginalStealthWaxersRelic) { $requiredSpawnRelics += 'StealthWaxers' }
    if ($OriginalChicotRelic) { $requiredSpawnRelics += 'BalatroEventChicot' }
    if ($OriginalTeamSpawnStatusRelic) { $requiredSpawnRelics += 'HymnistsApplyValorOnSummon' }
    if ($OriginalTunedGearRelic) { $requiredSpawnRelics += 'TunedGear' }
    if ($OriginalEggHatchRelic -or $OriginalEggTransformation) { $requiredSpawnRelics += 'EggHatchRemoval' }
    if ($OriginalSpawnCombatRelics) { $requiredSpawnRelics += @('DantesCandelabra', 'PressurizedBoiler') }
    $observedSpawnRelics = @($trace.Actions[0].Before.Spawn.Train.Context.Relics | Where-Object { $_.AssetKey -in $requiredSpawnRelics }).Count
    if ($trace.Schema -ne $expectedSpawnSchema -or $trace.ModifierScenario -ne $expectedSpawnScenario -or $births.Count -lt 3 -or
        $spawnRelicPlayers -lt 2 -or $spawnRelicEnemies -lt 1 -or
        (-not $OriginalEggTransformation -and ($spawnRelicFirsts -lt 1 -or $spawnRelicSkips -lt 1)) -or
        (-not $OriginalEggTransformation -and -not $SpawnStatusRelicsClones -and ($spawnRelicFirsts -lt 2 -or $spawnRelicTurns.Count -lt 2)) -or
        ($SpawnStatusRelicsClones -and (-not $cardlessUpgradeId -or $cardlessUpgradeApplied -lt 1 -or $cardlessCloneSkipped -lt 1)) -or
        @($births | Where-Object { -not $_.Completed -or -not $_.After -or $_.Difference }).Count -ne 0 -or
        $observedSpawnRelics -ne $requiredSpawnRelics.Count) {
        throw 'Native original spawn-status relic coverage is incomplete or failed.'
    }
    if ($OriginalEggHatchRelic -or $OriginalEggTransformation) {
        $egg = @($births[0].Before.Context.Relics | Where-Object { $_.AssetKey -eq 'EggHatchRemoval' -and $_.DataId -eq '8c8a2a2c-500c-4b77-90fd-0d309b94bb2c' })
        if ($egg.Count -ne 1 -or (@($egg[0].EffectTypes) -join ',') -ne 'RelicEffectRemoveStatusEffectOnSpawn,RelicEffectAddStatusEffectOnSpawn' -or
            $egg[0].SpawnStatuses.Count -ne 2 -or $egg[0].SpawnStatuses[0].Statuses[0].Id -ne 'hatch' -or
            $egg[0].SpawnStatuses[0].Statuses[0].Stacks -ne 3 -or $egg[0].SpawnStatuses[1].Statuses[0].Id -ne 'armor' -or
            $egg[0].SpawnStatuses[1].Statuses[0].Stacks -ne 30 -or
            $egg[0].SpawnStatuses[0].RequiredSubtype -ne 'SubtypesData_Egg' -or
            $egg[0].SpawnStatuses[1].RequiredSubtype -ne 'SubtypesData_Egg') {
            throw 'Original EggHatchRemoval effect order or payload is missing.'
        }
        $eggWitnesses = 0
        foreach ($birth in $births) {
            $beforeActor = @($birth.Before.Units | Where-Object Id -EQ $birth.UnitId)[0]
            $afterActor = @($birth.After.Units | Where-Object Id -EQ $birth.UnitId)[0]
            if ($beforeActor.Team -ne 1) { continue }
            $beforeHatch = @($beforeActor.Statuses | Where-Object Id -EQ 'hatch')
            $afterHatch = @($afterActor.Statuses | Where-Object Id -EQ 'hatch')
            $beforeArmor = @($beforeActor.Statuses | Where-Object Id -EQ 'armor')
            $afterArmor = @($afterActor.Statuses | Where-Object Id -EQ 'armor')
            $oldArmor = if ($beforeArmor.Count) { [int]$beforeArmor[0].Stacks } else { 0 }
            if ($beforeHatch.Count -eq 1 -and $beforeHatch[0].Stacks -eq $(if ($OriginalEggTransformation) { 5 } else { 3 }) -and
                $afterHatch.Count -eq $(if ($OriginalEggTransformation) { 1 } else { 0 }) -and
                (-not $OriginalEggTransformation -or $afterHatch[0].Stacks -eq 2) -and
                $afterArmor.Count -eq 1 -and $afterArmor[0].Stacks -eq ($oldArmor + 35)) { $eggWitnesses++ }
        }
        if ($eggWitnesses -lt 2) { throw "Original EggHatchRemoval produced only $eggWitnesses complete birth witnesses." }
        Write-Output "ORIGINAL-EGG-HATCH PASS: $eggWitnesses native births remove Hatch 3 and add Armor 30."
    }
    if ($OriginalEggTransformation) {
        $hatches = @($trace.TriggeredSummons | Where-Object Kind -EQ 'OnHatched')
        if ($trace.Actions[0].Before.BattlePreviewEnabled -or $hatches.Count -lt 2 -or
            @($hatches | Where-Object {
                -not $_.Completed -or $_.Error -or $_.RuleBefore.CharacterId -ne 'e2f7a12a-b33b-4dbe-b95b-73f39cdf3a70' -or
                $_.ActorAfter.SacrificeCardId -ne $_.SourceCardId -or
                @($_.After.Units | Where-Object AssetKey -EQ 'MonsterKinhostPupa').Count -lt 1
            }).Count -gt 0) { throw 'Native Egg transformation lacks complete sacrifice and Kinhost Pupa summons.' }
        Write-Output "NATIVE-EGG-TRANSFORMATION PASS: $($hatches.Count) original OnHatched sacrifice/summon chains."
    }
    if ($OriginalChicotRelic) {
        $chicotId = '92d66578-b148-49f8-9880-edb67f8b18de'
        $chicotRelic = @($trace.Actions[0].Before.Spawn.Train.Context.Relics | Where-Object {
            $_.AssetKey -eq 'BalatroEventChicot' -and $_.DataId -eq $chicotId
        })
        if ($chicotRelic.Count -ne 1 -or $chicotRelic[0].EffectTypes.Count -ne 1 -or
            $chicotRelic[0].EffectTypes[0] -ne 'RelicEffectAddStatusEffectOnSpawn' -or
            $chicotRelic[0].SpawnStatuses.Count -ne 1 -or $chicotRelic[0].SpawnStatuses[0].TargetPlayer -or
            -not $chicotRelic[0].SpawnStatuses[0].TargetEnemy -or
            $chicotRelic[0].SpawnStatuses[0].RequiredSubtype -ne 'SubtypesData_BossAll' -or
            $chicotRelic[0].SpawnStatuses[0].Statuses.Count -ne 1 -or
            $chicotRelic[0].SpawnStatuses[0].Statuses[0].Id -ne 'muted' -or
            $chicotRelic[0].SpawnStatuses[0].Statuses[0].Stacks -ne 3 -or
            $chicotRelic[0].SpawnStatuses[0].Conditions.Count -ne 0) {
            throw 'Original BalatroEventChicot identity, Boss filter or Mute payload is missing.'
        }
        $chicotWitnesses = 0
        foreach ($birth in $births) {
            $beforeActor = @($birth.Before.Units | Where-Object { $_.Id -eq $birth.UnitId })[0]
            $afterActor = @($birth.After.Units | Where-Object { $_.Id -eq $birth.UnitId })[0]
            $beforeMute = @($beforeActor.Statuses | Where-Object Id -EQ 'muted')
            $afterMute = @($afterActor.Statuses | Where-Object Id -EQ 'muted')
            $beforeStacks = if ($beforeMute.Count) { [int]$beforeMute[0].Stacks } else { 0 }
            $afterStacks = if ($afterMute.Count) { [int]$afterMute[0].Stacks } else { 0 }
            if ($beforeActor.Team -eq 0 -and $beforeActor.IsBoss -eq $true -and
                $beforeActor.Subtypes -contains 'SubtypesData_BossAll' -and $afterStacks -eq ($beforeStacks + 3)) {
                $chicotWitnesses++
            }
        }
        if ($chicotWitnesses -eq 0) { throw 'Original BalatroEventChicot produced no positive Boss mute birth witness.' }
        Write-Output "ORIGINAL-CHICOT-MUTE PASS: BossAll birth states gained three Mute stacks in $chicotWitnesses native witness."
    }
    if ($OriginalStealthWaxersRelic) {
        $stealthId = '22f5ff29-69be-4043-9fe1-245392ea3c95'
        $stealthRelic = @($trace.Actions[0].Before.Spawn.Train.Context.Relics | Where-Object { $_.AssetKey -eq 'StealthWaxers' -and $_.DataId -eq $stealthId })
        if ($stealthRelic.Count -ne 1 -or $stealthRelic[0].EffectTypes.Count -ne 1 -or
            $stealthRelic[0].EffectTypes[0] -ne 'RelicEffectAddStatusEffectOnSpawn' -or
            $stealthRelic[0].SpawnStatuses.Count -ne 1 -or $stealthRelic[0].SpawnStatuses[0].Statuses.Count -ne 1 -or
            $stealthRelic[0].SpawnStatuses[0].Statuses[0].Id -ne 'endless' -or
            $stealthRelic[0].SpawnStatuses[0].Statuses[0].Stacks -ne 1) {
            throw 'Original StealthWaxers identity or Endless payload is missing.'
        }
        $condition = $stealthRelic[0].SpawnStatuses[0].Conditions
        if ($condition.Count -ne 1 -or $condition[0].Query.Type -ne 'SubtypeInDeck' -or
            $condition[0].Query.Duration -ne 'ThisTurn' -or $condition[0].Comparator -ne 6 -or
            $condition[0].Value -ne 1 -or -not $condition[0].TrackTriggerCount -or $condition[0].AllowMultiple) {
            throw 'Original StealthWaxers native condition was not preserved.'
        }
        $stealthWitnesses = 0
        foreach ($birth in $births) {
            $beforeActor = @($birth.Before.Units | Where-Object { $_.Id -eq $birth.UnitId })[0]
            $afterActor = @($birth.After.Units | Where-Object { $_.Id -eq $birth.UnitId })[0]
            $beforeRule = @($birth.Before.Context.Relics | Where-Object { $_.DataId -eq $stealthId })[0].SpawnStatuses[0]
            $afterRule = @($birth.After.Context.Relics | Where-Object { $_.DataId -eq $stealthId })[0].SpawnStatuses[0]
            $beforeEndlessStatus = @($beforeActor.Statuses | Where-Object { $_.Id -eq 'endless' })
            $afterEndlessStatus = @($afterActor.Statuses | Where-Object { $_.Id -eq 'endless' })
            $beforeEndless = if ($beforeEndlessStatus.Count -gt 0) { [int]$beforeEndlessStatus[0].Stacks } else { 0 }
            $afterEndless = if ($afterEndlessStatus.Count -gt 0) { [int]$afterEndlessStatus[0].Stacks } else { 0 }
            if ($afterRule.Conditions[0].DurationTriggerCount -gt $beforeRule.Conditions[0].DurationTriggerCount -and
                $afterEndless -gt $beforeEndless) { $stealthWitnesses++ }
        }
        if ($stealthWitnesses -eq 0) { throw 'Original StealthWaxers produced no positive Endless birth witness.' }
        Write-Output "ORIGINAL-STEALTH-WAXERS PASS: original Endless-on-spawn condition changed $stealthWitnesses eligible birth states."
    }
    if ($OriginalTeamSpawnStatusRelic) {
        $teamStatusId = '55cf29f3-bc0d-4b5f-929e-07d4629141b3'
        $teamStatusRelic = @($trace.Actions[0].Before.Spawn.Train.Context.Relics | Where-Object {
            $_.AssetKey -eq 'HymnistsApplyValorOnSummon' -and $_.DataId -eq $teamStatusId
        })
        if ($teamStatusRelic.Count -ne 1 -or $teamStatusRelic[0].EffectTypes.Count -ne 1 -or
            $teamStatusRelic[0].EffectTypes[0] -ne 'RelicEffectAddStatusEffectToTeamOnSpawn' -or
            $teamStatusRelic[0].SpawnStatuses.Count -ne 1 -or -not $teamStatusRelic[0].SpawnStatuses[0].ApplyToTeam -or
            $teamStatusRelic[0].SpawnStatuses[0].Statuses.Count -ne 1 -or
            $teamStatusRelic[0].SpawnStatuses[0].Statuses[0].Id -ne 'valor' -or
            $teamStatusRelic[0].SpawnStatuses[0].Statuses[0].Stacks -ne 5 -or
            $teamStatusRelic[0].SpawnStatuses[0].RequiredSubtype -ne 'SubtypesData_Hymnist') {
            throw 'Original HymnistsApplyValorOnSummon identity or team Valor payload is missing.'
        }
        $teamWideWitnesses = 0
        foreach ($birth in $births) {
            $born = @($birth.Before.Units | Where-Object { $_.Id -eq $birth.UnitId })[0]
            if (-not $born -or $born.Team -ne 1) { continue }
            foreach ($member in @($birth.Before.Units | Where-Object {
                $_.Team -eq $born.Team -and $_.Id -ne $born.Id -and $_.Health -gt 0 -and
                $_.DeathState.IsDespawned -ne $true -and $_.DeathState.IsDestroyed -ne $true
            })) {
                $afterMember = @($birth.After.Units | Where-Object { $_.Id -eq $member.Id })[0]
                if (-not $afterMember) { continue }
                $beforeValor = @($member.Statuses | Where-Object { $_.Id -eq 'valor' })
                $afterValor = @($afterMember.Statuses | Where-Object { $_.Id -eq 'valor' })
                $oldStacks = if ($beforeValor.Count) { [int]$beforeValor[0].Stacks } else { 0 }
                $newStacks = if ($afterValor.Count) { [int]$afterValor[0].Stacks } else { 0 }
                if ($newStacks -eq ($oldStacks + 5)) { $teamWideWitnesses++ }
            }
        }
        if ($teamWideWitnesses -lt 1) { throw 'Original team-wide spawn relic has no living ally Valor witness.' }
        Write-Output "ORIGINAL-TEAM-SPAWN-STATUS PASS: $teamWideWitnesses living ally states gained five Valor from a summon."
    }
    if ($OriginalSpawnCombatRelics) {
        if (-not $births[0].Before.Units[0].IsPyre -or
            @($births[0].Before.Context.Relics | Where-Object { $_.AssetKey -in @('SpawnWithArmor', 'FirstUnitGainDamageShield', 'FrostbiteOnEnemies') }).Count -ne 0) {
            throw 'Original Pyre spawn effects were not captured during native battle setup.'
        }
        foreach ($owner in @(
            @{ Key = 'DantesCandelabra'; Id = 'a3dde0d6-0aa3-44e5-a6a4-0e993a5d9a15'; Status = 'titanskin'; Stacks = 2 },
            @{ Key = 'PressurizedBoiler'; Id = 'fda361aa-fecc-4adf-b19c-f92af04e0e19'; Status = 'burst'; Stacks = 4 }
        )) {
            $matching = @($trace.Actions[0].Before.Spawn.Train.Context.Relics | Where-Object {
                $_.AssetKey -eq $owner.Key -and $_.DataId -eq $owner.Id -and $_.EffectTypes.Count -eq 1 -and
                $_.EffectTypes[0] -eq 'RelicEffectAddStatusEffectOnSpawn' -and $_.SpawnStatuses.Count -eq 1 -and
                $_.SpawnStatuses[0].TargetPlayer -and -not $_.SpawnStatuses[0].TargetEnemy -and
                $_.SpawnStatuses[0].Statuses.Count -eq 1 -and $_.SpawnStatuses[0].Statuses[0].Id -eq $owner.Status -and
                $_.SpawnStatuses[0].Statuses[0].Stacks -eq $owner.Stacks -and $_.SpawnStatuses[0].Conditions.Count -eq 0
            })
            if ($matching.Count -ne 1) { throw "Original combat spawn relic payload missing: $($owner.Key)" }
            $witnesses = 0
            foreach ($birth in $births) {
                $beforeActor = @($birth.Before.Units | Where-Object Id -EQ $birth.UnitId)[0]
                $afterActor = @($birth.After.Units | Where-Object Id -EQ $birth.UnitId)[0]
                if (-not $beforeActor -or -not $afterActor -or $beforeActor.Team -ne 1) { continue }
                $oldStatus = @($beforeActor.Statuses | Where-Object Id -EQ $owner.Status)
                $newStatus = @($afterActor.Statuses | Where-Object Id -EQ $owner.Status)
                $oldStacks = if ($oldStatus.Count) { [int]$oldStatus[0].Stacks } else { 0 }
                $newStacks = if ($newStatus.Count) { [int]$newStatus[0].Stacks } else { 0 }
                if ($newStacks -eq ($oldStacks + $owner.Stacks)) { $witnesses++ }
            }
            if ($witnesses -eq 0) { throw "Original combat spawn relic has no positive birth witness: $($owner.Key)" }
            Write-Output "ORIGINAL-COMBAT-SPAWN PASS: $($owner.Key) applied $($owner.Stacks) $($owner.Status) on $witnesses births."
        }
    }
    if ($MixedCardlessRelicOrder) {
        $mixedRelic = @($trace.Actions[0].Before.Spawn.Train.Context.Relics | Where-Object AssetKey -EQ 'PyreHeartSon')
        $mixedOrder = if ($mixedRelic.Count -eq 1) { @($mixedRelic[0].EffectTypes) -join '|' } else { '' }
        if ($mixedOrder -ne 'RelicEffectAddStatusEffectOnSpawn|RelicEffectAddTempUpgrade' -or $mixedOrderWitnesses -lt 1) {
            throw 'Mixed cardless relic ordering lacks the native status-before-upgrade witness.'
        }
        Write-Output "NATIVE-MIXED-CARDLESS-RELIC-ORDER PASS: status then cardless upgrade matched on $mixedOrderWitnesses births."
    }
    if ($SpawnStatusRelicsClones) {
        Write-Output "NATIVE-CARDLESS-RELIC-UPGRADE PASS: upgrade applied to $cardlessUpgradeApplied non-clone cardless births and skipped on $cardlessCloneSkipped cardless clones."
    }
}
if ($OriginalEggCard -or $OriginalEggCardDelayed) {
    $first = @($trace.Actions)[0]
    $expectedCorruption = if ($OriginalEggCardDelayed) { 4 } else { 8 }
    $cardId = '057f7f77-df4b-4981-9e6d-533a6e667f39'
    $playedCard = @($first.Before.Spawn.Train.Context.Cards.Hand | Where-Object {
        $_.InstanceId -eq $first.Action.CardInstanceId -and $_.DataId -eq $cardId
    })
    $registryCard = @($first.Before.Spawn.Train.Context.CardRegistry | Where-Object {
        $_.InstanceId -eq $first.Action.CardInstanceId -and $_.DataId -eq $cardId
    })
    $room = @($first.Before.Spawn.Train.Context.RoomCapacities | Where-Object RoomIndex -EQ 2)
    $egg = @($first.Actual.Spawn.Train.Rooms[2].Units | Where-Object AssetKey -EQ 'MonsterKinhostVessel')
    $hatches = @($trace.TriggeredSummons | Where-Object {
        $_.Kind -eq 'OnHatched' -and $_.SourceCardId -eq $first.Action.CardInstanceId -and
        $_.ActorBefore.AssetKey -eq 'MonsterKinhostVessel' -and
        $_.RuleBefore.CharacterId -eq 'e2f7a12a-b33b-4dbe-b95b-73f39cdf3a70' -and
        $_.ActorAfter.SacrificeCardId -eq $_.SourceCardId -and $_.Completed -and $null -eq $_.Error -and
        @($_.After.Units | Where-Object AssetKey -EQ 'MonsterKinhostPupa').Count -gt 0
    })
    if ($trace.ModifierScenario -ne $(if ($OriginalEggCardDelayed) { 'original-egg-card-delayed' } else { 'original-egg-card' }) -or $trace.Schema -ne 103 -or
        -not $trace.NativeWon -or $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or
        $trace.Unsupported -ne 0 -or $trace.Pending -ne 0 -or
        $first.Before.BattlePreviewEnabled -or $first.Action.RoomIndex -ne 2 -or
        $playedCard.Count -ne 1 -or $registryCard.Count -ne 1 -or $room.Count -ne 1 -or
        $room[0].Corruption -ne $expectedCorruption -or $room[0].MaxCorruption -ne $expectedCorruption -or
        $room[0].PermanentCorruption -ne $(if ($OriginalEggCardDelayed) { 4 } else { 0 }) -or $egg.Count -ne 1 -or
        @($egg[0].Statuses | Where-Object { $_.Id -eq 'hatch' -and $_.Stacks -eq 8 }).Count -ne 1 -or
        @($egg[0].Triggers | Where-Object Kind -EQ 'OnRemoveHatch').Count -ne 1 -or
        @($egg[0].Triggers | Where-Object Kind -EQ 'OnHatched').Count -ne 1 -or
        $hatches.Count -lt 1) {
        throw 'Original Kinhost Vessel card play and natural hatch witness incomplete.'
    }
    Write-Output "NATIVE-ORIGINAL-EGG-CARD PASS: unchanged Kinhost Vessel played in room 2; $($hatches.Count) original Pupa hatch."
    if ($OriginalEggCardDelayed) {
        $firstCombat = @($trace.Turns | Where-Object Index -EQ 1)
        $secondCombat = @($trace.Turns | Where-Object Index -EQ 2)
        $partial = @($firstCombat[0].Actual.Spawn.Train.Rooms[2].Units | Where-Object AssetKey -EQ 'MonsterKinhostVessel')
        $pupa = @($secondCombat[0].Actual.Spawn.Train.Rooms[2].Units | Where-Object AssetKey -EQ 'MonsterKinhostPupa')
        if ($firstCombat.Count -ne 1 -or $secondCombat.Count -ne 1 -or $partial.Count -ne 1 -or
            @($partial[0].Statuses | Where-Object { $_.Id -eq 'hatch' -and $_.Stacks -eq 4 }).Count -ne 1 -or
            $firstCombat[0].Actual.Spawn.Train.Context.RoomCapacities[2].Corruption -ne 4 -or
            $pupa.Count -ne 1) {
            throw 'Delayed Kinhost Vessel lacks two-combat partial Hatch and Pupa witness.'
        }
        Write-Output 'NATIVE-ORIGINAL-EGG-DELAYED PASS: first combat leaves Hatch 4; second combat summons Pupa.'
    }
}
if ($IncantRelic) {
    $players = @($incantFires | Where-Object { $_.Actor.Team -eq 1 })
    $enemies = @($incantFires | Where-Object { $_.Actor.Team -eq 0 })
    $context = $trace.Actions[0].Before.Spawn.Train.Context
    if ($trace.Schema -ne 109 -or $players.Count -eq 0 -or $enemies.Count -eq 0 -or
        @($players.Actor.Triggers | Where-Object { $_.Kind -eq 'CardSpellPlayed' -and $_.FireCount -ne 2 }).Count -ne 0 -or
        @($enemies.Actor.Triggers | Where-Object { $_.Kind -eq 'CardSpellPlayed' -and $_.FireCount -ne 1 }).Count -ne 0 -or
        @($context.Relics | Where-Object { $_.DataId -eq '410ba540-7c4f-4dc5-a84f-b1d8af508891' -and $_.AssetKey -eq 'ExtraSpellCastTrigger' }).Count -ne 1 -or
        @($context.TriggerCounts.Modifiers | Where-Object { $_.Kind -eq 'CardSpellPlayed' -and $_.Value -eq 1 }).Count -ne 1 -or
        @($context.TriggerCounts.EnemyAllowedKinds).Count -ne 0) { throw 'Original relic trigger-count coverage incomplete.' }
    Write-Output "NATIVE-RELIC-TRIGGER-COUNT PASS: $($players.Count) player dispatches with count2 and $($enemies.Count) enemy dispatches with count1; original acquired relic and compiled cache."
    if ($IncantRelics) {
        foreach ($kind in @('OnSpawn','OnDeath')) {
            if (@($context.TriggerCounts.Modifiers | Where-Object { $_.Kind -eq $kind -and $_.Value -eq 1 }).Count -ne 1 -or
                @($players.Actor.Triggers | Where-Object { $_.Kind -eq $kind -and $_.FireCount -eq 2 }).Count -eq 0 -or
                @($enemies.Actor.Triggers | Where-Object { $_.Kind -eq $kind -and $_.FireCount -eq 1 }).Count -eq 0) { throw "Combined relic count coverage missing: $kind" }
        }
        if (@($trace.Turns | Where-Object { $_.Actual.Spawn.Train.Context.Statistics.MonstersDeadThisBattle -gt 0 }).Count -eq 0) { throw 'Combined relic battle lacks real player deaths.' }
        Write-Output 'NATIVE-RELIC-COUNTS-COMBINED PASS: original Incant/spawn/death relics, new paid births and real player deaths.'
    }
}
$abilityIncantCoverage = -not $AbilityIncant
if ($AbilityIncant) {
    $abilityPhases = @($trace.IncantPhases | Where-Object IsAnyAbility)
    $abilityActions = @($trace.Actions | Where-Object { $_.Action.ActivatorUnitId -gt 0 })
    $abilityIncantCoverage = $trace.ModifierScenario -eq 'ability-incant' -and $abilityPhases.Count -ge 4 -and
        @($abilityActions | ForEach-Object { $_.Action.ActivatorUnitId } | Sort-Object -Unique).Count -ge 2 -and
        @($abilityPhases | Where-Object { -not $_.Completed -or $null -eq $_.After -or $null -ne $_.Difference }).Count -eq 0 -and
        @($trace.IncantTriggers | Where-Object { -not $_.Completed -or $null -eq $_.After -or $null -eq $_.AfterActor -or $null -ne $_.Difference }).Count -eq 0 -and
        @($trace.IncantTriggers | Where-Object { $_.Actor.Team -eq 0 }).Count -gt 0 -and
        @($trace.IncantTriggers | Where-Object { $_.Actor.Team -eq 1 }).Count -gt 0
    if (-not $abilityIncantCoverage) { throw "Ability Incant coverage incomplete: phases=$($abilityPhases.Count) actions=$($abilityActions.Count)" }
}
$incantThresholdCoverage = -not $IncantThresholds
if ($IncantThresholds) {
    $positiveThresholds = 0; $zeroThresholds = 0; $negativeThresholds = 0; $spentThresholds = 0; $incorrectThresholds = 0
    foreach ($fire in $incantFires) {
        if ($fire.ParamInt -ne 0 -or $fire.TriggerCount -ne 1) { $incorrectThresholds++ }
        foreach ($trigger in $fire.AfterActor.Triggers) {
            if ($trigger.Kind -ne 'CardSpellPlayed') { continue }
            if ($trigger.TriggerAtThreshold -gt 0 -and $trigger.HasTriggered) { $incorrectThresholds++ }
            if ($trigger.TriggerAtThreshold -eq 1 -and @($trigger.Effects | Where-Object { $_.Type -eq 'CardEffectRewardGold' -and $_.Value -eq 23 }).Count -gt 0) { $positiveThresholds++ }
            if ($trigger.TriggerAtThreshold -eq 0 -and $trigger.HasTriggered -and @($trigger.Effects | Where-Object { $_.Type -eq 'CardEffectRewardGold' -and $_.Value -eq 31 }).Count -gt 0) { $zeroThresholds++ }
            if ($trigger.TriggerAtThreshold -eq -3 -and $trigger.Once -and $trigger.HasTriggered -and @($trigger.Effects | Where-Object { $_.Type -eq 'CardEffectRewardGold' -and $_.Value -eq 13 }).Count -gt 0) { $negativeThresholds++ }
        }
        if (@($fire.Actor.Triggers | Where-Object { $_.Kind -eq 'CardSpellPlayed' -and $_.TriggerAtThreshold -eq -3 -and $_.Once -and $_.HasTriggered }).Count -gt 0) { $spentThresholds++ }
    }
    $incantThresholdCoverage = $positiveThresholds -gt 0 -and $zeroThresholds -gt 0 -and $negativeThresholds -gt 0 -and $spentThresholds -gt 0 -and $incorrectThresholds -eq 0
    if (-not $incantThresholdCoverage) { throw "Incant threshold coverage incomplete: positive=$positiveThresholds zero=$zeroThresholds negative=$negativeThresholds spent=$spentThresholds incorrect=$incorrectThresholds" }
}
$result = [pscustomobject]@{
    PurifyCoverage = $purifyCoverage
    PurifyQueueCoverage = $purifyQueueCoverage
    IncantCoverage = $incantCoverage
    AbilityIncantCoverage = $abilityIncantCoverage
    IncantThresholdCoverage = $incantThresholdCoverage
    RevivalOperations = @($trace.RevivalOperations).Count
    Revivals = @($trace.Revivals).Count
    TriggeredEquipmentCoverage = $triggeredEquipmentCoverage
    TriggeredEquipmentApplications = $triggeredEquipmentApplications
    OwnedSummonApplications = $ownedSummonApplications
    OwnedSummonBirths = $ownedSummonBirths
    OwnedSummonDyingBirths = $ownedSummonDyingBirths
    OwnedSummonRevivedBirths = $ownedSummonRevivedBirths
    SummonRevivalHostSamples = $summonRevivalHostSamples
    SummonRevivalChildSamples = $summonRevivalChildSamples
    QueuedEquipmentAttachments = $queuedEquipmentAttachments
    TriggeredSummonCoverage = $triggeredSummonCoverage
    TriggeredSummonBirths = $triggeredSummonBirths
    TriggeredSummonZeroBirths = $triggeredSummonZeroBirths
    TriggeredSummonDyingSources = $triggeredSummonDyingSources
    PhysicalSpawnPoints = $PhysicalSpawnPoints.IsPresent
    PhysicalCompactions = @($trace.PhysicalCompactions).Count
    SpawnPointOperations = @($trace.SpawnPointOperations).Count
    PoolSummonSelections = @($trace.PoolSummonSelections).Count
    UnitBirths = @($trace.UnitBirths).Count
    DetachedCardClones = @($trace.DetachedCardClones).Count
    SpawnUpgrades = @($trace.SpawnUpgrades).Count
    FreshSpawners = @($trace.FreshSpawners).Count
    GlobalStandbyChecks = @($trace.GlobalStandbyChecks).Count
    RallyOperations = @($trace.RallyOperations).Count
    RallyPhases = @($trace.RallyPhases).Count
    RallyTriggers = @($trace.RallyTriggers).Count
    DyingHordeUpgradeOperations = @($trace.DyingHordeUpgradeOperations).Count
    HordeUpgradeOperations = @($trace.HordeUpgradeOperations).Count
    HordeDeathOperations = @($trace.HordeDeathOperations).Count
    HordeRemovalOperations = @($trace.HordeRemovalOperations).Count
    HarvestOperations = @($trace.HarvestOperations).Count
    HarvestTriggers = @($trace.HarvestTriggers).Count
    HordeStatusCoverage = (-not $HordeStatuses -or @($trace.HordeStatusOperations).Count -eq 8)
    HordeStatusOperations = @($trace.HordeStatusOperations).Count
    HordeMergeCoverage = (-not $HordeMerge -or @($trace.HordeMergeOperations).Count -eq 17)
    HordeMergeOperations = @($trace.HordeMergeOperations).Count
    HordeMergeSelections = @($trace.HordeMergeSelections).Count
    BumpCoverage = (-not $Bump -or @($trace.BumpOperations).Count -eq 22)
    BumpOperations = @($trace.BumpOperations).Count
    UnitCloneOperations = @($trace.UnitCloneOperations).Count
    UnitCopyOperations = @($trace.UnitCopyOperations).Count
    HeroCopyOperations = @($trace.HeroCopyOperations).Count
    SpawnEnchantments = @($trace.SpawnEnchantments).Count
    EquipmentAbilityCoverage = $equipmentAbilityCoverage
    InitialAbilitySpawns = @($trace.InitialAbilitySpawns).Count
    EquipmentAbilityActivations = $equipmentActivations.Count
    AbilityEffectsCoverage = $abilityEffectsCoverage
    AbilityEffectOperations = @($trace.AbilityEffectOperations).Count
    AbilityLifecycleCoverage = $lifecycleCoverage
    AbilityLifecycleOperations = @($trace.AbilityLifecycleOperations).Count
    AbilityActivationCoverage = $activationCoverage
    AbilityActivationSamples = @($trace.Actions | Where-Object { $_.Action.ActivatorUnitId -gt 0 }).Count
    AbilityTeleportCoverage = $teleportCoverage
    AbilityTeleportSameRoomMoves = $sameRoomTeleportMoves
    AbilityTeleportCrossRoomMoves = $crossRoomTeleportMoves
    AbilityCacheCoverage = $abilityCacheCoverage
    AbilityCacheSamples = @($trace.AbilityCardOperations).Count
    AbilityCooldownCoverage = $abilityCoverage
    AbilityCooldownSamples = @($trace.AbilityCooldownEffects).Count
    SentryCoverage = $sentryCoverage
    SentrySamples = @($trace.Sentries).Count
    CompanionBossCoverage = $companionCoverage
    Policy = $Policy
    Profile = $profile
    ExitCode = $process.ExitCode
    NativePassed = $nativePassed
    NativeWon = $trace.NativeWon
    NextInputProfile = $nextInputProfile
    CaptureFailures = $trace.CaptureFailures
    Mismatches = $trace.Mismatches
    Unsupported = $trace.Unsupported
    Pending = $trace.Pending
    Stages = @($trace.Stages).Count
    CardCycles = @($trace.CardCycles).Count
    TrainPhases = @($trace.TrainPhases).Count
    Spawns = @($trace.Spawns).Count
    EndTurns = @($trace.Turns).Count
    Actions = @($trace.Actions).Count
    DecisionTurns = @($trace.Checkpoints).Count - 1
    OriginalFilesUnchanged = $originalUnchanged
    ModifierActions = $modifierActions.Count
    ModifierCoverage = $modifierCoverage
    SacrificeEffectActions = $sacrificeEffectActions.Count
    SacrificeEffectCoverage = $sacrificeEffectCoverage
    SetHealthActions = $setHealthActions.Count
    SetHealthCoverage = $setHealthCoverage
    TransferAttackActions = $transferAttackActions.Count
    TransferAttackCoverage = $transferAttackCoverage
    BrainTransferActions = $brainTransferActions.Count
    BrainTransferCoverage = $brainTransferCoverage
    DeepOfferingActions = $deepOfferingActions.Count
    DeepOfferingCoverage = $deepOfferingCoverage
    MoldedActions = $moldedActions.Count
    MoldedCoverage = $moldedCoverage
    BrokenMemoriesActions = $brokenMemoriesActions.Count
    BrokenMemoriesCoverage = $brokenMemoriesCoverage
    WickedBlazeActions = $wickedBlazeActions.Count
    WickedBlazeCoverage = $wickedBlazeCoverage
    OfferingTokenActions = $offeringTokenActions.Count
    OfferingTokenCoverage = $offeringTokenCoverage
    MoonRitualActions = $moonRitualActions.Count
    MoonRitualCoverage = $moonRitualCoverage
    SelfPurgeEnergyGainActions = $selfPurgeEnergyGainActions.Count
    SelfPurgeEnergyGainCoverage = $selfPurgeEnergyGainCoverage
    SmeltedTreasureActions = $smeltedTreasureActions.Count
    SmeltedTreasureCoverage = $smeltedTreasureCoverage
    PyreGroActions = $pyreGroActions.Count
    PyreGroCoverage = $pyreGroCoverage
    DeadlyVariantActions = $deadlyVariantActions.Count
    DeadlyVariantCoverage = $deadlyVariantCoverage
    DrainActions = $drainActions.Count
    DrainCoverage = $drainCoverage
    FrostChannelingActions = $frostChannelingActions.Count
    FrostChannelingCoverage = $frostChannelingCoverage
    TransferAbilityActions = $transferAbilityActions.Count
    TransferAbilityCoverage = $transferAbilityCoverage
    DamageByUnitsKilledActions = $damageByUnitsKilledActions.Count
    DamageByUnitsKilledCoverage = $damageByUnitsKilledCoverage
    CardEffectKillActions = $cardEffectKillActions.Count
    CardEffectKillCoverage = $cardEffectKillCoverage
    CardEffectKillSubtypeCoverage = $cardEffectKillSubtypeCoverage
    CardRecursionActions = $cardRecursionActions.Count
    CardRecursionCoverage = $cardRecursionCoverage
    CardRecursionUpgradeCoverage = if ($CardRecursionUpgrade -or $CardRecursionUpgradeToHand -or $CardRecursionUpgradeChoose -or $CardRecursionUpgradeFilterChoose -or $CardRecursionUpgradeReplacementChoose) { $cardRecursionCoverage } else { $null }
    HealActions = $healActions.Count
    HealingCoverage = $healingCoverage
    OnHealCoverage = $onHealCoverage
    RoomSpellCoverage = $roomSpellCoverage
    DamagePerHpCoverage = $damagePerHpCoverage
    DamagePerHpAbilityCoverage = $damagePerHpAbilityCoverage
    DamageOverflowCoverage = $damageOverflowCoverage
    TerminalEffectsSettled = $terminalSettled
    TerminalSpellCoverage = $terminalSpellCoverage
    PostKillCoverage = $postKillCoverage
    RandomCoverage = $randomCoverage
    RandomStatusCoverage = $randomStatusCoverage
    CrossRoomCoverage = $crossRoomCoverage
    AttackCoverage = $attackCoverage
    MaxHealthCoverage = $maxHealthCoverage
    NumericRangeCoverage = $numericRangeCoverage
    TargetFilterCoverage = $targetFilterCoverage
    DrawCoverage = $drawCoverage
    HandRemovalCoverage = $handRemovalCoverage
    RandomDiscardCoverage = $randomDiscardCoverage
    RandomDiscardApplications = @($trace.RandomDiscards).Count
    GenerationCoverage = $generationCoverage
    PermanentConsumeGenerationCoverage = $permanentConsumeGenerationCoverage
    PermanentConsumeOverTemporaryCoverage = (-not $PermanentConsumeOverTemporary -or $modifierCoverage)
    DamageScalingCoverage = $scalingCoverage
    StatusScalingCoverage = $statusScalingCoverage
    UnitUpgradeScalingCoverage = $unitUpgradeScalingCoverage
    UnitTriggerUpgradeCoverage = $unitTriggerUpgradeCoverage
    SpawnTriggerCoverage = $spawnTriggerCoverage
    UnitTurnBeginCoverage = $unitTurnBeginCoverage
    TeamTurnBeginCoverage = $teamTurnBeginCoverage
    PreHandDiscardCoverage = $preHandDiscardCoverage
    CloneUpgradeRefreshCoverage = $cloneUpgradeRefreshCoverage
    PreCombatCoverage = $preCombatCoverage
    DamageDeathQueueCoverage = $damageDeathQueueCoverage
    TerminalDeathDamageCoverage = $terminalDeathDamageCoverage
    DyingUpgradeCoverage = $dyingUpgradeCoverage
    DyingUpgradeSamples = @($trace.DyingUpgrades).Count
    TriggeredStatusCoverage = $triggeredStatusCoverage
    StatusCallbackCoverage = $statusCallbackCoverage
    EnergyCoverage = $energyCoverage
    EnergySamples = @($trace.EnergyEffects).Count
    ForgePointsCoverage = $forgePointsCoverage
    XCostCoverage = $xCostCoverage
    BonusDrawCoverage = $bonusDrawCoverage
    BonusDrawSamples = @($trace.BonusDrawEffects).Count
    DirectUnitUpgradeCoverage = $directUpgradeCoverage
    EquipmentCoverage = $equipmentCoverage
    EquipmentOperations = @($trace.EquipmentOperations).Count
    CapacityCoverage = $capacityCoverage
    CapacitySamples = @($trace.CapacityEffects).Count
    CapacityTests = @($trace.CapacityTests).Count
    RoomCapacityAttachmentCoverage = $roomCapacityAttachmentCoverage
    RoomCapacityAttachment = $trace.RoomCapacityAttachmentCoverage
    TriggeredStatusSamples = @($trace.TriggeredStatuses).Count
    AttackTriggerCoverage = $attackTriggerCoverage
    AttackTriggerSamples = @($trace.AttackTriggers).Count
    HitKillCoverage = $hitKillCoverage
    HitKillSamples = @($trace.HitKills).Count
    TriggeredDamageCoverage = $triggeredDamageCoverage
    TriggeredHealingCoverage = $triggeredHealingCoverage
    TriggeredHealSamples = @($trace.TriggeredHeals).Count
    PostCombatHealingCoverage = $postCombatHealingCoverage
    UnitPostCombatPhases = @($trace.UnitPostCombats).Count
    StatisticQueryCalibration = $(if ($StatisticQueries) { Join-Path $profile 'statistic-query-calibration.json' } else { $null })
    StatisticOverflowCalibration = $(if ($StatisticOverflow) { Join-Path $profile 'statistic-overflow-calibration.json' } else { $null })
    StatisticZeroIncrementCalibration = $(if ($StatisticOverflow) { Join-Path $profile 'statistic-zero-increment-calibration.json' } else { $null })
    MonsterDamageStatisticsCalibration = $(if ($MonsterDamageStatistics) { Join-Path $profile 'monster-damage-statistics.mt2f' } else { $null })
    Trace = $tracePath
    HordeStatCalibration = $(if ($HordeStats) { Join-Path $profile 'horde-stat-calibration.mt2f' } else { $null })
    EnchantmentLifecycleCalibration = $(if ($EnchantmentLifecycle) { Join-Path $profile 'enchantment-lifecycle-calibration.mt2f' } else { $null })
    EnchantmentCombatCalibration = $(if ($EnchantmentCombat) { Join-Path $profile 'enchantment-combat-calibration.mt2f' } else { $null })
    EnchantmentWorldCalibration = $(if ($EnchantmentWorld) { Join-Path $profile 'enchantment-world-calibration.mt2f' } else { $null })
    EnchantmentSourceOrderCalibration = $(if ($EnchantmentWorld) { Join-Path $profile 'enchantment-source-order-calibration.mt2f' } else { $null })
    CharacterRemovalCalibration = $(if ($CharacterRemoval) { Join-Path $profile 'character-removal-calibration.mt2f' } else { $null })
}
if (-not $sacrificeEffectCoverage) { throw 'Native CardEffectSacrifice was not exercised through a full battle action.' }
if (-not $setHealthCoverage) { throw 'Native CardEffectSetHealth did not set a living player unit to one health in a matched action.' }
if (-not $transferAttackCoverage) { throw 'Native attack transfer did not buff a front unit and its spawner card in a matched action.' }
if (-not $brainTransferCoverage) { throw 'Original BrainTransfer did not transfer Rage, Scorch and attack in a matched action.' }
if ($OriginalDeepOffering -and ($deepOfferingActions.Count -ne 1 -or -not $deepOfferingCoverage)) {
    throw 'Original Deep Offering did not produce exactly one matched card play.'
}
if ($OriginalMolded -and ($moldedActions.Count -ne 1 -or -not $moldedCoverage)) {
    throw 'Original Molded did not produce exactly one matched card play.'
}
if ($OriginalBrokenMemories -and ($brokenMemoriesActions.Count -ne 1 -or -not $brokenMemoriesCoverage)) {
    throw 'Original Broken Memories did not produce exactly one matched card play.'
}
if ($OriginalWickedBlaze -and ($wickedBlazeActions.Count -ne 1 -or -not $wickedBlazeCoverage)) {
    throw 'Original Wicked Blaze did not produce exactly one matched card play.'
}
if ($OriginalOfferingToken -and ($offeringTokenActions.Count -ne 1 -or -not $offeringTokenCoverage)) {
    throw 'Original Offering Token did not produce exactly one matched card play.'
}
if ($OriginalMoonRitual -and ($moonRitualActions.Count -ne 1 -or -not $moonRitualCoverage)) {
    throw 'Original Moon Ritual did not produce exactly one matched card play.'
}
if ($OriginalSelfPurgeEnergyGain -and ($selfPurgeEnergyGainActions.Count -ne 1 -or -not $selfPurgeEnergyGainCoverage)) {
    throw 'Original Self-Purge Energy Gain did not produce exactly one matched card play.'
}
if ($OriginalSmeltedTreasure -and ($smeltedTreasureActions.Count -ne 1 -or -not $smeltedTreasureCoverage)) {
    throw 'Original Smelted Treasure did not produce exactly one matched card play.'
}
if ($OriginalPyreGro -and ($pyreGroActions.Count -ne 1 -or -not $pyreGroCoverage)) {
    throw 'Original PyreGro did not produce exactly one matched card play.'
}
if ($OriginalDeadlyVariant -and ($deadlyVariantActions.Count -ne 1 -or -not $deadlyVariantCoverage)) {
    throw 'Original Deadly Variant did not produce exactly one matched card play.'
}
if ($OriginalDrain -and ($drainActions.Count -ne 1 -or -not $drainCoverage)) {
    throw 'Original Drain did not produce exactly one matched card play.'
}
if ($OriginalStarterFrostbiteDiscard -and ($starterFrostbiteDiscardActions.Count -ne 1 -or -not $starterFrostbiteDiscardCoverage)) {
    throw 'Original Starter Frostbite Discard did not produce exactly one matched card play.'
}
if ($OriginalFeedingFrenzy -and ($feedingFrenzyActions.Count -ne 1 -or -not $feedingFrenzyCoverage)) {
    throw 'Original Feeding Frenzy did not produce exactly one matched card play.'
}
if ($OriginalTitansGratitude -and ($titansGratitudeActions.Count -ne 1 -or -not $titansGratitudeCoverage)) {
    throw 'Original Titan''s Gratitude did not produce exactly one matched card play.'
}
$perfectInsanityActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '9d04efb5-8794-42a8-8282-e8ef895e6c3a'
})
$perfectInsanityCoverage = -not $OriginalPerfectInsanity -or @($perfectInsanityActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalPerfectInsanity -and ($perfectInsanityActions.Count -ne 1 -or -not $perfectInsanityCoverage)) {
    throw 'Original Perfect Insanity did not produce exactly one matched card play.'
}
$starterReformActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'fa394e19-4279-4e43-b0b3-75da045fc1eb'
})
$starterReformCoverage = -not $OriginalStarterReform -or @($starterReformActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalStarterReform -and ($starterReformActions.Count -ne 1 -or -not $starterReformCoverage)) {
    throw 'Original Starter Reform did not produce exactly one matched card play.'
}
$rapidRaiseActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '5b88c130-70b3-42cc-9903-4d245b4f946f'
})
$rapidRaiseCoverage = -not $OriginalRapidRaise -or @($rapidRaiseActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalRapidRaise -and ($rapidRaiseActions.Count -ne 1 -or -not $rapidRaiseCoverage)) {
    throw 'Original Rapid Raise did not produce exactly one matched card play.'
}
$spawningPodsActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '7c772030-474d-414c-939d-9581c6a70741'
})
$spawningPodsCoverage = -not $OriginalSpawningPods -or @($spawningPodsActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalSpawningPods -and ($spawningPodsActions.Count -ne 1 -or -not $spawningPodsCoverage)) {
    throw 'Original Spawning Pods did not produce exactly one matched card play.'
}
$mindsOfTheirOwnActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '809b4e83-cbd6-4b59-a263-d0ad76252066'
})
$mindsOfTheirOwnCoverage = -not $OriginalMindsOfTheirOwn -or @($mindsOfTheirOwnActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalMindsOfTheirOwn -and ($mindsOfTheirOwnActions.Count -ne 1 -or -not $mindsOfTheirOwnCoverage)) {
    throw 'Original Minds of Their Own did not produce exactly one matched card play.'
}
$metallurgyActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'bdfec381-a336-4b7d-b08a-c10c7ce231c0'
})
$metallurgyCoverage = -not $OriginalMetallurgy -or @($metallurgyActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalMetallurgy -and ($metallurgyActions.Count -ne 1 -or -not $metallurgyCoverage)) {
    throw 'Original Metallurgy did not produce exactly one matched card play.'
}
$fertileGroundActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '0c718572-ef91-4152-b6a9-0fdf907a9b06'
})
$fertileGroundCoverage = -not $OriginalFertileGround -or @($fertileGroundActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalFertileGround -and ($fertileGroundActions.Count -ne 1 -or -not $fertileGroundCoverage)) {
    throw 'Original Fertile Ground did not produce exactly one matched card play.'
}
$coverOfNightActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'e022d66a-f794-4ff9-95a6-b3cc53f49a27'
})
$coverOfNightCoverage = -not $OriginalCoverOfNight -or @($coverOfNightActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalCoverOfNight -and ($coverOfNightActions.Count -ne 1 -or -not $coverOfNightCoverage)) {
    throw 'Original Cover of Night did not produce exactly one matched card play.'
}
$waxenSpikeActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '8d291f9a-30a1-4a6d-8d9e-6dc2df4432d1'
})
$waxenSpikeCoverage = -not $OriginalWaxenSpike -or @($waxenSpikeActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalWaxenSpike -and ($waxenSpikeActions.Count -ne 1 -or -not $waxenSpikeCoverage)) {
    throw 'Original Waxen Spike did not produce exactly one matched X-cost card play.'
}
$impPressiveActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'adfdfdab-18cf-4f2e-8664-f33dd9251ba4'
})
$impPressiveCoverage = -not $OriginalImpPressive -or @($impPressiveActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalImpPressive -and ($impPressiveActions.Count -ne 1 -or -not $impPressiveCoverage)) {
    throw 'Original ImpPressive did not produce exactly one matched native Imp-sacrifice play.'
}
$tomeOfEvergrowthActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'e3774f6e-ae41-4563-97f8-ee0b0a475a62'
})
$tomeOfEvergrowthCoverage = -not $OriginalTomeOfEvergrowth -or @($tomeOfEvergrowthActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalTomeOfEvergrowth -and ($tomeOfEvergrowthActions.Count -ne 1 -or -not $tomeOfEvergrowthCoverage)) {
    throw 'Original Tome of Evergrowth did not produce exactly one matched ability-setting play.'
}
$tomeOfTheLostPathActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'e79f31b0-749a-4655-8af8-1fa226974edc'
})
$tomeOfTheLostPathCoverage = -not $OriginalTomeOfTheLostPath -or @($tomeOfTheLostPathActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalTomeOfTheLostPath -and ($tomeOfTheLostPathActions.Count -ne 1 -or -not $tomeOfTheLostPathCoverage)) {
    throw 'Original Tome of the Lost Path did not produce exactly one matched ability-setting play.'
}
$makeItRainActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '8a6ebb24-d5c1-430f-9332-1d3f43f47121'
})
$makeItRainCoverage = -not $OriginalMakeItRain -or @($makeItRainActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalMakeItRain -and ($makeItRainActions.Count -ne 1 -or -not $makeItRainCoverage)) {
    throw 'Original Make It Rain did not produce exactly one matched damage/reward play.'
}
$deathroarActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '73da2bc8-68a5-41b2-a639-754c2a98b6fd'
})
$deathroarCoverage = -not $OriginalDeathroar -or @($deathroarActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalDeathroar -and ($deathroarActions.Count -ne 1 -or -not $deathroarCoverage)) {
    throw 'Original Deathroar did not produce exactly one matched damage/status-transfer play.'
}
$secretIngredientActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'f4cf7469-4d84-40e9-94f6-6b743973f2ad'
})
$secretIngredientCoverage = -not $OriginalSecretIngredient -or @($secretIngredientActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -ge 1
if ($OriginalSecretIngredient -and ($secretIngredientActions.Count -lt 1 -or -not $secretIngredientCoverage)) {
    throw 'Original Secret Ingredient produced no matched original Mix play.'
}
$greenRecruitActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'c052c567-1e3c-4f36-a6cd-89b0648b9475'
})
$greenRecruitCoverage = -not $OriginalGreenRecruit -or @($greenRecruitActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalGreenRecruit -and ($greenRecruitActions.Count -ne 1 -or -not $greenRecruitCoverage)) {
    throw 'Original Green Recruit did not produce exactly one matched deployment.'
}
$primordiumActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '2e1b29f2-fbe8-47b9-8ef8-1bac4c1f1f65'
})
$primordiumCoverage = -not $OriginalPrimordium -or @($primordiumActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalPrimordium -and ($primordiumActions.Count -ne 1 -or -not $primordiumCoverage)) {
    throw 'Original Primordium did not produce exactly one matched deployment.'
}
$cheeryDeathcapActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq '97260e75-4e11-439e-8eda-cd961143fc12'
})
$cheeryDeathcapCoverage = -not $OriginalCheeryDeathcap -or @($cheeryDeathcapActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalCheeryDeathcap -and ($cheeryDeathcapActions.Count -ne 1 -or -not $cheeryDeathcapCoverage)) {
    throw 'Original Cheery Deathcap did not produce exactly one matched deployment.'
}
$enthusiasticFanActions = @($trace.Actions | Where-Object {
    $entry = $_
    $played = $entry.Before.Spawn.Train.Context.Cards.Hand | Where-Object InstanceId -EQ $entry.Action.CardInstanceId
    $played.DataId -eq 'adaaaa9d-56a9-4a5f-a347-ee71d4767df5'
})
$enthusiasticFanCoverage = -not $OriginalEnthusiasticFan -or @($enthusiasticFanActions | Where-Object {
    -not $_.Difference -and $_.Predicted.Supported
}).Count -eq 1
if ($OriginalEnthusiasticFan -and ($enthusiasticFanActions.Count -ne 1 -or -not $enthusiasticFanCoverage)) {
    throw 'Original Enthusiastic Fan did not produce exactly one matched deployment.'
}
if (-not $frostChannelingCoverage) { throw 'Original FrostChanneling did not combine cross-team poison stacks in a matched action.' }
if (-not $transferAbilityCoverage) { throw 'Native ability-user transfer did not buff its actor and spawner card in a matched action.' }
if (-not $damageByUnitsKilledCoverage) { throw 'Original Shardtail effect did not sacrifice an Imp and damage an enemy in a matched action.' }
if (-not $cardEffectKillCoverage) { throw 'Native CardEffectKill did not kill one enemy and one player unit in a full battle action.' }
if (-not $cardEffectKillSubtypeCoverage) { throw 'Native CardEffectKill did not kill a matching subtype target in a full battle action.' }
if (-not $cardRecursionCoverage) { throw 'Native WurmkinEtchings recursion did not restore the expected cards in a matched full battle action.' }
$result | ConvertTo-Json
if ($SettleDeathDissolves) {
    if (-not $trace.DeathDissolveSettlementEnabled -or $trace.Schema -ne $(if ($OriginalInstalledInfernoRooms) { 168 } elseif ($UnplayedCardTrigger) { 161 } elseif ($UnplayedCardEffects) { 163 } elseif ($OriginalBigDamageFromManyMorsels) { 169 } elseif ($OriginalFloorCapacityRelics) { 119 } elseif ($PyreResourceRefresh) { 118 } elseif ($OriginalResourceRelicBatch) { 117 } elseif ($OriginalLifecycleRelicBatch) { 115 } elseif ($TypedDraw) { 112 } elseif ($SpawnStatusRelicsClones) { 111 } elseif ($SpawnStatusRelics) { 110 } elseif ($IncantRelic) { 109 } elseif ($AbilityIncant) { 108 } elseif ($SettleCardAnimations) { 106 } else { 105 }) -or
        @($trace.DeathDissolveSettlements).Count -eq 0 -or
        @($trace.DeathDissolveSettlements | Where-Object { -not $_.Completed -or $_.PendingAfter -ne 0 -or $_.Error }).Count -ne 0 -or
        @($trace.DeathDissolveCallbacks | Where-Object { $_.Error }).Count -ne 0) {
        throw 'Native death-dissolve settlement is incomplete or failed.'
    }
}
if ($SettleCardAnimations) {
    if ($trace.Schema -ne $(if ($UnplayedCardTrigger) { 161 } elseif ($UnplayedCardEffects) { 163 } elseif ($OriginalBigDamageFromManyMorsels) { 169 } elseif ($OriginalFloorCapacityRelics) { 119 } elseif ($PyreResourceRefresh) { 118 } elseif ($OriginalResourceRelicBatch) { 117 } elseif ($OriginalLifecycleRelicBatch) { 115 } elseif ($TypedDraw) { 112 } elseif ($SpawnStatusRelicsClones) { 111 } elseif ($SpawnStatusRelics) { 110 } elseif ($IncantRelic) { 109 } elseif ($AbilityIncant) { 108 } else { 106 }) -or -not $trace.CardAnimationSettlement.Enabled -or
        $trace.CardAnimationSettlement.PreviewWaits -lt 0 -or $trace.CardAnimationSettlement.DecisionWaits -lt 0 -or
        $trace.CardAnimationSettlement.ScheduledMovements -le 0 -or $trace.CardAnimationSettlement.PendingMovements -ne 0) {
        throw 'Native card-animation settlement protocol is missing or invalid.'
    }
}
if ($CharacterRemoval) {
    $removalPath = Join-Path $profile 'character-removal-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $removalPath)) { throw 'Missing native character removal calibration.' }
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $removalArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($removalPath)
    try { $removal = $removalArchive.RootElement.ToObjectGraph() }
    finally { $removalArchive.Dispose() }
    if ($removal.Boundary -ne 'NativeCharacterRemovalApis' -or $removal.GameplaySuppressed -or
        @($removal.Errors).Count -ne 0 -or @($removal.Samples).Count -eq 0 -or
        @($removal.Samples | Where-Object { -not $_.Completed -or $null -ne $_.Difference }).Count -ne 0) {
        throw 'Native character removal API calibration is incomplete or differs.'
    }
}
if ($EnchantmentWorld) {
    $sourceOrderPath = Join-Path $profile 'enchantment-source-order-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $sourceOrderPath)) { throw 'Missing native enchantment source-order calibration.' }
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $sourceOrderArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($sourceOrderPath)
    try { $sourceOrderData = $sourceOrderArchive.RootElement.ToObjectGraph() }
    finally { $sourceOrderArchive.Dispose() }
    if ($sourceOrderData.Boundary -ne 'NativeManagerListCollection' -or $sourceOrderData.GameplaySuppressed -or
        @($sourceOrderData.Samples | Where-Object { $_.Label.StartsWith('sort-stress-') }).Count -ne 32 -or
        @($sourceOrderData.Samples | Where-Object { @($_.Positions.Team | Select-Object -Unique).Count -eq 2 }).Count -eq 0) {
        throw 'Native source-order both-team/sort-threshold coverage is incomplete.'
    }
    $enchantmentPath = Join-Path $profile 'enchantment-world-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $enchantmentPath)) { throw 'Missing native automatic aura world calibration.' }
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $enchantmentArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($enchantmentPath)
    try { $enchantment = $enchantmentArchive.RootElement.ToObjectGraph() }
    finally { $enchantmentArchive.Dispose() }
    if (-not $enchantment.LiveContextUnchanged -or $enchantment.Mismatches -ne 0 -or
        $enchantment.Boundary -ne 'AutomaticControlStatusAndQueue' -or $enchantment.StatusMutationsSuppressed -or
        -not $enchantment.ExternalPreviewPreparationsRecorded -or @($enchantment.Samples).Count -ne 32 -or
        @($enchantment.Samples | Where-Object Completed -NE $true).Count -gt 0 -or
        @($enchantment.Samples | Where-Object { $null -ne $_.Difference }).Count -gt 0) {
        throw 'Native automatic aura world status coverage is incomplete or differs.'
    }
}
if ($EnchantmentCombat) {
    $enchantmentPath = Join-Path $profile 'enchantment-combat-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $enchantmentPath)) { throw 'Missing native real-status enchantment combat calibration.' }
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $enchantmentArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($enchantmentPath)
    try { $enchantment = $enchantmentArchive.RootElement.ToObjectGraph() }
    finally { $enchantmentArchive.Dispose() }
    if (-not $enchantment.LiveContextUnchanged -or $enchantment.Mismatches -ne 0 -or
        $enchantment.Boundary -ne 'RealStatusAndDrainedQueue' -or $enchantment.StatusMutationsSuppressed -or
        -not $enchantment.ExternalPreviewPreparationsRecorded -or
        @($enchantment.Samples).Count -ne 41 -or @($enchantment.Samples | Where-Object Completed -NE $true).Count -gt 0 -or
        @($enchantment.Samples | Where-Object { $null -ne $_.Difference }).Count -gt 0) {
        throw 'Native real-status enchantment combat coverage is incomplete or differs.'
    }
}
if ($EnchantmentLifecycle) {
    $enchantmentPath = Join-Path $profile 'enchantment-lifecycle-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $enchantmentPath)) { throw 'Missing native enchantment lifecycle calibration.' }
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $enchantmentArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($enchantmentPath)
    try { $enchantment = $enchantmentArchive.RootElement.ToObjectGraph() }
    finally { $enchantmentArchive.Dispose() }
    if (-not $enchantment.LiveContextUnchanged -or $enchantment.Mismatches -ne 0 -or
        $enchantment.Boundary -ne 'StatusApiRequests' -or -not $enchantment.StatusMutationsSuppressed -or
        @($enchantment.Samples).Count -lt 1000 -or @($enchantment.Samples | Where-Object Completed -NE $true).Count -gt 0 -or
        @($enchantment.Samples | Where-Object { $null -ne $_.Difference }).Count -gt 0) {
        throw 'Native enchantment lifecycle coverage is incomplete or differs.'
    }
}
if ($HordeStats) {
    $hordePath = Join-Path $profile 'horde-stat-calibration.mt2f'
    if (-not (Test-Path -LiteralPath $hordePath)) { throw 'Missing native Horde numerical calibration.' }
    Add-Type -Path (Join-Path $workspace 'src\FixtureArchive\bin\Release\net8.0\FixtureArchive.dll')
    $hordeArchive = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read($hordePath)
    $horde = $hordeArchive.RootElement.ToObjectGraph()
    $hordeArchive.Dispose()
    if (-not $horde.LiveContextUnchanged -or $horde.Mismatches -ne 0 -or @($horde.Samples).Count -ne 560 -or @($horde.Casualties).Count -ne 175) {
        throw 'Native Horde numerical coverage is incomplete or differs.'
    }
}
if ($StatisticQueries) {
    $queryPath = Join-Path $profile 'statistic-query-calibration.json'
    if (-not (Test-Path -LiteralPath $queryPath)) { throw 'Missing native statistic-query calibration.' }
    $queryCalibration = Get-Content -LiteralPath $queryPath -Raw | ConvertFrom-Json
    if (-not $queryCalibration.LiveContextUnchanged -or @($queryCalibration.Batches).Count -ne 6 -or
        @($queryCalibration.Batches.Samples).Count -lt 500) { throw 'Native statistic-query coverage is incomplete.' }
}
if ($MonsterDamageStatistics) {
    Add-Type -Path (Join-Path $workspace 'src/FixtureArchive/bin/Release/net8.0/FixtureArchive.dll')
    $damageDocument = [MonsterTrain2Poju.Fixtures.FixtureDocument]::Read((Join-Path $profile 'monster-damage-statistics.mt2f'))
    try {
        $damageRoot = $damageDocument.RootElement
        if ($damageRoot.GetProperty('Boundary').GetString() -ne 'IsolatedNativeOnMonstersDamaged' -or
            -not $damageRoot.GetProperty('LiveContextUnchanged').GetBoolean() -or
            -not $damageRoot.GetProperty('BattleEndCountersZero').GetBoolean() -or
            @($damageRoot.GetProperty('Rows').EnumerateArray()).Count -ne 43 -or
            @($damageRoot.GetProperty('Queries').EnumerateArray()).Count -ne 6) { throw 'Incomplete monster damage statistics component.' }
    } finally { $damageDocument.Dispose() }
}
if ($StatisticOverflow) {
    $overflow = Get-Content -LiteralPath (Join-Path $profile 'statistic-overflow-calibration.json') -Raw | ConvertFrom-Json
    if (-not $overflow.LiveContextUnchanged -or @($overflow.Samples).Count -ne 65) { throw 'Native statistic-overflow coverage is incomplete.' }
    $zero = Get-Content -LiteralPath (Join-Path $profile 'statistic-zero-increment-calibration.json') -Raw | ConvertFrom-Json
    if (-not $zero.LiveContextUnchanged -or @($zero.Samples).Count -ne 48 -or
        @($zero.Samples | Where-Object DetachedSource -EQ $true).Count -ne 24 -or
        @($zero.Samples | Where-Object Amount -NE 0).Count -ne 0) { throw 'Native zero-increment coverage is incomplete.' }
}
if ($null -eq $trace.NativeWon -or $process.ExitCode -ne 0 -or -not $nativePassed -or -not $originalUnchanged -or -not $modifierCoverage -or -not $healingCoverage -or -not $onHealCoverage -or -not $roomSpellCoverage -or -not $damagePerHpCoverage -or -not $damagePerHpAbilityCoverage -or -not $damageOverflowCoverage -or -not $terminalSettled -or -not $terminalSpellCoverage -or
    -not $postKillCoverage -or -not $randomCoverage -or -not $randomStatusCoverage -or -not $crossRoomCoverage -or -not $attackCoverage -or -not $maxHealthCoverage -or -not $numericRangeCoverage -or -not $targetFilterCoverage -or -not $drawCoverage -or -not $handRemovalCoverage -or -not $randomDiscardCoverage -or -not $generationCoverage -or -not $permanentConsumeGenerationCoverage -or -not $scalingCoverage -or -not $statusScalingCoverage -or -not $unitUpgradeScalingCoverage -or -not $unitTriggerUpgradeCoverage -or -not $spawnTriggerCoverage -or -not $unitTurnBeginCoverage -or -not $teamTurnBeginCoverage -or -not $preHandDiscardCoverage -or -not $cloneUpgradeRefreshCoverage -or -not $preCombatCoverage -or -not $triggeredHealingCoverage -or -not $postCombatHealingCoverage -or -not $triggeredDamageCoverage -or -not $damageDeathQueueCoverage -or -not $terminalDeathDamageCoverage -or -not $hitKillCoverage -or -not $dyingUpgradeCoverage -or -not $attackTriggerCoverage -or -not $triggeredStatusCoverage -or -not $statusCallbackCoverage -or -not $energyCoverage -or -not $forgePointsCoverage -or -not $xCostCoverage -or -not $bonusDrawCoverage -or -not $capacityCoverage -or -not $directUpgradeCoverage -or -not $equipmentCoverage -or ($PermanentConsumeOverTemporary -and -not $modifierCoverage) -or $trace.CaptureFailures -ne 0 -or $trace.Mismatches -ne 0 -or $trace.Unsupported -ne 0 -or $trace.Pending -ne 0) {
    throw "Full battle differential probe failed; inspect $tracePath and $unityLog"
}
} finally {
    try {
        if ($PlayerAdvisor -and $playerCheckPlugin -and (Test-Path -LiteralPath $playerCheckPlugin)) {
            if ($process -and -not $process.HasExited) { $process.Kill(); $process.WaitForExit() }
            Move-Item -LiteralPath $playerCheckPlugin -Destination (Join-Path $profile 'player-plugin')
            foreach ($dependency in @('Model.dll', 'FixtureArchive.dll')) {
                Copy-Item -LiteralPath (Join-Path $pluginDir $dependency) -Destination (Join-Path $profile 'player-plugin')
            }
            if ($playerConfigPath -and (Test-Path -LiteralPath $playerConfigPath)) {
                Move-Item -LiteralPath $playerConfigPath -Destination (Join-Path $profile 'checked-player-advisor.cfg')
            }
            if ($playerConfigBackup -and (Test-Path -LiteralPath $playerConfigBackup)) { Move-Item -LiteralPath $playerConfigBackup -Destination $playerConfigPath }
        }
    } finally { $nativeWorkerLease.Dispose() }
}
# Persist acceptance only after every requested coverage check and cleanup
# succeeds. Long-running batches can recover this evidence without console logs.
[pscustomobject]@{
    Schema = 1
    Profile = $profile
    ExitCode = $process.ExitCode
    NativePassed = $nativePassed
    OriginalFilesUnchanged = $originalUnchanged
    CaptureFailures = $trace.CaptureFailures
    Mismatches = $trace.Mismatches
    Unsupported = $trace.Unsupported
    Pending = $trace.Pending
    NativeWon = $trace.NativeWon
    NextInputProfile = $nextInputProfile
    NativeSeconds = $nativeTimer.Elapsed.TotalSeconds
    TraceSha256 = (Get-FileHash -LiteralPath $tracePath -Algorithm SHA256).Hash.ToLowerInvariant()
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $profile 'native-accepted-summary.json') -Encoding utf8
