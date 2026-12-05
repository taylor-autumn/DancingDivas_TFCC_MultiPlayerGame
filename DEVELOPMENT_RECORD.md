# Dancing Divas 开发记录

更新日期：2026年12月5日。

当前基础版本已完成双人独立输入、回应结果与扣血限制、图标与阶段文字、结算和重开。第一至第四阶段已由用户验收通过。第五阶段 DSP 计时、首格提前输入和末格边界已实现。本次追加 DSP 平滑和歌曲单次预约播放，等待用户进行 Unity 实机验收。第六阶段音效入口整理尚未开始；指定时长后接入循环音频的功能尚未实现。

## 合作范围

- 保留原有脚本、主要变量及 `Update → BeatsCounting → NextTurn → StartCurrentTurn → StartRecording / StartResponding` 调用链。
- 以当前项目代码为基线，不恢复以前使用 PhaseData、Advance 和通用阶段对象的重写版本。
- 使用完整分支和大括号，关键新逻辑使用英文注释，不新增游戏脚本。
- `statusSystem.cs`、`characterDanceAnimation.cs`、`heartStatus.cs` 以及其他组员脚本禁止修改，只使用现有接口。
- 场景、Prefab、Input Map、项目设置和素材绑定由用户手动操作。
- 每阶段实施、检查并等待验收；第五阶段验收前不继续后续阶段。

## 阶段进度

| 阶段 | 实现内容 | 状态 |
| --- | --- | --- |
| 第一阶段 | 左右 Shift 分别控制两名玩家，扣体力后检查终局，再执行动画和判定 | 用户验收通过 |
| 第二阶段 | Pending、Hit、Miss 回应结果，超窗和漏按，每次回应最多扣一血及一次 Stun | 用户验收通过 |
| 第三阶段 | 三种图标、TMP 当前玩家和阶段文字、保留致命失败图标 | 用户验收通过 |
| 第四阶段 | gameManager 观察 end，保存胜者与原因，显示一次结算面板，重开和返回菜单 | 用户验收通过 |
| 第五阶段 | DSP 时间依据、带时间戳的输入队列、准备时间、首格暂存、完整末格窗口 | 已实现，待用户验收 |
| 第六阶段 | 整理 audioManager 的简单音效入口 | 未开始 |

第三阶段曾出现录制失败图标不明显的问题：脚本控制 Slot 的 Image，但子对象 Note 的 Image 始终显示成功图标。用户关闭 Note 子对象的 Image 后确认显示恢复。后续应保留该配置，不能重新启用重叠的成功图片。

## 已确认玩法

游戏为本地双人回合制节奏对战。4/4 拍，每阶段8个八分音符槽，循环为玩家1录制、玩家2回应、玩家2录制、玩家1回应。普通输入仅当前玩家可以处理，下一阶段首格提前窗口是例外。

每次接收的按下扣1体力，包括重复输入。使体力归零的输入立即结束，不继续 Dance 或判定。录制每格只尝试一次，成功保存节奏；失败只显示图标，未按是正常留空。回应错按、超窗和漏按为失败，每个回应阶段最多扣一血。根据第五阶段验收时的新要求，每个首次结算为 Miss 的格子都调用 Stun；录制与回应仅成功时调用 Dance。已结算格子的重复输入仍扣体力，但不重复动画或判定。Stun 不阻止后续输入。

不实现体力恢复、转移、空图样处罚、评分、连击、动态变速或网络联机。

## 第五阶段代码位置

本阶段只修改以下两个现有游戏脚本，并新增本开发记录：

- `DancingDivas_TFCC/Assets/Scripts/rhythmSystem.cs`
- `DancingDivas_TFCC/Assets/Scripts/turnManager.cs`

`turnManager.Start()` 进入 waiting，`NextTurn()` 增加 waiting 到玩家1录制的分支。其余阶段顺序保持不变。

`rhythmSystem.Update()` 仍是唯一推进节奏和触发阶段切换的位置。原有最近格判定、结果数组、显示和状态接口继续使用。本次仅在 rhythmSystem 中追加歌曲播放和平滑计时，没有改动 turnManager、gameManager 或 audioManager。

## DSP 时间与输入映射

`rhythmStartDspTime` 是玩家1录制第0格的 DSP 时刻。当前按 `启动时原始 DSP 时间 + preparationDuration + firstBeatOffset` 建立起点。歌曲文件在准备时间结束时启动，第一格在歌曲开始后 firstBeatOffset 秒到达。

