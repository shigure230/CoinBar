// 任务栏行情小窗：多交易所（现货 / 永续合约），可设置周期、配色、字体、透明度、固定/置顶、三语界面等。
// 编译：运行同目录下的 build.cmd（用 Windows 自带的 .NET Framework 编译器，无需安装任何东西）。
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle("TickBar")]
[assembly: AssemblyProduct("TickBar")]
[assembly: AssemblyDescription("Live crypto prices on the Windows taskbar")]
[assembly: AssemblyCopyright("Copyright (C) shigure230. GPL-3.0")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyFileVersion("1.4.0.0")]

// ───────────────────────── 设置（保存在注册表 HKCU\Software\TaskbarTicker） ─────────────────────────
class Settings
{
    public string Source = "binance";
    public string Pairs = "BTC:P,ETH:P";                  // 币种:P(合约)/S(现货)，按显示顺序
    public string Period = "1d";
    public bool RedUp;                                    // 涨跌幅颜色：false = 绿涨红跌，true = 红涨绿跌
    public int RefreshSec = 10;                           // 5-180
    public bool Alerts = true;                            // 出错时弹系统通知
    public int BgColor = Color.FromArgb(32, 32, 32).ToArgb();
    public int BgOpacity = 90;                            // 0-100
    public int TextColor = Color.FromArgb(215, 215, 215).ToArgb(); // 币种名和价格的颜色
    public int TextOpacity = 100;                         // 10-100
    public int FontScale = 100;                           // 80-140
    public int FontWeight = 2;                            // 0 细, 1 常规, 2 中粗, 3 粗
    public bool Dock = true;                              // 停靠在任务栏
    public bool AlwaysOnTop = true;                       // 未停靠时是否置顶
    public bool Locked;                                   // 固定：鼠标穿透
    public bool HideFullscreen;                           // 全屏视频 / 游戏时隐藏（默认关）
    public int OffsetX = -1;                              // 停靠时距任务栏左边的距离
    public int PosX = int.MinValue, PosY = int.MinValue;  // 未停靠时的位置
    public string Lang = "";                              // "" 跟随系统, zh, ja, en
    public string Theme = "";                             // "" 跟随系统, dark, light（设置窗口）

    const string Key = @"Software\TaskbarTicker";
    static FieldInfo[] Fields { get { return typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Instance); } }

    public static Settings Load()
    {
        var s = new Settings();
        using (var k = Registry.CurrentUser.OpenSubKey(Key))
        {
            if (k == null) return s;
            foreach (var f in Fields)
            {
                object v = k.GetValue(f.Name);
                if (v == null) continue;
                try
                {
                    if (f.FieldType == typeof(string)) f.SetValue(s, v.ToString());
                    else if (f.FieldType == typeof(bool)) f.SetValue(s, Convert.ToInt32(v) != 0);
                    else f.SetValue(s, Convert.ToInt32(v));
                }
                catch { }
            }
            // 旧版本的 "BTCUSDT,ETHUSDT" 迁移成新格式（都按合约）
            object legacy = k.GetValue("Symbols");
            if (k.GetValue("Pairs") == null && legacy != null)
                s.Pairs = Pair.Join(legacy.ToString().Split(',').Select(x => Pair.Parse(x, true)).Where(p => p != null));
        }
        return s;
    }

    public void Save()
    {
        using (var k = Registry.CurrentUser.CreateSubKey(Key))
            foreach (var f in Fields)
            {
                object v = f.GetValue(this);
                if (v is bool) k.SetValue(f.Name, (bool)v ? 1 : 0, RegistryValueKind.DWord);
                else if (v is int) k.SetValue(f.Name, v, RegistryValueKind.DWord);
                else k.SetValue(f.Name, v ?? "", RegistryValueKind.String);
            }
    }
}

class Pair
{
    public const int Max = 10;
    public string Base;
    public bool Perp;

    // "btc" / "BTCUSDT" / "btc/usdt.p" / "BTC-USDT-SWAP" -> BTC；带 .P / SWAP / PERP 视为合约
    public static Pair Parse(string raw, bool defaultPerp)
    {
        string s = (raw ?? "").Trim().ToUpperInvariant();
        bool perp = defaultPerp;
        if (s.EndsWith(":S")) { perp = false; s = s.Substring(0, s.Length - 2); }
        else if (s.EndsWith(":P")) { perp = true; s = s.Substring(0, s.Length - 2); }
        var m = Regex.Match(s, @"(\.P|[-_/ ]?SWAP|[-_/ ]?PERP)$");
        if (m.Success) { perp = true; s = s.Substring(0, m.Index); }
        s = Regex.Replace(s, "[^A-Z0-9]", "");
        foreach (var q in new[] { "USDT", "USDC", "USD" })
            if (s.EndsWith(q) && s.Length > q.Length) { s = s.Substring(0, s.Length - q.Length); break; }
        return s.Length > 0 && s.Length <= 20 ? new Pair { Base = s, Perp = perp } : null;
    }

    public static List<Pair> ParseList(string text)
    {
        var list = new List<Pair>();
        foreach (var part in (text ?? "").Split(','))
        {
            var p = Parse(part, true);
            if (p != null && list.Count < Max && !list.Any(x => x.Base == p.Base)) list.Add(p);
        }
        return list;
    }

    public static string Join(IEnumerable<Pair> pairs) { return string.Join(",", pairs.Select(p => p.Base + (p.Perp ? ":P" : ":S"))); }
}

static class Periods
{
    public static readonly string[] Codes = { "1d", "4h", "1h", "30m", "15m" };
    public static int IndexOf(string code) { int i = Array.IndexOf(Codes, code); return i < 0 ? 0 : i; }
}

// ───────────────────────── 交易所：都取"当前这根 K 线"，开盘价 = 上一根收盘，收盘价 = 最新价 ─────────────────────────
class Exchange
{
    public readonly string Id, Name, Quote;
    public readonly bool HasPerp;
    readonly Func<string, bool, int, string> url;
    readonly Func<string, bool, string[]> parse; // 响应 → [开盘, 收盘]；没有数据返回 null

    internal Exchange(string id, string name, string quote, bool hasPerp, Func<string, bool, int, string> url, Func<string, bool, string[]> parse)
    {
        Id = id; Name = name; Quote = quote; HasPerp = hasPerp; this.url = url; this.parse = parse;
    }

