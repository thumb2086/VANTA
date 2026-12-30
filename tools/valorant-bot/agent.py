"""訓練場打靶 demo 主迴圈：截圖→偵測→瞄準→射擊。

用法：
  python agent.py --mode training-range            # dry_run，只看 log 不動滑鼠
  python agent.py --mode training-range --live     # 真正送鍵鼠（需 config allow_live=true）

啟動前必須手動輸入 TRAINING，確認人真的在訓練場。
任何時刻：F12、切出遊戲、超時 → 立刻停手。
"""

import argparse
import json
import math
import sys
import time
from pathlib import Path

from range_guard import RangeGuard
from perception import capture, detect_targets, motion_mask, filter_moving, scene_motion_frac, update_lock
from controller import Controller


def load_config(path):
    return json.loads(Path(path).read_text(encoding="utf-8"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--mode", required=True, choices=["training-range"])
    ap.add_argument("--live", action="store_true")
    ap.add_argument("--config", default="config.json")
    args = ap.parse_args()

    cfg = load_config(args.config)
    dry_run = True
    if args.live:
        if not cfg.get("allow_live"):
            print("拒絕：config.json 的 allow_live 不是 true，先用 dry_run 跑過再說")
            sys.exit(2)
        dry_run = False

    print("=" * 50)
    print("訓練場打靶 demo（只打固定靶，不進配對）")
    print(f"模式={'LIVE（會動滑鼠）' if not dry_run else 'DRY-RUN（只印log）'}")
    print("急停：F12 / 切出遊戲 / 超時都會立刻停手")
    print("=" * 50)
    confirm = input("人在訓練場靶位前、準星對著靶區？輸入 TRAINING 啟動：").strip()
    if confirm != "TRAINING":
        print("取消")
        sys.exit(1)

    guard = RangeGuard(cfg.get("rearm_timeout_sec", 120))
    print("5 秒後啟動，現在切回 VALORANT 訓練場…")
    for s in range(5, 0, -1):
        print(f"  {s}…", flush=True)
        time.sleep(1)
    ok, msg = guard.arm()
    for _ in range(30):
        if ok:
            break
        print(f"{msg}，請切到遊戲（等待中）…")
        time.sleep(1)
        ok, msg = guard.arm()
    print(msg)
    if not ok:
        sys.exit(1)

    ctl = Controller(dry_run=dry_run,
                     sensitivity=cfg.get("mouse_sensitivity_scale", 1.0))
    roi = cfg["roi"]
    fps = cfg.get("fps", 10)
    deadline = time.time() + cfg.get("max_runtime_sec", 300)
    max_shots = cfg.get("max_shots", 200)
    cooldown = cfg.get("shot_cooldown_sec", 0.35)
    deadzone = cfg.get("deadzone_px", 6)
    max_step = cfg.get("max_step_px", 200)
    min_conf = cfg.get("min_confidence", 0.3)
    require_motion = cfg.get("require_motion", True)
    motion_thresh = cfg.get("motion_thresh", 25)
    max_scene_motion = cfg.get("max_scene_motion", 0.15)
    settle_frames = cfg.get("settle_frames", 2)
    settle = 0
    last_shot = 0.0
    frames = 0
    prev_frame = None
    was_locked = False
    prev_lock_pos = None
    lock_missed = 0

    try:
        while time.time() < deadline:
            ok, reason = guard.check()
            if not ok:
                print(f"停止：{reason}")
                break
            frame = capture(roi)
            targets, _ = detect_targets(
                frame, cfg["hsv_ranges"],
                cfg.get("min_area", 400), cfg.get("max_area", 60000),
            )
            frames += 1
            mot = None
            if prev_frame is not None:
                mot = motion_mask(prev_frame, frame, motion_thresh)
            prev_frame = frame
            if settle > 0:
                settle -= 1
                time.sleep(1.0 / fps)
                continue  # 剛轉完頭，等鏡頭定住再打
            if mot is not None and scene_motion_frac(mot) > max_scene_motion:
                time.sleep(1.0 / fps)
                continue  # 整片在晃（手碰滑鼠），這幀不開槍
            if require_motion and mot is not None:
                targets = filter_moving(targets, mot)
            cands = [t for t in targets if t["conf"] >= min_conf]
            locked, prev_lock_pos, lock_missed, dropped = update_lock(
                cands, prev_lock_pos, lock_missed)
            if dropped and was_locked:
                print("目標消失（可能擊殺），等待下一隻…", flush=True)
                was_locked = False
            if locked is None:
                time.sleep(1.0 / fps)  # 沒鎖到就不動、不開槍
                continue
            was_locked = True
            dist = math.hypot(locked["dx"], locked["dy"])
            if frames % 30 == 0:
                print(f"[追蹤] dx={locked['dx']:.0f} dy={locked['dy']:.0f} "
                      f"dist={dist:.0f} area={locked['area']:.0f} "
                      f"conf={locked['conf']:.2f} 開火={ctl.clicks}", flush=True)
            if dist <= deadzone:
                if ctl.clicks < max_shots and time.time() - last_shot >= cooldown:
                    ctl.shoot()
                    last_shot = time.time()
            else:
                step = min(dist, max_step) / max(dist, 1e-6)
                ctl.look(locked["dx"] * step, locked["dy"] * step)
                settle = settle_frames
            time.sleep(1.0 / fps)
    except KeyboardInterrupt:
        print("Ctrl+C，停止")
    finally:
        guard.disarm()
        print(f"結束：{frames} 幀，移動 {ctl.moves} 次，開火 {ctl.clicks} 次")


if __name__ == "__main__":
    main()
