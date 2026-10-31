# Unity 2D 动作平台跳跃 Demo

一个使用 Unity 6 与 C# 开发的 2D 动作平台跳跃个人项目，参考《空洞骑士》的移动与战斗机制，当前已完成基础战斗循环。

## 已实现内容

- 角色移动、跳跃、二段跳、可变跳高、土狼时间
- 冲刺、贴墙滑、蹬墙跳
- 三段连招、圆形范围命中判定、击退
- 受击硬直、无敌帧、死亡与复活
- 敌人 AI：巡逻、追击、攻击、受击硬直
- 玩家血条与敌人头顶血条
- 敌人生成、击杀后补位、血条对象池
- 相机平滑跟随、视野前瞻与关卡边界限制

## 操作

| 操作 | 按键 |
|------|------|
| 移动 | A / D 或方向键 |
| 跳跃 | 空格（长按跳得更高） |
| 冲刺 / 奔跑 | 左 Shift：轻按冲刺，长按奔跑 |
| 攻击 | 鼠标左键 |

## 运行方式

1. 使用 Unity Hub 安装 Unity **6000.0.3f1**。
2. 打开本项目目录。
3. 打开 `Assets/Scenes/SampleScene.unity`，点击 Play。

## 项目结构

- `Assets/Scripts/PlayerController.cs`：角色移动与状态控制
- `Assets/Scripts/CombatSystem.cs`：连招与攻击判定
- `Assets/Scripts/Health.cs`：通用生命值、受击、死亡
- `Assets/Scripts/EnemyAI.cs`：敌人行为
- `Assets/Scripts/CameraTracking.cs`：相机跟随
- `Assets/Scripts/HealthUI.cs`：玩家血条
- `Assets/Scripts/DynamicHpUI.cs`：敌人头顶血条
- `Assets/Scripts/Spawner.cs`：敌人生成与补位

## 尚未完成

动画、打击感（顿帧/震屏/闪白/粒子/音效）、完整关卡、Boss、存档、菜单与暂停。

## 说明

这是个人学习项目，不是商业上线项目。项目起始包含基础移动与相机脚本，后续在此基础上进行了重构与扩展。
