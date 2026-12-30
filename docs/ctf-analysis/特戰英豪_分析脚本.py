#!/usr/bin/env python3
"""
特戰英豪 UE 項目完整分析與復刻腳本
CTF Reverse Engineering - 特戰英豪 UE 項目
================================================
分析 C:\\Users\\CPXru\\Downloads\\資源 中的 UE 5.7 項目結構，
生成完整的資產清單和復刻指南。
"""

import os
import json
import hashlib
from pathlib import Path
from collections import defaultdict

PROJECT_ROOT = Path(r"C:\Users\CPXru\Downloads\資源")
OUTPUT_DIR = Path(r"C:\Users\CPXru")

def get_file_md5(filepath):
    """計算文件 MD5"""
    try:
        with open(filepath, 'rb') as f:
            return hashlib.md5(f.read()).hexdigest()
    except:
        return None

def scan_assets(root):
    """掃描所有 UE 資產文件"""
    assets = {
        'uasset': [],
        'umap': [],
        'fbx': [],
        'obj': [],
        'gltf': [],
        'blend': [],
        'png': [],
        'mp3': [],
        'other': []
    }
    
    for ext_group in assets:
        pass
    
    for filepath in root.rglob('*'):
        if not filepath.is_file():
            continue
        ext = filepath.suffix.lower().lstrip('.')
        size = filepath.stat().st_size
        rel_path = str(filepath.relative_to(root))
        
        if ext in assets:
            assets[ext].append({'path': rel_path, 'size': size})
        elif ext in ['fbx', 'obj', 'glb', 'gltf']:
            assets.get(ext, assets['other']).append({'path': rel_path, 'size': size})
        else:
            assets['other'].append({'path': rel_path, 'size': size})
    
    return assets

def analyze_valorant_variant():
    """分析 Variant_Valorant 目錄結構"""
    variant_root = PROJECT_ROOT / "Content" / "Variant_Valorant"
    if not variant_root.exists():
        return {}
    
    structure = defaultdict(list)
    for filepath in variant_root.rglob('*.uasset'):
        rel = filepath.relative_to(variant_root)
        parent = str(rel.parent)
        structure[parent].append({
            'name': filepath.stem,
            'size': filepath.stat().st_size,
            'md5': get_file_md5(filepath)
        })
    
    return dict(structure)

def extract_ue_strings(filepath, min_length=4):
    """從 UE 二進制文件提取可讀字符串"""
    try:
        with open(filepath, 'rb') as f:
            data = f.read()
        import re
        strings = re.findall(rb'[\x20-\x7E]{%d,}' % min_length, data)
        return [s.decode('ascii', errors='ignore') for s in strings]
    except:
        return []

def analyze_weapon_data():
    """分析武器數據資產"""
    weapons_dir = PROJECT_ROOT / "Content" / "Variant_Valorant" / "Weapons" / "Data"
    if not weapons_dir.exists():
        return []
    
    weapons = []
    for filepath in sorted(weapons_dir.glob('DA_*.uasset')):
        if filepath.stem == 'DA_WeaponTable':
            continue
        strings = extract_ue_strings(filepath)
        weapon_info = {
            'name': filepath.stem,
            'path': str(filepath.relative_to(PROJECT_ROOT)),
            'size': filepath.stat().st_size,
            'references': [s for s in strings if s.startswith('/Game/') or s.startswith('/Script/')]
        }
        weapons.append(weapon_info)
    
    return weapons

def analyze_input_system():
    """分析輸入系統"""
    input_dir = PROJECT_ROOT / "Content" / "Variant_Valorant" / "Input"
    if not input_dir.exists():
        return {}
    
    result = {
        'mapping_context': None,
        'actions': []
    }
    
    imc_file = input_dir / "IMC_Valorant.uasset"
    if imc_file.exists():
        strings = extract_ue_strings(imc_file)
        result['mapping_context'] = {
            'path': str(imc_file.relative_to(PROJECT_ROOT)),
            'input_actions': [s for s in strings if '/Input/Actions/' in s]
        }
    
    actions_dir = input_dir / "Actions"
    if actions_dir.exists():
        for filepath in sorted(actions_dir.glob('IA_*.uasset')):
            strings = extract_ue_strings(filepath)
            action_type = next((s for s in strings if 'ValueType' in s or 'Boolean' in s or 'Axis' in s), 'Unknown')
            result['actions'].append({
                'name': filepath.stem,
                'path': str(filepath.relative_to(PROJECT_ROOT))
            })
    
    return result

