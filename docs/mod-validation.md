# Player Mod validation · 2026-10-28

2026-11-14: Steam is now game 2.3.1/build 26650011. Source builds and isolated
native smoke checks pass against the update; this work did not replace the
installed player payload. The installation evidence below predates the game
update and does not establish 2.3.1 player compatibility. See
[the current migration evidence](game-2.3.1.md).

The Windows Advisor built from `26b77878` passed Undo Turn again in an isolated original 2.3.1 profile. Independent replay matched the restored state and RNG, retired advice, and fresh publication. The runner verified the source checkpoint and installed game files after exit.
[Native run log](../results/windows-26b77878-advisor-undo.log)

On 2026-11-24 the separately built Windows Advisor rendered a partial forecast at the original
Endless Loop 2 deployment in an isolated profile. The observation recorded zero battle inputs and
unchanged battle state and RNG. In a second run the native game accepted one matching deployment.
The panel immediately showed the tentative next step and then retained the remaining 16 steps after
settlement. The total search count stayed at one.
[Deployment observation](../tests/compatibility/game-2.3.1/mechanics/endless-enemy-scaling/native-controlled-loop2-advisor.mt2f) ·
[Matching deployment](../tests/compatibility/game-2.3.1/mechanics/endless-enemy-scaling/native-controlled-loop2-advisor-handoff.mt2f)

A separate live run followed the published plan through six deployments and the first EndTurn.
The five scaled enemies and settled state matched the forecast. The Advisor published the exact
remaining ten steps on turn one with the original search count.
[First EndTurn](../tests/compatibility/game-2.3.1/mechanics/endless-enemy-scaling/native-controlled-loop2-advisor-first-end-turn.mt2f)

The Windows build also replayed 31 original inputs on the same isolated Ring 3 checkpoint.
It won with 76 Pyre health and matched all 24 paid actions and seven EndTurns. The release
journal kept Firebrand's explicit target as unit 2 with caster 3 on both uses. For both Savior
uses it recorded Fel as caster 2 and left the selected target empty. The diagnostic change
is in `369e5fc1`. The source battle is [the Ring 3 rolling archive](../tests/compatibility/game-2.3.1/mechanics/player-advisor-rolling/current-ring3.mt2f).

The Windows release Advisor also passed the original Restart Battle action at Covenant 0.
One paid deployment reached a separate publication. Restart retired that publication immediately
and restored the opening hand, combat state and RNG. The restored opening matched the original
publication with the preview copy allocator excluded. A fresh search supplied new advice.
[Restart observation](../tests/compatibility/game-2.3.1/mechanics/player-advisor-rolling/native-restart-restored-deployment.mt2f)

Original Undo Turn also passed in the first ordinary turn after a one-Ember deployment.
Undo removed one replay entry, retired the current advice immediately and restored the hand,
units and RNG. The comparison matched reconstructed cards by pile position and units by
physical position, then checked the remaining state fields and the newly published advice.
[Undo observation](../tests/compatibility/game-2.3.1/mechanics/player-advisor-rolling/native-undo-restored-first-turn.mt2f)

The original deployment confirmation was tested in an isolated Covenant 0 run where the champion
warning had yet to appear. Canceling the dialog kept the same published advice, search count and
exact battle state and RNG. The next End Turn produced one journal entry, retired the prior advice
and published a new verified decision on turn one. Independent replay matched the entire successor.
[End Turn observation](../tests/compatibility/game-2.3.1/mechanics/player-advisor-rolling/native-end-turn-confirmation.mt2f)

In a separate original placement test, the game rejected a unit drop on an enemy position.
The Advisor kept the published advice and search generation at rejection. The settled decision and
RNG matched the opening, with no additional search or recorded play. A legal paid deployment still
retired its prior advice in the native Restart Battle test.
[Rejected deployment observation](../tests/compatibility/game-2.3.1/mechanics/player-advisor-rolling/native-rejected-deployment.mt2f)

The Windows package at source `ff8da324` was tested using the three DLLs extracted from
the ZIP. The installed 2.3.1 build loaded the Advisor in an isolated profile, captured
the original deployment, and reproduced the archived Undo observation byte for byte.
`Check-SolverCompletion.ps1` passed after `45f11b7b` corrected the coverage index's
mixed-version input. The package uses BepInEx 5 Mono.
[Windows package](../results/mod-dist/PojuAdvisor-0.2.438-Windows-ff8da324.zip) ·
[Solver stage log](../results/solver-completion-release-45f11b7b.log)

The Windows package at source `393a6872` passed isolated 2.3.1 acceptance using the
three DLLs extracted from the ZIP. The original Spikedriver Factory prompt appeared,
cleared after confirmation, and reached a fresh publication. Independent replay
matched the paid successor and the next plan. The ZIP contains the three Advisor
DLLs, build metadata, and installation notes.
[Windows package](../results/mod-dist/PojuAdvisor-0.2.438-Windows-393a6872.zip) ·
[Native run log](../results/windows-393a6872-package-mix.log)

On 2026-11-21 the current Windows build completed a rolling player-advisor battle in an isolated
2.3.1 instance (seed 424242, one search worker, 1,000 ms per recommendation). The production
advisor published 27 recommendations. The driver sent 18 card plays and seven EndTurn inputs
through the game, won with 76 Pyre health, and matched all 25 native successors. Overlay
acceptance covered pending advice, history, and scrolling. Offline checks independently passed
the recorded plans, 16 branches, legal candidates, and serial/parallel replay.
The test used an isolated player profile. The installed Steam payload still has the earlier
acceptance record below, and manual gesture timing in the Steam session remains unverified.
The 54,804-byte binary and hash are registered under
`tests/compatibility/game-2.3.1/mechanics/player-advisor-rolling/`.

On 2026-11-23 the current Windows advisor won an isolated 2.3.1 battle with 73 Pyre health.
Two search workers, a three-turn horizon, and a 1,000 ms soft budget were configured. The
driver executed 19 card plays and seven EndTurns from the advisor. The 26 native successors
and published continuations replayed exactly. Their 449 card or skill candidates and 26
EndTurn successors passed with zero unsupported or truncated branches.
The driver exercised the panel in an isolated profile. Manual Steam interaction remains pending.
[Recorded battle](../tests/compatibility/game-2.3.1/mechanics/player-advisor-rolling/current-two-workers-rolling-win.mt2f)

The Windows build at `250e5a15` also passed the isolated rolling battle after
fixing recovery from a retired snapshot's preparation fault. It won with 73 Pyre
health, replayed all 26 decisions, and checked 449 card or skill successors and
26 EndTurn successors. The floor-browse driver switched floors seven times,
including during search, without starting another search. The fault itself was
exercised by the deterministic `--battle-advice-only` check.

The Windows build at `c82ebc12` passed the same isolated floor-browse and
rolling checks after removing one redundant hash of an already prepared
snapshot. The run verified 26 decisions and all 449 card or skill and 26
EndTurn successors. It won with 73 Pyre health and started no additional
search for seven floor changes. The run verifies compatibility of this change.
Its timing does not establish an end-to-end speedup.

The isolated 2.3.1 Ring 9 advisor now resolves units scheduled to appear later
in the plan. In the first expanded publication, the game supplied localized
names for all seven targets that previously appeared only as unit numbers.
The same battle reached native defeat after 15 plays and six EndTurns. All
21 advice decisions, 652 card or skill candidates and 21 EndTurn successors
passed independent replay.
The isolated [UI journal](../.probe-runs/full-battle-units-spells-and-junk-20261123-151305-7b2153a6/PojuAdvisor/diagnostics/advice.jsonl)
records the displayed names before the targets entered play.

Last documented Windows installation: 0.2.438, installed 2026-10-30 after an isolated
native player battle and focused continuation checks. The three installed DLL
hashes match the tested build; the prior 0.2.437 payload is retained at
`BepInEx/PojuBackups/FollowLatency-20261030-0.2.438/`. The game was stopped
for installation; real player-session loading and timing remain unverified.
See [tentative advice](tentative-advice.md) for measurements and boundaries.

Previous documented Windows installation:0.2.288, source`7873a29a`.
Installed at05:41 with67 protected save/config/other-mod files unchanged.
Sample25 Ring7 source052551-d5c5bb59 and independent normal replay
053440-668478dc win with actual10000ms/two-worker advice:59 inputs,
49 plays/10 EndTurns/Pyre46, full state/forecasts/RNG,19 train phases each
and four zero counters.58 normal events enter Ring8;131-file checkpoint
restores130 hashes. Seven actual default-budget native victory pairs form
one unchanged checkpoint chain.
Package`results/mod-dist/PojuAdvisor-0.2.288-Windows-20261028-054146.zip`,SHA256
`8DCD4C12345F7FDE061F8F1348F46B4918453E24D2BC66CE2552A25B04F37AEA`.
The three installed DLLs match both accepted native processes; backup/receipt:
`BepInEx/PojuBackups/RandomCampaign-20261028-054146/`.
The stopped real game loads288 next launch. Ring8's new Juice/Powerstone
combination is under isolated native calibration; no eight-battle clear yet.

Previous Windows installation:0.2.278, source`a9f3c3f1`.
Installed at03:40 with67 protected save/config/other-mod files unchanged.
Sample25 Underlegion/Pyreborne Ring6 wins with actual10000ms/two-worker advice:
57 inputs/46 plays/11 EndTurns,Pyre67. Source032535-b494124d and independent
normal replay033255-502a7bda match full state/forecasts/RNG,21 train phases
each and four zero counters.64 normal events heal20 and enter Ring7;127-file
checkpoint restores126 hashes. Six default-budget native victory pairs form
one unchanged checkpoint chain.
Package`results/mod-dist/PojuAdvisor-0.2.278-Windows-20261028-034041.zip`,SHA256
`53FBB603395B890608FFA6F8E86FE92F1EF198BEE367C231F3F2525FD1B86477`.
The installed DLLs match both accepted native processes; backup/receipt:
`BepInEx/PojuBackups/RandomCampaign-20261028-034041/`.
The stopped real game loads278 next launch. Ring7's new original upgrade room
modifier is under isolated calibration. There is no new eight-battle clear.

Previous Windows installation:0.2.273, source`3331413d`.
Installed at02:22 with67 protected save/config/other-mod files unchanged.
Sample25 Underlegion/Pyreborne Ring5 wins with actual10000ms/two-worker advice:
40 inputs/31 plays/nine EndTurns,Pyre79. Source021044-d25fb1db and independent
normal replay021620-947eb109 match full state/forecasts/RNG,17 train phases
each and four zero counters.39 normal events enter Ring6;123-file checkpoint
restores122 hashes. Five default-budget victory pairs form one native chain.
Package`results/mod-dist/PojuAdvisor-0.2.273-Windows-20261028-022202.zip`,SHA256
`E4A8A0784EDC7B19306FAD073DFE6C8ADD0D228AE6BDB259A1CBAC07AB6F9275`.
The three installed DLLs match both native processes; backup/receipt:
`BepInEx/PojuBackups/RandomCampaign-20261028-022202/`.
The stopped real game loads273 next launch. Ring6's initial background search
captures a missing-element exception and remains under diagnosis. This delivery
does not claim a new eight-battle clear, Mac build or full regression.

Previous Windows installation:0.2.267, source`92b4e5db`.
Installed at01:02 with67 protected save/config/other-mod files unchanged.
Sample25 Underlegion/Pyreborne Ring4 wins with actual10000ms/two-worker advice:
40 inputs/31 plays/nine EndTurns,Pyre89. Source004948-445f9184 and independent
normal replay005346-2f9e55de match full state/forecasts/RNG and four zero
counters.57 normal events enter Ring5;119-file checkpoint restores118 hashes.
Package`results/mod-dist/PojuAdvisor-0.2.267-Windows-20261028-010255.zip`,SHA256
`23E42DC19D6C9FF74971D595B5712C187F46E5E1293BA4BCD252AC2AE03D87DB`.
The three installed DLLs match both native processes; backup/receipt:
`BepInEx/PojuBackups/RandomCampaign-20261028-010255/`.
The stopped real game loads267 next launch. Four default-budget victories
are accepted; Ring5's enchantment preview discrepancy is under calibration.
No new eight-battle clear, Mac build or full regression is claimed.

Previous Windows installation:0.2.266, source`f5d1a1cd`.
Installed at00:42 with67 protected save/config/other-mod files unchanged.
Sample25 Underlegion/Pyreborne Ring3 wins with actual10000ms/two-worker advice:
43 inputs/34 plays/nine EndTurns,Pyre75. Source002815-a54c424c and independent
normal replay003330-98fa15f8 match full state/forecasts/RNG and four zero
counters.66 normal events enter Ring4;115-file checkpoint restores114 hashes.
Package`results/mod-dist/PojuAdvisor-0.2.266-Windows-20261028-004218.zip`,SHA256
`6822565BC52D2E4EBFA4902F967C56B02F7CEA5BB94EE235B4441AFBDBE77C67`.
The three installed DLLs match both native processes; backup/receipt:
`BepInEx/PojuBackups/RandomCampaign-20261028-004218/`.
The stopped real game loads266 next launch. Three default-budget victories
are accepted; Ring4's newly upgraded champion room aura is under calibration.
No new eight-battle clear, Mac build or full regression is claimed.

Previous Windows installation:0.2.263, source`b1b172f1`.
Installed at23:30 with67 protected save/config/other-mod files unchanged.
Sample25 Underlegion/Pyreborne Ring2 wins with actual10000ms/two-worker advice:
31 inputs/24 plays/seven EndTurns,Pyre80. Source232349-2d3e8d84 and independent
normal replay232559-38f3a537 match full state/forecasts/RNG and four zero
counters.61 normal events enter Ring3;111-file checkpoint restores110 hashes.
Package`results/mod-dist/PojuAdvisor-0.2.263-Windows-20261027-233027.zip`,SHA256
`252006A6F00A6EDDF48E7BE97D94C2BE9BA445F8EB33F4BCE40AFA90C50A0CC9`.
The three installed DLLs match both native processes; backup/receipt:
`BepInEx/PojuBackups/RandomCampaign-20261027-233027/`.
The stopped real game loads263 next launch. Later natural combinations remain
open; no Mac build or full regression was run.

Previous Windows installation:0.2.262, source`d1ca6fc9`.
Installed at23:14 with67 protected save/config/other-mod files unchanged.
The payload fixes physical treasure removal and wins sample25
Underlegion/Pyreborne Ring1 with actual10000ms/two-worker advice:
28 inputs/21 plays/seven EndTurns, Pyre80. Source230628-49787b6f and independent
normal replay230829-216572ae pass full state/forecasts/RNG and four zero counters.
47 normal events enter Ring2; the107-file checkpoint restores all106 hashes.
Package`results/mod-dist/PojuAdvisor-0.2.262-Windows-20261027-231422.zip`,SHA256
`D679FBCCB39421F5171702395DB4D2C0703EBF87CF26E5A1D823BE9CF33E94F4`.
All three installed DLL hashes match both accepted native processes; backup
and receipt:`BepInEx/PojuBackups/RandomCampaign-20261027-231422/`.
The stopped real game loads262 next launch. Later natural combinations remain
open; no Mac build or full regression was run.

Previous Windows installation:0.2.261, source`771b69b9`.
Installed at22:36 with67 protected save/config/other-mod files unchanged.
The exact payload wins sample24 Banished/Hellhorned Ring5 with actual10000ms/
two-worker advice:43 inputs/34 plays/nine EndTurns,Pyre76 with no Pyre damage.
Source222744-b45ff0e2 and independent replay223145-2dddfab1 match all complete
roots/successors/forecasts/RNG with four zero counters and966 mask contexts.
49 normal reward/map events heal to Pyre100 and create Ring6 save
06B90D3DA90CFC3ABB004E7C4488CAC7EBCE9E907CF15139B9059DAE55FB990C.
Package`results/mod-dist/PojuAdvisor-0.2.261-Windows-20261027-223625.zip`,SHA256
`FCD33D50B1EC6A2B64AEB27B83573B9BA5E1D68CF82DA1A7821E12E7FF8CAD27`.
All three installed DLL hashes match both native processes; the stopped real
game loads261 next launch. Backup/receipt:
`BepInEx/PojuBackups/RandomCampaign-20261027-223625/`.
Five consecutive default-budget victories are accepted. Later rings and native
eight-battle settlement remain open. No Mac build or full regression was run.

Previous Windows installation:0.2.260, source`b63bed54`.
Installed at22:02 with67 protected save/config/other-mod files unchanged.
The exact accepted payload wins sample24 Banished/Hellhorned Ring2 with
actual10000ms/two-worker advice:35 inputs/28 plays/seven EndTurns,Pyre80.
Source215231-5ef5c33f and independent normal-reward replay215531-ba3df3f7
match all complete roots/successors/forecasts/RNG, with four zero counters;
the source passes685 full mask contexts.51 normal events create Ring3 save
8B054327C739CC1EE41D809377DA8C9835927CCB09CEF2443E8260E5D4FB531C.
Package`results/mod-dist/PojuAdvisor-0.2.260-Windows-20261027-220208.zip`,SHA256
`5D8261C6772C11A97B1E0A6C600AF2D5F795D9967C3117D4C642382FEB15A8D1`.
All three DLL hashes match both accepted native processes. Previous DLLs
and receipt are under`BepInEx/PojuBackups/RandomCampaign-20261027-220208/`.
The real game was stopped; its next launch loads260. No Mac build was made.
Sample24 retains sample23's normally settled natural metagame and has four
accepted default-budget victories. Full default-budget campaign acceptance
remains open. Ring3 has41 inputs/Pyre56,1108 mask contexts and an independent
native pair;64 normal events enter Ring4. Ring4's46 inputs/Pyre76 have an
independent native pair and995 mask contexts;47 normal events enter Ring5.

Previous Windows installation:0.2.249, source`16fab624`.
Installed at19:49 with67 protected save/config/other-mod files unchanged.
The exact accepted payload wins sample23 Ring5 with actual10000ms/two-worker
advice:38inputs/29plays/9EndTurns,Pyre12. Independent normal-reward replay
matches every full root/successor/forecast/RNG and17 train phases per process,
with all four raw failure counters zero.63 normal events create Ring6 save
82C54A1DAB96252856C93C584A1AE585788AFF65D68C15A8FC0F0DCA542A8798.
Source193404-eae536e6 and replay194051-6f4415a9 bind the three installed hashes.
Package`results/mod-dist/PojuAdvisor-0.2.249-Windows-20261027-194910.zip`,SHA256
`36095F803B512CFE661C036F95ED205750475E092C3D1763900E99354C4FCC25`.
The real game was stopped. Next launch loads249. Previous DLLs and receipt
are under`BepInEx/PojuBackups/RandomCampaign-20261027-194910/`.
This includes reduced-cost triple Starstruck, its three original Conduit
contributors with TitanCurse, and Reanimate's completed terminal position.
Five default-budget native victory pairs now form one unchanged save chain,
retaining the prior completed profile's21 tracked values. Full eight-ring
default-budget acceptance remains open. Release250's isolated Cael creation
pair is source acceptance only and is not part of this installed payload.

Previous Windows installation:0.2.245, source`dae5fa35`.
Installed at18:37 with67 protected save/config/other-mod files unchanged.
The exact accepted three DLLs win sample23 Ring3 with actual10000ms/two-worker
advice:37inputs/28plays/9EndTurns,Pyre75. Independent normal-reward replay
matches every full root/successor/forecast/RNG and17 train phases per process,
with four zero counters.58 normal events create Ring4 save
8DDF1A2A36B7F3B0E32F1E964711EA3B327AC7BF2747FE49F2952AF9FFED3D7F.
Source182157-136dc51f and replay182617-be076140 bind the same payload hashes.
Package`results/mod-dist/PojuAdvisor-0.2.245-Windows-20261027-183739.zip`,SHA256
`817C4B459FCB80DBA77342961A85629B40DF7297EC085895A7004823CF28395B`.
The real game was stopped; isolated native workers use their copied payloads.
Next launch loads245. Previous DLLs and receipt are under
`BepInEx/PojuBackups/RandomCampaign-20261027-183739/`.
This adds241-245 trial-reward/consumed-curse Moon compatibility, triple-Juice
Starstruck and full-moon Dazed, mixed Arkion trigger relics, queued/fallback
unit copy-catalog capture and Green Recruit's remote preview retirement.
The first three default-budget victories form one accepted native save chain,
with the prior completed profile's21 tracked values retained. Ring4 continues
independent acceptance. No complete default-budget campaign is claimed.

Previous Windows installation:0.2.240, source`4804129a`.
Installed at17:23 with67 protected save/config/other-mod files unchanged.
The exact accepted three DLLs win sample23 Ring1 with actual10000ms/two-worker
advice:38inputs/31plays/7EndTurns,Pyre80. Independent normal-reward replay
matches every full root/successor/forecast/RNG and13 train phases per process,
with four zero counters.47 normal events create Ring2 save
5D5B91B8648A464B9F10BBCEBC4C89A49D9D71C6CAFF1434F288B14B2483C6FB.
Source171548-06d4bdca and replay171759-6302ac70 bind the same payload hashes.
Package`results/mod-dist/PojuAdvisor-0.2.240-Windows-20261027-172341.zip`,SHA256
`C6B58CC5896BDE32EF50670BD271BB58C48101BEB48CB6E3D849538BEE62455E`.
The real game was stopped; isolated native workers use their copied payloads.
Next launch loads240. Previous DLLs and receipt are under
`BepInEx/PojuBackups/RandomCampaign-20261027-172341/`.
This includes229-240 triple-Juice/Conduit/ChaosScepter/Consume, mixed Rage target,
paid outer-boss floor destruction, Burnout healing, Moon/Burnout-loss Rage and
retained hand-copy trait ordering, partial-horizon merge and upper-opening
portfolio, targeted damage, post-run setup audit and inherited troop-aura fixes.
The older branch has five default-budget accepted links and a verified Ring6
defeat; sample23 continues a retained metagame profile after Ring1. No complete
default-budget campaign or Mac build is claimed.

