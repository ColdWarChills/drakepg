#!/bin/sh
# ./build.sh <Rules folder> [out.dll]: compiles the climb's rules files (MaskClimb*.cs, Climb*.cs) and the editor's
# bots (Assets/Editor/ClimbStreamBot.cs beside them) with Bots.cs.
U="/c/Program Files/Unity/Hub/Editor/6000.3.30f1/Editor/Data"
R='C:\Program Files\dotnet\shared\Microsoft.NETCore.App\8.0.28'
RULES=$1
OUT=${2:-bots.dll}
rsp=build.rsp
{ echo -nologo; echo -nostdlib; echo -optimize+; echo -langversion:9; echo "-out:$OUT"
for f in System.Runtime System.Console System.Linq System.Linq.Parallel System.Threading.Tasks.Parallel System.Collections System.Private.CoreLib System.Runtime.Extensions System.Collections.Concurrent; do echo "-r:\"$R\\$f.dll\""; done
for f in "$RULES"/MaskClimb*.cs "$RULES"/Climb*.cs "$RULES"/../../Editor/ClimbStreamBot.cs "$RULES"/../../Editor/ClimbRunBot.cs; do echo "\"$(cygpath -w "$f")\""; done
echo Bots.cs; } > $rsp
"$U/NetCoreRuntime/dotnet.exe" "$U/DotNetSdkRoslyn/csc.dll" @$rsp || exit 1
printf '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > ${OUT%.dll}.runtimeconfig.json
