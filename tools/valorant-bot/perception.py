"""截圖＋標靶偵測（傳統 CV：HSV 閾值＋輪廓，無 ML）。

假設：準星在 ROI 中央。detect_targets 回傳相對中心的 (dx, dy)，
按離中心距離排序，最靠近準星的排第一。
"""

import numpy as np
import math

try:
    import cv2
except ImportError:  # pragma: no cover
    cv2 = None


def capture(roi):
    """回傳 BGR numpy 陣列。有 mss 用 mss，沒有退回 PIL。"""
    left, top, w, h = roi["left"], roi["top"], roi["width"], roi["height"]
    try:
        import mss

        with mss.mss() as sct:
            shot = sct.grab({"left": left, "top": top, "width": w, "height": h})
            return np.array(shot)[:, :, :3]  # BGRA -> BGR
    except ImportError:
        from PIL import ImageGrab

        img = ImageGrab.grab(bbox=(left, top, left + w, top + h))
        return np.array(img)[:, :, ::-1]  # RGB -> BGR


def detect_targets(bgr, hsv_ranges, min_area=400, max_area=60000):
    if cv2 is None:
        raise RuntimeError("需要 opencv-python")
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV)
    mask = None
    for r in hsv_ranges:
        lo = np.array([r["h_min"], r["s_min"], r["v_min"]])
        hi = np.array([r["h_max"], r["s_max"], r["v_max"]])
        m = cv2.inRange(hsv, lo, hi)
        mask = m if mask is None else cv2.bitwise_or(mask, m)
    mask = cv2.morphologyEx(mask, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    contours, _ = cv2.findContours(mask, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    H, W = mask.shape
    out = []
    for c in contours:
        area = cv2.contourArea(c)
        if not (min_area <= area <= max_area):
            continue
        x, y, w, h = cv2.boundingRect(c)
        aspect = h / max(w, 1)
        if not (0.8 <= aspect <= 3.0):  # 直立人形粗篩，擋掉橫條 UI
            continue
        M = cv2.moments(c)
        if M["m00"] == 0:
            continue
        out.append(
            {
                "dx": M["m10"] / M["m00"] - W / 2,
                "dy": M["m01"] / M["m00"] - H / 2,
                "area": area,
                "conf": min(1.0, area / 1500.0),
                "box": (x, y, w, h),
            }
        )
    out.sort(key=lambda t: (t["dx"] ** 2 + t["dy"] ** 2, -t["conf"]))
    return out, mask


def draw_debug(bgr, targets, mask, moved=None):
    """畫框＋中心十字，回傳 BGR（只寫檔，不開窗，headless 也能用）。
    moved：與 targets 等長的 bool list，會動的綠框、靜止的紅框。None 則全綠。"""
    dbg = bgr.copy()
    H, W = dbg.shape[:2]
    cv2.line(dbg, (W // 2 - 15, H // 2), (W // 2 + 15, H // 2), (0, 0, 255), 2)
    cv2.line(dbg, (W // 2, H // 2 - 15), (W // 2, H // 2 + 15), (0, 0, 255), 2)
    for i, t in enumerate(targets):
        x, y, w, h = t["box"]
        color = (0, 255, 0)
        if moved is not None and not moved[i]:
            color = (0, 0, 255)
        cv2.rectangle(dbg, (x, y), (x + w, y + h), color, 2)
        cv2.putText(
            dbg, f"{t['conf']:.2f}", (x, max(0, y - 6)),
            cv2.FONT_HERSHEY_SIMPLEX, 0.6, color, 2,
        )
    return dbg


def _gray_small(bgr, width=480):
    g = cv2.cvtColor(bgr, cv2.COLOR_BGR2GRAY)
    h, w = g.shape
    if w > width:
        g = cv2.resize(g, (width, int(h * width / w)))
    return g


def motion_mask(prev_bgr, curr_bgr, thresh=25):
    """兩幀差分，回傳與 curr 同尺寸的 binary mask（白＝有動）。"""
    p = _gray_small(prev_bgr)
    c = _gray_small(curr_bgr)
    diff = cv2.absdiff(p, c)
    _, m = cv2.threshold(diff, thresh, 255, cv2.THRESH_BINARY)
    m = cv2.dilate(m, np.ones((9, 9), np.uint8), iterations=1)
    h, w = curr_bgr.shape[:2]
    return cv2.resize(m, (w, h))


def hue_report(bgr, s_min=100, v_min=100, top_n=5):
    """統計飽和像素的色相分佈，回傳 [(H, 數量)]，用來找外框真正的 H 值。"""
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV)
    sat = (hsv[:, :, 1] >= s_min) & (hsv[:, :, 2] >= v_min)
    total = int(sat.sum())
    if total == 0:
        return [], 0
    hist, _ = np.histogram(hsv[:, :, 0][sat], bins=180, range=(0, 180))
    top = sorted(enumerate(hist), key=lambda kv: -kv[1])[:top_n]
    return [(int(h), int(c)) for h, c in top if c > 0], total


def update_lock(cands, prev_pos, missed, stick_px=80, drop_after=5):
    """黏著鎖定：鎖住的目標優先跟（同一個在附近就繼續打它），
    短暫跟丟先hold住不動，連丟 drop_after 幀才放掉換下一個。
    cands 需已按離準星距離排序。回 (locked|None, prev_pos, missed, dropped)。"""
    if prev_pos is not None:
        if cands:
            near = min(cands, key=lambda t: (t["dx"] - prev_pos[0]) ** 2 + (t["dy"] - prev_pos[1]) ** 2)
            if math.hypot(near["dx"] - prev_pos[0], near["dy"] - prev_pos[1]) <= stick_px:
                return near, (near["dx"], near["dy"]), 0, False
        missed += 1
        if missed >= drop_after:
            return None, None, 0, True
        return None, prev_pos, missed, False
    if cands:
        first = cands[0]
        return first, (first["dx"], first["dy"]), 0, False
    return None, None, 0, False


def scene_motion_frac(motion):
    """整張畫面有多少比例在動。太大＝鏡頭本身在晃（手碰滑鼠／剛轉完頭）。"""
    return float((motion > 0).mean())


def box_motion_frac(box, motion, min_frac=0.05):
    """該框內有多少比例在動。回傳 0~1。"""
    x, y, w, h = box
    H, W = motion.shape
    x0, y0 = max(0, x), max(0, y)
    x1, y1 = min(W, x + w), min(H, y + h)
    if x1 <= x0 or y1 <= y0:
        return 0.0
    return float((motion[y0:y1, x0:x1] > 0).mean())


def filter_moving(targets, motion, min_frac=0.05):
    """只留會動的候選（打機器人用，靜態牆面直接消失）嵌入 moved 旗標。"""
    out = []
    for t in targets:
        frac = box_motion_frac(t["box"], motion, min_frac)
        t["moved"] = frac >= min_frac
        t["motion_frac"] = frac
        if t["moved"]:
            out.append(t)
    return out