    public string Url(string symbol, bool perp, int period) { return url(symbol, perp && HasPerp, period); }
    public string[] Parse(string body, bool perp) { return parse(body, perp && HasPerp); }

    static string P(int i, params string[] codes) { return codes[i]; }

    // 当前这根 K 线的开始时间（UTC 秒），给没有 limit 参数的接口用
    static long Start(int i)
    {
        long len = new long[] { 86400, 14400, 3600, 1800, 900 }[i];
        long now = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
        return now - now % len;
    }

    // 第一组 [..] 里第 o / c 个字段（字段可带引号）
    static readonly Regex FirstArray = new Regex(@"\[\s*\[([^\[\]]*)\]");
    static string[] Arr(string body, int o, int c)
    {
        var m = FirstArray.Match(body);
        if (!m.Success) return null;
        var f = m.Groups[1].Value.Split(',');
        return f.Length > Math.Max(o, c) ? new[] { f[o].Trim(' ', '"'), f[c].Trim(' ', '"') } : null;
    }

    // 对象形式 {"open":"..","close":".."}
    static string[] Obj(string body, string o, string c)
    {
        var mo = Regex.Match(body, "\"" + o + "\":\"?([0-9.eE+-]+)");
        var mc = Regex.Match(body, "\"" + c + "\":\"?([0-9.eE+-]+)");
        return mo.Success && mc.Success ? new[] { mo.Groups[1].Value, mc.Groups[1].Value } : null;
    }

    public static readonly Exchange[] All =
    {
        new Exchange("binance", "Binance", "USDT", true, (b, perp, i) => (perp
            ? "https://fapi.binance.com/fapi/v1/klines?symbol=" : "https://api.binance.com/api/v3/klines?symbol=")
            + b + "USDT&limit=1&interval=" + P(i, "1d", "4h", "1h", "30m", "15m"),
            (s, perp) => Arr(s, 1, 4)),
        new Exchange("bybit", "Bybit", "USDT", true, (b, perp, i) =>
            "https://api.bybit.com/v5/market/kline?category=" + (perp ? "linear" : "spot") + "&symbol=" + b
            + "USDT&limit=1&interval=" + P(i, "D", "240", "60", "30", "15"),
            (s, perp) => Arr(s, 1, 4)),
        new Exchange("okx", "OKX", "USDT", true, (b, perp, i) =>
            "https://www.okx.com/api/v5/market/candles?instId=" + b + "-USDT" + (perp ? "-SWAP" : "")
            + "&limit=1&bar=" + P(i, "1Dutc", "4H", "1H", "30m", "15m"),
            (s, perp) => Arr(s, 1, 4)),
        new Exchange("bitget", "Bitget", "USDT", true, (b, perp, i) => perp
            ? "https://api.bitget.com/api/v2/mix/market/candles?productType=usdt-futures&symbol=" + b
              + "USDT&limit=1&granularity=" + P(i, "1Dutc", "4H", "1H", "30m", "15m")
            : "https://api.bitget.com/api/v2/spot/market/candles?symbol=" + b
              + "USDT&limit=1&granularity=" + P(i, "1Dutc", "4h", "1h", "30min", "15min"),
            (s, perp) => Arr(s, 1, 4)),
        // Gate 现货字段顺序是 [时间, 成交额, 收, 高, 低, 开]；合约返回 {"o":..,"c":..}
        new Exchange("gate", "Gate", "USDT", true, (b, perp, i) =>
            "https://api.gateio.ws/api/v4/" + (perp ? "futures/usdt/candlesticks?contract=" : "spot/candlesticks?currency_pair=")
            + b + "_USDT&limit=1&interval=" + P(i, "1d", "4h", "1h", "30m", "15m"),
            (s, perp) => perp ? Obj(s, "o", "c") : Arr(s, 5, 2)),
        // KuCoin 没有 limit 参数，从当前 K 线开始时间取；现货 [时间, 开, 收, ..]；合约里 BTC 叫 XBT
        new Exchange("kucoin", "KuCoin", "USDT", true, (b, perp, i) => perp
            ? "https://api-futures.kucoin.com/api/v1/kline/query?symbol=" + (b == "BTC" ? "XBT" : b)
              + "USDTM&granularity=" + P(i, "1440", "240", "60", "30", "15") + "&from=" + Start(i) * 1000
            : "https://api.kucoin.com/api/v1/market/candles?symbol=" + b + "-USDT&type="
              + P(i, "1day", "4hour", "1hour", "30min", "15min") + "&startAt=" + Start(i),
            (s, perp) => perp ? Arr(s, 1, 4) : Arr(s, 1, 2)),
        // Coinbase 公开接口只有可靠的现货（USDC），永续合约数据是停滞的，所以只提供现货
        new Exchange("coinbase", "Coinbase", "USDC", false, (b, perp, i) =>
            "https://api.coinbase.com/api/v3/brokerage/market/products/" + b + "-USDC/candles?limit=1&granularity="
            + P(i, "ONE_DAY", "FOUR_HOUR", "ONE_HOUR", "THIRTY_MINUTE", "FIFTEEN_MINUTE"),
            (s, perp) => Obj(s, "open", "close")),
    };

    public static Exchange Get(string id) { return All.FirstOrDefault(e => e.Id == id) ?? All[0]; }
}

class Quote
{
    public string Base, Symbol;  // Symbol：实际请求用的代码（股票代币现货可能是 NVDAX）
    public bool Perp;
    public string Price = "--";
    public double Change;
    public bool HasData, Ok, Tried;
    public int Error, Http, Streak; // Error 见 Err；Streak = 连续失败次数
    public string Status = "";
}

static class Err
{
    public const int None = 0, NotListed = 1, Restricted = 2, Network = 3, RateLimit = 4, Server = 5;
}

