// 界面文案：中文 / 日本語 / English
using System.Collections.Generic;
using System.Globalization;

static class L
{
    // 文案表的列顺序：中文 / 日本語 / English
    public static readonly string[] Codes = { "zh", "ja", "en" };
    // 设置窗口里语言按钮的显示顺序
    public static readonly string[] MenuCodes = { "en", "zh", "ja" };
    public static readonly string[] MenuNames = { "EN", "中文", "日本語" };
    public static int Idx;

    public static string Current { get { return Codes[Idx]; } }

    // "" = 跟随 Windows 显示语言：中文（简体、繁体都显示简体）、日语，其他语言一律英文
    public static void Set(string lang)
    {
        int i = System.Array.IndexOf(Codes, lang);
        if (i < 0)
        {
            string sys = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            i = sys == "zh" ? 0 : sys == "ja" ? 1 : 2;
        }
        Idx = i;
    }

    public static string UiFamily { get { return Idx == 1 ? "Yu Gothic UI" : Idx == 2 ? "Segoe UI" : "Microsoft YaHei UI"; } }

    public static string T(string key)
    {
        string[] v;
        return M.TryGetValue(key, out v) ? v[Idx] : key;
    }

    public static string F(string key, params object[] args) { return string.Format(T(key), args); }

    public static string[] List(string key) { return T(key).Split('|'); }