```text
节奏位置 = 平滑 DSP 时间 − rhythmStartDspTime
```

准备期间节奏位置为负数。`currentBeatIndex` 从 -1 开始，`beatTimer` 初始为 `beatInterval + processedRhythmTime`；达到第一格边界时仍经过 BeatsCounting 和 NextTurn，不另建开场调度系统。

输入事件时间来自 `InputAction.CallbackContext.time`，与 DSP 时钟不是同一计时轴。每次 Dynamic 输入更新前连续采样实时钟与 DSP 钟，使用相邻两次采样进行线性换算：

```text
R0、D0：上一次实时钟和已发布的平滑 DSP 时间
R1、D1：本次实时钟和已发布的平滑 DSP 时间
R：输入事件时间

比例 = (R − R0) / (R1 − R0)
输入 DSP 时间 = D0 + 比例 × (D1 − D0)
输入节奏位置 = 输入 DSP 时间 − rhythmStartDspTime
```

这是一种近似换算，不是硬件级同步，不消除输入、扬声器或显示延迟。原始 DSP 短暂重复时，平滑 DSP 时间仍向前推进；输入、漏按和指示器共同使用该时间。采样边界之后的输入保留到下一轮；早于已处理时间段或乱序的输入会被跳过并输出 Warning，不改成当前时刻输入。

## 新增和调整的数据

| 字段 | 用途 |
| --- | --- |
| preparationDuration | 播放歌曲前的准备时间，默认2秒；本次另新增 firstBeatOffset |
| rhythmStartDspTime | 第一格的 DSP 起点 |
| processedRhythmTime | 逻辑已处理到的节奏位置 |
| previousInputTime、previousDspTime | 上次时钟采样对 |
| currentInputTime、currentDspTime | 本次时钟采样对 |
| pendingInputPlayers、pendingInputTimes | 两个一一对应的队列，保存每次按下的玩家和原始时间 |
| firstBeatTurn | 暂存首格结果所属阶段 |
| firstBeatResult | 暂存首格的 Hit 或 Miss |
| firstBeatDamaged | 提前回应是否已扣血 |

共新增12个字段。已有 `pendingFirstBeat` 用于标记首格结果是否存在；没有另建阶段数据类。

`beatTimer`、`beatInterval` 和时间误差改为 double，CheckMissedBeats 的时间参数也改为 double；Inspector 成功窗口保留 float。窗口比较使用0.1微秒容差吸收 float 转换的边缘舍入，格子推进使用1纳秒容差处理时间相减误差。这不是玩家延迟补偿参数。

## 新增方法和执行顺序

| 方法 | 职责 |
| --- | --- |
| OnEnable、OnDisable | 订阅和取消输入更新采样；禁用时清空输入队列 |
| CaptureInputUpdateTime | 只采样 Dynamic 输入更新的两种时钟 |
| MapInputTimeToDsp | 两次采样之间的线性换算 |
| ProcessPlayer1Input、ProcessPlayer2Input | 承接原玩家输入分支，在正确事件时刻扣资源和判定 |
| TryFirstBeatInput | 单独处理下一阶段第0格的合法提前输入 |

两个 OnPlayer…Interact 方法保留名称，参数改为 InputAction.CallbackContext，只接收 performed 且按钮按下的事件，复制编号和时间入队，不保存回调对象。

```text
Update 检查 end
→ 取下一条输入并换算时间
→ 累加到 beatTimer
→ while 逐格推进、检查漏按、调用 BeatsCounting 和 NextTurn
→ 检查截至输入时刻已经过期的目标
→ 执行对应 ProcessPlayer…Input
→ 重复直到本轮输入处理完
→ 推进到本次 DSP 采样边界
→ 刷新图标和指示器
```

任何一次资源归零都中止剩余处理并清空队列。等于成功窗口截止点的输入可成功；恰好阶段开始时先完成初始化，再处理输入。计时和输入不再依赖上一帧 beatTimer。

## 首格与末格归属

下一阶段正确玩家在首格提前窗口内输入，先扣体力，检查终局，再暂存首格结果。成功才 Dance，回应失败调用 Stun。重复提前输入仍扣体力，但不替换结果、不重复播放成功音。提前录制成功暂不修改旧图样。

StartRecording 和 StartResponding 先按原逻辑清空本阶段数据，再应用匹配阶段的暂存，最后刷新 UI。正式切换不重复扣体力或播放成功反馈。回应的目标回放音仍在其准确格点触发。

