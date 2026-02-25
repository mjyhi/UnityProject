# 破界修途：万界飞升 · 开发记录

本文件用于追踪当前版本的目标、已交付内容、踩坑经验以及后续里程碑。每次迭代都应更新此处，以便团队随时接手。

---

## 1. 当前阶段目标

- 打造「斗气大陆」完整体验：突破曲线 + 纵向系统 + 破界循环。
- 确保 HUD / 武学 / 斗技 面板显示一致、交互顺畅，移动端与编辑器体验一致。
- 为后续系统（异火、门派、头衔、传承等）预留统一的技能/加成框架。

---

## 2. 已交付内容

| 模块 | 状态 | 说明 |
| --- | --- | --- |
| RealmDefinition / ProgressionManager | ✅ | 斗气大陆 10×10 曲线、吐纳 5 秒循环、破界入口完成。 |
| HUD 布局 | ✅ | 顶栏+三列资源+吐纳条重排；突破/破界按钮三列对齐，可配置文字。 |
| HUD 主题配置 | ✅ | 新增 `HudThemeProfile` ScriptableObject，UIHud 自动套用字体/颜色/按钮状态，可一键换肤。 |
| 吐纳闭关 UI | ✅ | 吐纳进度与闭关时长同列展示，可点击整栏收菜；IdleManager 清零储能秒数，文字更新同步。 |
| 武学系统 | ✅ | 10 本功法（10 级），支持升级、满级提示、滚动条、滚动范围。 |
| 斗技系统 | ✅ | 新 `BattleArtSystem` + Save/Unlock/UI 接入，配置 10 条斗技。 |
| 门派系统 | ✅ | `SectSystem` 继承 `SkillSystemBase` 并在 FeatureList 升级；声望模块已从斗气大陆阶段撤下。 |
| 字体资源 | ✅ | `hud_chars.txt` 包含 HUD/武学/斗技所有汉字（完成后必须去重+再生成字体 Atlas）。 |
| FeatureList 依赖注入 | ✅ | UIHud 显式注入武学/斗技等系统，可在编辑器指定额外系统，运行期不再 `FindObjectsOfType`。 |
| HUD/FeatureList 预览 | ✅ | FeatureList 支持编辑器预览（可指定 Realm/Stage），方便未运行时观察布局。 |
| Plan 文档 | ✅ | 统一记录完成项、经验、例行操作与下一阶段任务。 |
| 异火系统 | ✅ | 新增 `FlameSystem` + GameConfig 异火技能集、解锁配置与 FeatureList 展示，斗师阶段正式开启异火养成。 |

---

## 3. 踩坑经验 & 注意事项

1. **文案长度**  
   - 武学、斗技「简介」在 `MartialSkillDefinition.description` 内书写，并在 UI 中限制单行；`RealmFeatureDefinition.entries[].effect` 作为占位即可，避免出现两行重复描述。
2. **字体缺字**  
   - 新增任何中文文案后，务必把字符插入 `Assets/Font/hud_chars.txt`，去重后用 TMP Font Asset Creator 重新生成 `SourceHanSansSC-Regular SDF`，否则运行期会出现 `\u25A1` 警告。
3. **组件引用**  
   - 武学/斗技/异火/门派/头衔系统需与 `IdleManager` 同挂在 GameRoot 上；`UIHud` 要显式拖拽对应字段，避免 FeatureList 无法刷新。
4. **UI 对齐**  
   - ~~HUD 第二行使用 `AlignRow()` 固定偏移：左列 -420、中列 -120、右列 180。改变按钮位置时必须保持“3×3 表格”思路，防止错位。~~ 现改为在 Prefab/Scene 中直接调 RectTransform，保持 Anchor/Pivot 贴边即可实现 3 列布局（左/中/右 Anchor 分别设为 0 / 0.5 / 1）。
