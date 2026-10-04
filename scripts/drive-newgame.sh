#!/usr/bin/env bash
# Dev helper: drive a fresh launch from the launch screen all the way into gameplay via the dev
# HTTP endpoints, so a gameplay change can be re-verified without clicking through character
# creation. Not a player feature; needs the dev server (on by default) and a game launched by
# run-game.ps1. Picks the first empty save slot, Adventure mode, the first job, and the first
# two feats. Uses scripts/eval.sh (host-compiled eval), since this game build has no SRE.
set -e
H=http://127.0.0.1:8770
EVAL="$(dirname "${BASH_SOURCE[0]}")/eval.sh"

ev()    { "$EVAL" "$1"; }
field() { ev "return $1;" | sed -n 's/^=> //p'; }
menu()  { curl -s -X POST "$H/menu" -d "$1" >/dev/null; sleep "${2:-0.6}"; }

# Poll until an eval boolean expression is True (timeout ~30s).
wait_true() {
  for _ in $(seq 1 30); do
    [ "$(field "$1")" = "True" ] && return 0
    sleep 1
  done
  echo "  TIMEOUT waiting for: $1" >&2; return 1
}
wait_stage() {
  for _ in $(seq 1 30); do
    [ "$(field "TitleScreenScript.CreateStage.ToString()")" = "$1" ] && return 0
    sleep 1
  done
  echo "  TIMEOUT waiting for stage $1" >&2; return 1
}

curl -s --retry 90 --retry-connrefused --retry-delay 1 "$H/health" >/dev/null

echo "launch screen: press PLAY"
for _ in $(seq 1 20); do
  [ "$(field 'UnityEngine.SceneManagement.SceneManager.GetActiveScene().name')" = "LaunchScene" ] || break
  curl -s -X POST "$H/input" -d confirm >/dev/null; sleep 1
done

echo "title: waiting for the main menu"
wait_true "GameMasterScript.gmsSingleton != null && GameMasterScript.gmsSingleton.titleScreenGMS && TitleScreenScript.CreateStage == CreationStages.TITLESCREEN && UIManagerScript.dialogBoxOpen"

echo "new game"; menu confirm 2; wait_stage SELECTSLOT; sleep 1
# The first EMPTY slot, so a slot holding an earlier test character is never overwritten.
SLOT=$(field 'Array.FindIndex(UIManagerScript.saveDataDisplayComponents, b => b.displayType == SaveDataDisplayBlock.ESaveDataDisplayType.empty_af)')
echo "select empty slot $SLOT"; ev "TitleScreenScript.titleScreenSingleton.OnSelectSlotConfirmPressed($SLOT);" >/dev/null

echo "intros -> mode select"
for _ in $(seq 1 14); do
  [ "$(field 'TitleScreenScript.CreateStage.ToString()')" = "SELECTMODE" ] && break
  menu confirm 1.2
done
echo "adventure mode, regular new game"
menu down; menu down; menu confirm 2; menu down; menu confirm 2.5
wait_stage JOBSELECT

echo "first job"; menu down; menu confirm 2.5; wait_stage PERKSELECT
echo "feats: first two, finished"
ev 'GameStartData.ClearFeats();
var f = GameStartData.allFeats;
GameStartData.AddFeat(f[0]); GameStartData.AddFeat(f[1]);
GameStartData.newGame = true;
UIManagerScript.singletonUIMS.StartCharacterCreation_NameInput();' >/dev/null
wait_stage NAMEINPUT

echo "begin game"; ev 'CharCreation.singleton.ConfirmedAndGameIsReadyToStart();' >/dev/null
wait_true "GameMasterScript.actualGameStarted && GameMasterScript.gameLoadSequenceCompleted" && echo "IN GAME (slot $SLOT)" || echo "FAILED to enter game"
field '"hero at " + GameMasterScript.heroPCActor.GetPos() + " on " + MapMasterScript.activeMap.GetName()'
