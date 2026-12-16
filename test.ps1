# dotnet test no sirve aquí: el SDK de .NET no trae los targets de los proyectos web de .NET Framework.
$ErrorActionPreference = 'Stop'

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$visualStudio = $null
if (Test-Path $vswhere) {
    $visualStudio = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Workload.NetWeb -property installationPath
}
if (-not $visualStudio) {
    Write-Host 'No se encontró Visual Studio con la carga de trabajo "Desarrollo de ASP.NET y web".'
    exit 1
}

$msbuild = Join-Path $visualStudio 'MSBuild\Current\Bin\MSBuild.exe'
$vstest = Join-Path $visualStudio 'Common7\IDE\Extensions\TestPlatform\vstest.console.exe'
$solution = Join-Path $PSScriptRoot 'JobBoard.EE\JobBoard.EE.sln'
$tests = Join-Path $PSScriptRoot 'JobBoard.EE\JobBoard.Tests\bin\Debug\net472\JobBoard.Tests.dll'

& $msbuild $solution -t:Restore -p:RestorePackagesConfig=true -v:minimal -nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $msbuild $solution -t:Build -p:Configuration=Debug -v:minimal -nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $vstest $tests
exit $LASTEXITCODE
