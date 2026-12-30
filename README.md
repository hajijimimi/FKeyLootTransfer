# F-Key Quick Transfer / F 键快速转移

**Version 1.1.3 — bilingual merged build / 中英合并版**

For SPT 5.0.1 / BepInEx 6 (IL2CPP).

One DLL supports both Chinese and English. In-game warnings follow EFT's selected language; any non-Chinese language falls back to English. The F12 configuration lists both Chinese and English descriptions in the same entry.

同一个 DLL 同时支持中文和英文。游戏内提示跟随 EFT 当前语言，非中文环境回退到英文；F12 配置项同时显示中文和英文说明。

**Download / 下载：** [FKeyLootTransfer-Bilingual-1.1.3.zip](dist/FKeyLootTransfer-Bilingual-1.1.3.zip)

**Forge page / Forge 页面：** https://sp-mod.com/mod/3852/fkeyloottransfer

![F-Key Quick Transfer demo / 演示](media/preview.webp)

*Animated demo — optimized WebP for fast loading. The original recording is [media/preview.gif](media/preview.gif). / 动图演示：为加快加载已转为 WebP，原始录屏为 [media/preview.gif](media/preview.gif)。*

---

## English

### Features

- Hover the cursor over an item in the inventory, a container, a corpse, the stash, or a nearby-loot panel and press **F** to perform the same quick transfer as Ctrl+Click.
- **Tap F** to transfer once or use the normal quick-equip behavior.
- **Hold F** to keep transferring ordinary items under the cursor at a configurable interval.
- Equipment (weapons, armor, backpacks, etc.) only responds to a tap, so holding F cannot keep swapping gear.
- With auto-equip enabled:
  - Backpacks, armor, helmets, headsets, rigs, face covers, and eyewear are equipped immediately, replacing the currently worn item.
  - Weapons go into an empty weapon slot. If every weapon slot is full, the weapon is only picked up into your inventory; it is not swapped with an equipped one.
- Optionally restrict F to moving loot from containers/corpses into your own inventory, so F cannot transfer your own items out.
- Plays the native pickup sound after a successful transfer.
- The transfer key is configurable with any `UnityEngine.KeyCode` name, such as `F`, `H`, or `Mouse4`.

### Installation

Close the game and server, then extract the archive into the SPT root folder (the folder containing `EscapeFromTarkov.exe`). The installed file is:

```
BepInEx\plugins\FKeyLootTransfer\FKeyLootTransfer.dll
```

The configuration file is generated on first launch:

```
BepInEx\config\local.spt.fkeytransfer.cfg
```

Replace only the DLL when upgrading. Keep your existing configuration.

### Settings — `[Transfer]` section

The bilingual build uses English configuration keys. Each entry has descriptions in both languages.

| Option | Default | Description |
|---|---:|---|
| `Enabled` | `true` | Master switch. |
| `Transfer key` | `F` | Any `UnityEngine.KeyCode` name, for example `F`, `H`, or `Mouse4`. Invalid values fall back to F. |
| `Hold to repeat` | `true` | After holding past the threshold, continue transferring ordinary items under the cursor. |
| `Hold delay (seconds)` | `0.32` | Range 0.18–0.80. How long the key must be held before repeat starts. |
| `Repeat interval (seconds)` | `0.09` | Range 0.04–0.50. Delay before the same ordinary item is transferred again. |
| `Only take loot into inventory` | `false` | F only moves container/corpse loot into your pockets, rig, or backpack; your own items are not transferred out. |
| `Auto equip on F` | `true` | Equip or replace gear; weapons only fill empty weapon slots, otherwise they are just picked up. |
| `Play pickup sound` | `true` | Play the native pickup sound after a successful transfer. |

### Upgrading from the Chinese-only 1.1.3 build

On first launch, the plugin automatically copies your old `[转移]` values to the new `[Transfer]` keys and removes the old keys. Custom key bindings and switches are preserved. This was tested with changed values (`Transfer key = H`, `Hold to repeat = false`) before packaging.

### Compatibility

- **KeycardPouch**: F never acts on the key-pouch container itself, avoiding bypassing its synthetic equipment slot. Normal items inside the pouch are unaffected.
- **TKF nearby-loot panel**: recognizes the custom `TKF_NearbyLootGrid` and moves those real world items with the normal ground-pickup path.
- **Hideout transfer panels** (cultist circle, mannequin, generator, etc.): auto-equip is skipped when the left panel is a transfer target, so donated items and rewards are simply moved instead of equipped.
- Does not act while dragging, typing, in preview panels, on unsearched items, or on items without a valid address.
- Cancels a move that would destroy an item because there is not enough space.

### Uninstall

