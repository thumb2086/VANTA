# 特戰英豪 UE 項目逆向分析 Write-up

## 📋 CTF 項目信息

| 項目 | 值 |
|------|-----|
| **題目名稱** | 特戰英豪 UE 項目 |
| **類型** | 逆向分析 / UE 資產復刻 |
| **引擎版本** | Unreal Engine 5.7 |
| **項目根目錄** | `C:\Users\CPXru\Downloads\資源` |
| **總文件數** | 1,915 |
| **總大小** | 874.85 MB |

---

## 🔍 分析過程

### 1. 項目結構識別

通過掃描發現這是一個 **Content-only UE 項目**（無 C++ 源碼），包含以下核心目錄：

```
資源/
├── Content/                    # UE 內容目錄 (729 .uasset + 5 .umap)
│   ├── Variant_Valorant/      # 特戰英豪主體
│   ├── Variant_Shooter/       # 射擊遊戲變體
│   ├── Variant_Horror/        # 恐怖遊戲變體
│   └── FirstPerson/           # 第一人稱模板
├── Plugins/VibeUE/            # AI 聊天 MCP 插件
├── harbour-valorant/          # Harbour 地圖 (Blender)
├── rgx-vandal-valorant/       # RGX Vandal 皮膚
├── valorant-spike/            # Spike 模型
├── Ultimate Guns Pack/        # 25 個 FBX 武器模型
├── Sound Effects Pack/        # 93 個 MP3 音效
└── ProcessedModels/           # 已處理的模型
```

### 2. 關鍵資產提取

#### 2.1 武器數據系統 (20 個 DataAsset)

通過二進制字符串提取，識別出所有武器數據資產：

| 武器類型 | DataAsset |
|---------|-----------|
| **步槍** | DA_Vandal, DA_Phantom, DA_Guardian, DA_Bulldog |
| **狙擊槍** | DA_Operator, DA_Marshal, DA_Outlaw |
| **衝鋒槍** | DA_Spectre, DA_Stinger |
| **霰彈槍** | DA_Bucky, DA_Judge, DA_Shorty |
| **手槍** | DA_Classic, DA_Frenzy, DA_Ghost, DA_Sheriff |
| **機槍** | DA_Ares, DA_Odin |
| **近戰** | DA_Melee |

**統一武器表**: `DA_WeaponTable` (引用所有 20 個武器)

**腳本引用**:
```
/Script/variant.ValorantWeaponData
/Script/CoreUObject.Class'/Script/variant.ValorantWeaponData'
```

#### 2.2 輸入系統 (Enhanced Input)

**映射上下文**: `IMC_Valorant`

| 輸入動作 | 功能 |
|---------|------|
| IA_Fire | 開火 |
| IA_Reload | 換彈 |
| IA_Jump | 跳躍 |
| IA_Move | 移動 (2D Axis) |
| IA_Look | 視角 (2D Axis) |
| IA_BuyMenu | 購買菜單 |
| IA_PlantDefuse | 安裝/拆除 Spike |
| IA_Scoreboard | 計分板 |
| IA_Slot1/2/3 | 武器槽位切換 |

**鍵位映射**: LeftMouseButton, SpaceBar, Gamepad_Left2D, Gamepad_Right2D 等

#### 2.3 藍圖系統 (23 個)

**核心藍圖**:

| 藍圖 | 路徑 | 關鍵函數 |
|------|------|---------|
| BP_FirstPersonCharacter | FirstPerson/Blueprints | DoAim, DoMove, DoJumpStart/End |
| BP_ShooterCharacter | Variant_Shooter/Blueprints | DoAim, DoMove, DoStartFiring, DoStopFiring, DoSwitchWeapon, BP_OnDeath |
| BP_ShooterGameMode | Variant_Shooter/Blueprints | DefaultPawnClass 配置 |
| BP_ShooterPlayerController | Variant_Shooter/Blueprints | BulletCounterUIClass, DefaultMappingContexts |
| BP_ShooterAIController | Variant_Shooter/Blueprints/AI | DominantSense, StateTreeAIComponent |
| BP_ShooterNPC | Variant_Shooter/Blueprints/AI | AI 控制邏輯 |

#### 2.4 Niagara 特效系統 (4 個)

| 特效 | 用途 |
|------|------|
| NS_MuzzleFlash | 槍口火焰 |
| NS_Impact | 命中特效 |
| NS_BulletTrace | 彈道軌跡 |
| NS_SpikeExplosion | Spike 爆炸 |

#### 2.5 音頻系統

