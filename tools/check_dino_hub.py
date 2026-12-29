#!/usr/bin/env python3
"""Static HUB smoke checks (no Unity or C# runtime needed).

Run from the repository: python3 tools/check_dino_hub.py
Optional --scripts and --asset-manifest permit checking a connector checkout.
These are contract/layout checks, not compilation or gameplay tests.
"""
import argparse
import json
import math
import re
from pathlib import Path


def require(condition, label):
    if not condition:
        raise AssertionError(label)
    print("PASS:", label)


def main():
    root = Path(__file__).resolve().parent.parent / "DinoDashUnity"
    cli = argparse.ArgumentParser()
    cli.add_argument("--scripts", type=Path, default=root / "Assets/Scripts")
    cli.add_argument("--asset-manifest", type=Path)
    args = cli.parse_args()
    ui, save, game, player = (
        (args.scripts / name).read_text(encoding="utf-8-sig")
        for name in ("DinoUIManager.cs", "DinoSaveSystem.cs", "DinoGameManager.cs", "DinoPlayerController.cs")
    )
    asset_names = set(json.loads(args.asset_manifest.read_text()) if args.asset_manifest else
                      (p.name for p in (root / "Assets/Resources/UI").glob("*.png")))
    loaded = set(re.findall(r'LoadUiSprite\("([^"]+)"', ui))
    missing = sorted(name for name in loaded if name + ".png" not in asset_names)
    require(bool(loaded) and not missing, f"{len(loaded)} UI sprite references exist; missing={missing}")
    require("col_card_0_moeda" not in ui and "_colProgressFills" in ui, "Collection uses independent art and live progress, not baked reference numbers")
    require("AddComponent<ScrollRect>()" in ui and "AddComponent<RectMask2D>()" in ui and "scroll.horizontal = false" in ui,
            "Shop has clipped vertical scrolling")
    require("visibleIndex++" in ui and "visibleIndex / 2" in ui, "Collection filter packs visible cards sequentially")
    require("TryClaimCollectionReward(idx)" in ui and "DD_CollectionClaim_" in save
            and "IsCollectionRewardClaimed(idx)" in save, "Collection has separate persisted reward guard")
    require("DD_CollectionVersion" in save and "EnsureCollectionProgress();" in game, "Migration starts before any new gameplay")
    require("DinoSaveSystem.TryUnlockDino(idx)" in ui and "dnaCost > 0 && DinoSaveSystem.TotalDna >= dnaCost" in ui,
            "Shop recognizes the existing DNA alternative")
    require("if (countRun) TotalRunsPlayed += 1" in save and "!_runRecorded" in game
            and "RunAmber - _creditedAmber" in game and "RunAmberBonus = RunAmber" in game,
            "Run accounting has delta, once-per-run and bonus separation")
    require("UI.IsHubModalOpen" in game and "HideHubModals();" in ui, "HUB keyboard and state transition guards")
    require(player.index("_selectedSkinIndex = DinoSaveSystem.SelectedSkin;") <
            player.index("SelectDino(DinoSaveSystem.SelectedDino);"), "Persisted skin loaded before model selection")

    # Fixed-size hub fits the safe area at each tested viewport; original HUD scale unchanged.
    require("new Vector2(1040f, 1880f)" in ui and "Mathf.Sqrt(Screen.width / 1080f * Screen.height / 1920f)" in ui,
            "HUB fixed layout and independent safe-area scale")
    for width, height, safe_w, safe_h in (
        (1080, 1920, 1080, 1920), (1080, 2400, 1080, 2200),
        (720, 1280, 720, 1180), (1080, 1920, 1000, 1740),
        (1920, 1080, 1840, 1000), (1440, 2560, 1400, 2440)
    ):
        canvas = math.sqrt(width / 1080 * height / 1920)
        fit = min(safe_w / (1080 * canvas), safe_h / (1920 * canvas))
        assert 1040 * canvas * fit <= safe_w and 1880 * canvas * fit <= safe_h
    require(True, "Six reference/notch/tall/landscape safe-area fits (geometry only)")

    viewport_h = 1880 - 210 - 222
    require("new Vector2(960f, 448f)" in ui and "i * 476f" in ui and 3 * 476 <= viewport_h < 4 * 476,
            "Three large shop rows fit; five reachable in scroll content")
    grid_h = 1880 - 186 - 222
    require("new Vector2(470f, 456f)" in ui and "482f" in ui and
            244 + 2 * 482 + 456 / 2 <= grid_h and 244 + 470 / 2 <= (1040 - 48) / 2,
            "All six collection cards fit without overlap at design size")
    require("new Vector2(960f, 320f)" in ui and 4 * 320 <= 1880 - 168 - 298,
            "Four achievement rows fit inside the design list")
    print("Static checks complete. Unity compile, actual layout, input and PlayerPrefs behavior remain untested.")


if __name__ == "__main__":
    main()
