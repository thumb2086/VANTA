"""離線測試：合成圖驗證偵測＋安全閘邏輯。不需要開遊戲也能跑。"""

import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.dirname(__file__)))

from perception import detect_targets, motion_mask, box_motion_frac, filter_moving, scene_motion_frac, hue_report, update_lock  # noqa: E402
from range_guard import RangeGuard  # noqa: E402

BLUE = (255, 0, 0)  # BGR 純藍
BLUE_RANGE = [
    {"h_min": 110, "h_max": 130, "s_min": 100, "s_max": 255,
     "v_min": 100, "v_max": 255}
]


def test_detect_finds_target():
    img = np.zeros((480, 640, 3), dtype=np.uint8)
    img[200:320, 300:360] = BLUE  # 60x120 矩形，中心 (330, 260)，相對中心 dx=+10, dy=+20
    targets, _ = detect_targets(img, BLUE_RANGE, min_area=100)
    assert len(targets) == 1, f"應找到1個，找到{len(targets)}"
    assert abs(targets[0]["dx"] - 10) < 5, targets[0]
    assert abs(targets[0]["dy"] - 20) < 5, targets[0]
    print("[PASS] 合成靶偵測（位置誤差<5px）")


def test_detect_blank():
    img = np.zeros((480, 640, 3), dtype=np.uint8)
    targets, _ = detect_targets(img, BLUE_RANGE, min_area=100)
    assert targets == [], f"空白圖應無目標，卻有{len(targets)}"
    print("[PASS] 空白圖零誤報")


def test_guard_starts_disarmed():
    g = RangeGuard()
    ok, _ = g.check()
    assert not ok, "未啟動時 check 必須失敗"
    g.disarm()
    ok, _ = g.check()
    assert not ok, "disarm 後 check 必須失敗"
    print("[PASS] 安全閘預設關閉")


def test_guard_never_throws():
    g = RangeGuard()
    g.check()  # 不管什麼環境都不可拋異常
    print("[PASS] 安全閘不拋異常")


def test_motion_finds_moved_box():
    img1 = np.zeros((480, 640, 3), dtype=np.uint8)
    img1[200:320, 300:360] = BLUE
    img2 = np.zeros((480, 640, 3), dtype=np.uint8)
    img2[200:320, 340:400] = BLUE  # 右移 40px
    mot = motion_mask(img1, img2)
    frac_new = box_motion_frac((340, 200, 60, 120), mot)
    frac_old = box_motion_frac((0, 0, 50, 50), mot)
    assert frac_new > 0.05, f"新位置應偵測到移動，frac={frac_new}"
    assert frac_old == 0.0, f"空白區應無移動，frac={frac_old}"
    print("[PASS] 移動框被抓到、靜止區為零")


def test_motion_static_frames_zero():
    img = np.zeros((480, 640, 3), dtype=np.uint8)
    img[200:320, 300:360] = BLUE
    mot = motion_mask(img, img.copy())
    assert float((mot > 0).mean()) == 0.0, "完全靜止應零移動"
    targets, _ = detect_targets(img, BLUE_RANGE, min_area=100)
    kept = filter_moving(targets, mot)
    assert kept == [], "靜止大色塊應被 require_motion 濾掉"
    print("[PASS] 靜止色塊被移動閘門濾掉（牆面誤報消失）")


def test_hue_report_finds_yellow():
    img = np.zeros((100, 100, 3), dtype=np.uint8)
    img[40:60, 40:60] = (0, 255, 255)  # BGR 黃
    top, total = hue_report(img)
    assert total == 400, f"飽和像素應為400，得{total}"
    assert top and 20 <= top[0][0] <= 35, f"黃色應在H20~35，得{top}"
    print("[PASS] 色相統計找到黃色")


def test_scene_motion_guard():
    full = np.full((100, 100), 255, dtype=np.uint8)
    empty = np.zeros((100, 100), dtype=np.uint8)
    assert scene_motion_frac(full) > 0.15, "整片動應超過閾值"
    assert scene_motion_frac(empty) == 0.0, "全靜止應為零"
    print("[PASS] 整片晃動偵測（鏡頭晃就停火）")


def test_lock_sticks_to_prev_target():
    near_center = {"dx": 10, "dy": 0, "area": 500, "conf": 0.5}
    prev = {"dx": 200, "dy": 0, "area": 800, "conf": 0.6}
    prev_moved = {"dx": 205, "dy": 3, "area": 800, "conf": 0.6}
    locked, pos, missed, dropped = update_lock(
        [near_center, prev_moved], (200, 0), 0)
    assert locked is prev_moved, "應黏住原本那隻，不跳去離中心近的"
    assert not dropped and missed == 0
    print("[PASS] 黏著鎖定不亂跳")


def test_lock_hold_then_drop():
    locked, pos, missed, dropped = update_lock([], (200, 0), 0)
    assert locked is None and not dropped and pos == (200, 0), "短暫跟丟應hold"
    pos, missed, dropped = (200, 0), 0, False
    for _ in range(5):
        locked, pos, missed, dropped = update_lock([], pos, missed)
    assert dropped and pos is None, "連丟5幀應放掉"
    print("[PASS] 跟丟先hold、5幀後放掉")


if __name__ == "__main__":
    test_detect_finds_target()
    test_detect_blank()
    test_motion_finds_moved_box()
    test_motion_static_frames_zero()
    test_hue_report_finds_yellow()
    test_lock_sticks_to_prev_target()
    test_lock_hold_then_drop()
    test_scene_motion_guard()
    test_guard_starts_disarmed()
    test_guard_never_throws()
    print("ALL RANGE-BOT TESTS PASSED")
