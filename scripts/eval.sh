#!/usr/bin/env bash
# Dev helper: run C# against the live game WITHOUT in-process compilation.
#
# Current Tangledeep builds ship a stubbed mscorlib (no System.Reflection.Emit), so the dev
# server's Mono.CSharp /eval cannot compile. This script wraps the snippet in
# `public static class TbEval { public static object Run() { ... } }`, compiles it on the host
# with the .NET SDK's Roslyn against the game's own Managed DLLs + BepInEx + the built plugin,
# and POSTs the assembly's path to /evalasm, which loads and runs it on the main thread.
#
# Usage:  scripts/eval.sh 'System.Console.Write(GameMasterScript.heroPCActor.displayName);'
#         echo 'return TitleScreenScript.CreateStage;' | scripts/eval.sh
# - `using X;` lines in the snippet are hoisted above the class.
# - A snippet without `return` gets `return null;` appended; `return expr;` prints "=> expr".
# - Each call is a fresh assembly: stash cross-call state in Tangledeeper.Dev.AssemblyEvaluator.Vars.
# - Only PUBLIC game/mod members are visible; reach internals via reflection.
# Game folder: $TANGLEDEEP_GAME, else auto-located like the other scripts.
set -euo pipefail
H=${TANGLEDEEP_DEV_URL:-http://127.0.0.1:8770}
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if [ $# -gt 0 ]; then SRC="$1"; else SRC="$(cat)"; fi

GAME="${TANGLEDEEP_GAME:-}"
if [ -z "$GAME" ]; then
  GAME=$(powershell -NoProfile -Command ". '$(cygpath -w "$ROOT/scripts/TangledeepGameLocator.ps1")'; Resolve-TangledeepGame" | tr -d '\r')
fi
MANAGED="$GAME/Tangledeep_Data/Managed"
[ -f "$MANAGED/mscorlib.dll" ] || { echo "eval.sh: game Managed folder not found at $MANAGED" >&2; exit 1; }

CSC=$(ls -d "/c/Program Files/dotnet/sdk/"*/Roslyn/bincore/csc.dll 2>/dev/null | sort -V | tail -1)
[ -n "$CSC" ] || { echo "eval.sh: Roslyn csc.dll not found in the .NET SDK" >&2; exit 1; }

WORK="${TMPDIR:-/tmp}/tangledeeper-eval"
mkdir -p "$WORK"
# Unique name per call: Mono caches loaded assemblies by name, so a reused name would re-run old code.
NAME="tbeval_$(date +%s%N)"

USINGS=$(printf '%s\n' "$SRC" | grep -E '^[[:space:]]*using [A-Za-z0-9_.= ]+;[[:space:]]*$' || true)
BODY=$(printf '%s\n' "$SRC" | grep -vE '^[[:space:]]*using [A-Za-z0-9_.= ]+;[[:space:]]*$' || true)
case "$BODY" in *return*) ;; *) BODY="$BODY
return null;" ;; esac

cat > "$WORK/$NAME.cs" <<EOF
using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using UnityEngine;
$USINGS
public static class TbEval {
    public static object Run() {
$BODY
    }
}
EOF

REFS=()
for f in "$MANAGED"/*.dll; do REFS+=("-r:$(cygpath -w "$f")"); done
for f in "$GAME"/BepInEx/core/0Harmony.dll "$GAME"/BepInEx/core/BepInEx.dll \
         "$ROOT"/artifacts/bin/Tangledeeper/release/Tangledeeper.dll; do
  [ -f "$f" ] && REFS+=("-r:$(cygpath -w "$f")")
done

if ! dotnet "$CSC" -nologo -noconfig -nostdlib -target:library -langversion:7.3 -nowarn:1701,1702,0618 \
    -out:"$(cygpath -w "$WORK/$NAME.dll")" "${REFS[@]}" "$(cygpath -w "$WORK/$NAME.cs")" > "$WORK/$NAME.log" 2>&1; then
  echo "[compile]"; grep -E "error|warning CS" "$WORK/$NAME.log" | sed "s|^.*$NAME.cs||"; exit 1
fi

# Load from a file path, not bytes: an in-memory image gets a synthetic name Unity's Mono cannot
# resolve, and with such images loaded the next gameplay scene load was observed to hang. The DLL
# stays loaded (and locked) by the game, so it is left in $WORK (a temp dir; files are a few KB).
curl -s -X POST "$H/evalasm" --data-binary "path:$(cygpath -w "$WORK/$NAME.dll")"
