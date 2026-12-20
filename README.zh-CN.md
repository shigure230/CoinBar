<div align="center">

<img src="docs/icon.png" width="88" alt="TickBar 图标">

# TickBar

**把加密货币和股票代币的实时价格，放在 Windows 任务栏上。**

[English](README.md) · 简体中文 · [日本語](README.ja.md) &nbsp;|&nbsp; **[立刻开始 →](#快速开始)**

![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
![无依赖](https://img.shields.io/badge/依赖-无-22C55E)
![体积](https://img.shields.io/badge/exe-约%20100%20KB-334155)
[![Release](https://img.shields.io/github/v/release/shigure230/TickBar?color=22C55E&label=release)](https://github.com/shigure230/TickBar/releases/latest)
[![License: GPL-3.0](https://img.shields.io/badge/license-GPL--3.0-blue)](LICENSE)

<img src="docs/taskbar.png" alt="Windows 任务栏上的 TickBar" width="335">

</div>

---

TickBar 是一条常驻在 Windows 任务栏上的迷你行情条。低头扫一眼，就能看到最多 10 个合约或现货的最新价和涨跌幅，不用切到交易所 App。

## 为什么是 TickBar

1. **七家交易所，一键切换**：支持 Binance、OKX、Bybit、Bitget、Gate、KuCoin、Coinbase，每个币对都能单独选合约或现货。数据直接来自交易所的公开接口，不需要账号，也不需要 API Key。
2. **极低占用，高效简洁**：只有一个约 100 KB 的 exe，不用安装，也不用下载运行库。运行时约占 17 MB 内存，CPU 占用约为单核的 0.01%。
3. **位置和样式随你定**：可以停靠在任务栏上，也可以悬浮在任意位置。支持窗口置顶，还能开启"固定"防误触。文字和背景的颜色、透明度，以及字体大小、粗细都可以自定义。
4. **从不打扰**：不闪烁，不抢焦点。打开「全屏视频 / 游戏时隐藏」后，全屏看视频或打游戏时会自动隐藏。
5. **出错说得清**：币对不存在、地区受限、连不上交易所，都会给出明确说明，并弹一次 Windows 通知。

<div align="center">
<img src="docs/settings.png" alt="TickBar 设置窗口" width="760">
</div>

## 功能

- **七家交易所**：Binance（默认）、Bybit、OKX、Bitget、Gate、KuCoin、Coinbase，用的都是公开行情接口，不需要账号或 API Key。
- **每个币对单独选合约或现货**：股票代币会自动对应到交易所的代币，比如 Bybit 现货的 `NVDA` 会自动换成 `NVDAX`。
- **最多 10 个币对**：输入 `btc`、`BTCUSDT` 或 `btc/usdt.p` 后按回车即可。按住币对可以拖动排序。
- **按你看的周期算涨跌**：日线、4H、1H、30 分、15 分，对比当前这根 K 线的开盘价。
- **刷新间隔 5–180 秒**：全程复用一个 HTTPS 连接，每个币对每次只发一个请求。
- **状态页**：一眼看到七家交易所在你当前网络下能否连通，以及各自的响应延迟。
- **清楚的报错提醒**：分四种情况分别提示。
  - 交易所没有这个币对
  - 接口因地区受限被拒（HTTP 451/403）
  - 连不上交易所
  - 请求太频繁

  出错时，行情条上会出现警告标记，鼠标悬停能看到原因，同时弹一次 Windows 通知（同一个问题只弹一次）。
- **外观自定义**：文字颜色和不透明度、背景颜色和不透明度、字体大小和粗细都可以调，涨跌幅可选绿涨红跌或红涨绿跌。
- **位置随你放**：可以停靠在任务栏上左右拖动，也可以悬浮在任意位置。还可以开启"固定"，让鼠标点击直接穿透，防止误触。
- **开机自启**：通过计划任务在登录时以最高权限启动，并去掉了 Windows 默认的"仅交流电源"和"72 小时时限"两个限制。
- **界面支持 English、简体中文、日本語**：语言和深色 / 浅色默认跟随 Windows，手动选择后以手动为准；其他语言默认显示英文，繁体中文显示为简体中文。

## 支持的交易所

| 交易所 | 永续合约 | 现货 | 计价货币 |
| --- | :---: | :---: | --- |
| Binance | ✅ | ✅ | USDT |
| Bybit | ✅ | ✅ | USDT |
| OKX | ✅ | ✅ | USDT |
| Bitget | ✅ | ✅ | USDT |
| Gate | ✅ | ✅ | USDT |
| KuCoin | ✅ | ✅ | USDT |
| Coinbase | — | ✅ | USDC |

Coinbase 的公开接口只提供可靠的现货数据。所以选 Coinbase 时，所有币对都显示 USDC 现货价，合约 / 现货开关会锁定。

## 快速开始

1. 打开 [Releases](https://github.com/shigure230/TickBar/releases/latest) 页面，下载 **`TickBar-v1.3.zip`**。
2. 右键压缩包，选择 **「全部解压缩…」**，解压到一个长期保留的文件夹，比如 `文档\TickBar`。
3. 打开解压出来的文件夹，双击 **`TickBar.exe`**。
4. 如果 Windows 提示 *「Windows 已保护你的电脑」*，点 **「更多信息 → 仍要运行」**。这是因为 TickBar 暂时没有代码签名，SmartScreen 会在第一次运行时提示。
5. 任务栏左侧会出现行情条，默认显示 Binance 的 BTC 和 ETH。双击它打开设置，就可以添加自己的币对、切换交易所了。更多操作见下方的[使用](#使用)。

请在解压出来的文件夹里运行，不要直接在压缩包里双击打开，因为开机自启会记住 `TickBar.exe` 所在的位置。

只需要 Windows 10 或 11，以及系统自带的 .NET Framework 4.8，不用安装任何其他东西。升级时，先退出 TickBar，再用新版 `TickBar.exe` 替换旧文件即可，设置会保留。

## 使用

| 想要 | 操作 |
| --- | --- |
| 打开设置 | 双击行情条、双击托盘图标，或再运行一次 `TickBar.exe` |
| 添加币对 | 在「币对」里输入代码后按回车，也可以一次输入多个：`btc, eth, sol` |
| 调整顺序 | 按住币对片刻，然后拖动 |
| 切换合约 / 现货 | 点币对上的「合约 / 现货」标记 |
| 删除币对 | 点币对上的 × |
| 移动行情条 | 直接拖动。停靠时沿任务栏移动，悬浮时可以放到任意位置 |
| 查看详情或错误 | 鼠标悬停在行情条上 |
| 检查交易所连接 | 设置 → **状态** |

也可以用键盘：Tab 切到币对列表后，← / → 选择，Ctrl + ← / → 移动，空格切换合约 / 现货，Delete 删除。

### 涨跌幅怎么算

TickBar 读取你所选周期的当前这根 K 线。价格是这根 K 线的最新收盘价，涨跌幅对比的是它的开盘价，也就是上一根 K 线的收盘价。各交易所的日线统一在 UTC 0 点切日，所以不同数据源的日线数字可以直接对比。

价格统一四舍五入到两位小数。

### 开机自启

开机自启需要管理员权限，步骤如下：
1. 在「行为」页点「以管理员身份重启」。
2. 在弹出的 UAC 窗口里确认。
3. 打开「开机自启」。

TickBar 会注册一个登录时以最高权限运行的计划任务，并去掉 Windows 默认的两个限制："仅在使用交流电源时启动"和"运行满 72 小时停止"。

## 隐私

TickBar 只调用交易所的公开行情接口，不发送任何账号、密钥或统计数据，也没有自己的服务器。设置保存在注册表 `HKEY_CURRENT_USER\Software\TaskbarTicker`。

## 资源占用

测试条件：3 个币对、10 秒刷新、设置窗口关闭，测量 120 秒。

| | |
| --- | --- |
| CPU | 每秒约 0.13 毫秒（约为单核的 0.013%） |
| 内存（工作集） | 约 17 MB |
| 线程 | 17 |
| 网络 | 每个交易所域名保持一个复用的 HTTPS 连接 |

只有数据或设置变化时才重绘行情条。位置跟随用的是系统的前台窗口切换事件，加一个 1 秒定时器，不做高频轮询。

## 从源码构建

不需要 SDK，也不需要 Visual Studio，Windows 自带 C# 编译器。

```bat
git clone https://github.com/shigure230/TickBar.git
cd TickBar
build.cmd
```

`build.cmd` 会用 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` 编译出 `TickBar.exe`。

运行内置自检，可以在你的网络环境下检查每家交易所、每种市场、每个周期能否取到数据：

```bat
TickBar.exe --selftest selftest.txt
```

### 项目结构

| 文件 | 内容 |
| --- | --- |
| `TaskbarTicker.cs` | 设置、交易所与取数、任务栏行情条、开机自启、程序入口 |
| `SettingsUI.cs` | 主题、自绘控件、设置窗口 |
| `Strings.cs` | 中英日三语界面文案 |
| `build.cmd` | 一行编译脚本 |

## 常见问题

**某个币对显示 ⚠ 和 `--`。** 把鼠标悬停在上面查看原因。如果提示"没有……交易对"，说明这家交易所没有这个市场，可以切换合约 / 现货，或者换一个数据来源。

**所有币对都报 HTTP 451 或 403。** 交易所拒绝了你当前的网络，通常是地区限制。在「行情数据」里换一个数据来源，或者换一个网络。

**行情条不见了。** 如果在「行为」里打开了「全屏视频 / 游戏时隐藏」（默认关闭），有全屏程序在前台时它会自动隐藏，退出全屏后会回来。如果任务栏设置了自动隐藏，停靠模式下的行情条也会跟着隐藏。

**开启固定后点不到行情条了。** 这正是"固定"的效果。双击托盘图标，或再运行一次 `TickBar.exe`，打开设置后关掉"固定"即可。

## 卸载

1. 关闭「开机自启」，或者在任务计划程序里删除 `TickBar` 任务。
2. 退出 TickBar，删除 `TickBar.exe`。
3. 如果想彻底清理，再删除注册表项 `HKEY_CURRENT_USER\Software\TaskbarTicker`。

## 许可证

TickBar 采用 [GNU 通用公共许可证 v3.0（GPL-3.0）](LICENSE) 发布。你可以自由使用、研究、修改和分享。如果你分发修改后的版本，必须以同样的许可证公开其源代码。

## 免责声明

TickBar 显示的价格来自交易所公开接口，仅供参考，可能有延迟或错误，不构成任何投资建议。
