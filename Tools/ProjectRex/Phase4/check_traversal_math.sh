#!/bin/sh
set -eu
if [ "$#" -ne 1 ]; then
  printf 'Usage: %s /path/to/Unity.app\n' "$0" >&2
  exit 2
fi

root=$(CDPATH= cd -- "$(dirname -- "$0")/../../.." && pwd)
contents="$1/Contents"
dotnet="$contents/NetCoreRuntime/dotnet"
compiler="$contents/DotNetSdkRoslyn/csc.dll"
core="$contents/Managed/UnityEngine/UnityEngine.CoreModule.dll"
work=$(mktemp -d "${TMPDIR:-/tmp}/rex-traversal-math.XXXXXX")
runtime=$("$dotnet" --list-runtimes | awk '$1 == "Microsoft.NETCore.App" { version=$2 } END { print version }')
references="$contents/NetCoreRuntime/shared/Microsoft.NETCore.App/$runtime"
[ -n "$runtime" ] && [ -f "$core" ] && [ -d "$references" ]
"$dotnet" "$compiler" -nologo -nostdlib -out:"$work/TraversalMathRegression.dll" \
  -r:"$references/System.Private.CoreLib.dll" -r:"$references/System.Runtime.dll" \
  -r:"$references/System.Console.dll" -r:"$references/netstandard.dll" -r:"$core" \
  "$root/Assets/ProjectRex/Scripts/RexTraversalTuning.cs" "$root/Tools/ProjectRex/Phase4/TraversalMathRegression.cs"
cp "$core" "$work/"
printf '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"%s"}}}\n' "$runtime" \
  > "$work/TraversalMathRegression.runtimeconfig.json"
"$dotnet" "$work/TraversalMathRegression.dll"