class FetchError : Exception
{
    public readonly int Kind, Http;
    public FetchError(int kind, int http, string detail) : base(detail) { Kind = kind; Http = http; }
}

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct SZ { public int W, H; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Format; }
    public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int obj, int child, uint thread, uint time);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
    [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr64(IntPtr h, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr64(IntPtr h, int index, IntPtr value);
    [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr hdcDst, ref PT dst, ref SZ size, IntPtr hdcSrc, ref PT src, int key, ref BLEND blend, int flags);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] public static extern bool ChangeWindowMessageFilterEx(IntPtr h, int msg, int action, IntPtr info);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
    [DllImport("kernel32.dll")] public static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);

    public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1), HWND_NOTOPMOST = new IntPtr(-2);
    public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10;
    public const int GWL_EXSTYLE = -20, GWLP_HWNDPARENT = -8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80,
                     WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x08000000;
    public static readonly int ShowSettingsMsg = RegisterWindowMessage("TaskbarTicker_ShowSettings");

    // 所有者窗口（owner）。被拥有的窗口在 Z 序上永远压在所有者上面。
    public static IntPtr GetOwner(IntPtr h)
    {
        return IntPtr.Size == 8 ? GetWindowLongPtr64(h, GWLP_HWNDPARENT) : new IntPtr(GetWindowLong(h, GWLP_HWNDPARENT));
    }

    public static void SetOwner(IntPtr h, IntPtr owner)
    {
        if (IntPtr.Size == 8) SetWindowLongPtr64(h, GWLP_HWNDPARENT, owner);
        else SetWindowLong(h, GWLP_HWNDPARENT, owner.ToInt32());
    }

    // 把不用的内存页还给系统（常驻小工具空闲时没必要占着）
    public static void TrimMemory()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, new IntPtr(-1), new IntPtr(-1));
    }
}

// ───────────────────────── 开机自启：计划任务（登录时以最高权限运行，需要管理员） ─────────────────────────
static class AutoStart
{
    const string TaskName = "TaskbarTicker";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool IsElevated
    {
        get { using (var id = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator); }
    }

    public static bool IsEnabled()
    {
        string output;
        if (Schtasks("/query /tn \"" + TaskName + "\"", out output) == 0) return true;
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
            return k != null && k.GetValue(TaskName) != null; // 旧版本写的注册表自启
    }

    public static void Set(bool on)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) k.DeleteValue(TaskName, false);
        string output;
        if (on)
        {
            string file = Path.Combine(Path.GetTempPath(), "TaskbarTicker_task.xml");
            File.WriteAllText(file, TaskXml(), Encoding.Unicode);
            try
            {
                if (Schtasks("/create /tn \"" + TaskName + "\" /xml \"" + file + "\" /f", out output) != 0) throw new Exception(output);
            }
            finally { File.Delete(file); }
        }
        else if (Schtasks("/delete /tn \"" + TaskName + "\" /f", out output) != 0 && IsEnabled())
            throw new Exception(output);
    }

    // 手写 XML：去掉"仅交流电源时运行"和默认 72 小时执行时限，否则笔记本用电池时不启动、跑满 3 天会被系统杀掉
    static string TaskXml()
    {
        string user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
        string exe = SecurityElement.Escape(Application.ExecutablePath);
        string dir = SecurityElement.Escape(Path.GetDirectoryName(Application.ExecutablePath));
        return
"<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
"<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n" +
"  <RegistrationInfo><Description>Taskbar Ticker</Description></RegistrationInfo>\r\n" +
"  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + user + "</UserId><Delay>PT5S</Delay></LogonTrigger></Triggers>\r\n" +
"  <Principals><Principal id=\"Author\"><UserId>" + user + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\r\n" +
"  <Settings>\r\n" +
"    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n" +
"    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n" +
"    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n" +
"    <AllowHardTerminate>true</AllowHardTerminate>\r\n" +
"    <StartWhenAvailable>false</StartWhenAvailable>\r\n" +
"    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>\r\n" +
"    <IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>\r\n" +
"    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n" +
"    <Enabled>true</Enabled>\r\n" +
"    <Hidden>false</Hidden>\r\n" +
"    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n" +
"    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n" +
"    <Priority>7</Priority>\r\n" +
"  </Settings>\r\n" +
"  <Actions Context=\"Author\"><Exec><Command>" + exe + "</Command><WorkingDirectory>" + dir + "</WorkingDirectory></Exec></Actions>\r\n" +
"</Task>\r\n";
    }

    static int Schtasks(string args, out string output)
    {
        var psi = new ProcessStartInfo("schtasks.exe", args)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        using (var p = Process.Start(psi))
        {
            string o = p.StandardOutput.ReadToEnd(), e = p.StandardError.ReadToEnd();
            p.WaitForExit();
            output = (o + " " + e).Trim();
            return p.ExitCode;
        }
    }
}