FailResponse 现在显式接收回应阶段和是否属于提前首格。提前扣血使用 firstBeatDamaged，正式进入后转交 responseDamaged，因此本次回应不会再次扣血。没有临时修改全局 turn 来确定受伤玩家。提前回应致命失败时会显示第0格失败图标并进入终局。

尾部普通输入不再因最近格计算为8而直接丢弃：除符合下一阶段首格条件的输入外，当前玩家尾部输入归最后一格，按窗口或重复规则处理；绝不取模写回当前第0格。

成功窗口必须大于0且小于半个格间隔，准备时间至少覆盖开局录制提前窗口，拍号必须为4/4。无效配置报错并禁用节奏脚本，不静默改变数值。当前建议 BPM 120，录制窗口0.08秒，回应窗口0.1秒，准备2秒。

## 用户手动配置

1. 停止 Play Mode，等待脚本编译完成。
2. 选中 RhythmManager 上的 PlayerInput，将 Behavior 从 Send Messages 改为 Invoke Unity Events。
3. 保留 MultiPlayersInputMap 和默认 Player1Input Map。Player1Interact 仍为左 Shift，Player2Interact 仍为右 Shift。
4. 展开 PlayerInput 的 Events，将 Player1Interact 绑定到同一对象 rhythmSystem 的 OnPlayer1Interact；Player2Interact 绑定 OnPlayer2Interact。选择动态 InputAction.CallbackContext 版本，每项只绑定一次。
5. 在 Input System 设置中确认 Update Mode 为 Process Events In Dynamic Update。不由代码自动修改项目设置。
6. 检查 Preparation Duration、BPM 及两个成功窗口符合上述限制。
7. 保留三张 Sprite、Turn Status Text、八个 Beat Images、Indicator 和 Endpoint 引用；保留关闭 Note 子图片的配置。
8. 保留第四阶段结算面板、TMP、按钮绑定，以及构建列表中的 1_menu 和 3_game。保存场景。

若仍使用 Send Messages，新 CallbackContext 入口不能按旧 InputValue 方式接收消息。必须完成第2至4步后再验收。

## 验证结果

第五阶段使用当前实际 rhythmSystem 和 turnManager 源码进行隔离逻辑测试，Unity 时钟、输入、音频、UI、状态和动画依赖使用模拟实现。本次共43组测试通过：保留34组原有边界及动画测试，将2组原始 DSP 直读测试替换为平滑时间测试，并新增7组音乐与连续计时测试。覆盖：

- 准备期不提前走格；开局早按和重复输入结果保留。
- 开局错误玩家和超出提前窗口的输入忽略。
- 第0格准确时刻及晚按边界；录制超窗失败图标。
- 第7格早按、晚按及阶段尾部输入归属。
- 两方 Record 到 Respond 的首格提前成功。
- 双方同玩家 Respond 到 Record 的首格提前成功。
- 提前空槽失败、重复按键消耗，以及正式回应后不重复扣血。
- 原玩家按键不能代替下一玩家；回应截止点优先于漏按。
- 提前体力归零、提前生命归零、末格致命漏按后立即停止。
- 单帧包含多个按键和阶段时按时间顺序结算。
- 采样之后的事件延期处理；历史迟到和乱序事件拒绝。
- 平滑端点的输入映射与显示时间一致；原始 DSP 重复时仍连续推进。
- 松开或 started 事件不计费，终局不再接受输入。
- 两个脚本 Start 顺序不同仍正确；无效窗口和 Fixed 输入模式拒绝启动。
- 非 Dynamic 采样忽略，禁用后队列清空及事件退订。
- 录制失败不 Dance；回应每个新 Miss 都 Stun 但仍只扣一血；成功才 Dance；提前失败和重复输入遵循相同动画规则。

Assembly-CSharp 项目编译通过，0错误、1条原有 recordInputWindow 字段未使用警告。两个修改脚本的 git diff --check 通过。上述测试不是 Unity 实机验收，真实输入采集、声音、动画、Inspector 事件绑定和重开仍需用户确认。

## 第五阶段实机验收