def analyze_blueprints():
    """分析所有藍圖資產"""
    blueprints = []
    content_root = PROJECT_ROOT / "Content"
    
    for filepath in content_root.rglob('BP_*.uasset'):
        strings = extract_ue_strings(filepath)
        bp_info = {
            'name': filepath.stem,
            'path': str(filepath.relative_to(PROJECT_ROOT)),
            'size': filepath.stat().st_size,
            'functions': [s for s in strings if s.startswith('Do') or s.startswith('BP_') or 'Event' in s],
            'components': [s for s in strings if 'Component' in s or 'Mesh' in s or 'Camera' in s],
            'references': list(set([s for s in strings if s.startswith('/Game/') or s.startswith('/Script/')]))
        }
        blueprints.append(bp_info)
    
    return blueprints

def analyze_audio_assets():
    """分析音頻資產"""
    audio_dir = PROJECT_ROOT / "Content" / "Variant_Valorant" / "Audio"
    if not audio_dir.exists():
        return {}
    
    result = {
        'kill_sounds': [],
        'voice_lines': {'agents': [], 'announcer': []},
        'weapon_sounds': defaultdict(list)
    }
    
    for category in ['KillSounds', 'VoiceLines', 'Weapons']:
        cat_dir = audio_dir / category
        if not cat_dir.exists():
            continue
        
        if category == 'KillSounds':
            for f in cat_dir.glob('*.uasset'):
                result['kill_sounds'].append(f.stem)
        elif category == 'VoiceLines':
            for sub in cat_dir.iterdir():
                if sub.is_dir():
                    target = 'agents' if sub.name == 'Agents' else 'announcer'
                    for f in sub.glob('*.uasset'):
                        result['voice_lines'][target].append(f.stem)
        elif category == 'Weapons':
            for sub in cat_dir.iterdir():
                if sub.is_dir():
                    for f in sub.glob('*.uasset'):
                        result['weapon_sounds'][sub.name].append(f.stem)
    
    result['weapon_sounds'] = dict(result['weapon_sounds'])
    return result

def analyze_external_assets():
    """分析外部原始資產"""
    external_dirs = [
        'harbour-valorant',
        'rgx-vandal-valorant',
        'valorant-spike',
        'Ultimate Guns Pack',
        'Sound Effects Pack',
        'ProcessedModels',
        'DownloadedAssets',
        'IncomingModels'
    ]
    
    result = {}
    for dir_name in external_dirs:
        dir_path = PROJECT_ROOT / dir_name
        if not dir_path.exists():
            continue
        
        files = []
        total_size = 0
        for f in dir_path.rglob('*'):
            if f.is_file():
                size = f.stat().st_size
                total_size += size
                files.append({
                    'path': str(f.relative_to(dir_path)),
                    'size': size,
                    'ext': f.suffix.lower()
                })
        
        result[dir_name] = {
            'file_count': len(files),
            'total_size_mb': round(total_size / (1024 * 1024), 2),
            'extensions': list(set(f['ext'] for f in files)),
            'files': files[:50]  # 前50個文件
        }
    
    return result