Previous Windows installation:0.2.210, source`85ee266c`.
Installed at10:00 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.210-Windows-20261027-100012.zip`,SHA256
`5c0d3fd00b9dfd0dfa468408f79ff0d5ae4553206c8a63fba47040e91daffb0d`.
The exact payload wins sample19 Ring5 with the actual10000ms/two-worker
player search:43inputs,35plays/8EndTurns,Pyre26. Independent normal reward
replay matches every full state/forecast/RNG, all15 train phases and four
zero counters. Normal39 reward/map events reach a distinct Ring6 checkpoint.
The completed unchanged pair receipt and exact payload hashes are reused.
All real and isolated games were stopped; next launch loads0.2.210. Previous
DLLs and receipt:`BepInEx/PojuBackups/RandomCampaign-20261027-100012/`.
This includes the final-eaten Unstable forecast fix; its47-input independent
native boundary pair and the actual-budget Ring6 defeat match the corrected
terminal forecast. This installation does not include release211 under
isolated coverage. No Mac build or additional campaign clear is claimed.

Previous Windows installation:0.2.209, source`1db960b1`.
Installed at09:20 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.209-Windows-20261027-092017.zip`,SHA256
`d203be5b4e0b29dc72e22e3e5ce8a5d77e16c612473c8bc5b0c3f407566c774d`.
The exact payload wins sample19 Ring5 using the actual10000ms/two-worker
player search:43inputs,35plays/8EndTurns,Pyre26. The independent normal reward
replay matches all full states/forecasts/RNG,15train phases per process and
four zero counters. Normal40reward/map events reach Ring6. Delivery reuses
the completed unchanged native pair receipt and identical payload hashes.
The real and isolated games were stopped before installation. Next launch
loads0.2.209; previous DLLs and receipt are backed up under
`BepInEx/PojuBackups/RandomCampaign-20261027-092017/`. No Mac build was made.
Three installed DLLs and their compiled provenance match the accepted pair.
This includes the calibrated Juice/Echo and Conduit combinations, ordered
ability draft choices, early summon capacity checks, forbidden-floor ability
filtering and fixed-attack equipment target strategy. Sample19 has five
accepted battles with refinements in Rings3/4; no full campaign clear is claimed.

Previous Windows installation:0.2.200, source`c8354352`.
Installed at07:15 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.200-Windows-20261027-071459.zip`,SHA256
`34b35511410d44cb1df6c448c08a9b36237d1ce0c1342e9f58cb788790485e37`.
The exact payload wins sample18 Ring7 with44inputs,35plays/9EndTurns,Pyre97
in two independent native processes. All17train phases, state/forecast/RNG and
four zero counters pass; normal43reward/map events reach Ring8. The receipt
reuses the exact completed pair and both prediction bindings, without reruns.
The real game was stopped; next launch loads0.2.200. Previous DLLs and receipt:
`BepInEx/PojuBackups/RandomCampaign-20261027-071459/`. No Mac build was made.
This includes unbox/moon upgrades, inherent Juice/TitanCurse, exact null-source
sacrifice statistics, Echo Waxen Spike, MoreMass full-moon birth and living
unplaced summons' moon changes. Three installed DLL hashes and compiled
provenance match. Ring7 is an offline refined win; first six use the actual
default budget. Ring8 continues; no new campaign clear is claimed.

Source0.2.201 also removes the stale hardcoded plugin version0.2.164. The
BepInEx attribute and POJU-READY log constant now come from the project's
Version property through a generated intermediate source file. Release build
and assembly metadata inspection confirm0.2.201/0.2.201.0 agree. This display
fix is included in the accepted0.2.209 Windows installation above.

Previous Windows installation:0.2.190, source`ffcfbeb7`.
Installed at05:09 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.190-Windows-20261027-050955.zip`,SHA256
`3407bf6675a61e99b6cbc646de11ca22858a5286296c4e9a667eea3b05d92763`.
The exact payload wins sample18 Ring5 with31inputs,24plays/7EndTurns,Pyre100
and four zero failure counters. Independent frozen native replay matches every
state/forecast/RNG and progresses normally through61reward/map events.
The three installed DLLs,compiled provenance and package were verified using
the completed receipt, without repeating either native battle. The real game
was stopped; next launch loads0.2.190. Previous DLLs and receipt:
`BepInEx/PojuBackups/RandomCampaign-20261027-050955/`. No Mac build was made.
This adds calibrated double Juice and its TitanCurse cost upgrade, Fragile
full-moon birth, and stable room-upgrade provenance on retained dead units.
Sample18 has five accepted default-budget battles; this is not a campaign clear.

Previous Windows installation:0.2.186, source`8fdc8223`.
Installed at04:32 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.186-Windows-20261027-043224.zip`,SHA256
`c424db4c830d758a02a1545d48cdfc6ec06998b0f451e564167bdbf0a157c288`.
The exact payload wins sample18 Ring3 with45inputs,36plays/9EndTurns,Pyre80,
17train stages and four zero failure counters. Independent frozen native replay
matches all states/forecasts/RNG and advances normally through67events.
The three installed DLLs,compiled provenance and package were verified. The
real game was stopped; next launch loads0.2.186. Previous DLLs and receipt:
`BepInEx/PojuBackups/RandomCampaign-20261027-043224/`. No Mac build was made.
This includes the accepted ability-cache continuation, Untouchable room/front
relic fixes, Stasis shatter, triple Juice and TitanCurse cost combination.
Sample18 has three accepted battles; this is not a campaign clear.

Previous Windows installation:0.2.175, source`7ab8b50c6b8538fdf527a78a58f099304758c7d6`.
Installed at02:21 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.175-Windows-20261027-022154.zip`,SHA256
`dc5acdbdbe6f3aa6e2b16790ab997bb185079704029b2791c80fd689733a1e1e`.
The exact payload wins sample16 Ring5 with34inputs,27plays/7EndTurns,Pyre97,
14train stages and four zero failure counters. Independent frozen native replay
matches all states/forecasts/RNG and advances normally through39events.
The three installed DLLs,compiled provenance and package were verified. The
real game was stopped; next launch loads0.2.175. Previous DLLs and receipt:
`BepInEx/PojuBackups/RandomCampaign-20261027-022154/`. No Mac build was made.
This includes read-only future skill presentation and the previously accepted
Sentient/Conduit fixes. The five-ring uninterrupted
default-budget native checkpoint chain passes; this is not a campaign clear.

Previous Windows installation:0.2.173, source`2827d732bb75e93efaf414b644f78b0cb6319e34`.
Installed at01:50 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.173-Windows-20261027-015012.zip`,SHA256
`933032878d1aed3592823e3b3055dcd277445951024b4bc22b4a0a065dcb7639`.
The exact payload wins sample16 Ring2 with31inputs,26plays/5EndTurns,Pyre80,
9train stages and four zero failure counters. Independent frozen native replay
matches all states/forecasts/RNG and advances normally through50events.
All gameplay publications reuse the winning route; the former generation55
restart now retains its seven-input suffix with SearchMs0. All four searches
belong to initial planning and the explicit pause/hide/refresh acceptance test,
including its cancelled worker. No unexpected new-search capture was emitted.
The three installed DLLs,compiled provenance and package were verified. The
real game was stopped; next launch loads0.2.173. Previous DLLs and receipt:
`BepInEx/PojuBackups/RandomCampaign-20261027-015012/`. No Mac build was made.
This includes the Arkion full-moon birth repair. The second-tier Sentient fix
is separately under0.2.174 acceptance and is not in this installed payload.

Previous Windows installation:0.2.171, source`8f0c3a2400af2a3019250c8dfda17d16afb2608d`.
Installed at01:25 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.171-Windows-20261027-012536.zip`,SHA256
`2a85735417c0785865425434a67033639dfd13c939e54a573d22031582d65ab9`.
The exact payload wins sample16 Ring2 in the actual10000ms/two-worker source
and independent native replay:26inputs,21plays/5EndTurns,Pyre80,9train stages,
full state/forecast/RNG identity and four zero failure counters.52normal events
reach Ring3. The first EndTurn retains its winning suffix without another search.
One later automatic search remains under investigation; this does not establish
zero searches throughout a battle. All three installed DLLs,compiled provenance
and package were verified. The real game was stopped; next launch loads0.2.171.
Receipt and previous DLLs: `BepInEx/PojuBackups/RandomCampaign-20261027-012536/`.
No Mac package was built. Ring3 exposes an uncalibrated Arkion moon-birth
signature, not a completed battle or full default campaign clear.

Previous Windows installation:0.2.169, source`b67b653f`.
Installed at00:51 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.169-Windows-20261027-005138.zip`,SHA256
`8992e1c0459562c7bef2696b895aa805d47be3f4cd1b0219ba03d2f278e5fad0`.
The exact installed payload wins sample16 Ring1 in the actual10000ms/two-worker
source and independent frozen native process:26inputs,21plays/5EndTurns,
9train stages,full state/draw/forecast/RNG identity and four zero failure counters.
52normal reward/map events reach Ring2. This includes the sweep preview fix,
outer-boss attachment birth,guarded candidate ranking and original Sentient
draw-upgrade birth. All three installed DLLs,compiled provenance and zip
contents were verified. The real game was stopped; its next launch loads0.2.169.
Receipt and previous DLLs are under
`BepInEx/PojuBackups/RandomCampaign-20261027-005138/installation.json` and`previous/`.
No Mac package was built. Sample16 Ring2 exposes a separate stale-advice
counterexample under investigation; no full default campaign clear is claimed.

Previous Windows installation:0.2.166, source`9c319202624b903501415aa2a63c499172b57c05`.
Installed at00:20 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.166-Windows-20261027-002023.zip`,SHA256
`b4558e47f5b013039c76c395d8e85231afbadebbf20fac7e9c98bc614f3c3ca9`.
The exact installed payload wins sample15 Ring2 in an actual10000ms/two-worker
source and independent frozen native process:27inputs,22plays/5EndTurns,Pyre80,
9train phases,full state/forecast/RNG identity and four zero failure counters.
42normal reward/map events reach Ring3. The completed native pair and payload
hashes supply installation acceptance. Receipt and previous DLLs are under
`BepInEx/PojuBackups/RandomCampaign-20261027-002023/installation.json` and`previous/`.
All three installed DLLs,compiled provenance and zip contents were verified.
The real game was stopped; its next launch loads0.2.166. No Mac package built.
This repairs queued attack effects after lethal sweep preview cancellation;
the25-input native component pair and older related signatures pass. Ring3
and sample16 exposed separate open counterexamples, recorded in
[remaining goals](remaining-goals.md); no full default campaign clear is claimed.

Previous Windows installation:0.2.165, clean source`e1a8af9093d1f4bba8eb3a0c8d1c08bde53aa351`.
Installed at23:29 with67 protected save/config/other-mod files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.165-Windows-20261026-232914.zip`,SHA256
`91228f3bc45a6761f8b98c735105053967025049933034e6c69b7ccd6ae50146`.
The exact installed payload wins the fourteenth sample's fifth ring in an actual
10000ms/two-worker source and an independent frozen native process:41inputs,
32plays/9EndTurns,Pyre71,17train phases,identical full states/forecasts/RNG and
all four failure counters zero.39normal reward/map events reach Ring6. Curated
source/replay hashes are`5759ff025e710cacff2f903cbae3d4198a223110214185a05c39319c928d59b1`
and`f6784caf75fd80cda2257790e9757af33e948cdcc2e33a070bbc1bf7e437ba52`.
The installation reuses these unchanged accepted archives and payload hashes;
it does not repeat their completed battle/pair checks. Receipt and previous DLLs:
`BepInEx/PojuBackups/RandomCampaign-20261026-232914/installation.json` and`previous/`.
All three installed hashes,compiled provenance and package hash were rechecked.
The real game was stopped; its next launch loads0.2.165. No Mac package built.

This release includes the troop/enchantment write-world and dead-cache preview
birth repairs.24/29-input independent native pairs,older troop death/movement
controls and1958curated archive hashes/registrations pass. The improved Ring6
55-input native loss also matches92room/22train phases and380complete contexts,
but leaves395/370bossHP; it is not a win or campaign clear. Offline retained
card-instance targeting is separately verified and does not change live advice
execution. Current strategy gaps remain in[remaining goals](remaining-goals.md).

Previous Windows installation:0.2.151, clean source`6e98e952facd84d49e5c1bd11b8e4ebc39c907ca`.
Installed at19:21 with67 protected files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.151-Windows-20261026-192121.zip`,SHA256
`7dfba647258f5c7d1546b80b6d708e5fea4ab6c4525d76eb5a50c4ba72e0689a`.
The fifth-ring actual10000ms/two-worker40-input independent native pair below
supplies release acceptance,Pyre73. Ring6 and campaign completion remain pending.
No Mac package built.

Previous Windows installation:0.2.150, clean source`2ce22af82c3aeded04bf88d7c44cee53a273f584`.
Installed at19:00 with67 protected files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.150-Windows-20261026-190001.zip`,SHA256
`2302fb1d19f53d5e30a42e06cd40a3544dce7a210e537fc7979b460c58f8c9bd`.
The fourth-ring actual10000ms/two-worker39-input independent native pair below
supplies release acceptance,Pyre74. Ring5 and campaign completion remain pending.
No Mac package built.

Previous Windows installation:0.2.149, clean source`b805b05cceff90c98a05399069d006c35d8a0dea`.
Installed at18:45 with67 protected files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.149-Windows-20261026-184524.zip`,SHA256
`16637852c231a6002acb32fed0ddbc21439c6bb49ce02cb738055c8462a065b1`.
The third-ring offline refinement below supplies the independent native release
pair; it does not count as actual-default-budget acceptance. No Mac package built.

Previous Windows installation:0.2.143, clean source`858c2ca728de6aa58eb0f9f1d1028cafa919538c`.
Installed at17:42 with67 protected files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.143-Windows-20261026-174215.zip`,SHA256
`4d5dd4580f64d47040accebbbeb8dc0042ade060cbb9bd3ceec0d99c67b4da23`.
The fourteenth Underlegion/LunaCoven sample's second battle now passes actual
10000ms/two-worker advice and independent native replay:26 inputs,47 room stages,
9 train stages,identical complete states/forecasts/RNG and four zero failure counters.
Player birth identities,room-death preview ownership and terminal coroutine planes
are calibrated. The independent reward driver cancels an unselectable heavy-crystal
choice,selects the eligible light-crystal upgrade through normal UI,and reaches Ring3.
The two-battle continuous chain and16-file checkpoint restore(15 payloads) pass.
Development0.2.144-147 now has independent native pairs for the rank-two champion
deployment(1 input),full-moon outer-boss birth(2),TitanCurse preview(6),and the null
boss artifact during moon hand refresh(11). The last pair also confirms the real
unplayed curse upgrades twelve spells. At0.2.147 Ring3 reached25 inputs before a
newborn Funguy's moon/conduit registration order differed. Development0.2.148
corrects this order; its25-input independent native pair,older moon-upgrade control
and26-input prior room-death pair pass. Actual10000ms/two-worker Ring3 then completes
34 inputs(25plays/9EndTurns),18 train stages,identical complete states/forecasts/RNG
and four zero failure counters, but loses with206 bossHP. The native loss is preserved
for strategy work. Development0.2.149 also skips the original Soul Savior preview
copy effect; the older combined curse/copy fixture passes7turns/11plays and full
state checks. Fresh native control also passes14 train stages and the complete
policy chain,Pyre57 with all four failure counters zero. A34-input offline refinement
of Ring3 now wins in independent native processes:25plays/9EndTurns,Pyre32,18 train
stages and identical full states/forecasts/RNG. Both native traces bind the exact
frozen prediction.58 normal reward events reach Ring4; the mixed three-ring chain
and20-file checkpoint restore(19payloads)pass. Development0.2.150 calibrates the
original BossEmber moon-refresh boundary with a3-input independent native pair;
the older null-boss moon control passes. Actual10000ms/two-worker Ring4 wins in
independent native processes:39inputs/30plays/9EndTurns,Pyre74,18train stages and
identical full states/forecasts/RNG,four zero failure counters.57normal reward
events reach Ring5; the mixed four-ring chain and24-file checkpoint restore
(23payloads)pass. Development151 calibrates the Ring5 Moonbeam application/Consume/
copy combination through separate deployment and7-input independent native pairs.
The latter naturally draws turn4 Moonbeam,casts atX4 with inherited+20 magic,
then casts/purges itsX0 replacement copy. Full successors/RNG and four immutable
copy branches match. Original Moonbeam X0/1/3,intrinsic WurmkinSpike copy,and
BossEmber moon controls pass. Actual10000ms/two-worker Ring5 now wins in both
independent native processes:40inputs/31plays/9EndTurns,Pyre73,17train stages,
identical full states/forecasts/RNG and four zero failure counters.39normal
reward events reach Ring6; the mixed five-ring chain and28-file checkpoint
restore(27payloads)pass. Ring6 is being evaluated; see
[Moonbeam evidence](../tests/fixtures/notes/cards/moonbeam-copy.md).
The installation mentioned in this historical record was0.2.143; current151 is above.
No default-budget campaign clear is claimed.
No Mac package was built. See[terminal capture evidence](../tests/fixtures/notes/combat/terminal-coroutine-planes.md).

Previous Windows installation:0.2.138, clean source`0c4432af9c28b5c27f7df6295fe17ab6d461087e`.
Installed at16:44 with67 protected files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.138-Windows-20261026-164434.zip`,SHA256
`40c4725b471002ae16a9f7f8cbc2df6180bd9d572a17d3f4f5837c8122088c87`.
The fourteenth Underlegion/LunaCoven sample's first battle passes actual10000ms
advice and independent native replay:23 inputs/18plays/5EndTurns,Pyre80 with no
damage,9 train stages,identical complete states/forecasts/RNG and four zero failure
counters. Resumed moon capture now reads the explicit player-advisor setting in
the separate probe assembly. The original23 unsupported inputs are retained;
the live player's plan and forecasts remain identical. Equal-score losses now
include pending/live boss progress without changing the win/Pyre objective.
Ring2 exposes an Infectory preview identity mismatch at input12 and is not accepted.
No default-budget campaign clear is claimed. No Mac package was built.

Previous Windows installation:0.2.137, clean source`0716af6f6ac32c21248d15aa519e51de07765433`.
The thirteenth sample's sixth battle again passes independent native processes:
58 frozen inputs,47 plays,11 EndTurns,Pyre56 with no damage,21 train stages,
identical complete states/forecasts/RNG and four zero failure counters.
Versions129–137 include empty-teammate copy gating, original Fracture recasts,
X room-status target ranking, consumed/retained JustCause copies, intrinsic consumed
EchoInfusion, Corrupt Bloodsuit equipment, consumed Challenge recasts and Echoes
of the Past corruption snapshots. Each mechanism has focused native pairs.
Both policy seeds also rank corruption-scaled upgrades by their actual target gain.
Installed at15:58 with67 protected files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.137-Windows-20261026-155829.zip`,SHA256
`ac49dde8109ab5983052e0095e19f9142bba8fa115cbdc164162670e98435150`.
The mixed six-ring chain and32-file Ring7 checkpoint restore pass. Actual10000ms
Ring7 advice completes40 inputs without model discrepancies but loses; that trace
is curated. A60-input offline route reduces Rax to372 HP and still loses. No
default-budget campaign clear is claimed. No Mac package was built.

Previous Windows installation:0.2.128, clean source`0d0456bfc5a421f67f68be3435bb80c7d78c3adf`.
The thirteenth sample's sixth battle passes independent native processes with
58 frozen inputs,47 plays,11 EndTurns,Pyre56 and no damage,21 train stages,
identical complete states/forecasts/RNG and four zero failure counters.
Versions123–128 include spent-relic gating, normal player birth catalog capture,
unobserved preview-birth identity cleanup, intrinsic zero-energy X candidates,
original LiquidCourage Consume recasts and terminal companion outside-slot cleanup.
Their focused native calibrations pass. The mixed six-ring chain and32-file
Ring7 checkpoint restore pass; actual10000ms Ring7 advice is running.
Installed at13:33 with67 protected files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.128-Windows-20261026-133352.zip`,SHA256
`d1c1eb3cab9ba3d8e829c1a7777835816c45a8bf5b0d15144fb4b6c5b826d8d1`.
Delivery reuses unchanged completed pair, plan-binding and payload evidence.
This sixth-battle victory is an offline refinement; the separate0.2.127 default
61-input defeat remains curated. No default-budget campaign clearance is claimed.

Previous Windows installation:0.2.122, committed source`3b9ca2e58093a35729c64401086afa670bf0a09f`.
The thirteenth Banished/Wurmkin sample's fifth battle passes34 frozen inputs,
25 plays,9 EndTurns,Pyre56 and17 train stages in independent native processes.
Every root,successor,forecast and RNG matches,with four zero failure counters.
Versions120–122 fix Holdover private recasts and the original intrinsic WurmkinSpike
copy signature/trait installation; their19-input and8-input native component pairs
pass. This is an offline refined victory, not default-budget clearance.
Installed at12:13 with67 protected files unchanged. Package
`results/mod-dist/PojuAdvisor-0.2.122-Windows-20261026-121325.zip`,SHA256
`84c50c81ebdd2c6812540ee7313004560e8b07d23d480a62da919237407c7f95`.
The sixth battle completes55 actual default inputs and22 train stages without
model discrepancy, but loses; that counterexample remains curated.

Previous Windows installation:0.2.119, committed source`e1556f821734f618b3016778db29f9c5daa4cb8e`.
The exact payload passes the thirteenth random Banished/Wurmkin sample's fourth battle
with actual10000ms/two-worker advice and independent native replay:37 inputs,29 plays,
8 EndTurns,Pyre56 and15 train stages per process. Every root,successor,forecast and
RNG matches,with all four failure counters zero. The completed pair receipt is reused
only after rechecking archive and three DLL hashes. Versions118/119 fix copied JustCause
position/statistics and multi-slot teleport order; their13/19-input native component
pairs also pass. The fifth default battle is a36-input native defeat with no model
discrepancy; this release does not claim universal campaign wins.

Previous release0.2.117 passes the twelfth random Hellhorned/LazarusLeague sample's
final battle in independent native processes:85 frozen inputs,74 plays,11 EndTurns,
Pyre79 and21 train stages per process. Every root,successor,forecast and RNG matches;
all four failure counters are zero. Source`20261026-105617-6c66109e` and replay
`campaign-ring9-20261026-110355-15e48a48` bind the installed DLL hashes to the clean
committed build. The game records an eight-win Standard settlement and the complete
44-file checkpoint restores. The last three battles use offline refinement;
this is not an all-default-budget clearance. Versions115–117 fix post-battle reward
scope, old Sacrifice attribution after revival and nested retaliation/removal order.

Versions0.2.113/114 avoid simulating lower-ranked complex selections after a
legal seed input and reuse exact observed unaffordable-card rejections in
one immutable decision/room. Across74/82 real decision states, simulations
fall1156→957/1246→1012 with identical inputs and complete successors/RNG.
Changed-energy,ability/spawn-point bypass and full-frontier controls pass.
These counts do not imply equivalent wall-time savings or default-budget
campaign clearance; both actual ring6/7 defeats remain archived.

Version0.2.111 preserves the native BattleTest stream across effect legality
queries, including hand highlights, pre-play validation and standalone
pre-effect validation. Composite queries keep their internal random sequence;
original query results, exceptions and the live Battle stream are retained.
The original21/25-input counterexamples and independent passive traces remain
archived. The final guard passes25 paired native inputs, complete state,
forecast/RNG and eight immutable branches per process. The eleventh sample's
Pyre21 final entry now completes32 actual default inputs without a model
discrepancy, but loses. This is a strategy limitation, not a native win.