1. 开局准备时间内大部分按键不计费，最后的首格提前窗口允许玩家1输入；正式开始后结果保留。
2. 第0格和第7格分别测试早按、准确按、晚按和超窗。
3. 玩家1录制末尾由玩家2提前回应；玩家2录制末尾由玩家1提前回应，确认只有正确玩家被计费。
4. 同一玩家从回应转为录制时，合法提前输入写入新的录制第0格。
5. 提前回应空格失败后，在正式回应中继续错按，确认整段只扣一血，但每个新失败格均调用 Stun，重复按同一已结算格不重播。
6. 同一提前窗口反复按下，确认每次扣体力、结果和成功音只结算一次。
7. 当前玩家仍能正常完成末格晚按；末尾不合法的输入不会写回第0格。
8. 剩1体力时提前按下，确认立即结束且不继续 Dance 或判定。剩1生命时提前回应空格，确认正确玩家失败。
9. 在普通低帧率或短暂主线程卡顿下测试多个按下，确认无重复计费和错误阶段归属。不要用 Editor Pause 代替这项测试。
10. 终局后重开，确认重新准备、输入队列清空、生命体力和图样恢复，能再完成一局。

## 第五阶段验收修正

用户补充动画规则后，rhythmSystem 已将 Dance 从输入预处理移到成功分支，FailResponse 的扣血上限不再阻止后续新 Miss 的 Stun。没有修改状态或角色动画脚本。多个目标在同一帧漏按会分别调用 Stun，最终可见动作由现有动画实现决定。

指示器不平滑已找到代码层原因：CaptureInputUpdateTime 要求 DSP 数值前进，Update 在没有新采样时直接返回，因此音频时钟呈块状更新时，指示器会跳过部分渲染帧。相邻采样间的输入时间插值并未平滑最终显示时钟。在假设1024样本、48kHz的音频块状时钟下，以实际节奏代码模拟60个渲染帧，得到46次推进和14帧停顿；这不是 Unity 运行时 FPS 测量。项目保存的缓冲值为1024，实际设备采样率和实际 FPS 尚未测量。本次已实施统一 DSP 平滑。相同1024样本、48kHz假设下模拟600帧，每帧均前进，单帧增量位于真实间隔的95%～105%，最终误差小于25毫秒；这仍不是实际设备测量。

音乐文件已位于 Assets/Sounds/bgMusic/Dancing Diva_DemoForTest.mp3。导入文件与接入歌曲同步是两件事；当前保存场景已绑定 bgMusic 和测试歌曲，Play On Awake 关闭、Pitch 为1、Loop关闭。本次已新增唯一的 PlayScheduled 调用。素材 Preload Audio Data 仍需用户开启。输入更新模式的位置为 Edit → Project Settings → Input System Package → Update Mode；如界面提示 Create settings asset，先由用户创建设置资源。

## 已知限制和后续工作

- DSP 平滑和输入的两点映射均为近似值，没有设备延迟校准。异常迟到事件不做历史回滚；原始音频时钟长期停滞不能作为普通采样重复处理，暂停和设备中断恢复不属于本次功能。
- 失焦、Editor Pause、音频设备切换、手动暂停或运行中禁用再启用节奏脚本后的恢复协议尚未实现；当前重开通过重载场景重新初始化。
- 当前只支持固定 BPM、非重叠成功窗口。运行中改变 BPM 或窗口不是已验收功能。
- 当前 PlayOneShot 声音仍在 Update 实际执行时播放。掉帧后可能集中播放，DSP 判定时间正确不等于声音调度已经准确。
- 角色动画 resetPlayer 使用新建的 danceMotion 枚举器调用 StopCoroutine，可能无法停止此前启动的协程；该内部实现需由负责人修复，本轮不修改。
- 当前回应者不启动新 Idle 的设计规则仍未在原有 Idle 分支中落实；第五阶段保留该分支，没有顺便修改动画规则。此项需要后续单独确认修改，不能标记为已完成。
- 关闭空格扣血时，需要分别处理 RespondBeatsMap 和 TryFirstBeatInput 中标注的空格 FailResponse 调用。仅注释扣血调用仍会保留 Miss 及图标。
- 第六阶段音效入口整理需要单独批准。statusSystem 原有扣血音继续直接使用 audioManager.instance.fx。

## DSP 平滑和歌曲测试实施记录

本次授权只修改 rhythmSystem.cs 和本记录，保留已有动画修正、输入队列、首格暂存及 Update 内的阶段切换。没有编辑场景、素材导入设置、Input Map 或其他脚本。

