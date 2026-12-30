"""輸入聽診器：分段定位滑鼠訊號斷在哪。

第一段（桌面）：游標應在桌面上畫正方形 → 沒動＝本機/pyautogui 環境問題。
第二段（遊戲內）：視角應小幅左右轉 → 桌面會動但遊戲不動＝遊戲/Vanguard 擋掉，此路不通。
全程只動滑鼠、不開火。隨時 F12 或 Ctrl+C 可停。
"""

import time

import pyautogui

from range_guard import _fg_window_title

pyautogui.FAILSAFE = True
pyautogui.PAUSE = 0


def countdown(n, msg):
    for s in range(n, 0, -1):
        print(f"  {s}… {msg}", flush=True)
        time.sleep(1)


print("=== 第一段：桌面測試 ===")
print(f"目前前台視窗：{_fg_window_title()!r}")
print("眼睛看著桌面游標，5 秒後它應該畫一個正方形。")
countdown(5, "手離開滑鼠")
for _ in range(2):
    pyautogui.moveRel(200, 0, duration=0.2)
    pyautogui.moveRel(0, 200, duration=0.2)
    pyautogui.moveRel(-200, 0, duration=0.2)
    pyautogui.moveRel(0, -200, duration=0.2)
print("桌面段結束。游標有畫正方形嗎？有→按 Enter 進遊戲段，沒有→直接跟我說。")
input()

print("\n=== 第二段：遊戲內測試 ===")
print("切到 VALORANT 訓練場（人站好、手離滑鼠），5 秒後視角左右各轉一次。")
countdown(5, "切到遊戲")
print(f"送輸入時前台視窗：{_fg_window_title()!r}")
pyautogui.moveRel(150, 0, duration=0.3)
time.sleep(0.8)
pyautogui.moveRel(-150, 0, duration=0.3)
print("遊戲段結束。視角有轉嗎？結果跟我說（有轉／完全不動）。")
