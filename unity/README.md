# VANTA-Unity — VANTA 的 Unity 6 渲染／客戶端層

> 上游就是 VANTA 本體（`main/`，即本目錄的上一層）。這裡只放 Unity 6 專案 `unity_client/`，
> 作為新的渲染層（取代 Godot client）。
> 舊的上游鏡像 `upstream/` 已移到 `03_Reference/upstream/vanta-upstream-copy/`。

## 誠實聲明（重要）

- 角色／武器是**程式化佔位模型**（膠囊＋球＋方塊，配色取自工具鏈 `ashis.json`），
  **不是《特戰英豪》美術品質**，也不追求外觀還原。
- 伺服器權威邏輯（`../server/`）原樣保留，Unity 層目前是**展示場等級**：
  程序化地圖＋本機 FPS 操控＋hitscan 開火＋HUD，尚未接上 Python 伺服器做多人連線。

## 目錄

```
main/
  unity/             （本目錄）
  unity_client/      Unity 6000.3.24f1 專案（Built-in RP）
    Assets/Scenes/Showcase.unity   展示場（由 VantaBuild 產生）
    Assets/Scripts/Vanta/          執行期腳本（FpsController/HitscanFire/…）
    Assets/Editor/VantaBuild.cs    場景產生器（Unity 選單 Vanta/Build Showcase）
    Assets/VantaData/              工具鏈 JSON 來源（地圖＋人物）
  tools/gen_unity_data.py         JSON → MapData.cs / AgentSpec.cs（確定性產生）
  build/Showcase.exe              Windows  standalone 建置（含 -smoke 自測）
```

## 資料流（呼應上游 docs/09：外觀只搬資料）

```
../tools/assets/maps/map_seed42.json ───────┐
../tools/assets/agents/ashis.json ──────────┤
                                            ▼
                          python tools/gen_unity_data.py
                                            ▼
                    MapData.cs（18 牆／2 站點／5+5 出生點）
                    AgentSpec.cs（Ashis 配色 #3be236 / #4bf0c2）
                                            ▼
              Vanta/Build Showcase → 場景烘焙（材質一併烘入，無執行期 Shader.Find）
```

## 重現驗證

```powershell
# 1) 產生資料類
python tools\gen_unity_data.py            # 印 walls=18 sites=2 atk=5 dfn=5 agent=Ashis
                                          # 讀取 ../tools/assets/（先跑 python -m tools.cli all）
# 2) 建場景（Unity 6000.3 batchmode）
& "C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe" -batchmode `
  -openProject .\unity_client -executeMethod Vanta.Editor.VantaBuild.BuildShowcase `
  -quit -logFile build_scene.log          # 找 VANTA_BUILD_PASS
# 3) 建 Windows 版
& "...\Unity.exe" -batchmode -openProject .\unity_client `
  -buildWindows64Player .\build\Showcase.exe -quit -logFile build_player.log
# 4) headless 自測（移動＋開火＋命中＋零例外）
.\build\Showcase.exe -batchmode -nographics -smoke -logFile smoke.log
                                          # 找 VANTA_SMOKE_PASS moved>1 shots>=5 hits>=1
```

## 手動遊玩

用 Unity Hub 開啟 `unity_client` → 開 `Assets/Scenes/Showcase.unity` → Play：
WASD 移動｜Shift 加速｜Space 跳｜滑鼠視角｜左鍵開火。
