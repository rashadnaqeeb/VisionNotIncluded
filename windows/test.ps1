# test.ps1 - Build and run the offline test suite on Windows.
# Windows counterpart of test.sh, run from the repo root:
#   powershell -ExecutionPolicy Bypass -File windows\test.ps1
# The tests never need the game, only its assemblies to compile against.

$ErrorActionPreference = "Stop"
$Repo = Split-Path -Parent $PSScriptRoot

. "$PSScriptRoot\oni-env.ps1"

$TestProject = "$Repo\OniAccess.Tests\OniAccess.Tests.csproj"
$TestExe     = "$Repo\OniAccess.Tests\bin\Debug\net48\OniAccess.Tests.exe"

Write-Host "Building tests..." -ForegroundColor Cyan
dotnet build $TestProject -c Debug
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build FAILED." -ForegroundColor Red
    exit 1
}

Write-Host ""
# U60 game assemblies use Span APIs absent from desktop .NET Framework.
# The vendored Mono.CSharp evaluator has the opposite requirement: it calls
# AppDomain.DefineDynamicAssembly, which modern .NET removed. Run every test
# once, under the runtime its dependencies support: the classes marked
# [EvaluatorTests] on .NET Framework, everything else on .NET 8. The Mac Mono
# path stays a single run of the complete suite.
#
# The module names private game members directly (the game is referenced
# publicized). Mono skips the access checks because the module is compiled as
# unsafe code; .NET 8 honours the IgnoresAccessChecksTo attributes the
# publicizer adds to the module instead. The tests themselves stay away from
# private game members either way.
#
# test.runtimeconfig.json asks for the Windows Desktop runtime rather than the
# bare .NET runtime: the game's Newtonsoft.Json loads System.Security.Permissions
# when it serializes, and only the Desktop runtime ships that assembly.
Write-Host "Running the tests on .NET 8 or newer..." -ForegroundColor Cyan
dotnet exec --runtimeconfig "$PSScriptRoot\test.runtimeconfig.json" $TestExe --exclude-evaluator
$CoreExit = $LASTEXITCODE

Write-Host ""
Write-Host "Running evaluator tests on .NET Framework..." -ForegroundColor Cyan
& $TestExe --evaluator-only
$EvaluatorExit = $LASTEXITCODE

if ($CoreExit -ne 0) { exit $CoreExit }
exit $EvaluatorExit