// ───────────────────────── 行情数据 ─────────────────────────
static class Market
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    // 一个 HttpClient 复用到底：保持 TLS 连接，不用每次刷新重新握手
    static readonly HttpClient Http = CreateHttp();

    static HttpClient CreateHttp()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("TickBar/" + TickerForm.Version);
        return c;
    }

    public static async Task Fetch(Quote q, Exchange ex, int period)
    {
        try
        {
            string[] oc = await Candle(ex, q.Symbol ?? q.Base, q.Perp, period);
            // 股票代币的现货常以 X 结尾（xStocks，如 NVDAX）：找不到时自动再试一次
            if (oc == null && !q.Perp && q.Symbol == null && !q.Base.EndsWith("X"))
            {
                oc = await Candle(ex, q.Base + "X", false, period);
                if (oc != null) q.Symbol = q.Base + "X";
            }
            if (oc == null) throw new FetchError(Err.NotListed, 0, null);
            decimal open = decimal.Parse(oc[0], NumberStyles.Float, Inv), close = decimal.Parse(oc[1], NumberStyles.Float, Inv);
            q.Price = FormatPrice(close);
            q.Change = open == 0 ? 0 : Math.Round((double)((close - open) / open * 100m), 2, MidpointRounding.AwayFromZero);
            q.HasData = q.Ok = true;
            q.Error = Err.None;
            q.Streak = 0;
            q.Status = q.Price + "  " + FormatPct(q.Change) + "  (" + DateTime.Now.ToString("HH:mm:ss") + ")";
        }
        catch (FetchError e)
        {
            q.Ok = false;
            q.Error = e.Kind;
            q.Http = e.Http;
            q.Streak++;
            q.Status = Describe(q, ex, e.Message);
        }
        catch (Exception e) // 兜底：数据格式异常等，不能让一个币对的问题影响整轮刷新
        {
            q.Ok = false;
            q.Error = Err.Network;
            q.Streak++;
            q.Status = Describe(q, ex, e.Message);
        }
        finally { q.Tried = true; }
    }

    public static string Describe(Quote q, Exchange ex, string detail)
    {
        switch (q.Error)
        {
            case Err.NotListed: return L.F("errNotListed", ex.Name, q.Base, L.T(q.Perp ? "perp" : "spot"));
            case Err.Restricted: return L.F("errRestricted", ex.Name, q.Http);
            case Err.RateLimit: return L.F("errRate", ex.Name, q.Http);
            case Err.Server: return L.F("errServer", ex.Name, q.Http);
            default: return L.F("errNetwork", ex.Name, detail);
        }
    }

    // 返回 [开盘, 收盘]；交易对不存在或没有数据时返回 null；连不上 / 被拒 / 限频 / 服务端错误抛 FetchError
    static async Task<string[]> Candle(Exchange ex, string symbol, bool perp, int period)
    {
        HttpResponseMessage resp;
        try { resp = await Http.GetAsync(ex.Url(symbol, perp, period)); }
        catch (TaskCanceledException) { throw new FetchError(Err.Network, 0, L.T("timeout")); }
        catch (HttpRequestException e)
        {
            // DNS 失败、连接被重置、TLS 握手失败……受限地区常见的就是这些
            var inner = e.InnerException as WebException;
            throw new FetchError(Err.Network, 0, inner != null ? inner.Status.ToString() : e.Message);
        }
        using (resp)
        {
            int code = (int)resp.StatusCode;
            if (code == 451 || code == 403) throw new FetchError(Err.Restricted, code, null); // Binance 451 / Bybit CloudFront 403
            if (code == 429 || code == 418) throw new FetchError(Err.RateLimit, code, null);
            if (code >= 500) throw new FetchError(Err.Server, code, null);
            return ex.Parse(await resp.Content.ReadAsStringAsync(), perp);
        }
    }

    // 统一四舍五入到两位小数：47027.615 -> 47,027.62
    public static string FormatPrice(decimal v)
    {
        return decimal.Round(v, 2, MidpointRounding.AwayFromZero).ToString("#,##0.00", Inv);
    }

    public static string FormatPct(double v) { return (v >= 0 ? "+" : "") + v.ToString("0.00", Inv) + "%"; }

    // 自检：把每家交易所、每种市场、每个周期都请求一遍，结果写进文件（build 后验证用）
    public static void SelfTest(string path)
    {
        var sb = new StringBuilder();
        foreach (var ex in Exchange.All)
            foreach (bool perp in new[] { true, false })
            {
                if (perp && !ex.HasPerp) continue;
                for (int i = 0; i < Periods.Codes.Length; i++)
                {
                    var q = new Quote { Base = "BTC", Perp = perp };
                    Fetch(q, ex, i).Wait();
                    sb.AppendLine(string.Format("{0,-9} {1,-5} {2,-4} ok={3,-5} {4}", ex.Id, perp ? "perp" : "spot", Periods.Codes[i], q.Ok, q.Status));
                }
            }
        foreach (var t in new[]
        {
            Tuple.Create("bybit", "NVDA", false), Tuple.Create("binance", "NVDA", true), Tuple.Create("gate", "NVDA", true),
            Tuple.Create("kucoin", "ETH", true), Tuple.Create("binance", "NOPE123", true), Tuple.Create("coinbase", "NOPE123", false),
            Tuple.Create("gate", "NOPE123", false), Tuple.Create("kucoin", "NOPE123", true), Tuple.Create("kucoin", "NOPE123", false)
        })
        {
            var q = new Quote { Base = t.Item2, Perp = t.Item3 };
            Fetch(q, Exchange.Get(t.Item1), 0).Wait();
            sb.AppendLine(string.Format("{0,-9} {1,-5} {2} -> symbol={3} ok={4} {5}", t.Item1, t.Item3 ? "perp" : "spot", t.Item2, q.Symbol ?? q.Base, q.Ok, q.Status));
        }
        // 模拟连不上（DNS 失败）和地区受限（HTTP 451）
        foreach (var fake in new[]
        {
            new Exchange("fake-dns", "FakeDNS", "USDT", true, (b, p, i) => "https://tickbar-selftest.invalid/", (s, p) => null),
            new Exchange("fake-451", "Fake451", "USDT", true, (b, p, i) => "https://httpbin.org/status/451", (s, p) => null),
        })
        {
            var q = new Quote { Base = "BTC", Perp = true };
            Fetch(q, fake, 0).Wait();
            sb.AppendLine(string.Format("{0,-9} error={1} http={2} {3}", fake.Id, q.Error, q.Http, q.Status));
        }
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }
}

// ───────────────────────── 行情小窗 ─────────────────────────
class TickerForm : Form
{
    public const string MainTitle = "TaskbarTicker_Main";
    public const string Version = "1.4";
    static readonly Color Green = Color.FromArgb(46, 189, 133), Red = Color.FromArgb(246, 70, 93), Gray = Color.FromArgb(140, 140, 140);
    static readonly string[] WeightFamilies = { "Segoe UI Light", "Segoe UI", "Segoe UI Semibold", "Segoe UI" };

    public readonly Settings St;
    public readonly float Dpi;
    public readonly Icon AppIcon;
    public Action LockChanged;

    Quote[] quotes;
    string quotesKey, layoutKey;
    Font labelFont, priceFont;
    string fontKey;
    float labelH, priceH;
    float[] cellWs = new float[0];
    int layoutW, layoutH;
    Size drawnSize;
    bool topmostApplied;
    readonly Timer refreshTimer = new Timer();
    readonly NotifyIcon tray;
    readonly ToolTip tip = new ToolTip();
    readonly Native.WinEventProc foregroundProc;
    IntPtr foregroundHook;
    ToolStripMenuItem menuSettings, menuRefresh, menuLock, menuExit;
    SettingsForm settingsForm;
    bool busy, again, dragging, moved;
    DateTime fullscreenSince = DateTime.MinValue;
    Point dragStart;
    int dragOffX, dragPosX, dragPosY;

    public int S(float v) { return (int)Math.Round(v * Dpi); }
    public Exchange Source { get { return Exchange.Get(St.Source); } }

    public TickerForm(Settings st, bool openSettings)
    {
        St = st;
        L.Set(St.Lang);
        Text = MainTitle; // 不显示，只用来让第二个实例找到我
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) Dpi = g.DpiX / 96f;
        UI.K = Dpi;

        AppIcon = MakeIcon();
        var menu = BuildMenu();
        ContextMenuStrip = menu;
        tray = new NotifyIcon { Icon = AppIcon, Text = L.T("app"), ContextMenuStrip = menu, Visible = true };
        tray.MouseDoubleClick += delegate { OpenSettings(null); };