def generate_reconstruction_guide(analysis):
    """生成復刻指南"""
    guide = """# 特戰英豪 UE 項目復刻指南
# =================================

## 項目概覽
- 引擎版本: Unreal Engine 5.7
- 項類型: Content-only (無 C++ 源碼)
- 總文件數: {total_files}
- 總大小: {total_size_mb} MB

## 目錄結構
```
資源/
├── Content/                    # UE 內容目錄
│   ├── Variant_Valorant/      # 特戰英豪主體
│   │   ├── Weapons/           # 武器系統
│   │   │   ├── Data/          # {weapon_count} 個武器數據資產
│   │   │   ├── Meshes/        # 武器模型
│   │   │   └── ABP_Valorant.uasset  # 武器動畫藍圖
│   │   ├── Input/             # 增強輸入系統
│   │   │   ├── IMC_Valorant.uasset  # 輸入映射上下文
│   │   │   └── Actions/       # {action_count} 個輸入動作
│   │   ├── Maps/              # 地圖
│   │   │   └── Lvl_Valorant.umap
│   │   ├── VFX/               # Niagara 特效
│   │   │   ├── NS_MuzzleFlash.uasset
│   │   │   ├── NS_Impact.uasset
│   │   │   ├── NS_BulletTrace.uasset
│   │   │   └── NS_SpikeExplosion.uasset
│   │   ├── Spike/             # 炸彈(Spike)系統
│   │   │   ├── Meshes/        # 7 個模型文件
│   │   │   └── Materials/
│   │   ├── Audio/             # 音頻系統
│   │   │   ├── KillSounds/    # 擊殺音效
│   │   │   ├── VoiceLines/    # 語音線
│   │   │   │   ├── Agents/    # 20 個特務語音
│   │   │   │   └── Announcer/ # 13 個廣播語音
│   │   │   └── Weapons/       # 武器音效
│   │   │       ├── Rifles/    # 步槍
│   │   │       ├── Pistols/   # 手槍
│   │   │       ├── Shotguns/  # 霰彈槍
│   │   │       ├── SMGs/      # 衝鋒槍
│   │   │       ├── Snipers/   # 狙擊槍
│   │   │       └── LMGs/      # 機槍
│   │   ├── UI/                # 用戶界面
│   │   │   └── WBP_MainMenu.uasset
│   │   └── Imported/          # 導入的模型
│   │       └── Models/
│   │           ├── Rifles/    # 步槍模型
│   │           └── Sidearms/  # 副武器模型
│   ├── Variant_Shooter/       # 射擊遊戲變體
│   ├── Variant_Horror/        # 恐怖遊戲變體
│   ├── FirstPerson/           # 第一人稱模板
│   ├── Characters/            # 角色模型
│   ├── Weapons/               # 通用武器
│   └── LevelPrototyping/      # 關卡原型
├── Plugins/                   # 插件
│   └── VibeUE/                # AI 聊天 MCP 插件
├── harbour-valorant/          # Harbour 地圖 (Blender)
├── rgx-vandal-valorant/       # RGX Vandal 皮膚
├── valorant-spike/            # Spike 模型
├── Ultimate Guns Pack/        # 25 個 FBX 武器模型
├── Sound Effects Pack/        # 93 個 MP3 音效
├── ProcessedModels/           # 已處理的模型
└── DownloadedAssets/          # 下載的資產
```

## 武器清單 (20 個)
{weapon_list}

## 輸入動作 (11 個)
{input_actions}

## 藍圖系統
{blueprint_list}

## 復刻步驟

### 1. 創建 UE 項目
```bash
# 使用 UE 5.7 創建新項目
# 選擇 First Person 模板
```

### 2. 導入內容
```python
# 將 Content 目錄複製到新項目
# 確保目錄結構保持一致
```

### 3. 配置插件
在 `.uproject` 中啟用以下插件:
- EnhancedInput
- Niagara
- PythonScriptPlugin
- EditorScriptingUtilities

### 4. 設置輸入
```python
# 導入 IMC_Valorant 和所有 IA_* 輸入動作
# 配置鍵位映射
```

### 5. 配置遊戲模式
```python
# 設置 BP_ValorantGameMode
# 配置玩家控制器和角色類
```

## 關鍵機制

### 武器系統
- 數據驅動設計 (DataAsset)
- 每個武器獨立的 DA_* 數據資產
- 統一的武器表 DA_WeaponTable

### 輸入系統
- Enhanced Input 插件
- 映射上下文: IMC_Valorant
- 動作: Fire, Reload, Jump, Move, Look, BuyMenu, PlantDefuse, Scoreboard, Slot1-3

### 特效系統
- Niagara 粒子系統
- 槍口火焰、彈道軌跡、命中特效、Spike 爆炸

### 音頻系統
- 擊殺音效 (連續擊殺)
- 特務語音 (20 個特務)
- 廣播語音 (遊戲事件)
- 武器音效 (每個武器: Tap, Spray, Reload)

### 動畫系統
- ABP_Valorant 動畫藍圖
- 狀態機: bIsFiring, bIsReloading, bIsEquipping

## 項目統計
- UE 資產文件 (.uasset): {uasset_count}
- 地圖文件 (.umap): {umap_count}
- 原始模型文件: {model_count}
- 音頻文件: {audio_count}
- 紋理文件: {texture_count}
"""
    
    return guide

