"""校準工具：截一張 ROI，跑偵測，存 calib_raw.png / calib_debug.png。

流程：人站到靶前 → 執行 → 打開兩張圖對比 →
綠框有框到靶才算 HSV 範圍可用，沒有就調 config.json 的 hsv_ranges 重跑。
"""

import argparse
import json
import sys
import time
from pathlib import Path

import cv2

from perception import capture, detect_targets, draw_debug, motion_mask, filter_moving, scene_motion_frac, hue_report


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("config", nargs="?", default="config.json")
    ap.add_argument("--delay", type=int, default=5,
                    help="截圖前倒數秒數，讓你切回遊戲（預設 5）")
    args = ap.parse_args()
    cfg = json.loads(Path(args.config).read_text(encoding="utf-8"))
    for s in range(args.delay, 0, -1):
        print(f"{s} 秒後截圖，現在切到 VALORANT 訓練場、準星對著靶區…", flush=True)
        time.sleep(1)
    frame1 = capture(cfg["roi"])
    time.sleep(0.4)  # 間隔一拍，讓走動的機器人位移
    frame = capture(cfg["roi"])
    targets, mask = detect_targets(
        frame, cfg["hsv_ranges"],
        cfg.get("min_area", 400), cfg.get("max_area", 60000),
    )
    mot = motion_mask(frame1, frame, cfg.get("motion_thresh", 25))
    scene_frac = scene_motion_frac(mot)
    print(f"整體畫面變動 {scene_frac:.1%}（>15% 表示你動到滑鼠，移動判斷不可信，重跑時手離開）")
    moving = filter_moving(targets, mot)
    moved_flags = [t.get("moved", False) for t in targets]
    cv2.imwrite("calib_raw.png", frame)
    cv2.imwrite("calib_debug.png", draw_debug(frame, targets, mask, moved_flags))
    cv2.imwrite("calib_motion.png", mot)
    cv2.imwrite("calib_mask.png", mask)
    white = int((mask > 0).sum())
    print(f"顏色遮罩白點 {white} px（0＝顏色範圍完全沒中；>0但0候選＝被面積/長寬比刷掉）")
    top_hues, sat_total = hue_report(frame)
    print(f"飽和像素共 {sat_total}，色相前幾名（H, 數量）：{top_hues}")
    print("→ 把 hsv_ranges 的 h_min/h_max 對準上面數量最多的 H 值前後各放寬 5")
    print(f"找到 {len(targets)} 個候選，其中 {len(moving)} 個會動（綠框＝機器人，紅框＝靜止背景）：")
    for t in targets[:10]:
        tag = "會動" if t.get("moved") else "靜止"
        print(f"  [{tag}] dx={t['dx']:.0f} dy={t['dy']:.0f} area={t['area']:.0f} conf={t['conf']:.2f}")
    if not targets:
        print("一個都沒有 → 調 config.json 的 hsv_ranges（放寬 S/V 或 H 範圍）再跑一次")
    else:
        print("打開 calib_debug.png 確認綠框是不是真的框在靶上，不是就調範圍重跑")


if __name__ == "__main__":
    main()
