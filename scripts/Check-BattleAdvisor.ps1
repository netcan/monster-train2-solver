#requires -Version 7.4
[CmdletBinding()]
param([switch] $SkipBuild)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot -Parent
Push-Location $workspace
try {
    if (-not $SkipBuild) {
        dotnet build src/ModelChecks/ModelChecks.csproj -c Release --no-restore -p:WarningLevel=0 -v:q
        if ($LASTEXITCODE -ne 0) { throw 'Advice check build failed.' }
    }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --juice-exhaust tests/fixtures/planning/search/juice-exhaust.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Juice and exhaust failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --discount-juice-pseudoscience tests/fixtures/advisor/continuations/discount-juice-pseudoscience.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Discounted Juice Pseudoscience failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --revenge-harvest-trial tests/fixtures/bosses/outer/angel-duo-revenge-harvest-trial.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Revenge and Harvest trial failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --opening-corruption-horde tests/fixtures/advisor/continuations/opening-corruption-horde.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Corruption horde opening failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --forced-turn-search tests/fixtures/planning/search/forced-turn-corruptor.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Forced turn search failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --lower-ember-moon tests/fixtures/advisor/moon/lower-ember-capacity.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Lower Ember moon refresh failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --arkion-pyre-moon-trial tests/fixtures/bosses/arkion/pyre-moon-trial.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Arkion moon trial failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --titanskin-moon tests/fixtures/advisor/moon/titanskin-floor-transition.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Titanskin moon refresh failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --savagery-birth tests/fixtures/bosses/true-final/savagery-relic-birth.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'True final boss relic birth failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --partial-turn-refresh tests/fixtures/advisor/continuations/upgraded-ability-preview.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Partial turn refresh failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --upgraded-ability-preview tests/fixtures/advisor/continuations/upgraded-ability-preview.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Upgraded ability preview triggered a new search.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --undo-winning-turn tests/fixtures/advisor/continuations/undo-winning-turn.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Undo victory recovery failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --preview-enemy-reset tests/fixtures/planning/search/preview-enemy-reset.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Captured preview enemy reset failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --chaos-cost tests/fixtures/planning/search/chaos-cost-mutators.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'ChaosCost opening draw failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --true-final-rank-ten-relics tests/fixtures/planning/search/true-final-rank-ten-relics.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'True final boss relic regression failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --mid-battle-sweep tests/fixtures/advisor/continuations/undo-winning-turn.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Mid-battle sweep search failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --sweep-formation tests/fixtures/planning/search/fragile-rank-ten.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Sweep formation search failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --fragile-trial-rank-ten-only tests/fixtures/planning/search/fragile-rank-ten.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Fragile rank-ten trial failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --corrupter-trial-rank-ten-only tests/fixtures/planning/search/corrupter-rank-ten.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Corrupter tactics and victory replay failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --tentative-advice-only
    if ($LASTEXITCODE -ne 0) { throw 'Tentative advice input checks failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --battle-advice-only tests/fixtures/planning/search/full-battle-planner-starter-search.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Advice session check failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --floor-browse-advice-only tests/fixtures/advisor/presentation/full-battle-player-boss-search.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Floor-browsing advice reuse check failed.' }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --preview-continuation-only tests/fixtures/advisor/presentation/full-battle-player-boss-search.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Preview hover continuation reuse check failed.' }
    $workerDll = Join-Path $workspace 'src/PlannerWorker/bin/Release/net8.0/PojuPlannerWorker.dll'
    if (Test-Path -LiteralPath $workerDll) {
        dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --dotnet-worker-only tests/fixtures/advisor/presentation/full-battle-player-boss-search.mt2f $workerDll
        if ($LASTEXITCODE -ne 0) { throw 'Persistent .NET 8 worker check failed.' }
    }
    dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --suffix-repair-only tests/fixtures/advisor/presentation/full-battle-player-boss-search.mt2f tests/fixtures/advisor/continuations/full-battle-player-cross-turn-scroll-search.mt2f
    if ($LASTEXITCODE -ne 0) { throw 'Endgame suffix repair check failed.' }
    $cases = @(Get-ChildItem tests/fixtures -Recurse -File -Filter 'full-battle-advisor-*-search.mt2f')
    if ($cases.Count -ne 3) { throw 'Expected three curated natural advisor cases.' }
    foreach ($case in $cases) {
        $replay = Join-Path $case.DirectoryName ($case.Name -replace '-search\.mt2f$', '-replay.mt2f')
        dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --native-advice-only $case.FullName
        if ($LASTEXITCODE -ne 0) { throw "Live advisor evidence failed: $($case.Name)" }
        dotnet run --project src/ModelChecks/ModelChecks.csproj -c Release --no-build -- --planner-pair-only $case.FullName $replay
        if ($LASTEXITCODE -ne 0) { throw "Independent advisor replay failed: $($case.Name)" }
    }
} finally { Pop-Location }