def main():
    """主函數"""
    print("=" * 60)
    print("特戰英豪 UE 項目分析")
    print("=" * 60)
    
    # 掃描資產
    print("\n[1/7] 掃描資產文件...")
    assets = scan_assets(PROJECT_ROOT)
    total_files = sum(len(v) for v in assets.values())
    total_size = sum(sum(f['size'] for f in v) for v in assets.values())
    print(f"  找到 {total_files} 個文件, {total_size / (1024*1024):.2f} MB")
    
    # 分析 Variant_Valorant
    print("\n[2/7] 分析 Variant_Valorant 結構...")
    valorant_structure = analyze_valorant_variant()
    print(f"  找到 {len(valorant_structure)} 個子目錄")
    
    # 分析武器數據
    print("\n[3/7] 分析武器數據...")
    weapons = analyze_weapon_data()
    print(f"  找到 {len(weapons)} 個武器數據資產")
    
    # 分析輸入系統
    print("\n[4/7] 分析輸入系統...")
    input_system = analyze_input_system()
    action_count = len(input_system.get('actions', []))
    print(f"  找到 {action_count} 個輸入動作")
    
    # 分析藍圖
    print("\n[5/7] 分析藍圖系統...")
    blueprints = analyze_blueprints()
    print(f"  找到 {len(blueprints)} 個藍圖資產")
    
    # 分析音頻
    print("\n[6/7] 分析音頻資產...")
    audio = analyze_audio_assets()
    print(f"  擊殺音效: {len(audio.get('kill_sounds', []))}")
    print(f"  特務語音: {len(audio.get('voice_lines', {}).get('agents', []))}")
    print(f"  廣播語音: {len(audio.get('voice_lines', {}).get('announcer', []))}")
    
    # 分析外部資產
    print("\n[7/7] 分析外部資產...")
    external = analyze_external_assets()
    print(f"  找到 {len(external)} 個外部資產目錄")
    
    # 生成分析結果
    analysis = {
        'project_root': str(PROJECT_ROOT),
        'total_files': total_files,
        'total_size_mb': round(total_size / (1024 * 1024), 2),
        'asset_counts': {k: len(v) for k, v in assets.items()},
        'valorant_structure': {k: len(v) for k, v in valorant_structure.items()},
        'weapons': weapons,
        'input_system': input_system,
        'blueprints': blueprints,
        'audio': audio,
        'external_assets': external
    }
    
    # 保存 JSON 分析結果
    json_path = OUTPUT_DIR / "特戰英豪_分析結果.json"
    with open(json_path, 'w', encoding='utf-8') as f:
        json.dump(analysis, f, ensure_ascii=False, indent=2, default=str)
    print(f"\n[OK] 分析結果已保存: {json_path}")
    
    # 生成復刻指南
    weapon_list = "\n".join([f"- {w['name']}" for w in weapons])
    input_actions = "\n".join([f"- {a['name']}" for a in input_system.get('actions', [])])
    blueprint_list = "\n".join([f"- {bp['name']} ({bp['path']})" for bp in blueprints[:20]])
    
    guide = generate_reconstruction_guide(analysis)
    guide = guide.format(
        total_files=total_files,
        total_size_mb=analysis['total_size_mb'],
        weapon_count=len(weapons),
        action_count=action_count,
        weapon_list=weapon_list,
        input_actions=input_actions,
        blueprint_list=blueprint_list,
        uasset_count=analysis['asset_counts'].get('uasset', 0),
        umap_count=analysis['asset_counts'].get('umap', 0),
        model_count=sum(1 for ext in ['fbx', 'obj', 'glb', 'gltf'] for _ in PROJECT_ROOT.rglob(f'*.{ext}')),
        audio_count=sum(1 for _ in PROJECT_ROOT.rglob('*.mp3')),
        texture_count=sum(1 for _ in PROJECT_ROOT.rglob('*.png'))
    )
    
    guide_path = OUTPUT_DIR / "特戰英豪_復刻指南.md"
    with open(guide_path, 'w', encoding='utf-8') as f:
        f.write(guide)
    print(f"[OK] 復刻指南已保存: {guide_path}")
    
    print("\n" + "=" * 60)
    print("分析完成!")
    print("=" * 60)
    
    return analysis

if __name__ == "__main__":
    main()