5. **滚动条调试**  
   - `FeatureListUI` 会自动生成 `ScrollRect` 包装，因此不要在场景中额外嵌套 ScrollView；若出现“无法拖动”，检查是否处于 Play Mode（动态包装只在运行时执行）。
6. **吐纳 / 闭关行**  
   - ~~`txtProgressValue` 与 `txtProgressDesc` 使用 `AlignProgressRow` 固定在同一水平线；若需要改动，可同时调整 `UIHud.ConfigureProgressText` 的 anchor 与宽度。~~ 现在通过 RectTransform 直接控制左右文本，可视化调整 Anchor/Position 即可；脚本仅负责更新文案。
   - 吐纳栏默认整块可点击，通过 `btnBreathCollect` 绑定 `IdleManager.CollectBreath()`。如自定义 UI，请确保目标节点带有 `Image+Button` 并赋值 `progressClickArea`。

---

## 4. 例行自动化 / Checklist

| 场景 | 操作 |
| --- | --- |
| 新增功法/斗技 | - 在 `GameConfig.asset` 中添加定义<br>- 填写 `description`（单行），`effect` 可留空占位。 |
| 编辑文案 | - 收集新增汉字 → 更新 `hud_chars.txt` → 去重 → 重建 font atlas。 |
| UI 调整 | - 运行 Play Mode，确认 FeatureList 滚动、按钮点击、字体大小保持统一。 |
| 吐纳/闭关 | - 检查吐纳条数值是否刷新、点击整栏能否收菜且闭关时间清零；若失效，重新绑定 `progressClickArea`。 |
| 破界流程 | - 检查 `txtNextCost` 文案（普通/可破界），并验证突破与破界按钮互斥显示。 |

---

## 5. 执行排期（2025-12-31 ~ 2025-01-15）

| 序号 | 日期 | 里程碑 | 产物 |
| --- | --- | --- | --- |
| ✅ 1 | 12/31–01/02 | **SkillSystem 抽象** | `SkillSystemBase<T>` + 武学/斗技迁移 + FeatureList 初始化清理。 |
| ✅ 2 | 01/03–01/05 | **五秒周天 + 吐纳储能** | IdleManager 重构、吐纳动画、储能池/离线缓冲、收菜交互接口、脉冲存档。 |
| ✅ 3 | 01/06–01/07 | **加成/事件节流** | ProgressionManager 缓存基础产出、IdleManager 仅在技能变动时重建加成、存档节流。 |
| ✅ 4 | 01/13–01/14 | **FeatureList 依赖注入** | UIHud 显式注入 Systems、移除运行期查找、支持编辑器预览。 |
| ✅ 5 | 01/15 | **HUD 主题 + SaveVersion** | SaveVersion ✅（存档版本号/迁移完成），HUD 主题 ScriptableObject + 默认配置已落地，UIHud 运行时自动读取。 |

> 每完成一项，需同步更新 `整理.md`、`优化建议.md`、本排期表，并在版本控制中标记 Tag。

---

## 6. 进行中 / 待办（第二阶段）

| # | 事项 | 说明 | 状态 |
| --- | --- | --- | --- |
| 1 | 系统扩展 | 以 `SkillSystemBase` 为模板，依次落地 **异火 → 门派 → 头衔 → 传承**，补齐：`GameConfig` 配置、`*System` 派生类、存档字段、FeatureList 显示（含境界解锁）。 | 🟢 异火完成，门派/头衔/传承待继续 |
| 2 | 永久加成（Insight/Legacy） | 规划闭关收益、破界加成与 UI，明确 `LegacyManager` 数据结构与存档占位；需要 HUD/FeatureList 展示及结算入口。 | 🔸 设计中 |
| 3 | 数据沙盘脚本 | 编写独立脚本模拟 0→斗帝 72h 的资源曲线，输出 CSV/日志，供策划调参；完成后附在 `整理.md`。 | ⏳ 未启动 |
| 4 | 界面预研 | 明确后续（人界/灵界）模块的系统列表、资源命名、复用主题/FeatureList 的方式，整理到 `整理.md`。 | ⏳ 未启动 |