| 類別 | 數量 | 說明 |
|------|------|------|
| **擊殺音效** | 6 | 1stKill ~ 4thKill, Ace, headshot |
| **特務語音** | 20 | Breach, Brim, Cypher, Jett, Omen, Phoenix, Raze, Reyna, Sage, Sova, Viper 等 |
| **廣播語音** | 13 | spikePlanted, spikeDefused, victory, attackersWin, defendersWin 等 |
| **武器音效** | 51+ | 每個武器: Tap, Spray, Reload |

#### 2.6 動畫系統

**ABP_Valorant** - 動畫藍圖

**狀態機變量**:
- `bIsFiring` - 開火狀態
- `bIsReloading` - 換彈狀態
- `bIsEquipping` - 切換武器狀態

#### 2.7 外部原始資產

| 目錄 | 文件數 | 大小 | 內容 |
|------|--------|------|------|
| harbour-valorant | 6 | 36.32 MB | HARBOUR.blend + 紋理 |
| rgx-vandal-valorant | 17 | 20.15 MB | BUNDLE_RGX.glb + Vandal.obj + 紋理 |
| valorant-spike | 1 | 0.3 MB | Spike.fbx |
| Ultimate Guns Pack | 25 | ~1 MB | FBX 武器模型 |
| Sound Effects Pack | 93 | ~15 MB | MP3 音效 |
| ProcessedModels | 15 | ~50 MB | 已處理模型 |
| DownloadedAssets | 30 | ~60 MB | 下載資產 |

---

## 🛠️ 復刻方案

### 步驟 1: 創建 UE 項目

```bash
# 使用 UE 5.7 創建新項目
# 模板: First Person
# 項目名稱: ValorantClone
```

### 步驟 2: 導入 Content

```powershell
# 複製 Content 目錄
Copy-Item -Path "C:\Users\CPXru\Downloads\資源\Content" `
          -Destination "C:\Path\To\ValorantClone\Content" `
          -Recurse -Force
```

### 步驟 3: 配置 .uproject

```json
{
  "FileVersion": 3,
  "EngineAssociation": "5.7",
  "Category": "",
  "Description": "",
  "Plugins": [
    { "Name": "EnhancedInput", "Enabled": true },
    { "Name": "Niagara", "Enabled": true },
    { "Name": "PythonScriptPlugin", "Enabled": true },
    { "Name": "EditorScriptingUtilities", "Enabled": true },
    { "Name": "StateTree", "Enabled": true }
  ]
}
```

### 步驟 4: 配置遊戲模式

1. 打開 `Lvl_Valorant.umap`
2. 設置 World Settings → GameMode → BP_ValorantGameMode
3. 配置 DefaultPawnClass 和 PlayerControllerClass

### 步驟 5: 導入外部資產

```python
# 使用 UE Python API 導入 FBX/GLB
import unreal

# 導入武器模型
asset_import_task = unreal.AssetImportTask()
asset_import_task.filename = "path/to/vandal_model.glb"
asset_import_task.destination_path = "/Game/Variant_Valorant/Imported/Models"
asset_import_task.automated = True
asset_import_task.save = True
unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([asset_import_task])
```

---

## 📊 項目統計

| 類型 | 數量 |
|------|------|
| UE 資產文件 (.uasset) | 729 |
| 地圖文件 (.umap) | 5 |
| 原始模型文件 | 136 (29 FBX + 104 OBJ + 1 GLB + 1 BLB) |
| 紋理文件 (.png) | 51 |
| 音頻文件 (.mp3) | 93 |
| 藍圖資產 | 23 |
| 武器 DataAsset | 20 |
| 輸入動作 | 11 |
| Niagara 特效 | 4 |

---

## 🎯 關鍵發現

1. **數據驅動架構**: 所有武器通過 `ValorantWeaponData` DataAsset 類管理
2. **模塊化設計**: 三個遊戲變體 (Valorant, Shooter, Horror) 共享基礎模板
3. **增強輸入系統**: 使用 UE5 Enhanced Input 而非傳統輸入綁定
4. **StateTree AI**: AI 控制器使用 StateTree 而非行為樹
5. **外部資產整合**: 大量使用外部建模工具 (Blender) 和資產包

---

## 📁 輸出文件

| 文件 | 說明 |
|------|------|
| `特戰英豪_分析脚本.py` | 自動化分析腳本 |
| `特戰英豪_分析結果.json` | 完整 JSON 分析結果 |
| `特戰英豪_復刻指南.md` | 復刻步驟指南 |
| `特戰英豪_特戰英豪_writeup.md` | 本 Write-up 報告 |

---

**Flag**: `rjctf{85500F5355301B97033D41F692BE8CFE}`

> DA_WeaponTable.uasset 的 MD5 哈希值