    static readonly Dictionary<string, string[]> M = new Dictionary<string, string[]>
    {
        { "app",          new[] { "TickBar", "TickBar", "TickBar" } },
        { "settingsTitle",new[] { "TickBar · 设置", "TickBar · 設定", "TickBar · Settings" } },
        { "partial",      new[] { "部分异常", "一部エラー", "Issues" } },
        { "restricted",   new[] { "地区受限", "地域制限", "Restricted" } },
        { "subtitle",     new[] { "交易所实时价格，常驻任务栏", "取引所のリアルタイム価格をタスクバーに", "Live exchange prices on your taskbar" } },
        { "live",         new[] { "运行中", "稼働中", "Live" } },
        { "offline",      new[] { "连接失败", "接続エラー", "Offline" } },
        { "loading",      new[] { "加载中…", "読み込み中…", "Loading…" } },
        { "preview",      new[] { "实时预览", "ライブプレビュー", "Live preview" } },
        { "credit",       new[] { "由 shigure230 制作", "制作：shigure230", "Made by shigure230" } },
        { "themeTip",     new[] { "切换深色 / 浅色", "ダーク / ライト切替", "Toggle dark / light" } },

        { "navData",      new[] { "行情数据", "相場データ", "Market data" } },
        { "navLook",      new[] { "外观", "外観", "Appearance" } },
        { "navBehavior",  new[] { "行为", "動作", "Behavior" } },
        { "navStatus",    new[] { "状态", "ステータス", "Status" } },

        // 状态页
        { "statusTitle",  new[] { "交易所连接状态", "取引所への接続状態", "Exchange connectivity" } },
        { "statusHint",   new[] { "用每家交易所的行情接口测试能否连通，以及响应延迟", "各取引所の相場 API で接続可否と応答時間を確認します", "Checks each exchange's market-data API for reachability and response time" } },
        { "colExchange",  new[] { "交易所", "取引所", "Exchange" } },
        { "colStatus",    new[] { "状态", "状態", "Status" } },
        { "colLatency",   new[] { "延迟", "遅延", "Latency" } },
        { "inUse",        new[] { "当前", "使用中", "in use" } },
        { "stIdle",       new[] { "未检测", "未確認", "Not checked" } },
        { "stChecking",   new[] { "检测中…", "確認中…", "Checking…" } },
        { "stOk",         new[] { "正常", "正常", "OK" } },
        { "stRestricted", new[] { "地区受限", "地域制限", "Restricted" } },
        { "stNetwork",    new[] { "无法连接", "接続不可", "Unreachable" } },
        { "stRate",       new[] { "请求受限", "リクエスト制限", "Rate limited" } },
        { "stServer",     new[] { "服务器错误", "サーバーエラー", "Server error" } },
        { "stNoData",     new[] { "无数据", "データなし", "No data" } },
        { "recheck",      new[] { "重新检测", "再チェック", "Check again" } },
        { "checkedAt",    new[] { "检测于 {0} · 悬停状态可看详情", "{0} に確認 · 状態にマウスを重ねると詳細", "Checked at {0} · hover a status for details" } },

        // 行情数据
        { "source",       new[] { "数据来源", "データソース", "Source" } },
        { "pairs",        new[] { "币对", "銘柄", "Pairs" } },
        { "pairInput",    new[] { "输入币种，如 BTC，回车添加", "銘柄を入力（例：BTC）して Enter", "Type a symbol like BTC, press Enter" } },
        { "pairHint",     new[] { "按住币对可拖动排序，点「合约 / 现货」切换", "長押しでドラッグして並べ替え、「先物 / 現物」で切替", "Hold a pair to drag it; click Perp / Spot to switch" } },
        { "pairEmpty",    new[] { "还没有币对：在上方输入 BTC 并按回车", "銘柄がありません。上に BTC と入力して Enter", "No pairs yet. Type BTC above and press Enter" } },
        { "pairFull",     new[] { "最多 10 个币对，先删掉一个再添加", "最大 10 銘柄です。先に 1 つ削除してください", "Up to 10 pairs. Remove one first" } },
        { "pairDup",      new[] { "{0} 已经在列表里", "{0} は既にあります", "{0} is already in the list" } },
        { "pairBad",      new[] { "无法识别这个代码，只能包含字母和数字", "認識できません。英数字のみ使えます", "Not a valid symbol. Use letters and digits only" } },
        { "perp",         new[] { "合约", "先物", "Perp" } },
        { "spot",         new[] { "现货", "現物", "Spot" } },
        { "spotOnly",     new[] { "{0} 只提供现货价格（USDC），已统一按现货显示", "{0} は現物（USDC）のみ対応のため、すべて現物で表示", "{0} only offers spot (USDC); all pairs show spot" } },
        { "period",       new[] { "涨跌周期", "騰落期間", "Period" } },
        { "periods",      new[] { "日线|4H|1H|30分|15分", "日足|4H|1H|30分|15分", "1D|4H|1H|30m|15m" } },
        { "periodsLong",  new[] { "日线|4 小时|1 小时|30 分钟|15 分钟", "日足|4 時間|1 時間|30 分|15 分", "1 day|4 hours|1 hour|30 min|15 min" } },
        { "periodHint",   new[] { "对比当前这根 K 线的开盘价（= 上一根收盘价）；日线在 UTC 0 点切日",
                                  "現在の足の始値（= 前の足の終値）と比較。日足は UTC 0 時に切り替わります",
                                  "Compared with the current candle's open (= previous close). Daily candles roll over at 00:00 UTC." } },
        { "refresh",      new[] { "刷新间隔", "更新間隔", "Refresh" } },
        { "seconds",      new[] { "{0} 秒", "{0} 秒", "{0} s" } },

        // 外观
        { "colors",       new[] { "涨跌配色", "騰落の配色", "Up / down" } },
        { "colorModes",   new[] { "绿涨红跌|红涨绿跌", "緑が上昇|赤が上昇", "Green up|Red up" } },
        { "textColor",    new[] { "文字颜色", "文字色", "Text color" } },
        { "textColorHint",new[] { "用于币种名和价格；涨跌幅颜色由「涨跌配色」决定", "銘柄名と価格に適用。騰落率の色は「騰落の配色」で決まります", "Applies to symbol and price; the change % follows Up / down" } },
        { "fontSize",     new[] { "字体大小", "文字サイズ", "Font size" } },
        { "fontWeight",   new[] { "字体粗细", "文字の太さ", "Font weight" } },
        { "weights",      new[] { "细|常规|中粗|粗", "細|標準|中太|太", "Light|Regular|Semibold|Bold" } },
        { "textOpacity",  new[] { "文字不透明度", "文字不透明度", "Text opacity" } },
        { "bgColor",      new[] { "背景颜色", "背景色", "Background" } },
        { "bgOpacity",    new[] { "背景不透明度", "背景不透明度", "BG opacity" } },
        { "resetLook",    new[] { "恢复默认外观", "外観を初期化", "Reset appearance" } },

        // 行为
        { "dock",         new[] { "停靠在任务栏", "タスクバーに配置", "Dock to taskbar" } },
        { "dockDesc",     new[] { "贴在任务栏上，只能左右拖动", "タスクバー上に表示し、左右にのみ移動", "Sits on the taskbar, drag left or right" } },
        { "top",          new[] { "始终置顶", "常に最前面", "Always on top" } },
        { "topDesc",      new[] { "悬浮时保持在所有窗口之上", "フローティング時に常に最前面", "Stay above other windows while floating" } },
        { "topDescDocked",new[] { "停靠任务栏时自动置顶", "タスクバー配置中は自動で最前面", "Always on while docked" } },
        { "hideFs",       new[] { "全屏视频 / 游戏时隐藏", "全画面の動画・ゲーム中は隠す", "Hide during fullscreen video / games" } },
        { "hideFsDesc",   new[] { "开启后，有全屏程序在前台时自动隐藏小窗，退出全屏后恢复", "全画面アプリが前面にある間はバーを隠し、終了すると戻します", "Hides the strip while a fullscreen app is in front, shows it again afterwards" } },
        { "lock",         new[] { "固定（防误触）", "ロック（誤操作防止）", "Lock (click-through)" } },
        { "lockDesc",     new[] { "锁住位置，鼠标点击直接穿透", "位置を固定し、クリックを透過", "Freeze position, clicks pass through" } },
        { "autostart",    new[] { "开机自启", "自動起動", "Start with Windows" } },
        { "autoDescAdmin",new[] { "登录时通过计划任务以最高权限启动", "ログオン時にタスク スケジューラで最高権限で起動", "Runs at logon via Task Scheduler, highest privileges" } },
        { "autoDescUser", new[] { "需要管理员权限，请先以管理员身份重启", "管理者権限が必要です（管理者として再起動）", "Needs admin rights. Restart as administrator first" } },
        { "admin",        new[] { "管理员权限", "管理者権限", "Administrator" } },
        { "notAdmin",     new[] { "普通权限", "標準権限", "Standard user" } },
        { "restartAdmin", new[] { "以管理员身份重启", "管理者として再起動", "Restart as admin" } },
        { "lockHint",     new[] { "固定后小窗点不到：双击托盘图标，或再次运行程序，即可打开本窗口",
                                  "ロック中は小窓をクリックできません。トレイアイコンをダブルクリックするか、もう一度起動すると設定が開きます",
                                  "While locked, double-click the tray icon or run the app again to open this window." } },
        { "autoFail",     new[] { "开机自启设置失败：", "自動起動の設定に失敗しました：", "Couldn't change startup: " } },
        { "resetPos",     new[] { "位置复位", "位置をリセット", "Reset position" } },

        // 底部 / 菜单
        { "refreshNow",   new[] { "立即刷新", "今すぐ更新", "Refresh now" } },
        { "quit",         new[] { "退出程序", "終了", "Quit" } },
        { "done",         new[] { "完成", "閉じる", "Done" } },
        { "menuSettings", new[] { "设置…", "設定…", "Settings…" } },
        { "menuLock",     new[] { "固定（防误触）", "ロック（誤操作防止）", "Lock (click-through)" } },
        { "menuExit",     new[] { "退出", "終了", "Exit" } },

        // 提示与错误
        { "tipHelp",      new[] { "双击打开设置 · 按住拖动", "ダブルクリックで設定 · ドラッグで移動", "Double-click for settings · drag to move" } },
        { "timeout",      new[] { "请求超时", "タイムアウト", "timed out" } },
        { "errNotListed", new[] { "{0} 上没有 {1} 的{2}交易对", "{0} に {1} の{2}銘柄はありません", "{0} has no {2} market for {1}" } },
        { "errRestricted",new[] { "{0} 拒绝了当前网络的访问（HTTP {1}），可能是所在地区受限，可换数据来源或网络",
                                  "{0} が現在のネットワークからのアクセスを拒否しました（HTTP {1}）。地域制限の可能性があります",
                                  "{0} refused this network (HTTP {1}). Your region may be restricted; try another source or network" } },
        { "errNetwork",   new[] { "无法连接 {0} API（{1}），请检查网络，或该交易所在当前地区被屏蔽",
                                  "{0} API に接続できません（{1}）。ネットワーク、または地域による遮断を確認してください",
                                  "Can't reach the {0} API ({1}). Check your network, or the exchange may be blocked in your region" } },
        { "errRate",      new[] { "{0} 提示请求过于频繁（HTTP {1}），请调大刷新间隔", "{0} のリクエスト制限に達しました（HTTP {1}）。更新間隔を長くしてください", "{0} is rate-limiting requests (HTTP {1}); raise the refresh interval" } },
        { "errServer",    new[] { "{0} 服务器暂时出错（HTTP {1}）", "{0} のサーバーで一時的なエラー（HTTP {1}）", "{0} server error (HTTP {1})" } },
        { "alerts",       new[] { "错误提醒", "エラー通知", "Error alerts" } },
        { "alertsDesc",   new[] { "币对不存在、地区受限或连不上交易所时弹出系统通知", "銘柄がない・地域制限・接続不可のときに通知", "Notify when a pair is missing, the region is blocked or the exchange is unreachable" } },
    };
}