> 每完成一项：更新本表状态、补充完成日期，并在 `整理.md` / `优化建议.md` 中同步记录经验。

---

## 7. 历史修复记录（便于回溯）

- 2025-12：HUD 第二行与突破/破界列完成 3×3 对齐；提示文案 “达到本界巅峰…” → “已臻巅峰！”。  
- 2025-12：FeatureList 正式兼容多系统（武学/斗技），滚动条自动生成；按钮文案“升级/满级”自动切换。  
- 2025-12：字体缺字问题定位 → 统一使用 `hud_chars.txt` 管理字符。  
- 2025-12：斗技简介重复显示，改为仅使用 `MartialSkillDefinition.description`。  
- 2025-12：Plan 文档改版，确保团队接力时有统一信息源。
- 2025-12：抽象 `SkillSystemBase`，武学/斗技复用同一管线，方便后续异火/门派扩展。
- 2025-12：IdleManager 改为 5 秒周天 + 吐纳储能池，新增离线缓冲与脉冲存档。
- 2025-12：缓存基础产出与加成，IdleManager 只在技能变动时重算 Modifier，减少 CPU/GC，存档写入也改为脉冲方式。
- 2025-12：项目目录重命名为 `/Users/miao/Documents/UnityProject/BreakAscend/BreakAscend`，避免 Android 打包路径含中文。
- 2026-01：吐纳/闭关 UI 调整为同行显示并支持整栏收菜，IdleManager 存档新增 `breathStoredSeconds`，确保突破/收菜后秒数清零。
- 2026-01：门派系统继承 `SkillSystemBase`，支持 FeatureList 升级和统一存档格式。
- 2026-01：SaveManager 引入 `version` 字段（当前 V4）与迁移逻辑，旧档自动补全门派/异火/头衔技能数组。
- 2026-01：FeatureList 支持编辑器预览，可在 Inspector 中指定示例 Realm/Stage/层数查看布局。
- 2026-01：核心脚本补充中文注释，说明职责、接口及复用方式，便于后续接手。
- 2026-01：HUD 主题 ScriptableObject + UIHud 自动应用链路完成，界面换肤配置化。
- 2026-01：第二阶段计划确立（系统扩展 → Insight → 数据沙盘 → 界面预研），三大文档同步指引后续开发。
- 2026-01：异火系统正式上线（FlameSystem + 异火技能表 + FeatureList 展示），斗师阶段开启新纵向成长。
- 2026-01：声望模块在斗气大陆阶段下线；相关配置/存档字段清理，仅保留门派+头衔链路。
- 2026-01：~~`UIHud.AlignRow/AlignBreakRow/AlignProgressRow`~~ → HUD 统计/吐纳区域改为 RectTransform 可视化调整，自定义 Inspector 仅负责显隐逻辑。
- 2026-01：FeatureList 升级按钮统一尺寸/定位：通过 `LayoutElement` 固定 `160×60` 并在右侧保留 12px padding，避免滚动时大小跳动。

---

## 8. 长期里程碑

- [ ] SkillSystem 抽象完成并复用到异火/门派/头衔/传承。  
- [ ] 吐纳储能/离线缓冲上线，配套收菜玩法。  
- [ ] Insight/Legacy UI 落地，破界收益可视化。  
- [ ] 移动端分辨率适配完成（Canvas Scaler / Safe Area）。

> 完成后更新本节，并在历史修复记录中追加时间戳。

---

## 9. 每日日志（节选）

| 日期 | 事项 |
| --- | --- |
| 2026-01-08 | ① HUD 顶栏/吐纳行移除硬编码，改为 Prefab 直接调节；② 破界提示改成独立 Text，突破/破界按钮逻辑仅做显隐；③ 位面系统（武学/斗技/异火等）升级按钮统一 160×60 并靠右排列；④ `Plan.md` / `整理.md` / `优化建议.md` 同步记录。 |
