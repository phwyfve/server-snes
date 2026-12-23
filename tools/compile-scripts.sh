#!/bin/sh
# Rebuilds EmuServer_x64_Data/Managed/Assembly-CSharp.dll of an existing game
# server build from the scripts of this repository, without Unity.
#
#   tools/compile-scripts.sh <path to EmuServer_x64_Data> [output dll]
#
# Needs the .NET SDK (dotnet). Works from Linux, or Git Bash on Windows.
# Only valid while the serialized fields of the MonoBehaviours of the scene are
# unchanged: scenes and prefabs still come from the Unity build.
set -eu
data=${1:?usage: compile-scripts.sh <EmuServer_x64_Data> [output dll]}
managed="$data/Managed"
out=${2:-$managed/Assembly-CSharp.dll}
cd "$(dirname "$0")/.."
# csc is a Windows program under Git Bash: give it Windows paths.
if command -v cygpath >/dev/null 2>&1; then
  managed=$(cygpath -m "$managed")
  out=$(cygpath -m "$out")
fi

sdk=$(dotnet --list-sdks | tail -1 | sed -E 's/^([^ ]+) \[(.*)\]$/\2\/\1/')
rsp=$(mktemp)
trap 'rm -f "$rsp" "$out.new"' EXIT
{
  echo "-nologo -nostdlib+ -target:library -unsafe+ -optimize+ -debug- -deterministic+ -langversion:8.0"
  echo "-nowarn:0169,0649,0414,0618,0219,0168,0162,0067,0108,0114,1998,4014"
  echo "-define:UNITY_2020_3;UNITY_2020;UNITY_5_3_OR_NEWER;UNITY_2017_1_OR_NEWER;UNITY_2018_1_OR_NEWER;UNITY_2019_1_OR_NEWER;UNITY_2020_1_OR_NEWER;UNITY_2020_3_OR_NEWER;UNITY_STANDALONE;UNITY_STANDALONE_LINUX;UNITY_64;ENABLE_MONO;NET_4_6;UNITY_SERVER"
  echo "-out:\"$out.new\""
  for dll in "$managed"/*.dll; do
    case "$(basename "$dll")" in
      Assembly-CSharp.dll|NakamaEditor.dll) ;;
      *) echo "-r:\"$dll\"" ;;
    esac
  done
  # Scripts outside an assembly definition, editor scripts excluded.
  find Assets -name '*.cs' -not -path 'Assets/Plugins/Zenject/*' -not -path 'Assets/Nakama/*' -not -path '*/Editor/*' | sed 's/.*/"&"/'
} > "$rsp"
dotnet "$sdk/Roslyn/bincore/csc.dll" -noconfig "@$rsp"
mv "$out.new" "$out"
echo "written: $out"
