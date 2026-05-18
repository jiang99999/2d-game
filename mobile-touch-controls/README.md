# 移动端触摸控制 HTML 覆盖层

本目录包含用于 Unity WebGL 游戏的移动端触摸控制 HTML 文件。

## 文件说明

- `index.html` - 完整的 HTML 文件，包含了所有样式和脚本
- 使用方法：将此文件覆盖到 WebGL Build 输出的 `index.html`

## 控件布局

```
左侧: 虚拟摇杆（方向移动）
右下角: 5个圆形按钮网格（间距保证圆心距离>=70px）

[对话]                    [物品]
        [   背包   ]
[翻滚]                    [攻击]
```

## 与 Unity 的通信

HTML 通过 `unityInstance.SendMessage("MobileInputPlugin", "方法名")` 与 Unity C# 脚本通信。

需要 Unity 项目中有 `MobileInputPlugin.cs` 脚本，挂载在 GameObject 上，公开以下方法：
- `SetMove(string xy)` - 设置移动方向，格式 "x,y"
- `Attack()` - 攻击
- `Dodge()` - 翻滚
- `UseItem()` - 使用物品
- `OpenInventory()` - 打开背包
- `Communication()` - 对话
- `Trade()` - 交易
- `CloseInteraction()` - 关闭交互
- `ResetInput()` - 重置输入

## SendMessage 目标

- GameObject 名称：`MobileInputPlugin`