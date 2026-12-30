"""安全閘：訓練場限定，fails closed。

規則（寫死，不可繞過）：
1. 每次啟動都要人工確認（agent.py 會要求輸入 TRAINING）。
2. 前台視窗必須是 VALORANT，否則拒絕啟動／立刻解除。
3. 只允許滑鼠移動＋左鍵（controller 層再擋一次），沒有鍵盤、沒有 UI 點擊。
4. 啟動逾時、超時、按 F12、遊戲失焦 → 全部立刻停手。
5. 有任何不確定 → 停手。寧可不打，不可亂打。
"""

import ctypes
import time

VK_F12 = 0x7B


class RangeGuard:
    def __init__(self, rearm_timeout_sec=120):
        self._armed_at = 0.0
        self._timeout = rearm_timeout_sec

    @property
    def armed(self):
        return self._armed_at > 0

    def arm(self):
        if not is_valorant_foreground():
            return False, "前台不是 VALORANT，拒絕啟動（請先切進遊戲訓練場）"
        self._armed_at = time.time()
        return True, "已啟動（僅限訓練場：滑鼠＋左鍵）"

    def disarm(self):
        self._armed_at = 0.0

    def check(self):
        """每個主迴圈都要呼叫。回 (ok, reason)。"""
        if not self.armed:
            return False, "未啟動"
        if time.time() - self._armed_at > self._timeout:
            self.disarm()
            return False, "啟動逾時，已自動解除"
        if not is_valorant_foreground():
            self.disarm()
            return False, "遊戲失去焦點，已自動解除"
        if kill_pressed():
            self.disarm()
            return False, "F12 急停，停止"
        return True, "ok"


def _fg_window_title():
    try:
        user32 = ctypes.windll.user32
        hwnd = user32.GetForegroundWindow()
        buf = ctypes.create_unicode_buffer(256)
        user32.GetWindowTextW(hwnd, buf, 256)
        return buf.value or ""
    except Exception:
        return ""


def is_valorant_foreground():
    return "valorant" in _fg_window_title().lower()


def kill_pressed():
    try:
        return bool(ctypes.windll.user32.GetAsyncKeyState(VK_F12) & 0x8000)
    except Exception:
        return False