Installed at2026-10-26T11:35:17+08:00, with67 protected files unchanged.
Package:`results/mod-dist/PojuAdvisor-0.2.119-Windows-20261026-113515.zip`,
SHA256`4351841c9bee47f5cf1e034e2f0fda2a4488ab57a47a889c951ef2ecdf95ad99`.
Installed DLL SHA256 values:

- Advisor:`91050ce8f48faa45312e309c348119fee14d6b73dd8ad6ce7427fd06716aa262`
- Model:`185bd57156e28b70d0b004606def491017e64061b65c988f3d56dd2b788f2eac`
- FixtureArchive:`6cf63e2cdbfc0ad81593b8ef44c5cf971c7546b2c8cfb8645c95ed52de7dc08b`

Since0.2.84 the payload includes native-calibrated equipment Etch, returned
Permafrost draw callbacks, preview-born aura cleanup/mode and direct boss
Pyre-entry attachment ordering. The last correction passes52 unchanged
native inputs in independent processes. The tenth sample's first five actual
default battles and the ninth sample's mixed eight battles have passed
their continuous chains. The ninth sample reaches a native eight-win Standard
settlement: its final48-input offline-refined pair wins at Pyre1, and the
44-file completed-run archive restores with all43 payload hashes verified.
Its last three battles use offline refinement; an all-default-budget full
random clear remains unaccepted. The remote companion-roster stage
snapshot difference is fixed in0.2.95:98 room stages,22 train phases and52
inputs match independent native processes. Version0.2.96 adds calibrated
Small Box/expensive-card relic ordering and preserves copied temporary
upgrades:30 paired native inputs and focused box/Conduit/relic controls pass.
Ring6 now wins natively with54 actual/default inputs,Pyre2,and separately
with66 offline-refined inputs,Pyre82. Both normal-reward independent replays
pass. The six-battle default and mixed checkpoint chains are independently
verified. Version0.2.97 calibrates the merchant AddWurmScaleDamage birth rule
and positive-corruption attack getters. Ring7's two actual default66-input
defeats remain archived. Its54-input refined native pair passes the continuous
first-seven mixed checkpoint chain and normal progression to Ring8.
The0.2.98 code additionally fixes a removed character's stale queued Sentry
target:11-input independent native component pair and focused Sentry/binding
checks pass.
Version0.2.99 also corrects dying-enchanter updates after character Slay/hit
callbacks. The31-input independent native pair preserves the original extra
sword-growth counterexample; complete state/RNG,parallel parents and focused
Sentry,binding,enchantment-world/combat regressions pass. The original Ring8
checkpoint's actual0.2.99 advice finishes in a41-input defeat with all four
failure counters zero. Version0.2.100 requires the champion to survive both
the shift ability and its tank-restoring follow-up card in the tactical seed.
The native45/15/dead counterexample,three deployment preferences,legal branch
retention and safe54-input Fragile victory controls pass. Version0.2.101 also
prefers effective damage to a cast entirely blocked by shields. Its eight-input
native pair and all-shielded/mixed-effect controls pass. The same Ring8 entry
still loses with actual default advice:40 inputs on0.2.100 and31 inputs on
0.2.101,with zero capture/mismatch/unsupported/pending counters. These local
decisions do not establish better campaign results or a complete victory.
Version0.2.102 also calibrates cached Small Box copyability, permanent
CopyOnPlay installation and new spell damage-query ownership. All25 inputs
match independent native processes; eight immutable branches, missing-source
guards and focused box/Conduit/copy/relic/shield-target regressions pass.
See[boxed copy traits](../tests/fixtures/notes/combat/boxed-copy-trait.md).
Version0.2.103 calibrates Corrupt Exile's Diadem before equipment replacement:
32 identical inputs in independent native processes,corruption5->6,max4,
energy4->3 and size3->1. Complete state/RNG,eight immutable branches,eight
signature guards and prior Corrupt equipment/room-attachment pairs pass.
Version0.2.104 calibrates merchant Juice on MagicJuice. The original global
deployment refusal is preserved;14 paired native inputs confirm spell
weakness2->4 on three enemies, zero cost, Consume and12 source-attributed
status stacks. Eight immutable branches,ten signature guards and prior Juice
pairs pass. The full fifth battle also contains an actual upgraded cast.
The eleventh sample's six-battle default-budget continuous chain passes.
Version0.2.105's recipient-based room-debuff ordering passes focused native,
filter/immunity and existing target controls; its full default sixth-battle
qualification passes. Version0.2.106 calibrates merchant Juice on UnnamedTome
in15 paired native inputs. Version0.2.107 closes Consume-relic Tower callback
targeting and preview statistic-query storage in22/35 paired native inputs.
Ring7's actual10000ms/two-worker36-input defeat now passes complete native
state,forecast,RNG and all four zero failure counters. This is a strategy
counterexample rather than a blocked model or seventh-battle victory.

Version0.2.109 recovers equipment ownership from the native primary list during
intermediate dying-owner snapshots, while preserving settled capture rules.
The eleventh sample's refined seventh-battle route passes two native processes:
36 inputs,Pyre3,complete state/forecast/RNG and zero failure counters. Its
actual default final battle still loses after15 inputs with zero failures.
Version0.2.110 calibrates unit-ability caster Duality and IgnoreDualism against
independent31-input native observations. The natural Covenant3 seventh battle
then completes55 actual default inputs with zero failures,but loses. These
results separate strategy limitations from the corrected capture/model gaps.

The installed three DLLs match both accepted native processes. All67 protected
save/config/other-mod files retain their hashes. The real game was stopped;
its next launch loads0.2.110. Backup/receipt:
`BepInEx/PojuBackups/RandomCampaign-20261026-072345/installation.json`.
Package:`results/mod-dist/PojuAdvisor-0.2.110-Windows-20261026-072345.zip`,SHA256
`1e27201deb5c93903d9885a65b2fde4443b0700748c996aa09162ff75d121b13`.
No Mac package or full regression was run. A full random clear at the default
search budget is still unaccepted; historical sections describe earlier installations.

Windows0.2.25 passes the original third-spell magic-power / moon spell
composition with a 15-boundary component, a 22-play complete controlled win,
and actual player / fresh frozen replay victories at Pyre80. All 19 player
inputs, complete forecasts, state and RNG match; 80 native hand callbacks and
three actual fivefold offsets per battle pass. The exact release payload is
retained in the accepted source profile. See
[composition acceptance](../tests/fixtures/notes/relics/moon-spell-threshold.md).

It also fixes retained preview-born actor mode outside temporary boss scopes.
The formerly failing pure case, complete shared pure suite, native aura world
and combat calibrations, Angel Duo Incant/Slay and sweep-preview stage replay
pass. See [retained actor evidence](../tests/fixtures/notes/combat/retained-preview-mode.md).
No full curated native regression or Mac package was built.

The exact accepted Windows0.2.25 DLLs are installed offline at
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/plugins/PojuAdvisor`.
All28 other loader/plugin/config files stay unchanged; F10 and10000ms are
preserved. Previous0.2.24 payload and installation receipt are recoverable at
`BepInEx/PojuBackups/MoonThreshold-20261025-021815`. The next launch loads0.2.25.
Exact hashes and ZIP are recorded in the composition acceptance above.

## Earlier Windows0.2.12 acceptance

Windows0.2.12 fixes panel clearing and scroll resets while verified steps advance,
including the native LoadingScreen work used by card/turn animations. Pending
text stays readable with a separate checking label; the session and fresh-root
publication checks remain mandatory. See [presentation acceptance](advisor-presentation.md).

The exact release player passes a focused isolated native run:21 cards, seven
EndTurns,28 decisions, a win with73 Pyre HP, all four failure counters zero and
protected originals unchanged.111 input notifications retain pending text;33
verified publications retain the view, including19 non-top scroll checks. Existing
floor/idle/pause/reset/plan controls pass. No full regression or Mac build ran.

Windows0.2.12 is installed at
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/plugins/PojuAdvisor`.
Build, accepted native payload and installed hashes match:

| DLL | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `dc9f3a4cd4d56393a79c11f476de6f292f19183c2f6d30b581bb942c5706d49f` |
| Model.dll | `6977070601007944571098831c2c0cd12149c0d487c765b5ab877ca1d1ca7f5c` |
| FixtureArchive.dll | `70039ab0903a651d988b8a5d431de511a5ace6b9fa532a729846ac3fbb59c4cf` |

All28 other loader/plugin/config files are unchanged, including F10,
WholeBattle=true, two workers and3000ms. The previous0.2.11 payload is backed up
outside plugins at `BepInEx/PojuBackups/ReadableAdvice-20261024-175202/previous`.
PID59976 keeps its original0.2.10 assembly with both the earlier Conduit fix and
the temporary presentation fix active. An unchanged-root live smoke check adds
zero searches, preserves native state/RNG and restores the view. Its observer
detached; neither the real game nor its save was restarted/autoplayed. The next
launch loads0.2.12 from disk.

## Earlier Windows0.2.11 acceptance

Windows0.2.11 fixes the live Conduit scrolling case missed by0.2.10's starter
acceptance. [Direct live debugging](live-scroll-debug.md) identifies temporary
card upgrades and Conduit tracker callbacks on selection; the model now proves
their complete transition before retaining advice. Seven native wheel inputs
in the user's existing game keep search count4 and generation6 unchanged,
with zero native purity/overlay failures. The full native fixture and eight-step
forecast replay pass with the exact installed production Model.dll. Existing
floor/cost/RNG and ordinary continuation controls pass; the catalog has1355
verified registrations. No full regression or Mac package was built.

Windows0.2.11 is installed at
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/plugins/PojuAdvisor`.
Build and installed hashes match:

| DLL | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `a3d8c1c63ed0c3932197cafa63665a7814b4833754a2096a13a5efdb8fa0e421` |
| Model.dll | `e184a5d19d088e496382c073d36a675b7fb57e2d150f231b0066ecef236a49a8` |
| FixtureArchive.dll | `fcb5c54d4c55fcb795011ddf5442b8270133f146625016fd3ffc210e49c4727b` |

All28 other loader/plugin/config files are unchanged, including F10 and search
settings. The exact previous0.2.10 payload is preserved at
`BepInEx/PojuBackups/LiveConduitScroll-20261024-173332/previous`, outside plugins.
PID59976 remains running with0.2.10 and the temporary selection fix already
active. Observation/command hooks are detached; the fix persists until exit.
The next launch loads0.2.11. No real game was restarted or autoplayed.

Windows0.2.10 retains verified ordinary/partial forecasts across EndTurn,
retains unchanged roots after cosmetic busy boundaries, and preserves current
advice/search during native floor scrolling. It coalesces wheel events for120ms
and caches up to eight strict calibrated roots per suffix. Full native state/RNG
capture and publication checks remain mandatory. See
[continuation behavior and evidence](advice-continuation.md) for reset/exhaustion
boundaries and the distinction between search and capture/replay work.

The real0.2.10 source and independent frozen process both win with73 Pyre HP
after19 plays/seven EndTurns. Every input, root, successor, forecast and RNG
matches, with all four failure counters zero and originals unchanged. There
are22 zero-search ordinary continuations, including four nonwinning EndTurns;
seven actual native wheel switches add no searches, including during search.
Two exhausted three-turn windows require new route searches. The focused
source disables whole-battle mode solely to exercise ordinary forecasts; the
installed whole-battle default remains enabled. Session, floor/cost/RNG,
50-step winning and seven-step losing-forecast controls pass. The catalog
passes1354 hashes/registrations; no full regression was run.

The earlier tested0.2.10 three-DLL payload was installed at
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/plugins/PojuAdvisor`.
Its build, native source, native frozen replay and then-installed hashes matched:

| DLL | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `ee045ddc1465880e226c058409bb2a1045034ea2b780923b2b0bc4b5b0c61555` |
| Model.dll | `3670ba2f3bdb9ed405bd86d4822833925c66a6a84acea4ca027df60dfcbf42e1` |
| FixtureArchive.dll | `acfe62897c6a5903d9ea0d7028ebc92af9d0c71bea47b1a693280c9d34550fab` |

All28 other loader/plugin/config files are unchanged, including F10,
WholeBattle=true, two workers and the3000ms budget. The previous0.2.9 payload
is preserved at `BepInEx/PojuBackups/CrossTurnScroll-20261024-171813/previous`,
outside the plugins tree. No real game was running at that installation.
Its next player launch loaded0.2.10. No user game was stopped or autoplayed
and no Mac package was built. The curated native pair is
`full-battle-player-cross-turn-scroll-{search,replay}.mt2f`.

Windows0.2.9 finishes the allocation/idle follow-up: per-key-session pooled
encoding buffers and builders, repeated string/scalar reuse, omitted player
played-room diagnostics and typed idle effect readers. One focused .NET8
20-root sample allocates86.65MB instead of498.40MB (82.6% less), takes452.0ms
instead of641.8ms and records5 instead of31 generation-zero collections. All12
frozen state keys and Unicode/scalar/concurrent-instance controls pass. These
are offline key measurements, not native allocation or FPS guarantees.

[Native capture optimization](capture-performance.md) in Windows0.2.8 reduces
warm capture from51.99ms to12.92ms in the same frozen native route (19 no-GC
samples each, approximately75%). Canonical decisions share one immutable global
context after discovering all rooms, reuse card projections only within that
context and omit retained development branch-mask/room-query history from the
player. Dynamic costs/upgrades and native state/RNG purity checks remain active.
The profiler itself remains absent from the player assembly.

The new0.2.9 real-player search/UI source and independent frozen process both win
with73 Pyre HP after21 plays/seven EndTurns, with all four failure counters
zero and originals unchanged. Every input, root, successor, forecast and RNG
matches, including fourteen native train phases per process. Seven floor
switches add no searches, settled idle adds no captures/publications/searches,
and all27 later inputs retain the winning continuation. Source publishes36 plans
with278 pure captures; frozen replay has57 pure captures, zero publications and
zero searches after pause. The curated pair is
`full-battle-player-performance-finish-{search,replay}.mt2f`; the focused checker,
previous0.2.8 capture pair and native cost/moon evidence are in the capture
report. Session/cancellation, floor browsing and50-step continuation checks pass.
Full native state/RNG capture and publication guards remain active; GC/JIT spikes
and long searches are still possible.

