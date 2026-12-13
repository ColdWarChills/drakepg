# Builds the headless block-fight runner from this checkout's C# rules, outside the Unity editor.
# Needs only an installed Unity 6000.3.30f1 (its Roslyn compiler, .NET Standard refs, Newtonsoft and mono).
# Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File scripts/blockrun/build.ps1 [-Unity <Editor\Data folder>]
# Output: scripts/blockrun/out/ (git-ignored): Drakepg.Rules.dll, Newtonsoft.Json.dll, run.exe
param([string]$Unity = 'C:/Program Files/Unity/Hub/Editor/6000.3.30f1/Editor/Data')
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$repo = (Resolve-Path "$here/../..").Path
$rules = "$repo/unity/Assets/Scripts/Rules"
$out = "$here/out"
New-Item -ItemType Directory -Force $out | Out-Null
Copy-Item "$Unity/Managed/Newtonsoft.Json.dll" -Destination $out -Force

# The Rules assembly, the way Unity builds it (C# 9, .NET Standard 2.1, no engine references).
$rsp = @(
  '-target:library', '-langversion:9.0', '/deterministic', '/optimize+', '/nologo', '/utf8output',
  '/nowarn:0169', '/nowarn:0649', '/nowarn:0282', '/nowarn:1701', '/nowarn:1702',
  "-r:`"$Unity/NetStandard/ref/2.1.0/netstandard.dll`"",
  "-r:`"$out/Newtonsoft.Json.dll`""
)
$rsp += Get-ChildItem $rules -Filter '*.cs' -Recurse | Sort-Object FullName | ForEach-Object { '"' + $_.FullName + '"' }
$rsp | Set-Content "$out/Drakepg.Rules.rsp" -Encoding utf8
& "$Unity/NetCoreRuntime/dotnet.exe" "$Unity/DotNetSdkRoslyn/csc.dll" '/noconfig' "@$out/Drakepg.Rules.rsp" "/out:$out/Drakepg.Rules.dll"
if ($LASTEXITCODE) { throw 'rules compile failed' }

# The runner itself, for mono.
$mono = "$Unity/MonoBleedingEdge"
& "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /optimize+ "/r:$mono/lib/mono/4.5/Facades/netstandard.dll" `
  "/r:$out/Drakepg.Rules.dll" "/out:$out/run.exe" "$here/run.cs"
if ($LASTEXITCODE) { throw 'runner compile failed' }
"built $out/run.exe"