        refreshTimer.Tick += delegate { FetchAll(); };
        // 前台窗口一变就检查（全屏隐藏）；另外每秒跟一次任务栏位置。不再 250ms 轮询
        foregroundProc = delegate { Place(false); };
        var keep = new Timer { Interval = 1000 };
        keep.Tick += delegate { Place(false); };
        keep.Start();
        Load += delegate
        {
            foregroundHook = Native.SetWinEventHook(3, 3, IntPtr.Zero, foregroundProc, 0, 0, 0); // EVENT_SYSTEM_FOREGROUND
            ApplySettings(true);
            if (openSettings) OpenSettings(null);
            var trim = new Timer { Interval = 8000 };
            trim.Tick += delegate { trim.Dispose(); Native.TrimMemory(); };
            trim.Start();
        };
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_LAYERED;
            if (St != null && St.Locked) cp.ExStyle |= Native.WS_EX_TRANSPARENT;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // 以管理员运行时，普通权限的第二个实例发来的消息默认会被系统拦截，这里放行
        Native.ChangeWindowMessageFilterEx(Handle, Native.ShowSettingsMsg, 1, IntPtr.Zero);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.ShowSettingsMsg && m.Msg != 0) { OpenSettings(null); return; }
        base.WndProc(ref m);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (foregroundHook != IntPtr.Zero) Native.UnhookWinEvent(foregroundHook);
        tray.Visible = false;
        tray.Dispose();
        base.OnFormClosed(e);
    }

    ContextMenuStrip BuildMenu()
    {
        var m = new ContextMenuStrip();
        menuSettings = new ToolStripMenuItem("", null, delegate { OpenSettings(null); });
        menuRefresh = new ToolStripMenuItem("", null, delegate { FetchAll(); });
        menuLock = new ToolStripMenuItem("", null, delegate { St.Locked = !St.Locked; ApplySettings(false); });
        menuExit = new ToolStripMenuItem("", null, delegate { Application.Exit(); });
        m.Items.AddRange(new ToolStripItem[] { menuSettings, menuRefresh, menuLock, new ToolStripSeparator(), menuExit });
        m.Opening += delegate { menuLock.Checked = St.Locked; };
        UpdateMenuTexts();
        return m;
    }

    void UpdateMenuTexts()
    {
        menuSettings.Text = L.T("menuSettings");
        menuRefresh.Text = L.T("refreshNow");
        menuLock.Text = L.T("menuLock");
        menuExit.Text = L.T("menuExit");
    }

    public void OnLanguageChanged()
    {
        UpdateMenuTexts();
        foreach (var q in quotes) if (!q.Tried) q.Status = L.T("loading");
        UpdateTips();
    }

    public void OpenSettings(Point? at)
    {
        if (settingsForm == null || settingsForm.IsDisposed)
        {
            settingsForm = new SettingsForm(this);
            if (at.HasValue) { settingsForm.StartPosition = FormStartPosition.Manual; settingsForm.Location = at.Value; }
            settingsForm.FormClosed += delegate { BeginInvoke((Action)Native.TrimMemory); };
        }
        settingsForm.Show();
        if (settingsForm.WindowState == FormWindowState.Minimized) settingsForm.WindowState = FormWindowState.Normal;
        settingsForm.Activate();
    }

    // 换语言 / 主题后重建设置窗口
    public void ReopenSettings()
    {
        Point? at = null;
        if (settingsForm != null && !settingsForm.IsDisposed)
        {
            at = settingsForm.Location;
            settingsForm.Close();
        }
        settingsForm = null;
        OpenSettings(at);
    }

    public void RestartAsAdmin()
    {
        try
        {
            Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--restart --settings") { UseShellExecute = true, Verb = "runas" });
        }
        catch (Win32Exception) { return; } // 用户在 UAC 里点了"否"
        Application.Exit();
    }

    // 设置改动后调用：重建行情/字体/定时器/窗口样式，保存并重绘
    public void ApplySettings(bool fetch)
    {
        var ex = Source;
        var pairs = Pair.ParseList(St.Pairs);
        St.Pairs = Pair.Join(pairs);
        string key = ex.Id + "|" + St.Pairs;
        if (quotes == null || key != quotesKey)
        {
            var old = quotes ?? new Quote[0];
            bool sameSource = quotesKey != null && quotesKey.StartsWith(ex.Id + "|");
            quotes = pairs.Select(p =>
            {
                bool perp = p.Perp && ex.HasPerp;
                var o = sameSource ? old.FirstOrDefault(x => x.Base == p.Base && x.Perp == perp) : null;
                return o ?? new Quote { Base = p.Base, Perp = perp, Status = L.T("loading") };
            }).ToArray();
            quotesKey = key;
            fetch = true;
        }

        St.FontScale = Math.Max(80, Math.Min(140, St.FontScale));
        St.FontWeight = Math.Max(0, Math.Min(3, St.FontWeight));
        string fk = St.FontScale + "|" + St.FontWeight;
        if (fk != fontKey)
        {
            if (labelFont != null) { labelFont.Dispose(); priceFont.Dispose(); }
            float k = St.FontScale / 100f;
            int w = St.FontWeight, lw = Math.Max(0, w - 1);
            labelFont = new Font(WeightFamilies[lw], 11f * Dpi * k, lw == 3 ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            priceFont = new Font(WeightFamilies[w], 13.5f * Dpi * k, w == 3 ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            fontKey = fk;
        }

        St.RefreshSec = Math.Max(5, Math.Min(180, St.RefreshSec));
        if (refreshTimer.Interval != St.RefreshSec * 1000) refreshTimer.Interval = St.RefreshSec * 1000;
        refreshTimer.Start();

        if (!St.Dock && St.PosX == int.MinValue) ResetFloatingPos();

        if (IsHandleCreated)
        {
            int exs = Native.GetWindowLong(Handle, Native.GWL_EXSTYLE);
            exs = St.Locked ? exs | Native.WS_EX_TRANSPARENT : exs & ~Native.WS_EX_TRANSPARENT;
            Native.SetWindowLong(Handle, Native.GWL_EXSTYLE, exs);
            topmostApplied = false;
            if (!IsTopmostWanted)
            {
                // 先解除和任务栏的所有者关系，否则取消置顶会连任务栏一起取消
                Native.SetOwner(Handle, IntPtr.Zero);
                Native.SetWindowPos(Handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            }
        }

        St.Save();
        Redraw();
        if (LockChanged != null) LockChanged();
        if (fetch) FetchAll();
    }

    public void ResetPosition()
    {
        St.OffsetX = -1;
        ResetFloatingPos();
        St.Save();
        Place(true);
    }

    void ResetFloatingPos()
    {
        var wa = Screen.PrimaryScreen.WorkingArea;
        St.PosX = wa.Left + S(8);
        St.PosY = wa.Bottom - Math.Max(layoutH, S(40)) - S(8);
    }

    bool IsTopmostWanted { get { return St.Dock || St.AlwaysOnTop; } }

    Quote Find(string b) { return quotes == null ? null : quotes.FirstOrDefault(x => x.Base == b); }

    // 设置窗口的币对标签用：0 加载中，1 正常，3 出错
    public int PairState(string b)
    {
        var q = Find(b);
        return q == null || !q.Tried ? 0 : q.Ok ? 1 : 3;
    }

    public string PairTip(string b)
    {
        var q = Find(b);
        return q == null ? null : q.Status;
    }

    // 第一条问题的说明（设置窗口的提示行用）；没有问题返回 null
    public string IssueSummary()
    {
        var q = quotes == null ? null : quotes.FirstOrDefault(x => x.Tried && x.Error != Err.None);
        return q == null ? null : (q.Error == Err.NotListed ? "" : q.Base + "：") + q.Status;
    }

    public void GetStatus(out string text, out int kind)
    {
        bool tried = quotes != null && quotes.Length > 0 && quotes.All(q => q.Tried);
        if (quotes != null && quotes.Any(q => q.Ok))
        {
            if (quotes.Any(q => q.Tried && !q.Ok)) { text = L.T("partial"); kind = 2; }
            else { text = L.T("live"); kind = 1; }
        }
        else if (tried && quotes.All(q => q.Error == Err.Restricted)) { text = L.T("restricted"); kind = 3; }
        else if (tried) { text = L.T("offline"); kind = 3; }
        else { text = L.T("loading"); kind = 0; }
    }

    // 出现新问题时弹一次系统通知；同样的问题不重复弹，恢复后再出现会再提醒。
    // 网络类错误要连续失败 2 次才算，偶尔一次超时不打扰
    string alertedKey = "";
    void CheckAlerts()
    {
        var issues = quotes.Where(q => q.Error == Err.NotListed || (q.Error != Err.None && q.Streak >= 2)).ToList();
        string key = string.Join("|", issues.Select(q => q.Base + ":" + q.Error));
        if (key == alertedKey) return;
        var before = new HashSet<string>(alertedKey.Split('|'));
        bool newer = issues.Any(q => !before.Contains(q.Base + ":" + q.Error));
        alertedKey = key;
        if (!St.Alerts || !newer || issues.Count == 0) return;
        // 整个交易所连不上时只说一次；否则列出缺失的币对
        var net = issues.FirstOrDefault(q => q.Error != Err.NotListed);
        string msg = net != null && issues.All(q => q.Error == net.Error)
            ? net.Status
            : string.Join("\n", issues.Take(4).Select(q => q.Status)) + (issues.Count > 4 ? "\n…" : "");
        tray.ShowBalloonTip(8000, L.T("app"), msg, ToolTipIcon.Warning);
    }

    public async void FetchAll()
    {
        if (busy) { again = true; return; }
        busy = true;
        try
        {
            do
            {
                again = false;
                var qs = quotes;
                var ex = Source;
                int period = Periods.IndexOf(St.Period);
                await Task.WhenAll(qs.Select(q => Market.Fetch(q, ex, period)));
            } while (again);
        }
        finally { busy = false; }
        UpdateTips();
        Redraw();
        CheckAlerts();
    }

    void UpdateTips()
    {
        if (quotes == null) return;
        var ex = Source;
        var sb = new StringBuilder(ex.Name + " · " + L.List("periodsLong")[Periods.IndexOf(St.Period)]);
        foreach (var q in quotes)
            sb.Append("\n").Append(q.Base).Append("/").Append(ex.Quote).Append(" ").Append(L.T(q.Perp ? "perp" : "spot"))
              .Append(q.Symbol != null ? " (" + q.Symbol + ")" : "").Append("  ").Append(q.Status);
        sb.Append("\n").Append(L.T("tipHelp"));
        tip.SetToolTip(this, sb.ToString());

        var t = new StringBuilder();
        foreach (var q in quotes)
        {
            if (t.Length > 0) t.Append("\n");
            t.Append(q.Base).Append(" ").Append(q.Price);
            if (q.HasData) t.Append(" ").Append(Market.FormatPct(q.Change));
        }
        string s = t.Length > 0 ? t.ToString() : L.T("app");
        tray.Text = s.Length > 63 ? s.Substring(0, 63) : s;
    }

    // ───── 布局与位置 ─────
    void Redraw()
    {
        if (quotes == null) return;
        ComputeLayout();
        Place(true);
        if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.UpdateLive();
    }

    static float Measure(Graphics g, string s, Font f)
    {
        return g.MeasureString(s, f, PointF.Empty, StringFormat.GenericTypographic).Width;
    }

    void ComputeLayout()
    {
        // 同样的币对和字体下，格子只变宽不变窄：价格位数跳动时窗口不会来回伸缩
        string key = quotesKey + "|" + fontKey;
        bool keep = key == layoutKey && cellWs.Length == quotes.Length;
        layoutKey = key;
        using (var bmp = new Bitmap(1, 1))
        using (var g = Graphics.FromImage(bmp))
        {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            labelH = labelFont.GetHeight(g);
            priceH = priceFont.GetHeight(g);
            float pad = 8 * Dpi;
            var ws = new float[quotes.Length];
            float total = 0;
            for (int i = 0; i < quotes.Length; i++)
            {
                var q = quotes[i];
                // 用 8 代替数字来量宽度，价格跳动时宽度不变
                string pr = q.Price == "--" ? "88,888.88" : Regex.Replace(q.Price, "[0-9]", "8");
                float top = Measure(g, q.Base, labelFont) + 10 * Dpi + Measure(g, "+88.88%", labelFont);
                float bottom = Measure(g, pr, priceFont);
                ws[i] = (float)Math.Ceiling(Math.Max(top, bottom) + 2 * pad);
                if (keep) ws[i] = Math.Max(ws[i], cellWs[i]);
                total += ws[i];
            }
            cellWs = ws;
            layoutW = Math.Max((int)Math.Ceiling(total), S(40));
            layoutH = (int)Math.Ceiling(labelH + priceH + 8 * Dpi);
        }
    }

    // 算出小窗该在的位置。位置、尺寸和画面通过 UpdateLayeredWindow 一次性提交，不会出现"先变尺寸后画"的闪烁
    void Place(bool redraw)
    {
        if (layoutW == 0 || IsDisposed) return;
        if (!IsHandleCreated)
        {
            // 资源管理器重启时任务栏被销毁，作为它的附属窗口我们也会被一起销毁，这里重建
            CreateHandle();
            Native.ShowWindow(Handle, 4 /*SW_SHOWNOACTIVATE*/);
            topmostApplied = false;
            redraw = true;
        }
        IntPtr tb = Native.FindWindow("Shell_TrayWnd", null);
        Native.RECT r = default(Native.RECT);
        bool haveTb = tb != IntPtr.Zero && Native.GetWindowRect(tb, out r);
        Rectangle scr = Screen.PrimaryScreen.Bounds;

        // 全屏判断要持续 0.8 秒才隐藏：切换程序的瞬间常有全屏尺寸的窗口短暂成为前台，立即隐藏会闪一下
        if (St.HideFullscreen && IsTopmostWanted && ForegroundIsFullscreen(tb, scr))
        {
            if (fullscreenSince == DateTime.MinValue) fullscreenSince = DateTime.UtcNow;
        }
        else fullscreenSince = DateTime.MinValue;
        bool hide = fullscreenSince != DateTime.MinValue && (DateTime.UtcNow - fullscreenSince).TotalMilliseconds >= 800;

        Rectangle want;
        if (St.Dock)
        {
            if (!haveTb) return;
            int tbH = r.Bottom - r.Top;
            if (r.Top >= scr.Bottom - 4 || tbH < 10) hide = true; // 任务栏自动隐藏中
            int h = Math.Min(tbH - S(4), Math.Max(tbH - S(10), layoutH));
            if (St.OffsetX < 0) St.OffsetX = S(8);
            St.OffsetX = Math.Max(0, Math.Min(St.OffsetX, (r.Right - r.Left) - layoutW));
            want = new Rectangle(r.Left + St.OffsetX, r.Top + (tbH - h) / 2, layoutW, h);
        }
        else
        {
            var vs = SystemInformation.VirtualScreen;
            St.PosX = Math.Max(vs.Left, Math.Min(St.PosX, vs.Right - layoutW));
            St.PosY = Math.Max(vs.Top, Math.Min(St.PosY, vs.Bottom - layoutH));
            want = new Rectangle(St.PosX, St.PosY, layoutW, layoutH);
        }

        // 置顶时让任务栏成为我们的所有者：任务栏被点击提到最前时，系统会把我们一起带上来，不会被它盖住
        IntPtr owner = IsTopmostWanted && haveTb ? tb : IntPtr.Zero;
        if (Native.GetOwner(Handle) != owner) Native.SetOwner(Handle, owner);

        if (hide)
        {
            if (Visible) Hide();
            return;
        }
        if (redraw || want.Size != drawnSize) Draw(want);
        else if (want.Location != Location)
            Native.SetWindowPos(Handle, IntPtr.Zero, want.X, want.Y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        if (!Visible) Show();
        if (IsTopmostWanted && !topmostApplied)
        {
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
            topmostApplied = true;
        }
    }

    static readonly string[] ShellProcesses =
    {
        "explorer", "textinputhost", "shellexperiencehost", "startmenuexperiencehost",
        "searchhost", "searchapp", "lockapp", "shellhost", "applicationframehost"
    };
    readonly Dictionary<int, string> procNames = new Dictionary<int, string>();

    bool ForegroundIsFullscreen(IntPtr tb, Rectangle scr)
    {
        IntPtr fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero || fg == Handle || fg == tb) return false;
        Native.RECT r;
        Native.GetWindowRect(fg, out r);
        if (!(r.Left <= scr.Left && r.Top <= scr.Top && r.Right >= scr.Right && r.Bottom >= scr.Bottom)) return false;
        var sb = new StringBuilder(32);
        Native.GetClassName(fg, sb, 32);
        string c = sb.ToString();
        if (c == "Progman" || c == "WorkerW") return false; // 桌面
        // 系统外壳（输入法、开始菜单、搜索等）有全屏尺寸的透明窗口，它们不算全屏程序
        int pid;
        Native.GetWindowThreadProcessId(fg, out pid);
        string name;
        if (!procNames.TryGetValue(pid, out name))
        {
            try { using (var p = Process.GetProcessById(pid)) name = p.ProcessName.ToLowerInvariant(); }
            catch { name = ""; }
            if (procNames.Count > 100) procNames.Clear();
            procNames[pid] = name;
        }
        return Array.IndexOf(ShellProcesses, name) < 0;
    }

    // ───── 绘制（逐像素透明，背景和文字的透明度分开控制） ─────
    void Draw(Rectangle at)
    {
        if (quotes == null || at.Width < 2 || at.Height < 2) return;
        using (var bmp = Render(at.Width, at.Height))
        {
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            IntPtr mem = Native.CreateCompatibleDC(screen);
            IntPtr hb = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = Native.SelectObject(mem, hb);
            try
            {
                var size = new Native.SZ { W = at.Width, H = at.Height };
                var src = new Native.PT();
                var dst = new Native.PT { X = at.X, Y = at.Y };
                var blend = new Native.BLEND { Op = 0, Flags = 0, Alpha = 255, Format = 1 /*AC_SRC_ALPHA*/ };
                Native.UpdateLayeredWindow(Handle, screen, ref dst, ref size, mem, ref src, 0, ref blend, 2 /*ULW_ALPHA*/);
                drawnSize = at.Size;
            }
            finally
            {
                Native.SelectObject(mem, old);
                Native.DeleteObject(hb);
                Native.DeleteDC(mem);
                Native.ReleaseDC(IntPtr.Zero, screen);
            }
        }
    }

    // 给设置窗口的预览用：返回小窗当前样子的一张图（调用方负责释放）
    public Bitmap Snapshot()
    {
        if (quotes == null || layoutW == 0) return null;
        int h = St.Dock && drawnSize.Height > 1 ? drawnSize.Height : layoutH;
        return Render(layoutW, h);
    }

    Bitmap Render(int w, int h)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            int bgA = St.BgOpacity * 255 / 100;
            if (!St.Locked && bgA < 1) bgA = 1; // 完全透明的像素点不到，留 1 让小窗还能被拖动/右键
            using (var path = UI.Round(new RectangleF(0.5f, 0.5f, w - 1, h - 1), 6 * Dpi))
            {
                using (var br = new SolidBrush(Color.FromArgb(bgA, Color.FromArgb(St.BgColor)))) g.FillPath(br, path);
                if (bgA > 10)
                    using (var pen = new Pen(Color.FromArgb(bgA * 28 / 255, 255, 255, 255))) g.DrawPath(pen, path);
            }

            int ta = Math.Max(10, St.TextOpacity) * 255 / 100;
            Color textC = Color.FromArgb(ta, Color.FromArgb(St.TextColor));
            float pad = 8 * Dpi;
            float y0 = (h - labelH - priceH) / 2f;
            var fmt = StringFormat.GenericTypographic;
            float x = 0;
            using (var textBr = new SolidBrush(textC))
            using (var sep = new Pen(Color.FromArgb(ta * 50 / 255, Color.FromArgb(St.TextColor)), Math.Max(1f, Dpi)))
                for (int i = 0; i < quotes.Length; i++)
                {
                    var q = quotes[i];
                    float cw = i < cellWs.Length ? cellWs[i] : 0;
                    // 文字颜色：币种名和价格；涨跌幅颜色只跟随红涨绿跌 / 绿涨红跌
                    g.DrawString(q.Base, labelFont, textBr, x + pad, y0, fmt);
                    if (q.Tried && q.Error != Err.None)
                        DrawWarning(g, x + cw - pad - labelH, y0 + labelH * 0.08f, labelH * 0.9f, ta);
                    else if (q.HasData)
                        using (var trendBr = new SolidBrush(Color.FromArgb(ta, (q.Change >= 0) != St.RedUp ? Green : Red)))
                        {
                            string pct = Market.FormatPct(q.Change);
                            g.DrawString(pct, labelFont, trendBr, x + cw - pad - Measure(g, pct, labelFont), y0, fmt);
                        }
                    using (var dim = new SolidBrush(Color.FromArgb(ta, Gray)))
                        g.DrawString(q.Price, priceFont, q.Ok ? textBr : dim, x + (cw - Measure(g, q.Price, priceFont)) / 2f, y0 + labelH, fmt);
                    if (i > 0) g.DrawLine(sep, x, h * 0.22f, x, h * 0.78f);
                    x += cw;
                }
        }
        return bmp;
    }

    // 出错的格子在涨跌幅位置画一个琥珀色警告三角（悬停可看原因）
    static void DrawWarning(Graphics g, float x, float y, float s, int alpha)
    {
        var tri = new[] { new PointF(x + s / 2, y), new PointF(x + s, y + s * 0.9f), new PointF(x, y + s * 0.9f) };
        using (var b = new SolidBrush(Color.FromArgb(alpha, 251, 191, 36))) g.FillPolygon(b, tri);
        using (var p = new Pen(Color.FromArgb(alpha, 40, 30, 0), Math.Max(1.2f, s * 0.12f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(p, x + s / 2, y + s * 0.3f, x + s / 2, y + s * 0.56f);
            g.DrawLine(p, x + s / 2, y + s * 0.72f, x + s / 2, y + s * 0.73f);
        }
    }

    static Icon MakeIcon()
    {
        using (var b = new Bitmap(32, 32))
        {
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var br = new SolidBrush(Color.FromArgb(34, 197, 94))) g.FillEllipse(br, 1, 1, 30, 30);
                using (var p = new Pen(Color.FromArgb(5, 46, 22), 3.5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLines(p, new[] { new Point(7, 21), new Point(13, 14), new Point(18, 18), new Point(25, 10) });
            }
            return Icon.FromHandle(b.GetHicon());
        }
    }

    // ───── 鼠标：拖动 / 双击打开设置（固定后鼠标穿透，这些都不会触发） ─────
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        dragging = true; moved = false;
        dragStart = Cursor.Position;
        dragOffX = St.OffsetX; dragPosX = Left; dragPosY = Top;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging) return;
        int dx = Cursor.Position.X - dragStart.X, dy = Cursor.Position.Y - dragStart.Y;
        if (Math.Abs(dx) > 3 || Math.Abs(dy) > 3) moved = true;
        if (!moved) return;
        if (St.Dock) St.OffsetX = dragOffX + dx;
        else { St.PosX = dragPosX + dx; St.PosY = dragPosY + dy; }
        Place(false);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (dragging && moved) St.Save();
        dragging = false;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left) OpenSettings(null);
    }
}