The earlier tested0.2.9 three-DLL payload was installed at
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/plugins/PojuAdvisor`.
Its build, isolated real-player acceptance and then-installed hashes matched:

| DLL | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `f4eaea7a837f9337cd900d95295093cf8ef2756da91000cb7c395accb3369f8b` |
| Model.dll | `5637d5c9f46300e6462dbd893fcf26a74c295363e1c975b401381319e53e9a8b` |
| FixtureArchive.dll | `79b96aef10d1caa61c910bd6c7f20a21f5e34dcc756c68d007e0e23582a7f315` |

That installation preserved all28 other loader/plugin/config files, including F10 and the
3,000ms budget. The previous0.2.8 payload is preserved outside the plugins tree
at `BepInEx/PojuBackups/PerfFinish-20261024-164444/previous`. A subsequent real
player launch confirmed0.2.9 in the loader and F10 UI logs. Its fixture catalog
passed1352 hashes/registrations without a full regression. Current0.2.10
installation and launch requirements are recorded above.

Windows 0.2.7 adds bounded whole-battle planning and a two-worker background
portfolio. Workers explore different deployment/policy seeds with independent
full-state keys and RNG, split a total256-node budget, and use the same3,000ms
deadline at below-normal priority. The caller never joins from Unity's thread.
The whole-battle no-card rollout supplies an early terminal witness; later
winning seeds remain candidates while the remaining budget seeks higher final
Pyre HP. Partial forecasts remain explicitly distinguished from terminal ones.
`MaxSteps` bounds all actions and EndTurns in one route (default256), including
looping/endless states, without disabling the existing per-turn/action limits.

Focused checks on the accepted152321 native player root find a full seven-EndTurn
model victory in serial and parallel, both with28 steps and76 remaining Pyre HP.
The serial run takes3,015ms/66 nodes; the two-thread run2,687ms/256 total nodes.
These sequential cold/warm samples are not a speedup or FPS benchmark. Both
selected routes pass independent full-state/RNG replay and advice verification.
One-node, one-step, expired-budget and pre/in-flight cancellation controls pass;
the one-step result is a complete partial EndTurn, never a terminal prediction.
Existing session/coalescing and ready/in-flight floor-browse checks also pass.

Native source `full-battle-units-spells-and-junk-20261024-155017-28a6ef45`
loads the real0.2.7 player, records two search threads distinct from Unity's
thread1, and wins after3 plays/seven EndTurns with51 Pyre HP. All18 publications
use fresh complete roots. Its five searches include deliberate UI pause/refresh
controls; once the actual route is selected, all nine subsequent decisions reuse
the verified winning continuation with zero search nodes, including across turns.
Seven floor switches add no searches; complete-plan controls and the two-second
settled idle control pass. All four failure counters are zero, native exit is
normal and protected original files are unchanged. Native runtime/soft-budget
results can differ from the offline76-HP route; neither is claimed optimal.

Independent frozen replay
`full-battle-units-spells-and-junk-20261024-155224-b15941f2` wins with the same
three plays/seven EndTurns and all four counters zero, with originals unchanged.
The focused pair checker matches every input, root, successor, forecast and RNG,
and fourteen train phases per process; the paused player performs zero searches
and publications. Source/frozen durations are101.99s/53.67s, including native
startup, driver controls and checks, not search-only or FPS measurements.

The curated pair is `full-battle-player-whole-battle-{search,replay}.mt2f`:
SHA256 `2029dca9560fc145ee7dcf9e4b9b9dc4f748d76d1aa428d5c62f232d06677c88`
and `8f8e3ad712b3e899031753b2dcc1654ae0c8f4b9c4c7ea51e812807f7ba662e2`.
Recheck it with `ModelChecks --parallel-planner-pair-only <search> <replay>`;
`--parallel-planner-only <search>` exercises the bounded search controls.

The earlier0.2.7 installation preserved all28 other loader/plugin/config files
and the prior0.2.6 payload under
`BepInEx/PojuBackups/WholeBattleParallel-20261024-155428/previous`. It introduced
the whole-battle/two-worker/256-step defaults. The current installation and its
restart requirement are recorded above.

Windows 0.2.6 prepares full snapshot keys and floor-normalized comparisons on
a background worker. The UI thread reads native objects and performs the
original before/after native state/RNG purity checks, then submits detached
immutable model values. It neither waits for the worker nor hashes the model.
Search and continuation/rebase verification remain on background workers.

Every publication still matches a newly captured complete root. While its key
is being prepared, input, selection or native busy boundaries retire that
capture's revision; a cheap observation change also prevents acceptance. The
session separately rejects preparations made against an obsolete prior root.
Only the latest unchanged capture can publish, preserving floor browsing's
in-flight search. Response timing includes background preparation, and logs
separate the initial capture from the final publication capture/preparation.

Focused session and floor-browse checks pass, including background thread
identity, obsolete preparation rejection, latest observation, ready/in-flight
browsing, real-input invalidation and resource/card-cost/RNG divergence.
Source `full-battle-units-spells-and-junk-20261024-152321-2af4d557` wins after
15 plays/seven EndTurns. It records main thread1, preparation thread7, 63
accepted preparations, nine discarded preparations and thirty publications,
all with fresh full-root checks. Complete-plan controls, two-second idle and
seven floor switches pass, with no additional searches for browsing. All four
native failure counters are zero, exit is normal and protected originals are
unchanged. Independent frozen replay
`full-battle-units-spells-and-junk-20261024-152931-34e2239b` also wins with all
four counters zero and protected originals unchanged. The focused native pair
checker matches every input, root, successor, forecast and RNG in both
processes, including fourteen train phases each. Frozen advice performs no
searches or publications after pausing.

The thirty initial captures associated with publications range from38.66ms to
365.13ms, with a median45.25ms; these are isolated native measurements, not an
FPS benchmark. Early projections are typically38-57ms, with purity checks
around0.2-0.3ms. Background preparation work in those early observations ranges
from35ms to193ms. Native projection and occasional main-thread spikes remain;
the optimization moves pure hashing/comparison work without weakening purity.

All three 0.2.6 Windows player DLLs are installed with build/installed SHA256
verification; the other 28 loader/plugin/configuration files, including F10,
are unchanged. The previous payload is retained under
`BepInEx/PojuBackups/AsyncCapture-20261024-153306/previous`. The running real
process still has 0.2.5 loaded; a restart is required to load 0.2.6. No Mac
build or real-game autoplay is part of this change.

Windows 0.2.5 removes the half-second full capture after advice is ready. Native
input/mutation and settlement boundaries wake the observer; a value-only stamp
checks resources, floor, turn/phase and pile counts without traversing the model.
An unchanged publication also skips the full animation/enchantment scan. Exact
full-root publication checks, capture purity and background replay remain enabled.
`POJU-ADVICE` now distinguishes capture and verification time from search time.

The complete-plan button expands a scrollable ordered forecast grouped by turn,
then collapses back to the next-step summary. The twelve-step native UI control
verifies the final step is present, scrolling works, and both toggles leave
capture/search counts unchanged. A two-second settled control records zero
captures, searches or publications. This removes repeated idle work; captures
after real inputs and floor changes still have a measurable main-thread cost,
and no numerical FPS improvement is claimed.

Source `full-battle-units-spells-and-junk-20261024-145920-daf8dc68` wins after
15 plays/seven EndTurns with 59 native room stages and fourteen train phases.
All thirty publications have fresh full-root checks; seven floor switches
preserve the search count, including one switch during search. Pause/hide,
refresh, pointer controls, drag/clamp and the two new UI/idle checks pass.
All capture/mismatch/unsupported/pending counters are zero, native exit is normal
and protected originals are unchanged. Independent frozen replay
`full-battle-units-spells-and-junk-20261024-150309-713d7962` also wins after the
same 15 plays/seven EndTurns, with all four counters zero, normal exit and
protected originals unchanged. The paused advisor performs no new searches or
publications, while the replay verifies the actual input sequence independently.

The three 0.2.5 Windows DLLs are installed in the real Steam game with matching
build/installed SHA256 hashes. All 28 other loader/plugin/configuration files
are unchanged, including F10. The previous 0.2.4 payload remains under
`BepInEx/PojuBackups/IdlePlan-20261024-150747/previous`. A fresh real Steam
process (PID122100, started15:07:55) loads 0.2.5 and logs its own Update and
the F10 canvas at2560x1440. The real Unity window screenshot visibly shows
the panel, launcher and complete-plan button at the title screen; no save is
loaded or played by this startup check.

Windows 0.2.4 protects the BepInEx host with `HideAndDontSave`. With the real
loader's default `HideManagerGameObject = false`, the original host is disabled
and destroyed at frame zero, before the advisor receives Update. Moving UI
creation ahead of loading checks did not fix that lifetime problem. The
original bootstrap used a hidden manager and installed the probe update driver,
so it did not establish standalone player usability.

The new `player-ui` probe mode installs only startup/save/log isolation patches;
it supplies no update driver, observation hooks, scenario or autoplay. The
[startup checker](../scripts/Check-PlayerUiStartup.ps1) copies the actual loader
and advisor settings plus the installed Configuration Manager and Relic Picker
into the isolated worker, then restores the worker configuration afterward.
It requires the built Advisor/Probe DLLs, worker2 and the baseline profile.

With the actual loader configuration, the old player fails startup in
`player-ui-real-loader-control-20261024-142339-57a25ce5`. The diagnostic control
`player-ui-real-loader-lifecycle-20261024-142621-97279ab9` records host destruction
at frame zero. Fixed bootstrap
`player-ui-protected-host-final-20261024-142919-a66b8af6` receives its own Update,
creates the panel and right launcher, and retains both through loading to the
title screen during a further twelve-second observation. The native screenshot
visibly shows both controls and F10, with no advisor errors or premature host
destruction. Capturing/searching keep their original stable-state guards.

The three Windows player DLLs are installed with SHA256 verification; all 28
other loader/plugin/configuration files and the F10 setting are unchanged.
Previous files remain under
`BepInEx/PojuBackups/HostFix-20261024-143054/previous`. This validates isolated
Windows startup with the actual loader configuration, not a new full battle or
Mac acceptance. The subsequent real 0.2.4 process (PID137068, started14:37:50)
also logs its own Update, the F10 canvas and actual recommendations.

Moon spell/Lunacy/Eclipse refreshes now accept the original ordered cumulative
Covenant 1-3 prefix. Each rank has fifteen native component boundaries with
complete state/RNG and eight immutable branches, retaining original startup
callbacks and the actual twenty-card starting deck. The rank-three controlled
full battle wins at Pyre80 after 20 plays/five EndTurns; all 34 room stages,
nine train phases and sixteen immutable battle chains match. All four counters
are zero, exit is normal and protected originals are unchanged. The component
also exposed and fixed stale enchantment-world moon understanding after global
phase changes. Actual player source and independent frozen replay now both
win at Pyre80 after 47 inputs, with complete forecasts/state/RNG, 46 room
stages and thirteen train phases per process, normal exits and all four
failure counters zero. Forty-nine publications have fresh full-root checks;
nine ordinary and 36 winning continuations reuse plans. Frozen replay has
no searches or publications after pausing. Native player actions also exposed
and fixed separate original Heavenfall triggers recaching after remote Armor
removal and hand refresh after completed death focus; both original failed
prefixes remain preserved as boundary evidence. This controlled
six-turn/10000ms scene remains separate from natural/default-budget victory.
Additional active relics and later Covenants retain their separate guards. See
[Moon Covenant composition](../tests/fixtures/notes/campaign/moon-covenant.md).

Original New-moon Silent armor now composes with the five moon spells,
Lunacy and Eclipse room masks. The 15-boundary component and 20-play native
baseline pass. Actual player source and independent frozen replay both win
at Pyre80 after 50 inputs, with complete forecasts/state/RNG, 47 room stages
and 13 train phases per process, 54 original relic callbacks, two original
Sentinel ability activations and 16 immutable battle branches. Both exit
normally with all four failure counters zero. Fifty-two publications have
fresh full-root checks; nine ordinary and 39 winning continuations reuse
their plans. Frozen replay has no searches/publications after pausing.
The reusable pair runner accepts completed source/replay profiles and writes
its hashed receipt only after independent acceptance. This controlled
six-turn/10000ms scene remains separate from natural/default-budget victory.
See [New-moon Silent armor](../tests/fixtures/notes/relics/moon-status-relic.md).

Original moon spell upgrades/Lunacy/room masks now also support the exact
Full-moon end-turn hand magic-power relic. The 19-boundary component and
20-play baseline pass, including repeated stacks and immediate Conduit
CardUpdated ordering. Actual player source/independent frozen replay both
win at Pyre80 after 48 inputs, with complete forecasts/state/RNG, 47 room
stages and 13 train phases per process, normal exits and four zero counters.
Fifty publications have fresh full-root checks; nine ordinary and 37 winning
continuations reuse their verified plans. Frozen replay has no searches or
publications after pausing. This controlled six-turn/10000ms scene remains
separate from natural/default-budget victory. See
[end-turn hand magic power](../tests/fixtures/notes/relics/moon-hand-power-relic.md).

Original moon spell upgrades/Lunacy/room masks now also support the exact
original Full-moon energy relic and its once-per-turn condition. The isolated
component and20-play baseline pass. Actual player source/independent frozen
replay both win at Pyre80 after45 inputs,with complete forecasts/state/RNG,
36 room stages and ten train phases per process,normal exits and four zero
counters. Each has five positive Full gains/four New controls;paid X cost
remains distinct from any energy refunded afterward. Forty-seven publications
have fresh full-root checks;44 winning continuations reuse the verified route.
Frozen replay has no searches/publications after pausing. This controlled
six-turn/10000ms scene is separate from natural/default campaign victories.
See [Full-moon energy composition](../tests/fixtures/notes/relics/moon-phase-energy-relic.md).

Original moon spell upgrades/Lunacy/room masks now also support the exact
original phase-healing relic. The isolated15-boundary component and20-play
baseline pass,followed by a winning player source/independent frozen replay:
48 inputs,Pyre80,complete forecasts/state/RNG,47 room stages and13 train
phases per process,normal exits and four zero counters. Fifty publications
have fresh root checks;nine ordinary and37 winning continuations reuse plans.
The frozen process has zero searches/publications after pausing. This is a
controlled six-turn/10000ms scene,with unchanged original spell/relic definitions,
and a separate acceptance from natural/default campaign victories. See
[phase-healing composition](../tests/fixtures/notes/relics/moon-phase-heal-relic.md).

Natural Covenant3 Ring6 now gives complete actual-default advice,but still
loses after46 inputs. Its source-only counterexample passes complete forecasts/
state/RNG,player UI,normal exit and four zero counters;seven floor selections
add no searches. It is not a victory or independent pair. Four offline scouts
also lose,so no additional native attempt is spent on them. The continuous
runner retains structured loss/input diagnostics before stopping progression.
See [default loss](../tests/fixtures/notes/bosses/angel-duo.md#natural-covenant3-default-loss).

Natural Covenant3 Ring6 initially showed no advice because the exact original
Angel pair rejected its merchant-only third owner. The shared projection/model
gate now admits that ordered original prefix for Incant-Health only. Fresh
native birth,16 immutable branches and a seven-EndTurn no-card loss match
complete state/RNG,61 room stages and14 train phases; normal exit,protected
originals and four zero counters pass. Other variants remain guarded. This
mechanism calibration is separate from player-victory acceptance. See
[natural Angel birth](../tests/fixtures/notes/bosses/angel-duo.md#natural-cumulative-covenant3-birth).

Natural Covenant3 Ring5 now passes actual-default source and independent native
replay:43 inputs,Pyre72 wins,74 room stages and17 train phases per process,
complete forecasts/state/RNG,normal exits and four zero failure counters.
Thirty ordinary/five winning continuations avoid search; fifteen inputs use
explicitly marked shorter complete forecasts. The frozen process pauses after
one initial search and starts none afterward. The continuous runner restores
all15 input payloads and advances original rewards/map to Ring6; later battles
are not yet accepted. See [Ring5 evidence](../tests/fixtures/notes/campaign/native-covenant-campaign.md#natural-rank-three-ring5-with-actual-defaults).

Natural Covenant3 Ring3 now passes actual defaults too: both native processes
win original Siphon Rage at Pyre52 after36 inputs. Full forecasts/state/RNG,
67 room stages and17 train phases per process match, with normal exits and
all four failure counters zero. The exact original merchant-only third
Covenant no longer rejects the queued boss before the first recommendation.
Thirty-eight source publications have fresh full-root checks;24 ordinary/five
winning continuations reuse their verified suffixes without search. See
[natural Ring3 evidence](../tests/fixtures/notes/campaign/native-covenant-campaign.md#natural-rank-three-ring3-with-actual-defaults).

Natural Covenant3 Ring2 now also passes the actual three-turn/3000ms/top-floor
defaults with tactical seed off: source and independent native replay both win
at Pyre52 after 28 inputs. All complete forecasts/state/RNG and thirteen train
phases per process match; both exit normally with four zero failure counters.
Thirty source publications each have a fresh full-root check; sixteen ordinary
and seven winning continuations skip search. This extends natural higher-rank
advice beyond startup, not full campaign completion. See
[native campaign evidence](../tests/fixtures/notes/campaign/native-covenant-campaign.md#natural-rank-three-ring2-with-actual-defaults).

Endless carriers killed by a spell now retain their already completed return
to Draw during the spell's outer cleanup. An original Angel Duo rejected
candidate is captured after 23 legal prefix inputs, then independently
replayed with the repaired model in a fresh process. All 24 inputs and complete
states/RNG match, including draw order, retained temporary upgrades and unchanged
exhaustion statistics. Both component processes exit normally and preserve
protected original files. The existing complete Angel Duo player pair still
passes; this component repair does not establish a new boss victory. See
[Endless spell routing](../tests/fixtures/notes/cards/endless-spell-routing.md).

Original moon-upgrade spells now accept the unchanged `IncreaseSpellHealing`
relic after isolated resource-callback calibration, full controlled battle and
actual-player source/frozen native replay. Both player processes win at Pyre80
after 48 inputs; complete forecasts/state/RNG, real UI, normal exit and four
zero failure counters pass. Fifty source publications have fresh full-root
checks; 46 continuations reuse verified suffixes. This uses controlled cards,
six turns/10000ms and tactical seed, with no natural/default-budget claim. See
[moon/healing relic evidence](../tests/fixtures/notes/relics/moon-healing-relic.md).

Natural Fragile now passes a three-turn/3000ms, bottom-preference actual-player
source and independent native replay, with the extra tactical option off.
Both win at Pyre2 after 54 inputs; all complete forecasts/state/RNG and seventeen
train phases per process match, normal exits and four zero failure counters.
The ordinary-prefix timeout is fixed at the exact original native failure root.
Replay also completes original eight-battle Standard settlement; all 26 bundled
payloads pass fresh isolated restoration. See
[short-budget Fragile acceptance](../tests/fixtures/notes/bosses/player-fragile-short-budget.md).
The configured top-floor default now also passes an actual-default native pair
after adaptive opening-floor comparison: both processes win at Pyre2 after
54 inputs, all complete forecasts/state/RNG and seventeen train phases per
process match, normal exits and four zero failure counters pass. The source
uses eleven consumed searches, 39 ordinary and four winning continuations;
all 56 publications have fresh full-root checks. Replay also completes original
eight-battle Standard settlement. See
[default Fragile acceptance](../tests/fixtures/notes/advisor/adaptive-deployment.md).

Natural Ring7 also has a new actual-default player victory and independent
native replay: 60 inputs/ten EndTurns, Pyre62, all complete forecasts/state/RNG,
normal exits and four zero failure counters. It closes that checkpoint's old
default-budget loss, with requested three-turn/3000ms settings and the tactical
option off. Explicit shorter windows and atomic soft-budget overruns remain
visible. See [default strategy acceptance](../tests/fixtures/notes/planning/default-advice-strategy.md).

The complete-state key optimization now has a fresh actual-default player
source and independent native replay, both winning at Pyre69 after 28 inputs.
All complete forecasts/state/RNG and fourteen train phases per process match;
both exit normally, preserve protected files and have four zero failure
counters. The source's 36 publications each have a fresh full-root check.
Seven floor switches still add zero searches; twelve ordinary continuations
and eleven winning continuations skip search. See
[state-key performance and acceptance](../tests/fixtures/notes/planning/state-key-performance.md).

The player entry point is `src/Advisor/AdvisorPlugin.cs`. The 0.2.0 baseline below
is followed by the 0.2.1, 0.2.2 and 0.2.3 focused results.
It compiles against Mono game 2.2.1, module
`8fb07b96-f4db-4d2b-884d-c00536d6ccf4`, as an AnyCPU netstandard2.1 assembly.
The assembly excludes `ProbePlugin` and `NativeReplayScenario`. Startup selects
eleven observation/invalidation patches explicitly, including spawn-point copy
identity tracking, original source-trait capture for generated cards and shared
reference tracking for queued next-draw upgrades and native trigger creation
order. It does
not install every patch in its assembly.

## Focused results

- Same-turn ordinary continuation passes a default-budget source/frozen native
  pair: nine ordinary inputs reuse verified suffixes with zero search work,
  new turns retain the full planning horizon and seven floor switches still
  add no searches. Both processes win with Pyre 76, all 24 inputs/full
  forecasts/state/RNG match, normal exit and all four counters zero. See
  [same-turn advice continuation](../tests/fixtures/notes/advisor/player-ordinary-continuation.md).
- Both Advisor and the existing Probe Release builds succeed. The ordinary
  unsuppressed first build retains existing nullable warnings in reused code.
- `--battle-advice-only full-battle-planner-starter-search.mt2f` passes stale
  result rejection, latest-request coalescing, single-worker cancellation,
  replay-verified budget fallback, failures and nonblocking disposal.
- Both macOS `.command` files pass Bash syntax checking. Package validation
  checks exact payload membership, all internal SHA256 values, LF scripts,
  AnyCPU IL, absence of development entry points and a clean source revision.
- The unmodified official macOS BepInEx 5.4.23.5 ZIP matches GitHub's release
  asset digest `01c2ae782eb016dfd6c345a18dbd2dcafffb3d9d318449d6486689f426b4a323`.

## Windows native smoke

Temporary player DLLs were loaded alongside the isolated development driver in
the copied Windows game. The original save/log signatures remain unchanged.
The developer driver supplies game inputs; the player Mod only observes and
publishes recommendations. These inputs do not establish a separate native
replay of the player Mod's recommendations.

The first run omitted `-Planner`; the fast driver completed before advice was
published, so its advisor acceptance gate failed. This is not counted as a
successful advisor test. The corrected focused run used:

```powershell
pwsh -NoProfile -File scripts/Run-FullBattleProbe.ps1 `
  -Policy units-spells-and-junk -Planner -Advisor `
  -PlannerHorizon 3 -PlannerTimeLimitMs 3000 -BinaryCapture -SkipBuild
```

Source profile: `.probe-runs/full-battle-units-spells-and-junk-20261021-190926-e274fc76`.
The existing gate passes. The battle finishes in 80.70 seconds, with a native
win, 21 card actions, seven EndTurns, settled terminal effects and zero capture,
mismatch, unsupported and pending counters. The player Mod logs `POJU-READY`
and two `POJU-ADVICE` publications (12/11 steps, 3064.4/3162.5 ms), both with
`capturePurityFailures=0`. No player capture/overlay error is present.
The native panel render assertion passes for the development overlay; it is
not a separate render assertion for the player's canvas.

No full fixture regression was run for packaging. macOS loader startup,
Apple Silicon runtime compatibility, font rendering and actual Mac battles
remain unverified. `docs/macOS.md` and the package's `BUILD.json` preserve that
boundary; the installation preflight must not be reported as runtime acceptance.

## Version 0.2.1

The panel now has a persistent mouse toggle, a draggable title constrained to
the canvas, and configurable `PauseWhenHidden` (default true). Hiding cancels
the active advice request; showing invalidates its old snapshot before capture
resumes. Dynamic fonts are reused across canvas recreation and released on
disposal; player timing history retains only the latest 128 publications.

Both Release builds and the focused advice-session check pass. One development
advisor native run validates the shared updated overlay and existing planner:
`.probe-runs/full-battle-units-spells-and-junk-20261021-192259-9c8d2b52`.
It finishes in 76.80 seconds with a native win, 21 actions, seven EndTurns,
settled terminal effects, protected files unchanged and four zero counters.
Two advice publications have 12/11 steps and zero capture-purity failures.
The rendered panel has 352 text vertices and 85,699 nonbackground pixels;
visual inspection confirms the new mouse toggle and the recommendation text.
Mouse clicking/dragging and Mac font/loader behavior still require interactive
validation; this run does not assert those interactions.

`tests/packaging/check-macos-install.sh` runs against temporary file fixtures
under Git Bash, without a game or macOS runtime. It verifies first install,
upgrade preservation of config/extra files, Unicode/space paths, rollback after
an injected launcher replacement failure, temporary-directory cleanup, and
rejection of incomplete BepInEx, BepInEx 6 and renamed development probe DLLs.
All three product shell files pass Bash syntax checks. This verifies portable
file operations and failure handling, not actual macOS loader compatibility.

The installer performs existing-runtime checks even with `--check-only`, stages
replacement DLLs on the game's volume and retains the previous complete plugin
folder/launcher. Build version is read from `Advisor.csproj`; the package now
contains the shared `poju-common.sh` helper in its checksum coverage. No full
fixture regression was run for this increment.

## Real player assembly acceptance

`Run-FullBattleProbe.ps1 -PlayerAdvisor` loads the actual standalone player DLL
with the isolated native input driver, without creating a development overlay.
The driver reads the player's publication, checks its full root key against a
fresh pure native capture, and executes its frozen steps through the game UI.
Player and driver allocate separate capture IDs; native object references map
chosen card/target/activator IDs between them. Expected and actual planner
states stay in the player's identity space. The independent development trace
continues to check native effects in its own identity space. Choice-card ID
translation is deliberately rejected by this focused acceptance driver.

The harness dispatches Unity pointer events to the actual buttons after checking
the foremost raycast hit. It checks pause/resume, preservation of manual pause
across hiding/showing, cancellation while searching, no captures/publications
while paused or hidden, new generations after showing/refreshing, and dragging
to both canvas boundaries. This checks Unity input routing and callbacks; it
does not simulate hardware mouse input or establish Mac input compatibility.
It also renders the actual player canvas. The acceptance bridge is excluded
from the player assembly and rejected by package validation if present.

```powershell
pwsh -NoProfile -File scripts/Run-FullBattleProbe.ps1 `
  -Policy units-spells-and-junk -PlayerAdvisor `
  -PlannerHorizon 3 -PlannerTimeLimitMs 3000 -BinaryCapture -SkipBuild
```

Successful source profile:
`.probe-runs/full-battle-units-spells-and-junk-20261021-193549-f77c2b1f`.
The native battle wins in 106.29 seconds with 21 card actions, seven EndTurns,
settled terminal effects, protected files unchanged and four zero counters.
The player's 12-step, three-turn plan completes every native comparison;
score is -79931.1 against the no-card baseline -73884.4. Four publications have
zero capture-purity failures. The player's rendered canvas has 352 text vertices
and 85,699 nonbackground pixels. `PLAYER-ADVISOR-UI-PASS` and
`PLAYER-ADVISOR-PASS` both pass. This supersedes the earlier Windows player
recommendation/render/Unity pointer-event gaps; macOS acceptance remains open.

Two initial harness attempts correctly refused consumption: the first had
different branch-mask capture settings, and the second exposed separate unit-ID
allocation between assemblies. Neither is counted as successful evidence.
Temporary player DLLs/config are archived inside the isolated run profile;
the worker's prior config is restored even when acceptance fails.

### Independent frozen-window replay

The next fresh process uses the recorded player sequence without consuming new
search results:

```powershell
pwsh -NoProfile -File scripts/Run-FullBattleProbe.ps1 `
  -Policy units-spells-and-junk -PlayerAdvisor -BinaryCapture -SkipBuild `
  -PlannerInput .probe-runs/full-battle-units-spells-and-junk-20261021-193549-f77c2b1f/full-battle.mt2f
dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- `
  --planner-pair-only `
  .probe-runs/full-battle-units-spells-and-junk-20261021-193549-f77c2b1f/full-battle.mt2f `
  .probe-runs/full-battle-units-spells-and-junk-20261021-193815-14a08f1f/full-battle.mt2f
```

Replay profile: `full-battle-units-spells-and-junk-20261021-193815-14a08f1f`.
It wins in 72.20 seconds, with 21 actions, seven EndTurns, settled terminal
effects, protected files unchanged and four zero counters. The independent
model checker passes all 12 steps in both processes, identical roots, frozen
inputs, final full state and RNG; the replay record has zero search nodes.
The observing player worker can still run in this replay process, but none of
its newly computed recommendations chooses an input.

### Whole-battle player advice

`-PlayerAdvisor -RollingAdvice` consumes only the first step of each new real
player publication, then requires a new matching publication for the next input.
Its native terminal capture occurs after `StopCombatLoop`, before encounter
cleanup can reset player capture identities. This capture hook exists only in
the isolated development driver.

```powershell
pwsh -NoProfile -File scripts/Run-FullBattleProbe.ps1 `
  -PlayerAdvisor -RollingAdvice -PlannerHorizon 3 -PlannerTimeLimitMs 3000 `
  -BinaryCapture -SkipBuild -TimeoutSeconds 300
```

Source profile: `full-battle-units-spells-and-junk-20261021-194138-1f85eb5c`.
The unmodified natural encounter wins in 220.43 seconds. All 27 inputs (20 card
actions and seven EndTurns) come from player advice; 29 publications include
the initial UI checks. Terminal effects settle, protected files remain unchanged,
and capture/mismatch/unsupported/pending counters are all zero. The independent
`--rolling-advice-only` checker replays every chosen action and every published
continuation, verifies their states/RNG and confirms the final native victory.

`--rolling-replay-pair-only <search> <replay>` checks the two native sequences
without requiring a fixed-policy baseline or claiming an improvement over one.
The existing development ring-one search/replay control passes this checker too.
Only focused checks are run; no full fixture regression is needed for this
acceptance-driver increment.

The fresh whole-battle replay profile is
`full-battle-units-spells-and-junk-20261021-194538-e963d99e` (64.85 seconds).
It executes the same 27 frozen inputs with zero search nodes in every replay
record, wins with 80 Pyre HP, settles terminal effects and preserves protected
files; all four failure counters are zero. `--rolling-replay-pair-only` passes
every input, root, successor, complete published forecast and RNG comparison
across the two native processes. The source player overlay reports 350 pure
captures and 29 publications. This covers a natural first battle, not arbitrary
decks, later encounters or macOS execution.

The refreshed trial package is
`results/mod-dist/0.2.1-validated/PojuAdvisor-0.2.1-macOS.zip`, 2,918,539 bytes,
from clean source `e12ce8ef27cff5d749bf860b819e59cd3378b4a2`.
ZIP SHA256:
`20576252143c348118f4fd694ad48559b6c83c858729d8e9f1ea2e5e307f80ac`.
Package validation passes all 12 files, checksums, AnyCPU metadata and exclusion
of the player acceptance bridge. All three packaged DLL hashes equal the files
used by the successful fresh native replay; the archived player DLL SHA256 is
`5fe13c5448d2d128678d8908b717818bd73817921c175c89f2e9ef1586b4a00d`.
The product version remains 0.2.1; this increment strengthens validation and
does not establish Mac runtime acceptance.

## Natural Luna Coven player battle

Player capture now checks native moon-effect/trait signatures and the shared
moon transition validator instead of requiring a development scenario switch.
It captures unit moon masks only while the native deck activates moon tracking.
Unknown effects and model restrictions remain explicit refusals, including
Conduit with physical movement and uncalibrated room-mask callback combinations.

