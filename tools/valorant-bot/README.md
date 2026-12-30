# 訓練場打靶 demo（ Valorant 練習用，不進配對）

截圖 → HSV 找靶 → 滑鼠瞄準 → 左鍵射擊。只打訓練場固定靶。

## 安全規則（寫死在程式裡）

- 每次啟動要手動輸入 `TRAINING`，前台必須是 VALORANT
- 只動滑鼠＋左鍵，沒有鍵盤、沒有 UI 點擊、沒鎖到就不開槍
- F12／切出遊戲／超時（預設 120s 啟動窗＋300s 總時限）→ 立刻停手
- 預設 `dry_run=true`：只印 log 不動滑鼠，先跑順再談 live
- **不上正式配對、不進自訂房打真人**，訓練場限定

## 安裝

```powershell
pip install mss opencv-python pyautogui numpy
```

## 使用順序

1. 人先站到訓練場靶位前，準星對著靶區
2. 校準 HSV（config 的值是佔位猜測，一定不準）：
```powershell
python calibrate.py
```
打開 `calib_debug.png`，綠框真的框到靶才算數，沒有就調 `config.json` 的 `hsv_ranges` 重跑。
3. 先 dry_run 看決策對不對：
```powershell
python agent.py --mode training-range
```
4. 都對了才開 live（先把 `config.json` 的 `allow_live` 改 true）：
```powershell
python agent.py --mode training-range --live
```

## 測試（不用開遊戲）

```powershell
python tests/test_bot.py
```

## 誠實聲明

- HSV 閾值未經實機校準，config 內是猜的，不調不會動
- Vanguard 可能擋合成輸入：如果 live 下準星完全不動就停手，不要裝驅動繞過（繞反作弊＝封號＋超出本專案範圍）
- 命中統計目前只計開火數，不計實際命中（需要再做靶消失偵測）
