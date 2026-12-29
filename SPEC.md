# Project STRIKE-ZERO · Unity URP 正式立项规范 (v1.0)

本工程为 **Unity 6 (`6000.0 LTS` / URP Forward+ `4× MSAA` HDR)** 原生客户端工程，100% 继承网页原型已验证的战斗/肉鸽/Boss/音效逻辑与 5 台经过 Blender 去碎片及挂点预埋的真 `.glb` 模型资产。

- 模型与贴图：`Assets/_Project/Art/Models/`（`strike.glb`、`sword_strike.glb`、`launcher_strike.glb`、`duel.glb`、`aegis.glb`，均已统一缩放至英雄高度基准并预埋 `Socket_*` 挂点）、`Assets/_Project/Art/Textures/`（NASA Blue Marble + ESO 银河系）
- 定制着色器：`MechaURPToon.shader`、`MechaOutline.shader`、`BeamVolume.shader`、`AtmosphereRim.shader`
- 15 张 `22°` 军工斜切 9-Slice 矢量 UI 切图：`Assets/_Project/Art/UI/`
- 一键建场景与资产菜单：打开 Unity 后点击顶部菜单 **`STRIKE-ZERO → Setup URP & Build Demo Scene`**