`Run-FullBattleProbe.ps1 -PlayerAdvisor -RollingAdvice -PrimaryClan LunaCoven`
selects the clan through the native run-setup handler. Only the disposable
profile's clan unlock and moon tutorial marker are prepared; the game generates
the starting deck, champion, relics and encounter without card/stat edits.
`-PrimaryClan Hellhorned -SecondaryClan Banished` selects both clans explicitly.
Legacy clan selection also unlocks the native Crew feature in the disposable
profile; DLC availability checks remain active. Neither clan selector can be
combined with a resumed checkpoint, and the two requested clans must differ.
The player acceptance bridge reports an unavailable plan immediately instead
of waiting for timeout.

The refreshed 0.2.2 search profile
`full-battle-units-spells-and-junk-20261021-201209-120850e8`
wins in 304.33 seconds with 80 Pyre HP: 38 decisions, 31 card plays, seven EndTurns,
40 publications and 486 pure captures. The UI checks pass (340 vertices,
85,699 visible pixels). Fresh profile
`full-battle-units-spells-and-junk-20261021-203819-580f52ed` wins in 83.65 seconds
using the same 38 frozen inputs with zero search nodes. Both runs settle terminal
effects, preserve protected files and have zero capture/mismatch/unsupported/pending
counters. Full roots, successors, published continuations and RNG match.

The complete archives are committed as
`tests/fixtures/advisor/moon/full-battle-player-moon-search.mt2f` and
`tests/fixtures/advisor/moon/full-battle-player-moon-replay.mt2f`. Run
`ModelChecks --player-moon-pair-only <search> <replay>` to verify both native
sequences, both moon phases, repeated shifts, the retained native mask bit and
Witchweave casts in each phase. The existing set/advance/unit-callback fixtures
and pure transition controls also pass. No full regression was run.

Player capture now also waits for native retired-character destruction at the
frame boundary. A dead character can have `IsDestroyed == true` while its Unity
reference and aura binding remain live until the frame ends. Reading that
intermediate state caused a full-state discrepancy; the observer waits without
changing the native cleanup. The fresh moon replay above uses this settlement
gate and still matches all 38 inputs, full roots, successors, forecasts and RNG.

The player now installs the read-only next-draw queue identity observer too.
A final-boss diagnostic previously left `NextUpgradeReferenceId` at 1 after
Soldier of Fortune while the model expected 2. Frozen diagnostic profile
`full-battle-units-spells-and-junk-20261021-203527-1128a495` reaches all 12 recorded
inputs and matches that successor at 2; it then stops because the diagnostic
input ends before combat completion. This is a focused failure reproduction,
not a completed battle acceptance. The original Soldier of Fortune model
fixture also passes its paid/unaffordable draw, shared-upgrade and full-chain
checks.

The frozen driver waits for the separately loaded overlay to establish its
native battle identity space before issuing inputs. Deep player UI checks also
receive time for all three publications and their full forecast verification.
The source plan's configured budget is unchanged. Frozen root errors include
the first differing field, and a diagnostic source's old error is cleared before
the new observation. Both player acceptance checkers explicitly require the
player assembly in source and replay processes.

This establishes the natural Luna Coven starter battle in the real player
entry point. It does not establish every later moon deck, room/relic combination,
final boss or macOS runtime.

## Delivered 0.2.3 Hellhorned/Banished check

The requested main Hellhorned / secondary Banished pair was selected through
native setup in a fresh disposable profile, seed `20261021`. The three Advisor
build-output DLLs were temporarily replaced with the original delivered 0.2.3
package payload before running, then restored afterward. The archived loaded
DLLs match all three package files by SHA256.

```powershell
pwsh -NoProfile -File scripts/Run-FullBattleProbe.ps1 `
  -PlayerAdvisor -RollingAdvice -PrimaryClan Hellhorned -SecondaryClan Banished `
  -Seed 20261021 -PlannerHorizon 3 -PlannerTimeLimitMs 3000 `
  -BinaryCapture -SkipBuild -TimeoutSeconds 360
```

Profile `full-battle-units-spells-and-junk-20261021-232913-afdc977e` completes
the natural `Level1BattleHorde` encounter in 252.73 seconds, winning with 80 Pyre
HP. All 28 inputs (21 card plays, seven EndTurns) consume fresh player advice;
30 publications and 363 pure captures pass UI and stale-result checks. The
first rendered recommendation deploys a Shield Steward on floor one, position
one, after a 3.11-second search. All four native failure counters are zero,
terminal effects settle, protected files remain unchanged, and the independent
`--rolling-advice-only` checker passes every input and published continuation.

The initial attempt stopped before battle because the blank profile lacked the
native Crew unlock. Only the isolated selection driver was updated to prepare
that prerequisite; it is excluded from the player assembly. Duplicate clan
requests and clan selection with resumed checkpoints are rejected before launch.
This Windows first-battle check does not reproduce the reported macOS failure
or establish later decks or both main/secondary orientations. No Mac package
was rebuilt and no full regression was run.

## Efficient complete-window player validation

The isolated frozen-window driver waits for player capture initialization before
any native input. A searched window still verifies the real player UI and a new
publication after the first action. It then pauses unused background planning
through the player's existing pause button while executing that original plan.
A frozen replay pauses planning before its first input. The separate player
assembly, native observation and every complete-state/RNG comparison stay active.
This mode verifies one complete publication; it does not establish rolling
replanning at every subsequent decision. The rolling acceptance mode is unchanged.

The driver also skips the unused fixed-policy candidate while a player plan owns
the decision. Ordinary policy execution before and after the window is retained.
These driver changes are excluded from the player assembly and package.

Player probes load both shared dependencies from the Advisor build output and
archive all three loaded DLLs. This keeps the native replay and package byte
identical even if an intervening checker build refreshes another output tree.

## Natural final-boss player plan

Player capture accepts the original `Boss_Level8_AllyBuffer` definition through
the same calibrated queued-birth, action-controller, physical-anchor and
enchantment-world projections as the native model. It does not enable the
development boss-forcing patches. Other boss definitions and unsupported
payloads retain their existing refusal.

The input is the unmodified naturally progressed checkpoint
`campaign-ring8-20261021-140958-4b20355b-before-ring8`, after seven native wins.
The real in-process player uses 12 turns, a 30,000 ms budget, preferred room 2
and tactical seed. Its third initial publication finds a complete 50-input win
in 24,784.5 ms; full forecast verification takes another 14,738.2 ms. The four
actual publications take 37.2–47.1 seconds from capture to publication.
The configured search budget is not a bound on total response latency.

Source profile `full-battle-units-spells-and-junk-20261021-205527-92aaa977`
wins in 606.83 seconds with 21 Pyre HP, 39 card actions and 11 EndTurns.
The player records four publications, 279 pure captures, 296 text vertices and
85,699 visible pixels. Native UI checks, action-triggered refresh and every
full-state/RNG successor pass. Terminal effects settle, protected files stay
unchanged, and capture/mismatch/unsupported/pending counters are all zero.

Fresh replay profile `full-battle-units-spells-and-junk-20261021-210553-12f4d7bf`
wins in 246.13 seconds with the same 39 card actions, 11 EndTurns and 21 Pyre HP.
Its planner record has zero search nodes; no new recommendation selects an input.
Every input, root, successor, complete forecast and gameplay RNG matches the
source. Terminal effects settle, protected files remain unchanged and all four
failure counters are zero. The three archived player DLL hashes equal the
Advisor output used for packaging. Both complete archives are curated as
`full-battle-player-boss-search.mt2f` and `full-battle-player-boss-replay.mt2f`.

This is one complete real player publication, followed by frozen execution after
checking the first action's new publication. It is not an acceptance of winning
rolling replans under a 30-second budget. An earlier rolling diagnostic matched
its first five inputs but was stopped before completion; shorter 10-second
searches returned losing forecasts. Neither diagnostic is curated as a win.

The pair checker independently replays every source and frozen input and checks
the queued boss at turn zero, both Casting/Relentless phases, newly generated
Entropy Scourges with captured source traits, and native unit-ability creation
and activation. Run
`scripts/Check-PlayerAdvisor.ps1 -Case OuterBoss -SkipBuild` for the manifest-
verified focused gate, or omit `-Case` to check moon, boss and Conduit pairs.
No full fixture regression is needed for this player-capture increment.

## Delivered 0.2.2 trial package

`results/mod-dist/0.2.2-validated/PojuAdvisor-0.2.2-macOS.zip` is 2,919,431 bytes,
packaged from clean source `a1c96934370209dd01961bc287d49b381cb618cb` using the
native-validated binaries. ZIP SHA256 is
`224237d214c88293d34f8451534d22face1742c043148dbfb3782a63fe8a27e6`.
The package checker passes all 12 files, complete checksums, LF shell scripts,
AnyCPU IL metadata, the player entry point and exclusion of the test bridge.
All three ZIP DLLs exactly match the fresh final-boss replay payload:

| DLL | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `0e257b05ff04e5992e15c496ed38fe053ab9fe25b4626f66d2d0ad16dec6abe9` |
| Model.dll | `de2ccc1553f50b23f89356a0ceddc85471d39bb8adad1ce6a5f2aa83911df5b2` |
| FixtureArchive.dll | `9da684f8af93795b507e5ddd3aed1b29d23def54054611fc73298856ab93147d` |

The ZIP and its `.sha256` file are copied to `/tank` share root,
`\\intel-n100.local\tank` (this workstation's `Z:`). Both network copies match
their local SHA256 values. The previous 0.2.1 package remains available.
Mac runtime acceptance remains unverified and the package retains its trial label.

## Version 0.2.3: physical Conduit capture

The player captures primary Conduit trackers, including dead or detached
contributors, together with physical spawn points. An explicitly selected
read-only `AddTrigger` observer preserves native trigger creation identities
when relic callbacks prepend a new trigger to the visible list.

The initial player diagnostic matched nine inputs, then stopped publishing:
the native game retained a destroyed ordinary enemy as a live Unity object.
Decision readiness now waits only for a retired, still-bound enchantment source
whose Unity destruction changes the captured aura binding. Ordinary corpses do
not block advice. The existing retired-unit destruction fixture still matches
all six EndTurns, upgrade cleanup, aura unbinding and gameplay RNG. Failed
diagnostics are not curated as accepted battles.

Source profile `full-battle-units-spells-and-junk-20261021-221018-514570eb`
completes 30 rolling decisions (24 card actions, six EndTurns) in 265.04 seconds
and wins with 80 Pyre HP. The real player records 32 publications, 398 pure
captures, 300 panel vertices and 85,699 visible pixels. Native UI interactions
pass, 275 compactions and 2,765 complete physical decision captures are recorded,
terminal effects settle, original files remain unchanged and all four failure
counters are zero.

Fresh profile `full-battle-units-spells-and-junk-20261021-221504-75c1e557`
repeats all 30 inputs with zero planner nodes in 93.11 seconds, again winning
with 80 HP. It records 70 pure captures, no publications and 550 physical
decision captures; all counters remain zero and terminal effects settle.
The focused pair checker matches every root, input, successor, forecast and
gameplay RNG, independently verifies 14 relic births and observes 96 contributor
snapshots, 37 rooms with multiple contributors and 12 upgraded card plays.
Original relic definitions are unchanged, but carriers are authored controls;
this does not establish a natural Conduit deck or arbitrary combinations.

Both archives are curated as `full-battle-player-conduit-{search,replay}.mt2f`.
Run `scripts/Check-PlayerAdvisor.ps1 -Case Conduit -SkipBuild` for this focused gate.

## Delivered 0.2.3 trial package

`results/mod-dist/0.2.3-validated/PojuAdvisor-0.2.3-macOS.zip` is 2,927,620 bytes,
from clean source `e8499e053edad73807dbdc679beaf77ecf7fd2a9`. ZIP SHA256:
`8e0d2c0ce1b61a8664fc8ce4e19040d7a599c61fd25bb158399952885440794e`.
All 12 files pass package checks. All three DLLs exactly match the fresh
Conduit replay payload:

| DLL | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `841e2b3e33df115e8050232c7a1c1b0b2e8ce2827b4f450cf87ced98441e0981` |
| Model.dll | `54b693d24c310c19fa292899bcb21a606991ab72843d8fca070f5c7432fe788b` |
| FixtureArchive.dll | `41d034870b67b28e6202d76b735ae1577c1fbe1bdb44aacdf1530c972f14f53e` |

The ZIP and checksum are copied to `/tank` root with network hashes verified;
0.2.2 remains available. Mac runtime acceptance is still outstanding.

## Room moon masks with original Full/New callbacks

The actual player entry now passes a complete authored Eclipse encounter with
original Selene and Nightingale callback payloads. Source profile
`full-battle-units-spells-and-junk-20261021-230548-15477baa` completes 23 rolling
decisions (18 plays, five EndTurns) in 178.82 seconds, winning with Pyre80.
It records 25 publications, 246 pure captures, 352 panel vertices and 85,699
visible pixels, with native pause/hide/refresh/pointer interaction checks passing.

Fresh profile `full-battle-units-spells-and-junk-20261021-230904-1abf02f5` repeats
all 23 frozen inputs with zero search nodes in 84.21 seconds and wins with Pyre80.
It records 55 pure captures and no publications. Complete roots, successors,
forecasts and gameplay RNG match. Both settle terminal effects, preserve
protected files and retain zero capture/mismatch/unsupported/pending counters.
All three player DLL hashes match between profiles.

The pair checker independently reproduces seven native spawn boundaries in each
process and observes both phases, five callback actors, mixed masks and four
enemy births under an active mask. Heroes initialize their phase off-train;
the extra room phase enters on a later refresh. Earlier diagnostics exposing
four spawn-mask mismatches were not curated. Authored carriers establish this
combination, not arbitrary late-game natural decks, enemy moon callbacks,
preview callbacks or friendly movement through masked rooms.

Archives: `full-battle-player-room-moon-{search,replay}.mt2f`. Run
`scripts/Check-PlayerAdvisor.ps1 -Case RoomMoon -SkipBuild` for the manifest-
verified pair gate. Existing Moon and Conduit player gates also pass.
Per the user's request, no further Mac packages are built.

## Retaining verified winning continuations

The in-process player session now retains one immutable winning line after its
complete independent model replay. At the next settled input boundary it hashes
the captured state on the worker and can publish the remaining suffix under a
new generation. Every gameplay property, RNG stream, physical reference and
selected room must match a forward position on the proven line. The next unused
UI preview-copy number is normalized only while the allocator is present and
valid; existing copy identities remain in the key. Ordinary search and
publication keys still include that number.

Input and animation boundaries immediately hide old advice. A divergent state
requests fresh search; explicit refresh, undo, restart, pause, hide and a new
battle clear the retained line. Cancelled or obsolete workers cannot install
one. A reused suffix reports zero search nodes/time and displays
`沿用已验证胜局`; it does not claim to have searched again. Custom external
verifiers retain their existing behavior and do not create these proofs.

`--winning-advice-only full-battle-player-boss-search.mt2f` checks all 49 native
successor roots of the archived 50-input win. It also checks resource changes,
RNG seed and word changes, forward jumps, backward moves, explicit reset, forged
publication keys, cancelled work, immutable roots and the preview-allocator
boundary. Existing advice-session cancellation/coalescing/failure checks pass.

Source profile `full-battle-units-spells-and-junk-20261021-234726-00a8770f`
completes 50 rolling decisions (39 plays, eleven EndTurns) in 774.50 seconds,
winning with Pyre21. All 50 consumed publications predict victory: the initial decision
uses real search, and the following 49 publish the exact remaining winning
suffix with zero new search nodes. Retained capture-to-publication latency is
2.18 seconds median, 3.64 seconds P95 and 4.24 seconds maximum. The initial
consumed publication still takes 42.91 seconds; the search budget does not
bound capture, verification or total response time.

The player records 52 publications, 554 pure captures, 296 text vertices and
85,699 visible pixels. Native UI interactions pass, terminal effects settle,
protected files remain unchanged, `DEPTH-PASS` is present and all four failure
counters are zero. The source archive retains all 3,010 complete decision
contexts and is curated as `full-battle-player-boss-rolling-search.mt2f`.

Fresh profile `full-battle-units-spells-and-junk-20261022-000038-aa55e6f7`
repeats all 50 frozen inputs with zero search nodes in 339.36 seconds, again
winning with Pyre21. It records 120 pure captures and no publications. Terminal
effects settle, protected files remain unchanged, `DEPTH-PASS` is present and
all four failure counters are zero. The frozen record preserves the historical
source labels; it does not run a winning-continuation cache or a new search.
Its archive is `full-battle-player-boss-rolling-replay.mt2f`.

The pair checker independently replays every input and every published suffix,
compares full state/RNG between native processes and checks each retained root
with only the unused allocator normalized. It also requires exact remaining
steps, unchanged terminal forecasts/scores, fresh generations, zero new search
work and correct source/timing labels. Queued boss birth, Casting/Relentless,
generated Entropy Scourge source traits and three native ability activations
remain covered. Run `scripts/Check-PlayerAdvisor.ps1 -Case OuterBossRolling -SkipBuild`.

Both runs resume the natural ring-eight checkpoint
`campaign-ring8-20261021-140958-4b20355b-before-ring8`, distance seven, with the
12-turn/30,000-ms tactical configuration and deployment room two. This validates
following a verified winning line; it does not establish a fresh winning search
at every input or sufficient performance under the default three-turn budget.
All three loaded player DLL hashes match between the two processes:

| DLL | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `9df82bedd1ee9b7f5325fffda37621659301478c01d1af4523fbdb22f6f7ad34` |
| Model.dll | `7bf1fc6f38ba504598151455fee922a030e4f5bf254c73e91479aaff25a1042f` |
| FixtureArchive.dll | `dd0c12238c09b68252f0d0e65425337d3ecf324df3257cc85cdd084ddba0d6f4` |

Only focused checks and the coverage metadata refresh are run. No full
regression or Mac package build is performed.

### Player advice after friendly movement through moon rooms

On 2026-10-22, actual player publications execute original Hidden Passage and
Dripfall through an original Eclipse mask with authored callback carriers.
Source `full-battle-units-spells-and-junk-20261022-003336-e5a057dd` completes
thirty decisions (twenty-five plays/five EndTurns), winning with Pyre80 in
211.32 seconds. It records 32 publications, 285 pure captures, 1,620 complete
contexts and a panel with 300 vertices/85,699 pixels. Five actual moves change
original New callback upgrades; one ordinary champion move changes its mask
without adding that upgrade. Twenty-nine later publications retain the
verified winning suffix; median/P95 response is 0.93/1.32 seconds, with the
first consumed response taking 5.98 seconds.

Fresh `full-battle-units-spells-and-junk-20261022-004005-67a70205` repeats all
thirty frozen inputs in 111.34 seconds, winning with Pyre80, 69 pure captures,
520 complete contexts and zero publications/search nodes. Complete states,
forecasts, gameplay RNG and all seven native spawn boundaries match. Both
runs settle terminal effects, keep protected originals unchanged, contain
`DEPTH-PASS` and have all four failure counters zero. Their three loaded DLL
hashes match exactly:

| DLL | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `e9a9735246edf23e063b687e9498334c5a21144ac0168cd1473d72db7b00d332` |
| Model.dll | `ab5a32f9a6716d631fdab93bfbfb11ee27c3f4552cf87d2c58ca708b08ff7f41` |
| FixtureArchive.dll | `4d9b8e584aa6441a490a150f3c769c16266a3d8c022090c0104c97991abd1a95` |

Run `scripts/Check-PlayerAdvisor.ps1 -Case RoomMoonMovement -SkipBuild`.
The harness orders an authored hand, retains four owned movement cards with
temporary Freeze, and uses a six-turn/10,000-ms tactical budget. It does not
establish a natural late-game deck, mixed-mask enemy births in this case or
default-budget performance. The earlier RoomMoon birth gate remains intact.
No full regression or Mac package build is performed.

### Natural event-graft player victory

On 2026-10-22, actual player search on the natural seed424244 before-Ring5
checkpoint wins with Pyre15: 38 plays, nine EndTurns, 47 consumed inputs and
49 publications. Source `full-battle-units-spells-and-junk-20261022-082738-90f25d85`
takes 472.33 seconds; independent frozen replay
`full-battle-units-spells-and-junk-20261022-083546-9b98f087` takes 214.89 seconds.
The dedicated pair check passes every input, root, successor, forecast and RNG;
both native runs have zero failure counters and settled terminal effects.
Actual temporary event graft attachment and reversed enemy physical/identity
orders are required. Enemy IDs are now observed at original creation, before
physical front/back arrangement, using a readonly callback wrapper.

The first search takes 10.71 seconds. All 46 later inputs retain the winning
continuation with zero search nodes; median/P95 response is 1.57/2.07 seconds.
The original pure-capture, pause/resume, hide/cancel, show/refresh, raycast and
drag checks also pass. The panel visibly reports victory with Pyre15.

Both native processes load these exact player payloads:

| DLL | SHA256 |
| --- | --- |
| MonsterTrain2Poju.Advisor.dll | `bac9886556735f4c6aec68a49aabb23acb98fdaac5c678fd50f5a18f26c37a79` |
| Model.dll | `5ffd517565621b635dabec5f534799148f97e95d5f7f893ae84dcd514cb6bc50` |
| FixtureArchive.dll | `de42e87278baaf2129fae646fae58b3105b4b19eff92d561c74c9725c23d919e` |

Run `scripts/Check-PlayerAdvisor.ps1 -Case EventGraft -SkipBuild`.
This uses horizon12/30,000-ms tactical search and floor2. It establishes natural
Ring5 acceptance for the exact Firebrand/MeatShield event pair, not default
budget performance, Ring7 victory or Fragile player acceptance. The weaker
Ring7 scout only published losing plans and was stopped; it is not curated
as a complete acceptance trace. No full regression or Mac build was run.

### Natural seventh-battle player victory

Actual player publications now defeat original Rax from the stronger natural
seed424244 checkpoint: 50 plays, ten EndTurns and Pyre62. The 60 consumed
publications include a verified deployment fallback, two successful fresh
winning searches and 57 retained winning continuations. Every forecast after
the first winning search remains a full victory. The source records 683 pure
captures, 62 publications and zero failures; the rendered panel and the normal
pause/hide/refresh/pointer/drag controls pass. Median/P95 consumed response is
2.50/3.94 seconds, with the fresh winning searches requiring additional search
and verification time.

The source captures its settled terminal state and `DEPTH-PASS`, then hits
the outer harness's 900-second deadline during exit. This is a completed native
battle capture, **not a clean source runner pass**; its final protected-file
comparison is unverified. The harness now gives an already captured terminal
result a single sixty-second exit grace without relaxing its normal checks.
Independent frozen native replay from the retained original checkpoint also
wins with Pyre62 in 504.36 seconds, with all 60 unchanged inputs and complete
state/RNG matched. It has zero failure counters, settled terminal effects,
normal code-zero exit and protected originals unchanged. Its actual player
assembly records 206 pure captures and zero publications/search nodes.
See [complete evidence and limits](../tests/fixtures/notes/campaign/natural-ring7-tactics.md).

This case uses horizon12/30,000-ms tactical search, floor3 in the user config
(zero-based room2). It does not establish default three-turn/3,000-ms performance
or a Fragile victory. No full regression or Mac package build is performed.

## Original Level9 bounded player advice

The actual player assembly now admits the original no-Covenant Level9
five-body encounter. A fresh native source and independent frozen replay
complete all 17 inputs (12 card plays, five EndTurns), with every full
forecast/state/RNG matched and all four failure counters zero. The source
passes panel/pointer/state interactions, records 19 publications and 247 pure
captures; replay records 43 pure captures and zero publications. Three-turn,
3,000-ms tactical advice has actual median/P95 response 4.62/6.63 seconds.

The native jump explicitly overrides the encounter unlock; assets, original
HP, deck and Pyre80 are unchanged. Both runs lose. This establishes bounded
advice and replay, while natural victory and higher Covenant remain open.
Diagnostic writers stay disabled in the player build. See
[the complete evidence and supported scope](../tests/fixtures/notes/bosses/player-true-final-boss-bounded.md).

## Original Level9 ordinary ally · 2026-10-23

The actual player assembly also completes the original encounter with an
explicitly added original HornedWarrior, using three-turn/3,000-ms tactical
advice. It publishes 22 plans and executes 20 inputs: 15 card plays and five
EndTurns, including the Warrior summon. A fresh process replays every input
with matching roots, complete forecasts, successors and RNG. Native counters
are all zero; overlay interactions and pure captures pass (290 source/49 replay).
Actual median/P95 response is 4.55/6.09 seconds.

This uses explicit native jump/unlock and added-card controls; enemy assets,
original HP/phases and Pyre80 are unchanged. Both runs lose. The original
17-input player pair remains passing. See [ordinary ally player evidence](../tests/fixtures/notes/bosses/player-true-final-boss-ordinary.md).

## Original Level9 numeric ordinary ally · 2026-10-23

The actual player entry also summons an original HornedWarrior with two
explicit original permanent numeric upgrades: 25/28 and Multistrike 1.
All 20 inputs (15 plays/five EndTurns), complete forecasts, successors and RNG
match a fresh native frozen replay. Both exit normally, settle their losses
and retain zero native failure counters. Source overlay interactions and
283/49 source/replay pure captures pass; source publishes 22 plans.
Actual median/P95 total response is 4.54/6.35 seconds at the same bounded
three-turn/3,000-ms tactical configuration.

This extends controlled deck acceptance, with original enemy HP/phases and
Pyre80. Natural victory remains open. The unmodified ordinary ally pair still
passes. See [numeric ally player evidence](../tests/fixtures/notes/bosses/player-true-final-boss-ordinary-upgraded.md).

## Natural Fragile winning player pair · 2026-10-23

The actual player entry now wins from the unchanged natural Ring8 checkpoint:
45 plays/nine EndTurns, 54 inputs, Pyre2. A freshly restored checkpoint in a
new game process repeats all inputs and wins at Pyre2. Complete roots,
published forecasts, successors and RNG match; both settle, exit normally,
leave protected files unchanged and retain four zero native failure counters.

The first consumed publication searches the complete victory; all 53 later
decisions retain the exact winning suffix with zero search work. Native panel
and pointer/pause/hide/refresh interactions pass; 603 source and 125 replay
captures are pure. At twelve turns/30,000 ms with tactical candidates and
bottom deployment, the first consumed total response is 51.09 seconds.
Retained response median/P95 is 2.38/3.96 seconds. The default bounded-loss
pair remains separate. See [complete winning evidence](../tests/fixtures/notes/bosses/player-fragile-winning.md).

## Original Level9 OnHit ally · 2026-10-23

Actual three-turn/3,000-ms player advice summons the original 20/40 Avenger
and executes nine inputs (four plays/five EndTurns). A fresh native process
repeats all inputs; roots, complete forecasts, successors and RNG match.
Three linked attacker unit turns exercise the original OnHit melee-weakness
callback. Both controlled losses settle, exit normally, leave protected files
unchanged and retain four zero native failure counters. Panel interactions
and 141 source/29 replay pure captures pass; source publishes eleven plans.
Actual response median/P95 is 5.18/5.57 seconds. See [player evidence](../tests/fixtures/notes/bosses/player-true-final-boss-avenger.md).

## Floor-browsing advice reuse · 2026-10-23

Pure floor selection keeps displayed advice and its running search. A background
replay validates the existing line against the fresh complete native root;
selection-sensitive costs/results or actual gameplay inputs still update advice.
Seven actual user floor switches, including one during search, launch zero new
searches. The default-budget player battle and its independent frozen replay
both win, matching all 28 inputs and full forecasts/state/RNG. Both exit normally
with protected originals unchanged and four zero failure counters. Focused
session and resource/cost/RNG controls pass. The historical boss winning-plan
check fails identically on baseline `74f9272c` and is recorded separately.
See [floor-browsing evidence](../tests/fixtures/notes/advisor/player-floor-browse.md) and run
`scripts/Check-FloorBrowseAdvice.ps1`; no full regression is required.

## Natural covenant-three Ring4 defaults · 2026-10-24

Both actual-default player advice and the independent native frozen replay win
with35 inputs and Pyre72. Full forecasts/state/RNG,68 room stages and15 train
phases match, with normal exits, unchanged protected originals and four zero
failure counters. This closes the natural player aura-capture and original
Harvester birth-movement guards; cross-floor movement has its separate27-input
native component. Frozen replay pauses after one initial search, starts zero
further searches and publishes no advice. See [Ring4 evidence](../tests/fixtures/notes/campaign/native-covenant-campaign.md#natural-rank-three-ring4-with-actual-defaults)
and [birth calibration](../tests/fixtures/notes/combat/harvester-birth.md). No full regression
or Mac package is built.

## Deferred floor browsing · Windows 0.2.17 · 2026-10-24

Floor view events now record their callback order without capturing native
state, replaying the forecast or replacing the current publication. The next
real input replays those callbacks and verifies the remaining forecast against
its complete actual decision/RNG. This supersedes the capture/rebase behavior
described in the historical floor-browsing entries above.

The isolated native acceptance covers seven wheel inputs including one during
search, then four more with an already deployed Conduit contributor. The latter
add zero captures, publications and searches and retain text/status/color/scroll.
The battle wins after four plays and seven EndTurns, with all four native failure
counters zero and protected player files unchanged. The focused captured Conduit,
ordinary floor concurrency/divergence, live moon continuation and 1360-fixture
catalog checks pass without a full regression.

Windows 0.2.17 is installed with three source/installed hash matches and a previous
payload backup. PID33172 still runs 0.2.16 until the user restarts the game.
See [acceptance and delivery](deferred-floor-browsing.md) for exact evidence,
payload hashes, backup and package locations. No Mac package was built.

## Overlapping advised inputs · Windows 0.2.18 · 2026-10-24

Starting verification no longer consumes the prior published root or its floor
history. Consecutive advised inputs, including EndTurn before a new publication,
match ordered full-state/RNG checkpoints and retain the verified suffix. New
floor callbacks survive earlier publications; an off-route intermediate resource
checkpoint still forces fresh search. All focused cases pass with the exact
production Model.dll.

The actual isolated player wins at Pyre74 after four plays and seven EndTurns,
with ten reused suffixes, 53 room stages and four zero failure counters. Eleven
native wheel inputs retain the existing capture-free browsing behavior, with
the deployed Conduit case adding zero captures/publications/searches. The run
exits normally and protects original player files. Ordinary floor concurrency,
cost/resource/RNG divergence and live moon continuation controls pass. See
[rapid-input acceptance](rapid-advice-continuation.md) for the race regression,
native timing boundary and exact payload hashes. No full regression or Mac build
was performed.

## Random native campaigns · Windows 0.2.26 · 2026-10-25

Two randomly sampled Covenant0 campaigns reached actual terminal defeats:
Banished/Umbra at Ring7 and Pyreborne/Banished at Ring3. Earlier wins have
independent native frozen replays; neither campaign cleared. See
[random campaign validation](random-campaign-validation.md) for seeds, exact
upgrade fixes, immutable archives and the subsequently fixed preview/cooldown cache discrepancy.

The final 0.2.26 player payload separately wins Ring1 in both actual advice and
independent frozen native replay: nine inputs, matching full state/forecasts/RNG,
zero capture/mismatch/unsupported/pending counters and unchanged original files.
Focused affected checks and the 1392-fixture hash/registration catalog pass;
no full regression or Mac package was run.

Code revision `98f8ea97` was committed and pushed before Windows delivery.
Three installed DLLs exactly match both accepted native processes. The real
game was stopped; the next launch loads 0.2.26. All67 protected save/config/other
mod and loader files retain their hashes, including F10 and the10000ms user
budget. Previous DLLs and the installation receipt are under
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/PojuBackups/RandomCampaign-20261025-032259/`.

