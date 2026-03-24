# vrm10-arkit-expression-generator

Unity Editor tool that batch-creates VRM 1.0 Custom Expression assets from ARKit blendshapes, enabling facial capture in apps like Warudo, VSeeFace, and VMC-compatible software.

## Problem

Some VRM 1.0 models have ARKit-compatible blendshapes on the mesh but no corresponding Expression clips configured, such as [Kizuna AI's KAMATTE model](https://kizunaai.com/download/kamatteaimodel/). Without these clips, facial capture software cannot drive the blendshapes. Manually creating 52 Expression assets and wiring up each MorphTargetBinding is tedious and error-prone.

## What This Tool Does

- Scans a SkinnedMeshRenderer for all 52 ARKit blendshapes
- Supports prefixed naming (e.g. `facial_bs.jawOpen` matches `jawOpen`)
- Auto-detects the RelativePath from the VRM prefab hierarchy
- Generates one VRM10Expression asset per matched blendshape
- Assigns all generated clips to the VRM10Object's Custom Clips list
- Sets the preview prefab reference on each Expression asset

## Tested Environment

- Unity 6000.0.41
- [UniVRM](https://github.com/vrm-c/UniVRM) v0.131.0 (VRM 1.0 support)

## Installation

Copy `BatchCreateVRM10Expressions.cs` into your project's `Assets/Editor/` folder.

## Usage

1. Import your VRM file and drag the prefab into the scene
2. Open **Tools > VRM10 > Batch Create ARKit Expressions**
3. Drag your **VRM10 Object** asset into the first field
4. Drag the **SkinnedMeshRenderer** (the mesh with ARKit blendshapes) from the scene into the Target Mesh field
5. RelativePath is auto-detected; override manually if needed
6. Click **Generate Custom Expressions**

Generated assets are saved to `Assets/VRM10Expressions/` by default.

After generation, export your VRM via **VRM1 > Export VRM 1.0** as usual. Load the exported VRM into your preferred software to start ARKit facial capture.