新增四个字段：firstBeatOffset（Inspector、默认0秒）、dspSmoothingDuration（内部0.5秒）、maxDspCorrectionRatio（常量0.05）和 musicScheduled（播放预约标记）。新增 GetSmoothedDspTime 和 StopMusic 两个方法。

CaptureInputUpdateTime 每次真实时间前进时，先以真实时间间隔预测 DSP，再按指数权重修正原始 DSP 与预测值的差。每次修正不超过该间隔的5%，因此正常连续运行中时间始终向前。previousDspTime 和 currentDspTime 保存平滑结果；MapInputTimeToDsp 使用这对已发布端点，不回头重算旧输入。Update 使用相同时间推进 beatTimer，UpdateBeatIndicator 仍使用 beatTimer / beatInterval，没有单独的显示时钟。

Start 中唯一的歌曲播放入口先检查音源、音频加载状态和首拍偏移，然后预约：

```text
songStartDspTime = 原始 DSP 时间 + preparationDuration
rhythmStartDspTime = songStartDspTime + firstBeatOffset
bgMusic.PlayScheduled(songStartDspTime)
```

音乐要求独立于节拍音效的 AudioSource，已绑定并加载 AudioClip，Play On Awake 和 Loop 关闭，Pitch 为1，首拍偏移非负且小于音频长度。无效配置报错并禁用节奏脚本，不静默修改 Inspector。Start 先 Stop 清理旧播放位置，再预约一次；StopMusic 在所有 Update 终局退出位置及 OnDisable 中调用，并通过 musicScheduled 避免重复停止。重开通过原有场景重载重新初始化。

新增验证覆盖：首拍偏移和唯一预约、致命输入同帧停止、漏按终局停止、禁用取消预约、六类错误音乐配置、块状 DSP 连续600帧，以及模拟时钟速率偏差0.01%的五分钟跟踪（最终误差小于1毫秒）。测试使用实际脚本和模拟 Unity 依赖，不验证音频设备、真实渲染帧率或素材首拍准确性。

### 本次手动配置与验收

1. 歌曲导入设置启用 Preload Audio Data，关闭 Load In Background，点击 Apply。当前测试素材仍为关闭预加载的保存状态，代码不会自动更改。
2. 保留 audioManager.bgMusic 的测试歌曲引用，使用独立2D AudioSource；Play On Awake 和 Loop 关闭，Pitch 为1。
3. 设置真实歌曲 BPM 和 First Beat Offset（从文件开头到选定小节第一拍的秒数），Preparation Duration 保持2秒。总开局准备时间为准备秒数加首拍偏移。
4. 保留 Dynamic Update、已有双人事件绑定、图标及 TMP 引用。
5. Play 后确认准备结束时开始歌曲，歌曲首拍与第一格对齐。观察多个回合的指示器是否连续；分别测试首格早按、末格晚按、阶段切换后的暂存结果及错误玩家输入。
6. 多次失败确认每段只扣一血，每个新 Miss 都 Stun；录制失败不 Dance。剩1体力或1生命触发终局，音乐应立即停止；重新开始后歌曲从头重新预约。
7. 歌曲持续播放期间观察是否逐渐漂移。实际游戏掉帧、设备延迟和素材 BPM 错误仍可能影响体验，不能以模拟测试替代实机验收。
8. 当前为单次播放；歌曲自然播完不新增胜负规则，游戏若未结束会继续无伴奏运行。暂停、失焦及设备切换恢复尚未实现。

### 后续无缝循环约定

用户希望在歌曲开始播放指定时长后接入指定的循环音频，并保持简单、集中式播放入口。本次不实现循环，不启用 AudioSource.loop。

后续应沿用绝对 DSP 起点，将首次循环边界定义为 songStartDspTime 加指定时长，提前预约循环音频；不能等 Update 发现时间已到后才调用 Play。循环切换不重置 rhythmStartDspTime、beatTimer 或阶段状态。是否需要第二个 AudioSource、循环片段长度及无缝裁切点待下一次方案确认，播放调度仍集中维护，不分散到各阶段或输入方法。

参考资料：

- [fizzd 的节奏游戏计时指南](https://fizzd.me/posts/how-to-make-a-rhythm-game-a-quick-and-dirty-guide-to-setting-up-your-project)
- [Rhythm Quest 音乐与游戏同步](https://rhythmquestgame.com/devlog/04.html)
- [Unity DSP 时间](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioSettings-dspTime.html)
- [Unity 预定音频播放](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioSource.PlayScheduled.html)