Package: `results/mod-dist/PojuAdvisor-0.2.26-Windows-20261025-032259.zip`.
All five ZIP payloads match their staging files. Package SHA-256:
`fc219ad9659f41c44fdcd7b92326a14984851044dfd6f9b2d83cabb86658b941`.
Installed Advisor / Model / FixtureArchive SHA-256 values, respectively:

```text
3daaa465eef3f0a1fb809340b85b828cbafb922bed3c7e2eec4a5849ffa26016
58eb4d5cd67d5a6d61407e274f8456388cac71df06e33887aa25cb1daae3a72f
b383a1f48d463787712b8efd23db77604ebb1703a9c7d6e41d9ef94e27941ccc
```

## Whole-battle continuation · Windows 0.2.27 · 2026-10-25

The native `MonsterTurn` guard also applies to relentless UI previews. Matching
that cooldown rule restores the ability-ready room-cache callback;44 observed
native inputs and the existing cooldown boundaries pass. Whole-battle search
now continues its policy's future card choices before an empty-hand terminal
rollout spends the budget. Fixed-window search retains its earlier behavior.

The accepted0.2.27 payload wins the previously failing Pyreborne/Banished Ring3
at10000ms:48 inputs,39 plays,9 EndTurns and Pyre5. An independent native process
freezes all inputs, also wins and passes complete state/forecast/RNG comparison.
The source has50 publications and all four failure counters are zero. This
resumes the original Ring3 checkpoint; the preceding two battles used3000ms.
Banished/Umbra Ring7 still loses at10000ms. Neither result establishes a whole
campaign clear; see [current campaign evidence](random-campaign-validation.md).

Source revision `fd14ed58` was committed and pushed before delivery. The stopped
real Windows game now has the same three DLLs as both accepted native processes.
All67 protected save/config/other-mod/loader files remain unchanged, including
F10,10000ms and two search workers. The next launch loads0.2.27.
Backup and installation receipt:
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/PojuBackups/RandomCampaign-20261025-075407/`.

Package: `results/mod-dist/PojuAdvisor-0.2.27-Windows-20261025-075407.zip`.
All five ZIP entries match their staged payloads. SHA-256:
`6a485e8da4b6262ed2cbdb10932e5dbd1aec942da2b8947d7922ff2104c353c3`.
Installed Advisor / Model / FixtureArchive hashes:

```text
7f8facdbf2218e9012429576b70131f4766de2a34d45ade1149084f6e94648e3
0c3a248fe484259862d4247ea7c17a24bd38a5544d02e208a66c1c45d241340d
b383a1f48d463787712b8efd23db77604ebb1703a9c7d6e41d9ef94e27941ccc
```

No Mac package or full regression was run. Focused affected checks and1397
archive hashes/registrations pass.

## Native combination repairs · Windows 0.2.28 · 2026-10-25

Authored Consume/copy-on-play and dead-caster status ordering now pass their
isolated native comparisons. The accepted final payload also wins Remnant/Awoken
Ring1 in both actual-advice and independent frozen processes:33 inputs,26 plays,
7 EndTurns,Pyre73; complete state/forecast/RNG match and all four failure counters
are zero. Later battles are recorded separately in the campaign ledger.

Source revision `7ee2e699` was committed and pushed before delivery. All67
protected files remain unchanged, including F10,10000ms and two search workers.
The stopped real Windows game has the exact accepted DLLs; next launch loads0.2.28.
Backup/receipt:
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/PojuBackups/RandomCampaign-20261025-084914/`.
Package: `results/mod-dist/PojuAdvisor-0.2.28-Windows-20261025-084914.zip`, SHA-256
`bf5ee1fd02615207d10a9f788708e0b03cc0e2f53e022f468d0f1fd1e90c81de`.
Installed Advisor / Model / FixtureArchive hashes:

```text
1dc3fc032175c8d5a2c4c384949a2d4ea32a132979a039de30e6fb16f3101f91
d667742ab9586d67da19f1fedad49d1c9e953dec72c4e2a1c2da5167e7373ea6
b383a1f48d463787712b8efd23db77604ebb1703a9c7d6e41d9ef94e27941ccc
```

No Mac package or full regression was run.

## Commanded attack death centering · Windows 0.2.29 · 2026-10-25

Stable native Wrath ability decisions center surviving physical unit references
after a front unit dies. The original27-input counterexample and independent
repaired component observation pass, alongside ability and dead-caster controls.
The final player payload also wins the full Remnant/Awoken Ring4 in two native
processes:42 inputs,34 plays,8 EndTurns,44 source publications and15 matched train
stages, with complete state/forecast/RNG equality and zero failure counters.

The real Windows installation now contains those exact accepted DLLs. Source
revision `e2e20774` was committed and pushed before delivery; all67 protected
files remain unchanged, including F10,10000ms and two search workers. The game
was stopped; its next launch loads0.2.29.

Backup/receipt:
`F:/SteamLibrary/steamapps/common/Monster Train 2/BepInEx/PojuBackups/RandomCampaign-20261025-091247/`.
Package: `results/mod-dist/PojuAdvisor-0.2.29-Windows-20261025-091247.zip`, SHA-256
`8b3f967e41febeffeb03ebe2c61e613e9d325a7c97ca3696d3f9c5f70f00d3ac`.
Installed Advisor / Model / FixtureArchive hashes:

```text
ead21a618584c4ef388c2e8823468a744be2093c718df7a618e2dbca46e707cb
e6487af8c01fc85a0d1885bf9ce60053ba265a3894f43edd0874d449547b49d7
b383a1f48d463787712b8efd23db77604ebb1703a9c7d6e41d9ef94e27941ccc
```

No Mac package or full regression was run.

## Room cleanup and current-battle growth · Windows 0.2.30 · 2026-10-25

Windows0.2.30 was installed from the accepted Hellhorned/Wurmkin fourth-battle
pair (27 inputs, two native wins, Pyre32). Backup/receipt:
`BepInEx/PojuBackups/RandomCampaign-20261025-093404/installation.json`.
Package:`results/mod-dist/PojuAdvisor-0.2.30-Windows-20261025-093404.zip`, SHA256
`af002c65b8d24e4ae4e0313cee52a01873bf2ad312dfec82cb96dba5f17437b4`.
All67 protected files remained unchanged; the next real-game launch loads0.2.30.
Source revision:`103452c850fa92aacd4ec160ac48e00fe35df2bf`.

## Native fifth-battle pair · Windows 0.2.31 · 2026-10-25

The installed0.2.31 payload is identical to the accepted Remnant/Awoken fifth
battle source/replay (54 inputs, two native wins, Pyre98). Source revision:
`12dc7b9dd086f6928b176d4626919c4fdf9234cf`.
Backup/receipt:`BepInEx/PojuBackups/RandomCampaign-20261025-095641/installation.json`.
Package:`results/mod-dist/PojuAdvisor-0.2.31-Windows-20261025-095641.zip`, SHA256
`4eb090d7601d7ff8ad8bcb16c94ab3cb90824fc8a26a0f2c54917f45ce54b514`.
All67 protected files remain unchanged; the next real-game launch loads0.2.31.
Subsequent0.2.32 component work refines raw vanishing-listener timing; it has
not replaced this installed payload or claimed a complete random campaign clear.

## Windows delivery · 0.2.58 · 2026-10-25 · superseded

The current installation contains committed `4d67d918` Advisor/Model/FixtureArchive
DLLs, identical to the Stygian/LazarusLeague natural sixth-battle native win and
independent frozen replay (50 inputs, Pyre59, four zero failure counters).
The route came from offline root search; BUILD.json explicitly marks
OfflineRootPlan and DefaultSearchBudgetAccepted=false. No random campaign
eight-battle clear is claimed. The later0.2.59/60 catalog calibrations are not installed.

Package:`results/mod-dist/PojuAdvisor-0.2.58-Windows-20261025-161647.zip`, SHA256
`4e0066f672a3d8232920cab9918e1a761890beaef7f4a480fec10ec70b55344c`.
Backup/receipt:`BepInEx/PojuBackups/RandomCampaign-20261025-161647/installation.json`.
All67 protected save/config/other-mod files are unchanged; F10,10000ms and two
workers are preserved. The real game was stopped; its next launch loads0.2.58.
No Mac package or full regression was run.

## Current Windows delivery · 0.2.61 · 2026-10-25

Committed`58dd14a0` fixes ordinary Hydra/graft equipment catalogs and front-damage
spell placement. The installed three DLLs exactly match random06 Hellhorned/
LazarusLeague Ring1 actual10000ms/two-worker native win and independent replay:
24 inputs, Pyre80, complete forecasts/state/RNG, four zero failure counters.
The generated-graft branch has its separate31-input native calibration pair;
this single opening win does not establish an eight-battle campaign clear.

Package:`results/mod-dist/PojuAdvisor-0.2.61-Windows-20261025-170843.zip`, SHA256
`d914b398c07d808083be5a5ee2308d533bb88123295c93459abf900a3d71945f`.
Backup/receipt:`BepInEx/PojuBackups/RandomCampaign-20261025-170843/installation.json`.
All67 protected save/config/other-mod hashes are unchanged; the real game was
stopped and its next launch loads0.2.61. No Mac package or full regression ran.

## Current Windows delivery · 0.2.63 · 2026-10-25

Committed`ded28633` includes repeated Infusion trigger merging, the no-OnCast
query shortcut and the calibrated Ritual of Battle Juice owner. Installed
DLLs exactly match random06 Ring4 actual10000ms/two-worker native victory and
independent replay:32 inputs, Pyre100->94, full forecasts/state/RNG and four
zero failure counters. The default route did not cast Ritual11; its positive
Juice boundary has a separate19-input independent native pair. Random06 has
four accepted victories so far; no eight-battle clear is claimed.

Package:`results/mod-dist/PojuAdvisor-0.2.63-Windows-20261025-174603.zip`, SHA256
`efaf210fde56f5679c0cc6d75047fcc8cadb865e537966b605a8c4985139f440`.
Backup/receipt:`BepInEx/PojuBackups/RandomCampaign-20261025-174603/installation.json`.
All67 protected save/config/other-mod hashes remain unchanged; F10,10000ms and
two workers are retained. The real game was stopped; its next launch loads
0.2.63. This supersedes0.2.61. No Mac package or full regression ran.

## 建议牌常驻高亮 · 0.2.439 · 2026-12-12

源码 `307ed7ed` 工作树（含本功能改动，未提交）。Advisor/Probe Release 构建通过；玩家
DLL 含三个 guidance 运行时类型，且排除 dev-only `AdvisorGuidanceProbe`。聚焦原生验收
（worker3/新版 2.3.1 沙箱；worker1/2 沙箱为旧构建，缺 `SetupForCardChoice`）通过：
profile `.probe-runs/full-battle-units-spells-and-junk-20261212-193534-7e929c10`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、四项失败计数 0、
`NativeSeconds=101.06`、Trace SHA256
`0c65f7b57273a81afa2e6981cf33f2bae60ca4e719e0addaf76dfbb1fbf39d47`；
`PLAYER-ADVISOR-GUIDANCE-PASS persistent=1 placement=1 deselect=1 raycasts=1 dim=1
projection=1 purity=1`，既有 presentation/UI/browse 检查保持通过。详见
[advisor-guidance-highlight.md](advisor-guidance-highlight.md)。

已安装到 `F:/SteamLibrary/.../BepInEx/plugins/PojuAdvisor`（2026-12-12 19:38:25，
游戏停止时）；备份/凭据 `BepInEx/PojuBackups/GuidanceHighlight-20261212-193825/
installation.json`，配置哈希未变。工作树未提交，未生成/校验 macOS 发布包，未跑完整回归。

## 实时调试快照与 0 血终局修正 · 0.2.440 · 2026-12-12

源码 `307ed7ed` 工作树。Advisor/Probe Release 构建通过。聚焦原生验收（worker3）：
profile `.probe-runs/full-battle-units-spells-and-junk-20261212-200958-3e10f45e`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、四项失败计数 0、
`NativeSeconds=110.29`、Trace SHA256
`2161f0bed0a2e49fcb8faa1127d7546b36ade346d497e3b2ea0118950e7258c4`。
新增 `PLAYER-ADVISOR-FORECAST-SCOPE-PASS cases=8`（0 血终局显示检查）、
`PLAYER-ADVISOR-DEBUG-SNAPSHOT-PASS bytes=2919400`（只读快照，计数不变），
既有 guidance/presentation/UI/browse 检查保持通过。

0 血终局：`RoomCombat.Finish` 在薪火死亡且未复活时将 `BattleWon` 改为
`PlayerDefeated`；显示端对 `BattleWon` + 终局薪火 ≤0 输出“终局存疑”。这是按原生
`HandleTowerHPChanged` 停止顺序的保守修正；同一结算首领死亡 + 薪火归零的专项原生
对拍仍待补齐，实时快照用于后续采样。详见
[advisor-live-debug.md](advisor-live-debug.md)。

安装：2026-12-12 20:15:37 游戏正常退出后自动替换完成（游戏停止时），三个安装 DLL
与验收构建逐字节一致：Advisor `f454d787...41092`、Model `6cb84d18...77b71`、
FixtureArchive `014dd797...670c7`。备份/回执
`BepInEx/PojuBackups/DebugSnapshot-20261212-201207/installation.json`。下次启动加载
0.2.440；配置哈希在替换前未变。未跑 Mac 构建、完整回归，未提交 Git。

## OfferingToken 弃 Treasure 间接施法 · 0.2.441 · 2026-12-12

源码 `307ed7ed` 工作树。`CardChooseDiscardModel.Apply` 新增 `onTreasure` 并透传到
`HandRemovalModel.Apply`；`CardSpells` 的 `ChooseDiscard` 传入 `Treasure` 回调。
`IndirectSpellModel` 将遗物保护收窄为开局/设置/出生/静态 effect 白名单，
`DamageOnExhaust` 仅在被弃 Treasure 无 Exhaust/Consume 特性时放行；未知回调、
OnCast/OnUnplayed 及白名单外遗物仍拒绝。详见
[treasure-indirect-casts.md](treasure-indirect-casts.md)。

