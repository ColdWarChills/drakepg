#!/bin/sh
# ./run.sh [class name parts, default Climb]: the EditMode tests without Unity, 15 s: compiles the project's code as it is
# on disk (compile.py), then runs the tests in 6 processes. The few that need Unity itself (the progress file, its data) are
# only counted; the editor's own run_tests stays the full check.
cd "$(dirname "$0")" || exit 1
python compile.py || exit 1
U=$(ls -d "/c/Program Files/Unity/Hub/Editor/"6000.3*/Editor/Data | tail -1)
R=$(ls -d "/c/Program Files/dotnet/shared/Microsoft.NETCore.App/"8.* | tail -1)
cd out
if [ ../Runner.cs -nt runner.dll ]; then
  { echo -nologo; echo -nostdlib; echo -langversion:9; echo -out:runner.dll
    for f in "$R"/System*.dll "$R"/Microsoft.CSharp.dll "$R"/netstandard.dll "$R"/mscorlib.dll; do case "$f" in *Native*) ;; *) echo "-r:\"$(cygpath -w "$f")\"";; esac; done
    echo ../Runner.cs; } > runner.rsp
  "$U/NetCoreRuntime/dotnet.exe" "$U/DotNetSdkRoslyn/csc.dll" @runner.rsp | grep error
  printf '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > runner.runtimeconfig.json
fi
[ $# -eq 0 ] && set -- Climb
for i in 0 1 2 3 4 5; do dotnet runner.dll "$(cygpath -w "$PWD/Drakepg.Tests.EditMode.dll")" dirs.txt $i 6 "$@" > part$i.txt 2>&1 & done; wait
cat part?.txt | cut -c1-420
! grep -q "^FAIL" part?.txt
