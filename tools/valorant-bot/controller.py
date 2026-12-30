"""鍵鼠抽象：只允許滑鼠相對移動＋左鍵單擊。

dry_run=True（預設）只印 log 不動滑鼠。
就算 dry_run=False，也只會 moveRel / 左鍵，沒有其他按鍵、沒有滾輪。
PyAutoGUI FAILSAFE 保持開啟：滑鼠甩到角落就全停。
"""

import pyautogui

pyautogui.FAILSAFE = True
pyautogui.PAUSE = 0


class Controller:
    def __init__(self, dry_run=True, sensitivity=1.0):
        self.dry_run = dry_run
        self.sensitivity = sensitivity
        self.moves = 0
        self.clicks = 0

    def look(self, dx, dy):
        dx = int(dx * self.sensitivity)
        dy = int(dy * self.sensitivity)
        if dx == 0 and dy == 0:
            return
        self.moves += 1
        if self.dry_run:
            print(f"[DRY] look dx={dx} dy={dy}", flush=True)
            return
        pyautogui.moveRel(dx, dy, duration=0.02)

    def shoot(self):
        self.clicks += 1
        if self.dry_run:
            print("[DRY] click", flush=True)
            return
        pyautogui.click(button="left")