实机快照模型重放：接线前拒绝；接线后因额外遗物回调拒绝；收窄白名单后同一动作在
原遗物状态下 Supported；清空遗物对照也 Supported。聚焦原生验收（worker3）：
profile `.probe-runs/full-battle-units-spells-and-junk-20261212-202936-721919cc`，
`ExitCode=0`、`NativeWon=true`、四项失败计数 0、`NativeSeconds=110.38`、Trace
SHA256 `54c68b98ee224e72d7aafb5a6c362d8fb02ed01fde6c744ab586b551444311d3`；
forecast/debug snapshot/guidance 及既有检查保持通过。

**限制**：尚未为“高 Covenant 遗物下 OfferingToken 弃 Treasure 的完整列车间接施法”
构造专项原生对拍；当前结论来自实机快照重放与遗物 effect 审计。下一步按 F9 采样该
动作前后原生态，若差异则收紧白名单。

安装：2026-12-12 20:33:41 游戏正常退出后自动替换完成（游戏停止时），三个安装 DLL
与验收构建逐字节一致（Advisor `918cc1c6...59d`、Model `d46612b6...4b`、
FixtureArchive `014dd797...0c7`）；游戏随后重新启动并加载 0.2.441。备份/回执
`BepInEx/PojuBackups/TreasureIndirect-20261212-203143/installation.json`，配置
哈希未变。未跑 Mac 构建、完整回归，未提交 Git。

## 开局三层覆盖与重复种子去重 · 0.2.442 · 2026-12-12

`BattlePlanner.PlanCore` 在 `UseTacticalSeed == true` 且未触发 `BossTargetAlternate`
分叉时跳过同一首选楼层的重复 `strength` 遍历（消除 `CachedPolicies` 空耗节点），并
新增 `secondaryDeploymentRooms` 在共享预算内补跑未覆盖的可部署开局楼层；
`ParallelBattlePlanner.Plan` 过滤 `Enabled && !IsPyre && !SummonBlocked` 备用层，在
开局部署时让 2 线程（Worker 1 补跑）和 1 线程均覆盖全部三层。详见
[opening-floor-search.md](opening-floor-search.md)。

实机 0.2.441 F9 快照（`Level2BattleJunker`，Distance 1，Turn 0，薪火 32）在
`MaxNodes=256`、`SearchWorkers ∈ {2, 1}` × `PreferredFloor ∈ {3, 2, 1}` 全部 6 组
配置下均找到第 2 层部署 6 回合胜局（`BattleWon`，薪火 `32 → 26`，32 步，
`CachedPolicies=0`，独立重放一致）。规划器相关模型检查（含 `SearchPruningChecks`、
`ParallelOpeningPortfolioChecks`、`ParallelPlannerChecks`、`EarlyStopChecks`、
`DeploymentAdviceBudgetChecks`、`Check-BattlePlanner`、`Check-BattleAdvisor` 等）通过。

聚焦原生验收（worker3）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261212-211136-d22ca20f`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数 0、`NativeSeconds=97.12`、Trace SHA256
`0d391f87f384ce502b1e0da09d7a7aee93eb994a62bfca18c983694aeb7e3c09`；
`PLAYER-ADVISOR-PASS version=0.2.442.0 publications=30`，forecast/debug snapshot/
guidance/presentation/browse/history 检查全部通过，日志 `cachedPolicies=0`。

安装：2026-12-12 21:19:26（游戏停止时）完成备份与替换，三个安装 DLL 与验收构建逐字节
一致（Advisor `45cbdec4...889`、Model `fa18208a...25c`、FixtureArchive
`014dd797...0c7`），备份/回执
`BepInEx/PojuBackups/OpeningFloorSearch-20261212-211926/installation.json`，配置
哈希未变。未跑 Mac 构建与全量回归。

## 搜索算法与模拟热路径性能优化 · 0.2.443 · 2026-12-12

在模拟/校验/状态键热路径实施零语义变更优化：无锁缓存不可变 `CombatRelicState` /
`CombatContext` / `TriggerCountState` / `BattleSpawnPoints` 校验结果，`CombatContext` /
`CombatUnit` / `BattleStatistics` / `RoomCombatState` 高频派生改用 `MemberwiseClone()`
与零分配循环，消除 `ApplyRelicUnitUpgradeTriggers` 循环闭包与 `TriggerCountModel`
重复去重分配，并预计算 `BattleStateKeys` 常用标量与前缀。搜索算法层在
`ParallelBattlePlanner` 消除 Worker 1 重复确定性基线，并将 `BattlePlanner.PlanCore`
的 Beam 子节点展开统一为战术策略续跑 `TacticalRollout`（延迟首回合状态建键去重，
消除空手 `Rollout` 丢弃剩余手牌的短视界陷阱）。详见
[search-performance-optimization.md](search-performance-optimization.md)。

.NET 8 基准下 `PlayCard` 提速 3.5×–8.7×、分配下降 78%–92%，`EndTurn` 提速 3.2×、
分配下降 81%；10 场 256 节点并行整场搜索提速 2.8×–4.6× 且全部通过完整状态/RNG 重放；
`FragileDefault` 3 秒滚动预测展开节点从 309 增至 999、胜局薪火从 2 血提升至 12 血。
`Check-SolverCompletion.ps1`（2,875 份归档与全部机制/负向守卫）、`Check-BattlePlanner`、
`Check-BattleAdvisor`、`Check-DefaultAdvice` 及全部并行/剪枝/早停/预算检查均通过。

聚焦原生验收（worker3，Unity Mono）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261212-224936-1d0fd5b9`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数 0、`NativeSeconds=95.11`、Trace SHA256
`ce4be2d35a86d3d3456618a44385d5f177409d1de3653def4f42411036005d85`；
`PLAYER-ADVISOR-PASS version=0.2.443.0 publications=30` 及全部 UI/guidance/presentation/
browse/history/debug snapshot 检查通过。实机 Unity Mono 首回合热态 256 节点全部完成
耗时 `1875.1ms`（此前 0.2.442 在 `3003.7ms` 超时仅展开 130 节点，吞吐提升 **3.15×**）。

安装：2026-12-12 22:51:50（游戏停止时）完成备份与替换，三个安装 DLL 与验收构建逐字节
一致（Advisor `b906f949...92d`、Model `21d72d16...0c4`、FixtureArchive
`c9aa99ee...b82`），备份/回执
`BepInEx/PojuBackups/SearchPerfOpt-20261212-225149/installation.json`，配置
哈希未变（`85ab790c...a0`）。未跑 Mac 构建与全量千归档回归。

## 高契约飞行 Boss、肉团泰坦试炼召唤与弃牌 Treasure 间接施法泛化 · 0.2.444 · 2026-12-13

`TrueFinalBossCovenantModel.CalibratedOuterBossOwners` 新增严格升序契约等级校验
`OrderedOwners`，并对已建模的战役飞行 Boss（Ring 8 三 Boss、Ring 3 `Arkion` /
`Fleshweaver` 全三系、Ring 6 `AngelDuo` / `Cael` / `CaelTrial` 全三系）泛化放行
`CalibratedOrdinaryWaveOwners`（契约 1–10）；`OuterBossDefinitions.CalibratedCaelTrial`
保留契约 2 `+700 HP` 守卫并在高契约校验非负 `BirthStats` 与契约来源；
`TriggeredSummonModel.KnownFleshweaverTrial` 放行经 `ValidateBirthStats` 校验的契约
`BirthStats`（`KnownAthaneRock` 保留原门控）；`IndirectSpellModel.SafeIndirectTreasureEffects`
补齐不触发出牌回调的占位/视觉/开局/抽选/静态属性/出生/终局类遗物 effect（含
`BalatroEventGrosMichel` 与 `Enemy_Boss_Level3_ImmortalMass_*_TitanTrial`）。详见
[high-covenant-outer-bosses-and-treasure.md](high-covenant-outer-bosses-and-treasure.md)。

实机契约 10 + 泰坦试炼 F9 快照（`snapshot-20261212-134312-516-manual-g67.json`，
`Level3ImmortalMass_MoreMass`）全 6 组配置均达到 `UnsupportedAttempts=0`，正常生成
`7/800`、`mass=12` 肉团并完成小肉团受击召唤与弃牌 `Treasure` 间接施法，完整状态/RNG
重放一致且 5 项负向守卫均拦截。Fleshweaver 三系试炼、Cael 全部 4 组试炼、AngelDuo /
Arkion 契约 3 与 10、Athane 召唤、Devote Treasure、OriginalOpeningForsaken 契约 10、
`Check-CovenantOuterBosses -StartingRank 10` 均通过。

聚焦原生验收（worker3）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261213-000842-4543493b`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数 0、`NativeSeconds=85.63`、Trace SHA256
`0384754e62c3b7113e4d1f31b2daad69d70b2897169a02c505aa5deea2f407d1`；
`PLAYER-ADVISOR-PASS version=0.2.444.0 publications=30` 及全部既有检查通过。

安装：2026-12-13 00:10:27（游戏停止时）完成备份与替换，三个安装 DLL 与验收构建逐字节
一致（Advisor `84fb811e...0e`、Model `1b9647c1...22`、FixtureArchive
`65a7c007...17`），备份/回执
`BepInEx/PojuBackups/HighCovenantBossAndTreasure-20261213-001027/installation.json`，
配置哈希未变（`85ab790c...a0`）。未跑 Mac 构建与全量千归档回归。

## 动态节点预算、开局阵型多样性与站位前端高亮优化 · 0.2.445 · 2026-12-13

`BattleAdvisorOverlay.SearchMaxNodes` 按用户配置时长动态缩放节点上限（3s=256、
10s=853、30s=2048）；`BattleTacticalPolicy` / `BattleHeuristicPolicy` /
`BattlePlanner` / `ParallelBattlePlanner` 计入 `Titanite`、`Armor`、`Titanskin`、
`Reanimate`、`Multistrike`，将墓碑 `OnDeath` 单位优先放前排，支持带抽弃/后续效果的
敌方房间法术，并在主力强于勇者且容量冲突时补充非勇者优先开局种子；
`AdvisorPlacementHighlight` 改用暖金插入光柱 + 下拉箭头 `▼` + 邻居/槽位条标签
（`● ● [★] ●`），悬停对准建议槽位时切亮绿 `✓ 已对准`，侧边面板同步显示实景站位提示。
详见 [dynamic-budget-and-slot-guidance.md](dynamic-budget-and-slot-guidance.md)。

实机契约 10 肉团快照（`snapshot-20261212-134312-516-manual-g67.json`）在 3s(256n)
即搜出完整胜局 `41->28`，10s(853n) 与 30s(2048n) 提升至 `41->40`；2 环契约 10
快照（`g1`）在 10s(853n) 升级为无伤 `32->32`（全部通过独立状态/RNG 重放）。10 场基准
`wins=7/10`、`totalWinPyre=234`（`OpeningPortfolio` `37->53`）；`Check-BattlePlanner`、
`Check-BattleAdvisor`、`Check-DefaultAdvice`（Targets/Keys/FragileStrategy/FragileNative）
及多项预算/策略回归均通过。

聚焦原生验收（worker3）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261213-011731-3f6550a4`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数 0、`NativeSeconds=86.22`、Trace SHA256
`dd57eebbedd62610fa55f07a99dd3fd5f3e4462861f021b1bb9da5b4e36003e4`；
`PLAYER-ADVISOR-PASS version=0.2.445.0 publications=30`、
`PLAYER-ADVISOR-BUDGET-PASS changes=4 newSearches=0 persisted=true`、
`PLAYER-ADVISOR-GUIDANCE-SLOT room=2 position=0 targetUnit=0 slotShown=True slotLabel=第 1 位（空层）`、
`PLAYER-ADVISOR-GUIDANCE-PASS` 全部通过。

安装：2026-12-13 01:19:37（游戏停止时）完成备份与替换，三个安装 DLL 与验收构建逐字节
一致（Advisor `38016bae...e7`、Model `29b5bdce...21`、FixtureArchive
`cedd5f2d...9b`），备份/回执
`BepInEx/PojuBackups/DynamicBudgetAndSlotGuide-20261213-011937/installation.json`。
未跑 Mac 构建与全量千归档回归。

## 连打站位引导优化、多核根分裂并行与渐进式胜局刷新 · 0.2.446 · 2026-12-13

`BattleAdvisorOverlay.Guidance` 放行连打临时步骤（`stepIndex > 0`）与渐进胜局期间持续
显示楼层/站位光柱；`AdvisorPlacementHighlight` 改用屏幕投影精确计算单单位楼层前后方向、
在槽位条加 `后 ... 前` 端标并在顶层防箭头重叠。`ParallelBattlePlanner` / `BattlePlanner`
/ `AdvisorPlugin` 将 `SearchWorkers` 扩展至 `1..8`（16 核默认 6 线程），开局并发覆盖全楼层
与非勇者优先种子，Beam 根节点按 `beamPartitionIndex/Stride` 互斥分裂防重复；
`BattleAdviceSession` / `BattleAdvisorOverlay` 新增经 `VerifyAndRetain` 全验证的渐进式
胜局（`session.Progressive`）即时上屏与出牌零重搜续行复用。详见
[multi-worker-and-progressive-guidance.md](multi-worker-and-progressive-guidance.md)。

离线验证：6 线程下 `g67`（3 环肉团契约 10）3s 即搜出 `41->40` 胜局（首胜 `781ms`），
端到端渐进会话于 `1952ms` 发布全验证 48 步胜局并在落牌后 `59ms` 零重搜复用剩余 47 步；
10 场 6 线程 3s 基准 `10/10 Verify=OK`、`totalWinPyre` 从 `234` 升至 `249`；
`Check-BattlePlanner`、`Check-BattleAdvisor`、`--parallel-opening-portfolio/horizon/merge-only`
及全部预算检查均通过；4 个工程 Release 编译 0 错误。因用户真实游戏正在运行，隔离原生
验收与 Steam 离线安装留待关闭游戏后执行。

## 悬停预览单位偏移续行复用修复 · 0.2.447 · 2026-12-13

定位并修复玩家实机拖拽怪物牌落牌后立即触发整场重搜的缺陷：原生 `PreviewCardPlay` 在悬停预览期
生成的临时单位会留存为已销毁 `SpawnedInPreview` 幽灵（如 `g3` 占 `id=2` 使真实单位移至 `id=3`、
`NextUnitId 3->4` 并推进预览专用 `TestRng`），导致精确续行匹配失配。新增
`PreviewContinuationReuse` 与 `BattleStateKeys.PreviewNormalization`（公开键行为 100% 不变），
在严格保留全部游戏状态/卡牌/能量/统计/`BattleRng`/`RngStreams` 全图校验的前提下，对非幽灵单位建立
单调规范 ID 映射，并从真实实机根独立重放剩余步骤（自动重映射后续 `TargetUnitId`/`ActivatorUnitId`
如 `6->7`）以生成全新 `VerifiedAdviceContinuation`。详见
[hover-preview-continuation-reuse.md](hover-preview-continuation-reuse.md)。

实机快照验证：`g1 -> g3` 以 `searches=1`、`ReusedWinningContinuation=True` 零重搜复用剩余 47 步
并正确重映射雷克特技能 `actor 6->7`；`g1 -> g5` 站位错误与 `Energy+1` / `RngStream^1` 均严格拒绝；
`g1 -> g3 -> g5` 连续双悬停与未轮询连打均以 `searches=1` 复用并通过 `BattleAdviceSession.Verify`。
离线回归 `Check-BattleAdvisor`（含新增 `PREVIEW-CONTINUATION PASS steps=50`）、
`Check-OrdinaryAdvice`、`Check-FloorBrowseAdvice`、`Check-BattlePlanner`、
`--ability-cache-continuation-only` 及预算/键检查均通过；`Advisor` / `Probe` / `ModelChecks`
Release 编译 0 错误 0 警告。

聚焦原生验收（worker3，同时覆盖 0.2.446 + 0.2.447）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261213-100917-dfef8b58`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数 0、`elapsedSeconds=86.55`、Trace SHA256
`df484f72c9f2bb198b6d5fb2254ac9456788c1f48766c3699a8ae96d60d41ace`；
`PLAYER-ADVISOR-PASS version=0.2.447.0 publications=30`、`PLAYER-GUIDANCE-PASS`、
`PLAYER-PRESENTATION-PASS`、`PLAYER-ADVICE-HISTORY-PASS`、
`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (902 contexts)` 全部通过。

安装：2026-12-13 10:11:04（确认游戏未运行）备份旧版 `0.2.445` 并离线安装 `0.2.447.0`，三个安装 DLL
与验收构建逐字节一致（Advisor `77ea7090...f5`、Model `2c4ab2a0...01`、FixtureArchive `c4e6b073...9f`），
配置文件哈希未变（`91e83da6...4e`），备份/回执
`BepInEx/PojuBackups/HoverPreviewContinuationReuse-20261213-101103/installation.json`。
未跑 Mac 构建与全量千归档回归。

## 常驻 .NET 8 外部多核搜索进程与 Mono 降级保护 · 0.2.448 · 2026-12-13

实机 6 线程日志证实 Unity 2022.3 Mono 的 Boehm GC 全局堆锁导致 6 线程在 10 秒内总模拟仅
`2,526` 次（与 2 线程 `2,428` 次几乎持平）。新增常驻 `.NET 8` 后台搜索守护进程
`PojuPlannerWorker`（`src/PlannerWorker/`、`src/Probe/PlannerWorkerProtocol.cs`、
`src/Probe/PersistentDotNetPlanner.cs`），通过 4 字节长度前缀二进制管道 + `PreserveReferencesHandling.Objects`
通信，内置 `--parent-pid` 监控与零杀进程热取消；并在 `BattleStateKeys` 新增跨运行时 `targetCoreLib`
对齐（公开键与冻结摘要 100% 不变），使 `.NET 8` 生成的 `RootKey`/`FinalStateKey` 与全部续行键
同 Unity Mono 逐字节一致；无 `.NET 8` 守护进程时无缝降级回内置 Mono 搜索并自动限制为 2 线程避免
Boehm GC 争抢。详见 [dotnet8-persistent-worker.md](dotnet8-persistent-worker.md)。

实机肉团契约 10（`g1`）6 核对比：10 秒模拟次数从 Mono `2,526`（未出胜）升至 `.NET 8` 守护进程
**`15,759`**（6.24× 吞吐），`2.79s` 流式上屏已验证 `41 → 40` 胜局，`verifyMs` 从 `2,120ms` 降至
`471.6ms`（3 秒预算亦可稳定搜出 `41 → 40`）。离线回归 `Check-BattleAdvisor`（含
`PREVIEW-CONTINUATION PASS` 与 `DOTNET-WORKER PASS`）及 `STATE-KEY PASS` 全部通过；4 个工程
Release 编译 0 错误 0 警告。

聚焦原生验收（worker3 实测 Unity Mono ↔ `.NET 8.0.29` 零降级通信）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261213-112048-c0807eee`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数全 0、`elapsedSeconds=82.86`、Trace SHA-256
`1922b98d6c3f3c8a7e3063c3df7edcdda3e96663197c110d29596fc5e3ee2c72`；
`PLAYER-ADVISOR-PASS version=0.2.448.0 publications=30`，日志实证零降级、2 线程预热搜索从
`1,885.3ms` 降至 `407.0ms`（4.63×）、验证从 `307.9ms` 降至 `66.8ms`（4.61×），全部 27 步后续
走 `verified-continuation`，退出后零孤儿进程。

安装：2026-12-13 11:23:13（游戏未运行）备份 `0.2.447` 并安装 `0.2.448.0` 插件三 DLL 至
`BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`
（逐字节 SHA-256 校验一致，Advisor `024b2844...41`、Model `9d1e3c51...82`、PojuPlannerWorker.exe
`d35282a6...18`），配置文件哈希未变（`f5269714...2f`，保持 `SearchWorkers = 6`），回执
`BepInEx/PojuBackups/DotNet8PersistentWorker-20261213-112312/installation.json`。
未跑 Mac 构建与全量千归档回归。

## 终局尾部修复搜索与契约 5+ 薪火早停恢复 · 0.2.449 · 2026-12-13

实机 3 环肉团契约 10 第 1 回合快照（`snapshot-20261213-035955-505-manual-g1.json`）在 6 核
`.NET 8` 下 10s/30s 仍停在“仅预测 7 回合”，定位出三个通用算法瓶颈并彻底修复：
（1）在 `BattlePlanner.PlanCore` 与 `ParallelBattlePlanner` 新增 **终局尾部修复（Endgame Suffix Repair）**，
对临近/已达全部波次终局（`Phase + 1 >= Waves.Count && QueuedTrueFinalBoss == null`）的深层回合边界锚点，
在单线程累计受控子预算（≤30% 时间且 ≤2.2s、≤256 节点）与跨线程去重下调用 `ExactBattleSolver.MinimizeCore` /
受限 mini-Beam 局部修复后缀，搜出胜局直接拼接并渐进上屏；
（2）在 `BattleEarlyStop` 允许非负直接薪火伤害（如契约 5+ `复仇碎片` `Damage -> Pyre`）保留薪火上界，恢复所有契约 5+ 对局的满血提前停搜；
（3）在 `BattleAdvisorOverlay` 为 `.NET 8` 守护进程新增 `DaemonSearchMaxNodes`（保留原有 `SearchMaxNodes` 供 Mono 与回归探针不变）。详见 [endgame-suffix-repair.md](endgame-suffix-repair.md)。

实机 3 份契约 10 F9 快照 6 核 10s 前后对比（全通过独立完整状态/RNG 重放）：
肉团第 1 回合 `035955` 从 30s 未出胜（7 回合部分）→ **`2.81s` `BattleWon 41 → 41`（`early=True`）**；
肉团第 0 回合 `012915` 从 10s `41 → 40` → **`3.10s` `BattleWon 41 → 41`（`early=True`）**；
乞求者第 0 回合 `123437` 从 30s 未出胜（6 回合部分）→ **`4.20s` `BattleWon 32 → 32`（`early=True`）**。
离线回归 `Check-BattleAdvisor`（含新增 `SUFFIX-REPAIR PASS` 与 `DOTNET-WORKER PASS`）、`EARLY-STOP PASS`、
`Check-BattlePlanner`、`Check-OrdinaryAdvice` 与 `Check-DefaultAdvice`（`Keys,Native,FragileStrategy,FragileNative,Targets`）全部通过。