Close the game and server, then delete `BepInEx\plugins\FKeyLootTransfer\`. You may also delete the generated config file if you want to reset all settings.

### Build and verification

- Plugin GUID `local.spt.fkeytransfer`, version `1.1.3`.
- Rebuilt from the source with 0 warnings and 0 errors.
- Legacy Chinese-keyed settings migration was tested separately and changed values were preserved.
- Not run in a live raid during this packaging step.

---

## 中文

### 功能

- 把鼠标放在背包、容器、尸体、仓库或附近战利品面板里的物品上，按 **F** 即可执行与 Ctrl+单击相同的快速转移。
- **点按 F**：转移一次，或执行当前的快速装备逻辑。
- **按住 F**：达到长按判定时间后，按设定间隔继续转移鼠标下的普通物品。
- 武器、护甲、背包等装备只响应点按，长按不会连续换上装备。
- 开启自动装备时：
  - 背包、护甲、头盔、耳机、弹挂、面罩和眼镜按 F 会直接换上，原先身上那件被换下。
  - 武器会放进空着的武器槽；所有武器槽都满时，只拾取进背包，不与已装备的武器交换。
- 可限制为只把容器、尸体里的战利品拿进自己的口袋、弹挂或背包，不把自己的物品转出去。
- 转移成功后播放与 Ctrl+单击相同的原生拾取音效。
- 转移按键可自定义为任意 `UnityEngine.KeyCode` 键名，例如 `F`、`H`、`Mouse4`。

### 安装

关闭游戏和服务端，把压缩包解压到 SPT 根目录（`EscapeFromTarkov.exe` 所在目录）。安装后的文件为：

```
BepInEx\plugins\FKeyLootTransfer\FKeyLootTransfer.dll
```

首次启动会生成配置：

```
BepInEx\config\local.spt.fkeytransfer.cfg
```

升级时只替换 DLL，保留现有配置文件即可。

### 配置——`[Transfer]` 分类

中英合并版使用英文配置键名，每项的说明同时包含中文和英文。

| 选项 | 默认值 | 说明 |
|---|---:|---|
| `Enabled` | `true` | 总开关。 |
| `Transfer key` | `F` | 任意 `UnityEngine.KeyCode` 键名，例如 `F`、`H`、`Mouse4`。无效值回退到 F。 |
| `Hold to repeat` | `true` | 长按超过判定时间后，继续转移鼠标下的普通物品。 |
| `Hold delay (seconds)` | `0.32` | 可调范围 0.18–0.80，按键需按住多久才开始连续转移。 |
| `Repeat interval (seconds)` | `0.09` | 可调范围 0.04–0.50，同一件普通物品再次转移的间隔。 |
| `Only take loot into inventory` | `false` | F 只把容器、尸体里的战利品拿进自己的口袋、弹挂或背包，不把自己的物品转出去。 |
| `Auto equip on F` | `true` | 装备直接换上或替换；武器只进空槽，槽满则只拾取。 |
| `Play pickup sound` | `true` | 转移成功后播放原生拾取音效。 |

### 从纯中文 1.1.3 升级

首次启动时，插件会自动把旧的 `[转移]` 配置值复制到新的 `[Transfer]` 选项，并删除旧键。自定义按键和开关都会保留。打包前已用修改过的值（`Transfer key = H`、`Hold to repeat = false`）验证迁移。

### 兼容性

- **KeycardPouch（钥匙卡包）**：F 不会操作钥匙卡包容器本身，避免绕过它的合成装备槽；卡包里的普通物品不受影响。
- **TKF 附近战利品面板**：识别自定义 `TKF_NearbyLootGrid`，按正常地面拾取路径移动这些实际物品。
- **藏身处转移面板**（邪教徒圈、人体模型、发电机等）：左侧是转移目标时不执行自动装备，避免把正在提交的物品或奖励直接穿上。
- 拖动物品、输入文字、物品尚未搜索完成、预览面板中的物品、没有有效地址的物品都不会触发。
- 空间不足且转移会销毁物品时，会取消本次转移。

### 卸载

关闭游戏和服务端，删除 `BepInEx\plugins\FKeyLootTransfer\`。如需重置全部设置，也可删除生成的配置文件。

### 构建与验证

- 插件 GUID `local.spt.fkeytransfer`，版本 `1.1.3`。
- 使用源码重新编译，0 警告、0 错误。
- 旧中文键配置迁移已单独测试，修改过的值能够保留。
- 本次打包未在实机战局中运行测试。

---

## License / 许可

Released under the [MIT License](LICENSE).

Anyone has the right to edit and republish my mod (after all, it makes little difference whether I write it or not).

本项目以 [MIT 许可证](LICENSE) 发布。

同时，任何人都有权编辑和再发布我的 mod（毕竟我写不写都差不多）。