static class Program
{
    const string MutexName = "TaskbarTicker_SingleInstance";

    [STAThread]
    static void Main(string[] args)
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
        int st = Array.IndexOf(args, "--selftest");
        if (st >= 0 && st + 1 < args.Length) { L.Set("zh"); Market.SelfTest(args[st + 1]); return; }

        bool restart = args.Contains("--restart"), openSettings = args.Contains("--settings");
        Mutex mutex;
        try { mutex = new Mutex(false, MutexName); }
        catch (UnauthorizedAccessException) { SignalRunning(); return; } // 已有一个以管理员身份运行的实例

        bool owned;
        try { owned = mutex.WaitOne(restart ? 10000 : 0); } // 以管理员重启时，等旧实例退出
        catch (AbandonedMutexException) { owned = true; }
        if (!owned) { SignalRunning(); mutex.Dispose(); return; }

        try
        {
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var form = new TickerForm(Settings.Load(), openSettings);
            form.Show();
            // 不把小窗当主窗体：它万一被系统销毁（资源管理器重启），程序也不会跟着退出
            Application.Run(new ApplicationContext());
        }
        finally
        {
            mutex.ReleaseMutex();
            mutex.Dispose();
        }
    }

    // 已经在运行：让正在运行的那个打开设置窗口
    static void SignalRunning()
    {
        IntPtr running = Native.FindWindow(null, TickerForm.MainTitle);
        if (running == IntPtr.Zero) return;
        Native.AllowSetForegroundWindow(-1);
        Native.PostMessage(running, Native.ShowSettingsMsg, IntPtr.Zero, IntPtr.Zero);
    }
}