聚焦原生验收（worker3 实测 `0.2.449.0` Unity Mono ↔ `.NET 8.0.29` 零降级通信）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261213-123632-a758c9e5`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数全 0、`elapsedSeconds=75.76`、Trace SHA-256
`5e20c8724b5b523f9cd51f8460cb47c0481038c5245556bd6321b4eeca0e2171`；
`PLAYER-ADVISOR-PASS version=0.2.449.0 publications=26`、`PLAYER-GUIDANCE-PASS`、
`PLAYER-PRESENTATION-PASS`、`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (853 contexts)`，
日志实证零降级、3 次搜索全部 `stoppedEarly=True pyreHealthBound=80`（预热后 `791.0ms`、`verifyMs=54.5ms`），
全部 23 步后续走 `verified-continuation`，退出后零孤儿进程。

安装：2026-12-13 12:38:19（游戏未运行）备份 `0.2.448` 并安装 `0.2.449.0` 插件三 DLL 至
`BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`
（逐字节 SHA-256 校验一致，Advisor `cd79c237...03`、双边 Model `002cc5d3...15`、PojuPlannerWorker.exe
`d836d25e...64`），配置文件哈希未变（`023c4a57...82`），回执
`BepInEx/PojuBackups/EndgameSuffixRepair-20261213-123819/installation.json`。
未跑 Mac 构建与全量千归档回归。

## 肉团预览召唤幽灵续行修复与 Undo/Restart 附魔重置 · 0.2.450 · 2026-12-13

实机 `LogOutput.log`、`advice.jsonl` 及 `g7` / `g23` / `g39` F9 快照定位出三个关联问题并一次修复：
（1）在 `PreviewContinuationReuse.CollectPreviewGhosts` 中豁免 `Enchantments.RetainedUnits` 内
`RoomIndex == -1`、`HasStatisticsListener != true`、无附魔光环且在 `SpawnPoints` 中已标记为
`SpawnedInPreview=true, Current=null, LastKnown=null` 的预览战斗召唤幽灵（如肉团小怪 `MiniFleshweaver`，
其 `Preview=false, IsDestroyed=false`），修复每次拖牌出牌均失配重算的问题；
（2）在 `EnchantmentBattleScenario` 中将静态 `observed` 严格绑定至当前 `FullBattleTrace` 并在
`FullBattleTrace` 构造时同步调用 `ResetAdvisorSession()`，同时对 `retained` 与 `enchanters` 做 `UnitId`
去重防御，根除 Undo Turn / Restart Battle 后旧单位残留引发的 `Live and retained enchantment identities must be unique.` 永久报错；
（3）在 `PlannerWorkerProtocol` / `PlannerWorker` / `PersistentDotNetPlanner` 中区分 IPC 错误与模型规划异常（`PlannerFault = true`），避免模型异常误杀或禁用健康的常驻 `.NET 8` 守护进程。详见 [preview-ghost-and-restart-fix.md](preview-ghost-and-restart-fix.md)。

实机验证：`g1 → g7 → g23` 连续 11 步（跨 3 回合、含 19→44 个小肉团与怪物预览幽灵）在 `BattleAdviceSession`
下归一化 SHA-256 全程逐字节一致，`searches=1` 全程零重算续行（`steps=50→47→39`）。离线回归
`Check-BattleAdvisor`（含新增 7 项负向控制 `PREVIEW-CONTINUATION PASS`、3 次连续 `PlannerFault` 保活
`DOTNET-WORKER PASS`、`SUFFIX-REPAIR PASS` 与 3 组自然原生对）、`EARLY-STOP PASS`、`STATE-KEY PASS` 全绿。

聚焦原生验收（worker3 实测 `0.2.450.0` Unity Mono ↔ `.NET 8.0.29` 零降级通信）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261213-145808-a32d75c7`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数全 0、`elapsedSeconds=75.87`、Trace SHA-256
`c77304708281fe65828615386429eda09892cd649b395882a7a1e97e13e0f258`；
`PLAYER-ADVISOR-PASS version=0.2.450.0 publications=26`、`PLAYER-GUIDANCE-PASS`、
`PLAYER-PRESENTATION-PASS`、`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (836 contexts)`，
日志实证 `FallbackOrUnavailableCount=0`，3 次搜索全 `stoppedEarly=True pyreHealthBound=80`
（预热后 `842.0ms`、`verifyMs=54.5ms`），后续 23 步全走 `verified-continuation`，退出零孤儿进程。

安装：2026-12-13 14:59:44（游戏未运行）备份 `0.2.449` 并安装 `0.2.450.0` 插件三 DLL 至
`BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`
（逐字节 SHA-256 校验一致，Advisor `430b766d...34`、双边 Model `619566bb...b1`、PojuPlannerWorker.exe
`8e2faafd...fe`），配置文件哈希未变（`25b21cba...c6`），回执
`BepInEx/PojuBackups/PreviewGhostAndRestartFix-20261213-145944/installation.json`。
未跑 Mac 构建与全量千归档回归。

## .NET 8 守护进程续算加速、献祭代币异步弃牌修复与选牌/技能高亮 · 0.2.451 · 2026-12-13

针对 `0.2.450` 实机体验反馈与 F9 快照（`g1`/`g7`/`g13`/`g15`/`g57`）完成四项交付：
（1）在 `BattleAdviceSession` / `VerifiedAdviceContinuation` / `SelectionAdviceReuse` / `PreviewContinuationReuse`
与 `PojuPlannerWorker`（8 条 LRU 缓存 + 紧凑 `"reuse"` RPC + `PipelinedKeyHasher` 双线程并行哈希）实现
O(1) 精确续算快路径 + `.NET 8` 守护进程续算卸载，在保持完整独立状态/RNG 验证与 `BattlePreviewEnabled` 不变的前提下，
22MB 真实血肉编织者场面 O(1) 精确命中降至 **`5.3 ms`**、45 步悬停/楼层切换续算降至 **`169.4 ms`**、
偏离路径 `miss` 检测降至 **`295.8–303.8 ms`**（较旧版 Unity Mono `2.0–5.7 s` 提速 **9×–33×** 以上）；
（2）在 `CardSpells` / `BattleActions` 修复 `OfferingToken`（`ChooseDiscard(Discard)`）在手牌数 `> 1` 时因原生
`CardManager.SelectCardFromHand` 异步打开 `HandSelectionUI` 导致的弃牌堆顺序 `[OfferingToken, chosen]`，保留单手牌
`automaticallySelectLastCard` 同步顺序，并更新 `OriginalOfferingTokenScenario` / `PlayerAdvisorProbe` 走真实原生
`HandSelectionUI` 确认与 3 份 `OfferingToken` 归档及清单；
（3）在 `AdvisorGuidanceHighlight` / `BattleAdvisorOverlay.Guidance` 新增原生 `HandSelectionUI` 选牌青色脉冲描边与
`"建议弃牌/消耗/保留/复制/永冻 · 第 X 张"` 徽章（严格只读、保持 `SetTarget` 3 参反射签名不变）；
（4）新增 `AdvisorAbilityHighlight` 并扩展 `AdvisorPlacementHighlight` / `AdvisorGuidanceGeometry`，当下一步为单位技能或房间技能时
常驻高亮楼层框、施法单位、技能图标（`CharacterUI.GetUnitAbilityActiveRect()`）、跳动 `▼` 指针与离屏上下方向横幅，点选技能后
自动切换为目标楼层/单位/站位高亮。详见 [continuation-reuse-speedup.md](continuation-reuse-speedup.md)。

离线回归：`Check-BattleAdvisor`（含新增 O(1) 命中 + 守护进程后缀偏移续算 + 偏离 `Miss` + 未知键 `cache-miss` 的 `DOTNET-WORKER PASS`，
2 轮 50 步幽灵续算合计 `663.2 ms`）、`Check-OrdinaryAdvice`、`Check-DefaultAdvice -Case Keys`（`STATE-KEY PASS`）与 `-Case Native`
（`PLAYER-NATURAL-RING7-DEFAULT-WIN PASS`）、`Check-SolverCompletion`（含全部 5 项 `OfferingToken` 检查、卡片/遗物覆盖清单校验）与
`--early-stop-only`（`EARLY-STOP PASS`）全部通过。

聚焦原生验收（worker3 实测 `0.2.451.0` Unity Mono ↔ `.NET 8.0.29` 零降级通信）：
- 两份真实 `HandSelectionUI` `OriginalOfferingToken` 原生录制（常规弃牌 & 弃刚抽牌）均 `ExitCode=0`、`Mismatches=0`、`NativeWon=true`；
- 完整 `PlayerAdvisor` + `AdvisorPresentation` + `AdvisorGuidance`：profile
  `.probe-runs/full-battle-units-spells-and-junk-20261213-164222-4be1d0b9`，
  `ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
  四项失败计数全 0、`elapsedSeconds=80.48`、Trace SHA-256
  `1d5de1239c6c87b2916ffb9a24796c8f1af3cffa2f641133154fa65cad844101`；
  `PLAYER-ADVISOR-PASS version=0.2.451.0 publications=26`、`PLAYER-GUIDANCE-PASS`、
  `PLAYER-PRESENTATION-PASS`、`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (1026 contexts)`、`FallbackOrUnavailableCount=0`，
  实机 Unity Mono 中 3 步精确续算 `reuseCheckMs=0.0 ms`，悬停续算 `reuseCheckMs=39.1–58.0 ms`，退出零孤儿进程。

安装：2026-12-13 16:44:37（游戏未运行）备份 `0.2.450` 并安装 `0.2.451.0` 插件三 DLL 至
`BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`
（逐字节 SHA-256 校验一致，Advisor `8635c584...a1`、双边 Model `e66d5693...3c`、PojuPlannerWorker.exe
`a965c261...a3`），配置文件哈希未变（`72d3340b...0e`），回执
`BepInEx/PojuBackups/DaemonReuseAndAbilityHighlight-20261213-164436/installation.json`。
未跑 Mac 构建与全量千归档回归。

## 技能高亮残留修复、部署预览拷贝组保留与搜中悬停防取消 · 0.2.452 · 2026-12-13

针对 `0.2.451` 实机体验反馈与会话日志完成三项修复与可观测性增强：
（1）拆分 `AdvisorAbilityHighlight`、`AdvisorGuidanceHighlight`、`AdvisorPlacementHighlight` 的
`Hide()`（清除 `Authorized` 与全部目标引用后隐藏）与 `HideVisuals()`（供 `Refresh()`/`OnDisable()`
瞬态隐藏，避免技能触发后因 `Authorized` 未清零在下一帧 `LateUpdate` 被重新点亮导致高亮残留），并在
`AdvisorAbilityHighlight.Refresh()` 增加 `ActorUnit.CanActivateUnitAbility()` 守卫；
（2）在 `BattleSpawnPointProbe.Capture` 的 `CanonicalDecisionCapture` 分支中，将存活单位仍引用的预览拷贝组一并并入
`canonicalGroups`，修复重开战斗后部署阶段触发 `Uncaptured retained physical reference.` 的捕获失败，
且当不存在此类引用时保持与旧版逐字节一致；
（3）在 `PreparedBattleObservation` 与 `BattleAdviceSession.Observe` 接入
`PreviewContinuationReuse.HasPreviewOnlyDeltaCandidate && MatchesPreviewNormalized(..., ignoreRoomSelection: true)`，
在不放宽严格 `SelectionAdviceReuse.SameBattle` 语义的前提下避免搜中鼠标悬停/预览幽灵或 `BattleTest` RNG
微小偏差取消正在进行的搜索；修复 `BattleAdviceSession.Poll()` 变基分支未同步 `continuation` 的问题；
并将紧凑 `reuseMiss=...` 诊断字段贯通 `PreviewContinuationReuse` → `PojuPlannerWorker` IPC →
`PersistentDotNetPlanner` → `BattleAdviceSession` → `POJU-ADVICE` 日志。

离线回归：`Check-BattleAdvisor`（含新增 `PreviewContinuationChecks` 测试 `4c` 验证搜中悬停幽灵不取消搜索且顺利变基、
`DOTNET-WORKER PASS`、`SUFFIX-REPAIR PASS` 与 3 组自然原生对）、`Check-OrdinaryAdvice`（`ORDINARY-ADVICE-FOCUSED PASS`）、
`Check-DefaultAdvice -Case Keys`（`STATE-KEY PASS`）与 `--early-stop-only`（`EARLY-STOP PASS`）全绿。

聚焦原生验收（worker3 实测 `0.2.452.0` Unity Mono ↔ `.NET 8.0.29` 零降级通信）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261213-194643-4d1eb1e1`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数全 0、`NativeSeconds=81.38`、Trace SHA-256
`4bab582c2a63a03324ca36a11870fa2ae03688c7734e716ecc8645ef97ce5589`；
`POJU-DOTNET-WORKER ready pid=90208 runtime=.NET 8.0.29`、
`PLAYER-ADVISOR-GUIDANCE-PASS persistent=1 placement=1 deselect=1 raycasts=1 dim=1 projection=1 purity=1`、
`PLAYER-ADVISOR-PRESENTATION-PASS reuse=22`、`ROLLING-REPLAY-PASS decisions=24 mode=rolling`、
`DEPTH-PASS`、`FallbackOrUnavailableCount=0`。

安装：2026-12-13 19:48:26（游戏未运行）备份 `0.2.451` 并安装 `0.2.452.0` 插件三 DLL 至
`BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`
（逐字节 SHA-256 校验一致，Advisor `ba303e75...99`、双边 Model `c33792fd...c7`、FixtureArchive
`a8ed2680...62`、PojuPlannerWorker.exe `fa0d28e4...e9`），配置文件哈希未变（`b7276ff3...32`），回执
`BepInEx/PojuBackups/AbilityHighlightAndHoverRebase-20261213-194825/installation.json`。
未跑 Mac 构建与全量千归档回归。

## 选牌后建议面板滚动复位修复与右侧自动显隐滚动条 · 0.2.453 · 2026-12-13

针对 `0.2.452` 实机 F9 快照（`g17`）与诊断日志（`advice.jsonl` Seq 61–64）复现的“手牌高亮第 4 张而面板顶行显示第 3 步”问题完成修复：
（1）根因：打出 `献祭代币` 等需要选牌/提示的牌时，面板临时切为 1 行 `"选择 …"` / `"正在核对局面…"`；在 Unity `ScrollRect` 中
内容高度小于视口高度时 `verticalNormalizedPosition` 会返回 `0`（最底端），随后同回合复用续算触发 `preserveScroll` 将 `0` 写回，
把多步方案强行滚至底端隐藏第 1、2 步。
（2）在 `BattleAdvisorOverlay` / `BattleAdvisorOverlay.MixChoice` 新增 `bodyShowingPlan` 状态标记、`IsPlanScrollable()`、
`ReadPreservedScroll()` 与 `SetTransientBodyText()`，仅当先前确实展示方案且内容超出视口高度时才保留滚动位置，否则一律复位至顶部第 1 步；
同时在 `Plan viewport` 右侧添加 6px 自动显隐垂直 `Scrollbar`（`AutoHide`，不挤压正文宽度与悬停几何）。
（3）在 `AdvisorPresentationProbe` 新增 `CheckChoiceScrollReset()` 真实 Unity `ScrollRect` 回归测试（覆盖瞬态提示、短方案与长方案 3 种场景及滚动条校验）。

聚焦原生验收（worker3 实测 `0.2.453.0` Unity Mono ↔ `.NET 8.0.29` 零降级通信）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261213-203848-2d95b6e5`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数全 0、`NativeSeconds=84.17`、Trace SHA-256
`b295ee4a6ffdb1c2625254e362a7dd54aabfd38a1035e15dc340c1d181a24ff0`；
`PLAYER-ADVISOR-PASS version=0.2.453.0 publications=26`、
`PLAYER-ADVISOR-SCROLL-RESET-PASS cases=3 scrollbar=AutoHide`、
`PLAYER-PRESENTATION-PASS retainedInputs=106 pendingFrames=4868 reusedPublications=21 scrolledPublications=1 resets=2 budgetChanges=4 collapsedTurnResets=3`、
`PLAYER-ADVISOR-GUIDANCE-PASS persistent=1 placement=1 deselect=1 raycasts=1 dim=1 projection=1 purity=1`、
`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (962 contexts)`，退出零孤儿进程。

安装：2026-12-13 20:41:08（游戏未运行）备份 `0.2.452` 并安装 `0.2.453.0` 插件三 DLL 至
`BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`
（逐字节 SHA-256 校验一致，Advisor `eac5a8c8...41`、双边 Model `35a73333...8c`、FixtureArchive
`4bd59d18...e6`、PojuPlannerWorker.exe `7ec8da03...b8`），配置文件哈希未变（`a992a8c2...34`），回执
`BepInEx/PojuBackups/ScrollResetAndScrollbar-20261213-204038/installation.json`。
未跑 Mac 构建与全量千归档回归。

## 开局刷怪试炼 `Enemy_SpawnSpikeRocksT2` 原生标定 · 0.2.454 · 2026-12-13

针对 `0.2.453` 实机 Ring 4（`Level4BattleHunterAttackers`）F9 快照 `g1` 触发的
`Uncalibrated opening-spawn relic Enemy_SpawnSpikeRocksT2 (ddd058f2-9398-4e62-9636-ceed1c0bb419)` 完成标定与验证：
（1）在 `RelicOpeningSpawnModel.Validate` 接入 `Enemy_SpawnSpikeRocksT2`（3 条顺序 `RelicEffectSpawnUnitStartOfCombat`，
在 3/2/1 层各刷 1 只 `SpikyRockT2_BasicNonAttack` `844535d7-b067-489d-8715-1c0aea2b43f8`），复用既有
`HeroUnitBirthModel` 与 `EnemySpawningModel.ValidateBirthStats`，保持 `Enemy_SpawnHordeT1`、`SpawnRandomMorsels`
与未知开局遗物的严格校验不变；
（2）在 `OriginalOpeningMorselsScenario`、`FullBattleTrace`、`Run-FullBattleProbe.ps1`、`OpeningForsakenTrialChecks`
与 `ModelChecks` 接入 `-OriginalOpeningSpikeRocksTrial` / `--original-opening-spikerocks-only` 真实原生标定与 11 项负向控制校验；
（3）针对实机 Ring 4 F9 快照离线复演：`First EndTurn` 在 3/2/1 层正确刷出 `SpikyRockT2_BasicNonAttack(0/100, immobile:1, spikes:4)`，
6 worker 整场搜索 `2269 ms` 找到 49 → 49 无伤胜局（7 回合 43 步，完整复演通过）。

聚焦原生验收（worker3 实测不变原生 `Enemy_SpawnSpikeRocksT2` 试炼 + Covenant 10）：profile
`.probe-runs/full-battle-units-and-junk-20261213-205832-78e82a67`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`TerminalEffectsSettled=true`、`OriginalFilesUnchanged=true`、
四项失败计数全 0、`NativeSeconds=61.38`、Trace SHA-256
`b307ea039be8f39983f9029420bd3048e1d53b4518350cce8ab1124ce6a7dcf4`；
`OPENING-SPIKEROCKS-NATIVE PASS`（3 层顺序出生、11 项负向控制、16 路并发不可变复演、11 次刷怪与 7 次回合结束全状态/RNG 0 差异）。

离线回归：`--original-opening-forsaken-only`、`--live-forsaken-only`、`--original-opening-morsels-only` 与
`Check-BattleAdvisor`（含 `PREVIEW-CONTINUATION PASS`、`DOTNET-WORKER PASS`、`SUFFIX-REPAIR PASS` 及 3 组自然原生对）全绿。

安装：2026-12-13 21:02:03（游戏未运行）备份 `0.2.453` 并安装 `0.2.454.0` 插件三 DLL 至
`BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`
（逐字节 SHA-256 校验一致，Advisor `9b642d43...39`、双边 Model `5266ed7f...64`、FixtureArchive
`71aee3fd...48`、PojuPlannerWorker.exe `80674ea8...ee`），配置文件哈希未变（`07062daa...b1`），回执
`BepInEx/PojuBackups/SpikeRocksT2Trial-20261213-210201/installation.json`。
未跑 Mac 构建与全量千归档回归。

## 无目标/房间选牌法术跨层保留选牌提示 · 0.2.455 · 2026-12-13

针对 `0.2.454` 实机 `advice.jsonl` Seq 29–30（建议在 3 层释放 `献祭代币 · 选择 盾牌乘务员`，玩家在 1 层直接释放
无目标 `献祭代币` 导致 `HandSelectionUI` 未弹出弃牌提示与青色高亮）完成修复：
（1）在 `TentativeAdviceProgress` 新增 `MatchedRoomAgnosticCardChoice`（保持原严格 `MatchedCard` / `Matches` 语义不变），
在 `BattleAdvisorOverlay.PrepareCardInput` 对无目标或房间型且不指向单位的选牌/调配法术（如 `献祭代币`）在楼层不同时
回退匹配选牌提示，确保打开 `HandSelectionUI` / 选牌弹窗后仍正常显示 `"选择 …"` 与青色高亮，而选牌完成后的完整状态/RNG
验证仍保持严格一致；
（2）在 `TentativeAdviceProgressChecks` 补齐跨层选牌/调配正负向回归用例。

离线回归：`Check-BattleAdvisor`（含更新后的 `TentativeAdviceProgressChecks`、`PREVIEW-CONTINUATION PASS`、
`DOTNET-WORKER PASS`、`SUFFIX-REPAIR PASS` 与 3 组自然原生对）全绿。

聚焦原生验收（worker3 实测 `0.2.455.0` Unity Mono ↔ `.NET 8.0.29` 零降级通信）：profile
`.probe-runs/full-battle-units-spells-and-junk-20261213-214214-9db51d4b`，
`ExitCode=0`、`NativePassed=true`、`NativeWon=true`、`OriginalFilesUnchanged=true`、
四项失败计数全 0、`NativeSeconds=85.93`、Trace SHA-256
`bfe6ef7cc7c9648b2d93c82e865e5715e7c6a5fa1e351f16be646cfb014c0863`；
`PLAYER-ADVISOR-PASS version=0.2.455.0 publications=26`、
`PLAYER-PRESENTATION-PASS retainedInputs=106 pendingFrames=4883 reusedPublications=21 scrolledPublications=1 resets=2 budgetChanges=4 collapsedTurnResets=3`、
`PLAYER-GUIDANCE-PASS persistent=1 placement=1 deselect=1 dim=1 projection=1 purity=1`、
`NATIVE-BRANCH-CARD-MASK-CAPTURE PASS (940 contexts)`，退出零孤儿进程。

安装：2026-12-13 21:44:02（游戏未运行）备份 `0.2.454` 并安装 `0.2.455.0` 插件三 DLL 至
`BepInEx/plugins/PojuAdvisor/`、6 个 `.NET 8` 守护进程文件至 `BepInEx/PojuAdvisor/worker/`
（逐字节 SHA-256 校验一致，Advisor `c33d334f...e0`、双边 Model `9601d377...db`、FixtureArchive
`e4b9f631...3d`、PojuPlannerWorker.exe `7b4d23de...42`），配置文件哈希未变（`06ebd66e...d2`），回执
`BepInEx/PojuBackups/RoomAgnosticCardChoice-20261213-214402/installation.json`。
未跑 Mac 构建与全量千归档回归。
