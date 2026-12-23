# DR1 School Mode Material Helper

**简体中文** | [English](README.en.md)

<p>
  <a href="../../releases/latest"><img alt="Release" src="https://img.shields.io/badge/release-v0.1.0-ff70a5"></a>
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-4c8bf5">
  <img alt="Language" src="https://img.shields.io/badge/C%23-.NET%20Framework%204.x-6a5acd">
  <a href="LICENSE"><img alt="License" src="https://img.shields.io/badge/license-MIT-2e9d68"></a>
</p>

一个开源的《弹丸论破1》**学院模式背包辅助工具**。用 C# WinForms 写成，单个 EXE 约 30 KB，无安装器、无联网、无后台常驻。

> **性质说明**：这是和“风灵月影”同类的单机内存修改器，不是正常游玩。它只修改本机游戏进程里的材料库存字节；不伪造 Steam 成就，也不修改天数、体力、好感度或目标完成标志。若你在意原汁原味的手打体验，请不要使用。

## 已有工具与这个项目的定位

学院模式修改并不是全新的点子，发布前先说明已有的同类方案：

- **[morgana-x/dr_menu](https://github.com/morgana-x/dr_menu)** 及其 **[PorcoDio00033/dr_menu](https://github.com/PorcoDio00033/dr_menu)**：功能更全面的 C++ 游戏内菜单，同样可以改材料、礼物、外出券、通讯录、等级、好感、体力等；需要加载 DLL，通常借助注入器。
- **Cheat Engine 社区表**：也能直接修改学院模式物品、外出券和目标值，但需要安装 Cheat Engine 并操作地址表。

本项目不是“首个学院模式修改器”，也不打算取代上面功能更全的项目。它只做一个范围很窄的小工具：**免安装、免注入、中文界面的单 EXE，专注材料补齐和全背包拉满，并带一键取消更改**。适合只缺材料、不想研究 Cheat Engine 的玩家，也适合作为一个小型 C# WinForms / 内存读写练手项目。

## 功能

两个大按钮，随时可切换、可撤销：

| 按钮 | 作用 |
|---|---|
| **① 补齐十只熊所需材料** | 按攻略把所有黑白熊的总需求“只补不足”：原始采集素材和加工品分别可选。普通库存已经等于或超过目标的不会减少；`255` 未解锁标志按不足处理。 |
| **② 全部物品拉满** | 将学院模式背包全部可堆叠物品拉到游戏正常上限 **99**：采集素材 44 种、加工品 13 种、消耗品 12 种；8 种拥有型工具设为 **1**。已经超过 99 的条目保持原值。 |

其它细节：

- **再次点击已生效的按钮即取消更改**：只还原仍保持写入值的条目；已经被游戏加工、交付、采集而变动的数量保留，不覆盖你的真实进度。
- **只改内存，不直接改存档**：退出游戏后修改消失；读档恢复存档中记录的数量。若修改期间手动存档，游戏会把当时库存写进存档。
- **不联网、无遥测、不写注册表**；源码很短，可自行审计或编译。
- 状态栏实时显示游戏天数、目标剩余期限、清洁度、外出券；列表显示全部 77 项背包物品的当前值、目标值和状态。
- **界面语言可切换**：启动默认简体中文；右上角点 `English` 切换英文，按钮随后显示 `简体中文`，再点即可切回。

## 下载与使用

前往 **[Releases](../../releases/latest)** 下载 `DR1_Material_Helper.exe`，或下载完整 ZIP。

1. 启动 Steam PC 版《弹丸论破1》，进入**学院模式**（停在行动设定、持有物品等界面均可）。
2. 双击 `DR1_Material_Helper.exe`。窗口为普通置顶关闭状态，不会一直压在其他窗口上面。
3. 看到“已连接 DR1_us.exe”即可使用。上面两个大按钮二选一，并都遵循“再点一次取消更改”的规则。
4. 如果提示无法打开游戏进程：如果游戏以管理员身份运行，请右键助手 → 以管理员身份运行。若游戏重启后请重新开一下助手。

**系统要求**：Windows 10/11 x64；.NET Framework 4.x（Win10/11自带）。目前只验证了 Steam PC 版的 `DR1_us.exe`（包含繁体中文界面）。

## 材料目标总览

按钮①的数量是**十只黑白熊完整攻略需求合计**（包括帅气黑白熊，以及加工品所消耗的原始素材）。因为一周目只随机出现 7 只，按全部 10 只备料会比单周目需求多一些。

<details>
<summary><b>采集素材合计 · 32 种有需求（点击展开）</b></summary>

| 材料 | 总需求 |
|---|---:|
| 大理石 Marble Slab | 16 |
| 铝罐 Aluminum Can | 48 |
| 雕刻刀 Chisel | 37 |
| 螺丝 Bag of Screws | 92 |
| 扳手 Wrench | 47 |
| 足球 Soccer Ball | 15 |
| 笔记本 Notebook | 76 |
| 编程书 Programming Textbook | 108 |
| 抹布 Dustcloth | 5 |
| 螺丝刀 Screwdriver | 13 |
| 小灯泡 Small Light Bulb | 30 |
| 参考书 Reference Book | 35 |
| 集成电路 Integrated Circuit | 81 |
| 铁板 Metal Plate | 72 |
| 铃鼓 Tambourine | 41 |
| 厚纸箱 Cardboard | 120 |
| 树枝 Tree Branch | 120 |
| 酒精灯 Bunsen Burner | 45 |
| 食虫植物 Venus Flytrap | 2 |
| 肠胃药 Digestive Medicine | 5 |
| 菜刀 Kitchen Knife | 10 |
| 食谱 Recipe Book | 20 |
| 注射器 Syringe | 60 |
| 乐谱 Music Score | 80 |
| 弹珠 Sack of Marbles | 40 |
| 水彩颜料 Watercolor Paints | 140 |
| 绷带 Bandage | 5 |
| 荧光笔 Penlight | 2 |
| 梯子 Stepladder | 5 |
| 黑白熊画集 Monokuma Photo Album | 1 |
| 钢板 Iron Plate | 5 |
| 科幻小说 Sci-Fi Novel | 30 |

</details>

<details>
<summary><b>加工品合计 · 12 种有需求（点击展开）</b></summary>

| 材料 | 总需求 |
|---|---:|
| 希腊雕刻 Greek Statue | 16 |
| 马达 Motor | 15 |
| 二进制九九表 Binary Converter | 38 |
| 圆周率计算器 Pi Calculator | 15 |
| IC芯片 Micro Chip | 45 |
| 焊接机 Welder | 31 |
| 不锈钢 Stainless Steel Sheeting | 40 |
| 燃气炉 Gas Burner | 40 |
| 秘密诗集 Secret Book of Poems | 40 |
| 油漆 Paint | 70 |
| 电锯 Power Saw | 10 |
| 程序代码 Program Code | 20 |

</details>

更完整的逐只黑白熊需求与计算说明见 [docs/material-targets.md](docs/material-targets.md)。

## 为什么是 99 而不是 999？

学院模式里每个物品数量在内存中只占 **1 个字节**，最大只能表示 255；而游戏把 `255` 用作“未解锁/未发现”的特殊标志值。游戏正常可堆叠上限是 **99**，所以按钮②用 99；工具是拥有型，最大为 1。999 超过了单字节能表示的范围；把 255 当数量则会被游戏当作未解锁。

## 从源码构建

不需要 Visual Studio 或 .NET SDK，使用 Windows 自带的 .NET Framework 4.x `csc.exe`：

```powershell
git clone https://github.com/1505012440/DR1-SchoolMode-Material-Helper.git
cd DR1-SchoolMode-Material-Helper
.\build.ps1
```

输出在 `dist\DR1_Material_Helper.exe`。建议在 Windows PowerShell 5.1 或 PowerShell 7 中运行。

## 项目结构

```text
DR1-SchoolMode-Material-Helper/
├─ src/DR1MaterialHelper.cs        # 单文件 C# 源码：UI、进程访问、目录与校验
├─ build.ps1                        # 使用系统 csc.exe 一键编译
├─ docs/material-targets.md         # 逐只黑白熊的材料表与算法
├─ docs/material-targets.en.md      # 逐只黑白熊的材料表（英文）
├─ assets/donate/                   # 打赏码
├─ CHANGELOG.md
├─ LICENSE                          # MIT
├─ README.md                        # 简体中文（默认）
└─ README.en.md                     # English
```

## 原理与边界

- 定位游戏窗口 → 取得 PID → 打开 `DR1_us.exe` → 读取模块基址 → 按已验证的偏移读写库存字节。
- 写入前会校验天数、清洁度和角色 HP 等字段是否符合学院模式的数据布局，不符合时不会写入，避免写错到其它版本。
- 仅适用于当前验证的 Steam PC 版。游戏更新、其他重置版、模拟器、PSV/PS4/手机版、Microsoft Store 版的偏移不保证相同，请不要混用。
- `已连接` 只表示成功附加到游戏进程；若游戏不是学院模式，内存布局校验会拒绝应用。
- Windows SmartScreen 可能对全新未签名 EXE 提示“未知发布者”。这是缺少受信任代码签名证书和下载信誉造成的，文件属性里的作者 `Sgwr9` 只是元数据，不等于数字签名。可自行审阅源码后用 `build.ps1` 构建。

## 打赏

如果这个小工具帮你省了一点刷材料的时间，可以自愿扫码请作者喝杯咖啡。打赏不解锁任何额外功能，也不影响项目继续免费开源。

<table>
  <tr>
    <th align="center">微信 WeChat</th>
    <th align="center">支付宝 Alipay</th>
  </tr>
  <tr>
    <td align="center"><img src="assets/donate/wechat.png" width="260" alt="微信收款码"></td>
    <td align="center"><img src="assets/donate/alipay.png" width="260" alt="支付宝收款码"></td>
  </tr>
</table>

> 支付宝/微信收款码仅用于真实的自愿打赏。付款前请确认收款人显示；本项目不会在 QQ、群聊或其它地方索要付款。

## 素材与致谢

- 材料需求数据参考 [ゲームライン（GAMELINE）学院模式目标一览](https://gameline.jp/danganronpa/school-mode/mokuhyou/)，并与中文社区攻略交叉核对。
- 字段位置用公开的社区 Cheat Engine 表辅助定位，并针对当前 Steam PC 版进程逐个只读核对、再用可逆写入测试验证；本项目不包含游戏本体、游戏素材或修改器文件。
- 感谢上面提到的 `dr_menu` 作者和 Cheat Engine 社区表作者的先行工作；本项目没有复用它们的二进制文件或源码。
- 感谢所有愿意花时间做攻略、整理资料和写开源小工具的玩家。

## 免责声明

本项目为非官方的个人爱好项目，与 Spike Chunsoft、Steam、Valve 或《弹丸论破》相关权利方无关联。请先备份存档，并仅在单机模式使用；使用产生的风险由使用者自行承担。游戏名称与相关素材版权归其各自权利人所有。

## License

[MIT](LICENSE) © 2026 Sgwr9
