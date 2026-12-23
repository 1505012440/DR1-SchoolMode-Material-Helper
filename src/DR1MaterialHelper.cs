using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("DR1 School Mode Material Helper")]
[assembly: AssemblyDescription("学院模式材料助手 · by Sgwr9")]
[assembly: AssemblyCompany("Sgwr9")]
[assembly: AssemblyProduct("DR1 School Mode Material Helper")]
[assembly: AssemblyCopyright("Copyright © 2026 Sgwr9")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]

namespace Dr1MaterialHelper
{
    internal static class Loc
    {
        public static bool English = false;
        public static string T(string zh, string en) { return English ? en : zh; }
    }

    internal sealed class Item
    {
        public readonly string Label;
        public readonly uint Rva;
        public readonly byte Target;
        public readonly byte MaxValue;
        public readonly int Group; // 0 = raw material, 1 = processed material, 2 = consumable, 3 = tool
        public int Current;
        public bool Processed { get { return Group == 1; } }
        public bool IsMaterial { get { return Group <= 1; } }
        public string CategoryName
        {
            get
            {
                if (Group == 0) return Loc.T("采集物", "Raw");
                if (Group == 1) return Loc.T("加工品", "Processed");
                if (Group == 2) return Loc.T("消耗品", "Consumable");
                return Loc.T("工具", "Tool");
            }
        }
        public string DisplayName
        {
            get
            {
                if (!Loc.English) return Label;
                int split = Label.IndexOf(" · ", StringComparison.Ordinal);
                return split >= 0 ? Label.Substring(split + 3) : Label;
            }
        }
        public Item(string label, uint rva, int target, bool processed)
        {
            Label = label; Rva = rva; Target = (byte)target; Group = processed ? 1 : 0; MaxValue = 99; Current = -1;
        }
        public Item(string label, uint rva, int maxValue, int group)
        {
            Label = label; Rva = rva; Target = 0; Group = group; MaxValue = (byte)maxValue; Current = -1;
        }
    }

    internal sealed class Change
    {
        public readonly Item Item;
        public readonly byte Original;
        public Change(Item item, byte original) { Item = item; Original = original; }
    }

    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public struct ProcessEntry
        {
            public uint Size; public uint Usage; public uint ProcessId;
            public IntPtr DefaultHeapId; public uint ModuleId; public uint Threads;
            public uint ParentProcessId; public int BasePriority; public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string ExeFile;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public struct ModuleEntry
        {
            public uint Size; public uint ModuleId; public uint ProcessId;
            public uint GlobalUsage; public uint ProcessUsage;
            public IntPtr BaseAddress; public uint BaseSize; public IntPtr ModuleHandle;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string ModuleName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string ExePath;
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool Process32First(IntPtr snapshot, ref ProcessEntry entry);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool Process32Next(IntPtr snapshot, ref ProcessEntry entry);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool Module32First(IntPtr snapshot, ref ModuleEntry entry);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool Module32Next(IntPtr snapshot, ref ModuleEntry entry);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
        [DllImport("psapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumProcessModules(IntPtr process, [Out] IntPtr[] modules, uint bytes, out uint needed);
        public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int count);
        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ReadProcessMemory(IntPtr process, IntPtr address, byte[] buffer, IntPtr size, out IntPtr read);
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WriteProcessMemory(IntPtr process, IntPtr address, byte[] buffer, IntPtr size, out IntPtr written);
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr handle);
    }

    internal sealed class GameMemory : IDisposable
    {
        public static int PreferredPid = 0;
        private const uint PROCESS_VM_OPERATION = 0x0008;
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint PROCESS_VM_WRITE = 0x0020;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private IntPtr handle = IntPtr.Zero;
        private long baseAddress;
        public int Pid { get; private set; }

        // Offsets are relative to the DR1_us.exe module base for this Steam build.
        public const uint DayRva = 0x2E45B8;
        public const uint TicketRva = 0x2E45B9;
        public const uint DaysLeftRva = 0x2E45BA;
        public const uint CleanlinessRva = 0x2E45BC;
        public const uint HpRva = 0x2E4597;

        public void Connect()
        {
            if (handle != IntPtr.Zero) return;
            int foundPid = 0;
            // Preferred: resolve the PID straight from the game's visible top-level window.
            // This works even when process enumeration is filtered or a launcher is involved.
            try
            {
                Native.EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
                {
                    if (!Native.IsWindowVisible(hwnd)) return true;
                    StringBuilder title = new StringBuilder(256);
                    Native.GetWindowText(hwnd, title, title.Capacity);
                    if (title.ToString().IndexOf("Danganronpa", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        uint owner;
                        Native.GetWindowThreadProcessId(hwnd, out owner);
                        if (owner != 0) { foundPid = (int)owner; return false; }
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch { foundPid = 0; }
            // Fallback: process snapshot.
            if (foundPid == 0)
            {
                IntPtr snapshot = Native.CreateToolhelp32Snapshot(0x00000002, 0);
                if (snapshot != new IntPtr(-1) && snapshot != IntPtr.Zero)
                {
                    try
                    {
                        Native.ProcessEntry entry = new Native.ProcessEntry();
                        entry.Size = (uint)Marshal.SizeOf(typeof(Native.ProcessEntry));
                        if (Native.Process32First(snapshot, ref entry))
                        {
                            do
                            {
                                if (string.Equals(entry.ExeFile, "DR1_us.exe", StringComparison.OrdinalIgnoreCase)) { foundPid = (int)entry.ProcessId; break; }
                            } while (Native.Process32Next(snapshot, ref entry));
                        }
                    }
                    finally { Native.CloseHandle(snapshot); }
                }
            }
            if (PreferredPid != 0)
            {
                // Diagnostic/manual override; normal desktop launches discover the PID above.
                foundPid = PreferredPid;
            }
            if (foundPid == 0)
            {
                // Optional pinned PID for restricted launch contexts where process enumeration is filtered.
                try
                {
                    string pinFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "game_pid.txt");
                    if (File.Exists(pinFile)) int.TryParse(File.ReadAllText(pinFile).Trim(), out foundPid);
                }
                catch { foundPid = 0; }
            }
            if (foundPid == 0) throw new InvalidOperationException(Loc.T("未检测到 DR1_us.exe，请先启动游戏。", "DR1_us.exe was not found. Please start the game first."));
            IntPtr h = Native.OpenProcess(PROCESS_VM_OPERATION | PROCESS_VM_READ | PROCESS_VM_WRITE | PROCESS_QUERY_INFORMATION, false, foundPid);
            if (h == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                throw new InvalidOperationException(Loc.T("无法打开游戏进程（Win32 错误 " + err + "）。如果游戏以管理员身份运行，请也用管理员身份启动本助手。", "Could not open the game process (Win32 error " + err + "). If the game is running as administrator, start this helper as administrator too."));
            }
            long baseAddr = 0;
            try
            {
                IntPtr[] modules = new IntPtr[256]; uint needed = 0;
                if (Native.EnumProcessModules(h, modules, (uint)(IntPtr.Size * modules.Length), out needed) && needed >= (uint)IntPtr.Size)
                    baseAddr = modules[0].ToInt64();
            }
            catch { }
            if (baseAddr == 0) { Native.CloseHandle(h); throw new InvalidOperationException(Loc.T("无法读取游戏模块基址（Win32 错误 " + Marshal.GetLastWin32Error() + "）。", "Could not read the game module base (Win32 error " + Marshal.GetLastWin32Error() + ").")); }
            handle = h; baseAddress = baseAddr; Pid = foundPid;
            try
            {
                int day = ReadRva(DayRva), clean = ReadRva(CleanlinessRva), daytime = ReadRva(DaysLeftRva + 1);
                if (day < 1 || day > 50 || clean > 100 || daytime < 1 || daytime > 3)
                    throw new InvalidOperationException(Loc.T("游戏内存布局与预期不一致，已停止以免写错位置。", "The game memory layout did not match; stopped before writing to a wrong address."));
                for (uint i = 0; i < 15; i++) if (ReadRva(HpRva + i) > 100) throw new InvalidOperationException(Loc.T("角色体力校验失败。", "Character HP validation failed."));
            }
            catch
            {
                Dispose();
                throw new InvalidOperationException(Loc.T("当前游戏版本或模式与预期不一致。请确认已进入学院模式，且是同一 Steam 版本。", "The game version or mode did not match. Make sure you are in School Mode on the supported Steam PC build."));
            }
        }

        public bool Alive
        {
            get
            {
                if (handle == IntPtr.Zero) return false;
                return Native.WaitForSingleObject(handle, 0) == 0x102; // WAIT_TIMEOUT means still running.
            }
        }

        public byte ReadRva(uint rva)
        {
            if (handle == IntPtr.Zero) throw new InvalidOperationException(Loc.T("尚未连接游戏。", "Not connected to the game."));
            byte[] buf = new byte[1]; IntPtr got;
            if (!Native.ReadProcessMemory(handle, new IntPtr(baseAddress + rva), buf, new IntPtr(1), out got) || got.ToInt64() != 1)
                throw new InvalidOperationException(Loc.T("读取游戏内存失败（Win32 错误 " + Marshal.GetLastWin32Error() + "）。", "Failed to read game memory (Win32 error " + Marshal.GetLastWin32Error() + ")."));
            return buf[0];
        }

        public void WriteRva(uint rva, byte value)
        {
            if (handle == IntPtr.Zero) throw new InvalidOperationException(Loc.T("尚未连接游戏。", "Not connected to the game."));
            byte[] buf = new byte[] { value }; IntPtr written;
            if (!Native.WriteProcessMemory(handle, new IntPtr(baseAddress + rva), buf, new IntPtr(1), out written) || written.ToInt64() != 1)
                throw new InvalidOperationException(Loc.T("写入游戏内存失败（Win32 错误 " + Marshal.GetLastWin32Error() + "）。", "Failed to write game memory (Win32 error " + Marshal.GetLastWin32Error() + ")."));
            if (ReadRva(rva) != value) throw new InvalidOperationException(Loc.T("写入后校验不一致，已停止操作。", "Read-back verification failed; the operation was stopped."));
        }

        public void Dispose()
        {
            if (handle != IntPtr.Zero) { Native.CloseHandle(handle); handle = IntPtr.Zero; }
            Pid = 0;
        }
    }

    internal static class Catalog
    {
        public static readonly Item[] Items = new Item[]
        {
            new Item("大理石 · Marble Slab", 0x2E44DAu, 16, false),
            new Item("铝罐 · Aluminum Can", 0x2E44E7u, 48, false),
            new Item("雕刻刀 · Chisel", 0x2E44D8u, 37, false),
            new Item("螺丝 · Bag of Screws", 0x2E44E4u, 92, false),
            new Item("扳手 · Wrench", 0x2E44E6u, 47, false),
            new Item("足球 · Soccer Ball", 0x2E44DBu, 15, false),
            new Item("笔记本 · Notebook", 0x2E44CBu, 76, false),
            new Item("编程书 · Programming Textbook", 0x2E44CFu, 108, false),
            new Item("抹布 · Dustcloth", 0x2E44E8u, 5, false),
            new Item("螺丝刀 · Screwdriver", 0x2E44E5u, 13, false),
            new Item("小灯泡 · Small Light Bulb", 0x2E44D1u, 30, false),
            new Item("参考书 · Reference Book", 0x2E44CCu, 35, false),
            new Item("集成电路 · Integrated Circuit", 0x2E44D2u, 81, false),
            new Item("铁板 · Metal Plate", 0x2E44E3u, 72, false),
            new Item("铃鼓 · Tambourine", 0x2E44D9u, 41, false),
            new Item("厚纸箱 · Cardboard", 0x2E44D4u, 120, false),
            new Item("树枝 · Tree Branch", 0x2E44E9u, 120, false),
            new Item("酒精灯 · Bunsen Burner", 0x2E44D0u, 45, false),
            new Item("食虫植物 · Venus Flytrap", 0x2E44F5u, 2, false),
            new Item("肠胃药 · Digestive Medicine", 0x2E44DEu, 5, false),
            new Item("菜刀 · Kitchen Knife", 0x2E44EBu, 10, false),
            new Item("食谱 · Recipe Book", 0x2E44CEu, 20, false),
            new Item("注射器 · Syringe", 0x2E44E0u, 60, false),
            new Item("乐谱 · Music Score", 0x2E44D7u, 80, false),
            new Item("弹珠 · Sack of Marbles", 0x2E44D3u, 40, false),
            new Item("水彩颜料 · Watercolor Paints", 0x2E44D6u, 140, false),
            new Item("绷带 · Bandage", 0x2E44DCu, 5, false),
            new Item("荧光笔 · Penlight", 0x2E44EDu, 2, false),
            new Item("梯子 · Stepladder", 0x2E44DDu, 5, false),
            new Item("黑白熊画集 · Monokuma Photo Album", 0x2E44F0u, 1, false),
            new Item("钢板 · Iron Plate", 0x2E44F4u, 5, false),
            new Item("科幻小说 · Sci-Fi Novel", 0x2E44CAu, 30, false),
            new Item("希腊雕刻 · Greek Statue", 0x2E4542u, 16, true),
            new Item("马达 · Motor", 0x2E4548u, 15, true),
            new Item("二进制九九表 · Binary Converter", 0x2E453Fu, 38, true),
            new Item("圆周率计算器 · Pi Calculator", 0x2E453Eu, 15, true),
            new Item("IC芯片 · Micro Chip", 0x2E4541u, 45, true),
            new Item("焊接机 · Welder", 0x2E4546u, 31, true),
            new Item("不锈钢 · Stainless Steel Sheeting", 0x2E4543u, 40, true),
            new Item("燃气炉 · Gas Burner", 0x2E4545u, 40, true),
            new Item("秘密诗集 · Secret Book of Poems", 0x2E453Du, 40, true),
            new Item("油漆 · Paint", 0x2E4547u, 70, true),
            new Item("电锯 · Power Saw", 0x2E4544u, 10, true),
            new Item("程序代码 · Program Code", 0x2E4540u, 20, true),
            new Item("数码相机 · Digital Camera", 0x2E44CDu, 99, 0),
            new Item("美工刀 · Boxcutter", 0x2E44D5u, 99, 0),
            new Item("秒表 · Stopwatch", 0x2E44DFu, 99, 0),
            new Item("牛奶 · Milk", 0x2E44E1u, 99, 0),
            new Item("热狗面包 · Hot Dog Bun", 0x2E44E2u, 99, 0),
            new Item("橡胶管 · Rubber Hose", 0x2E44EAu, 99, 0),
            new Item("银汤匙 · Silver Spoon", 0x2E44ECu, 99, 0),
            new Item("三角尺 · Triangle Ruler", 0x2E44EEu, 99, 0),
            new Item("电子表 · Electronic Table", 0x2E44EFu, 99, 0),
            new Item("油画颜料 · Oil Paints", 0x2E44F1u, 99, 0),
            new Item("消毒水 · Antiseptic Solution", 0x2E44F2u, 99, 0),
            new Item("哨子 · Whistle", 0x2E44F3u, 99, 0),
            new Item("方向盘 · Steering Wheel", 0x2E4549u, 99, 1),
            new Item("午餐牛奶 · Lunch Milk", 0x2E452Eu, 99, 2),
            new Item("三明治 · Sandwich", 0x2E452Fu, 99, 2),
            new Item("小麦面包 · Wheat Bread", 0x2E4530u, 99, 2),
            new Item("活力盖饭 · Rad Bowl", 0x2E4531u, 99, 2),
            new Item("妈妈的热牛奶 · Mom's Warm Milk", 0x2E4532u, 99, 2),
            new Item("元气之素 · Nonsenzu Bean", 0x2E4533u, 99, 2),
            new Item("元气炸弹DX · Spirit Bomb", 0x2E4534u, 99, 2),
            new Item("鸡毛掸子 · Feather Duster", 0x2E4535u, 99, 2),
            new Item("小型吸尘器 · Small Vacuum", 0x2E4536u, 99, 2),
            new Item("大型吸尘器 · Big Vacuum", 0x2E4537u, 99, 2),
            new Item("作弊小抄 · Cheat Sheet", 0x2E4538u, 99, 2),
            new Item("扫除大师 · Cleaning Maestro", 0x2E4539u, 99, 2),
            new Item("古代参考书 · Ancient Compendium", 0x2E4524u, 1, 3),
            new Item("显微镜 · Microscope", 0x2E4525u, 1, 3),
            new Item("蒙娜丽莎 · Monalisa", 0x2E4526u, 1, 3),
            new Item("胸背带 · Pectoral Harness", 0x2E4527u, 1, 3),
            new Item("出勤簿 · Attendance Record", 0x2E4528u, 1, 3),
            new Item("可乐瓶眼镜 · Coke Bottle Glasses", 0x2E4529u, 1, 3),
            new Item("长柄拖把 · Long Mop", 0x2E452Au, 1, 3),
            new Item("高科技拖把 · Hi-Tech Mop", 0x2E452Bu, 1, 3),
        };

        public static bool NeedsSet(Item item, int current)
        {
            // 0xFF is the game's "not yet discovered/uninitialised" sentinel.
            return item.Target > 0 && (current == 255 || current < item.Target);
        }

        public static bool NeedsMax(Item item, int current)
        {
            return current == 255 || current < item.MaxValue;
        }
    }

    public sealed class MainForm : Form
    {
        private readonly GameMemory memory = new GameMemory();
        private readonly List<Change> changes = new List<Change>();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly Label titleLabel = new Label();
        private readonly Label subtitleLabel = new Label();
        private readonly Label statusLabel = new Label();
        private readonly Label infoLabel = new Label();
        private readonly Label summaryLabel = new Label();
        private readonly GroupBox scopeGroup = new GroupBox();
        private readonly CheckBox rawCheck = new CheckBox();
        private readonly CheckBox processedCheck = new CheckBox();
        private readonly Button needButton = new Button();
        private readonly Button maxButton = new Button();
        private readonly Button languageButton = new Button();
        private readonly ListView list = new ListView();
        private readonly Label footerLabel = new Label();
        private readonly List<Item> ordered = new List<Item>();
        private bool applied;
        private int appliedMode = 0; // 0 = none, 1 = needs, 2 = all-at-max
        private bool busy;
        private string lastConnectionError = "";

        private static readonly Color NeedColor = Color.FromArgb(39, 135, 93);
        private static readonly Color MaxColor = Color.FromArgb(98, 78, 184);
        private static readonly Color ActiveColor = Color.FromArgb(181, 110, 24);

        public MainForm()
        {
            ClientSize = new Size(724, 852);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(24, 28, 38);
            ForeColor = Color.FromArgb(235, 239, 246);
            Font = new Font("Microsoft YaHei UI", 9.5f);
            TopMost = false;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            titleLabel.Font = new Font("Microsoft YaHei UI", 16.5f, FontStyle.Bold);
            titleLabel.ForeColor = Color.FromArgb(255, 112, 165);
            titleLabel.AutoSize = true; titleLabel.Location = new Point(22, 17);
            Controls.Add(titleLabel);

            languageButton.Location = new Point(608, 23); languageButton.Size = new Size(94, 31);
            languageButton.FlatStyle = FlatStyle.Flat;
            languageButton.FlatAppearance.BorderColor = Color.FromArgb(102, 118, 148);
            languageButton.FlatAppearance.BorderSize = 1;
            languageButton.BackColor = Color.FromArgb(42, 49, 66);
            languageButton.ForeColor = Color.FromArgb(232, 238, 249);
            languageButton.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            languageButton.Cursor = Cursors.Hand;
            languageButton.Click += delegate { Loc.English = !Loc.English; ApplyLanguage(); RefreshReadings(); };
            Controls.Add(languageButton);

            subtitleLabel.ForeColor = Color.FromArgb(150, 162, 184);
            subtitleLabel.AutoSize = true; subtitleLabel.Location = new Point(24, 58);
            Controls.Add(subtitleLabel);

            statusLabel.AutoSize = true; statusLabel.Location = new Point(24, 89);
            statusLabel.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            Controls.Add(statusLabel);

            infoLabel.AutoSize = true; infoLabel.Location = new Point(24, 118);
            infoLabel.ForeColor = Color.FromArgb(187, 199, 220);
            Controls.Add(infoLabel);

            scopeGroup.Location = new Point(22, 148); scopeGroup.Size = new Size(680, 86);
            scopeGroup.ForeColor = Color.FromArgb(167, 180, 204);
            Controls.Add(scopeGroup);
            rawCheck.AutoSize = true; rawCheck.Location = new Point(18, 22);
            rawCheck.Checked = true; rawCheck.ForeColor = Color.FromArgb(224, 231, 244);
            rawCheck.CheckedChanged += delegate { if (!busy) RefreshReadings(); };
            scopeGroup.Controls.Add(rawCheck);
            processedCheck.AutoSize = true; processedCheck.Location = new Point(18, 49);
            processedCheck.Checked = true; processedCheck.ForeColor = Color.FromArgb(224, 231, 244);
            processedCheck.CheckedChanged += delegate { if (!busy) RefreshReadings(); };
            scopeGroup.Controls.Add(processedCheck);

            needButton.Location = new Point(22, 244); needButton.Size = new Size(680, 56);
            needButton.FlatStyle = FlatStyle.Flat; needButton.FlatAppearance.BorderSize = 0;
            needButton.BackColor = NeedColor; needButton.ForeColor = Color.White;
            needButton.Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold);
            needButton.Cursor = Cursors.Hand; needButton.UseVisualStyleBackColor = false;
            needButton.Click += delegate { if (!busy) ButtonClicked(1); };
            Controls.Add(needButton);

            maxButton.Location = new Point(22, 307); maxButton.Size = new Size(680, 56);
            maxButton.FlatStyle = FlatStyle.Flat; maxButton.FlatAppearance.BorderSize = 0;
            maxButton.BackColor = MaxColor; maxButton.ForeColor = Color.White;
            maxButton.Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold);
            maxButton.Cursor = Cursors.Hand; maxButton.UseVisualStyleBackColor = false;
            maxButton.Click += delegate { if (!busy) ButtonClicked(2); };
            Controls.Add(maxButton);

            summaryLabel.AutoSize = true; summaryLabel.Location = new Point(24, 375);
            summaryLabel.ForeColor = Color.FromArgb(124, 217, 150);
            Controls.Add(summaryLabel);

            list.Location = new Point(22, 403); list.Size = new Size(680, 358);
            list.View = View.Details; list.FullRowSelect = true; list.GridLines = false;
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable; list.MultiSelect = false;
            list.HideSelection = true;
            list.BackColor = Color.FromArgb(32, 37, 50);
            list.ForeColor = Color.FromArgb(213, 221, 236);
            list.BorderStyle = BorderStyle.FixedSingle;
            list.Font = new Font("Microsoft YaHei UI", 9f);
            list.Columns.Add("", 68);
            list.Columns.Add("", 336);
            list.Columns.Add("", 56, HorizontalAlignment.Right);
            list.Columns.Add("", 56, HorizontalAlignment.Right);
            list.Columns.Add("", 128);
            list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(list);

            foreach (Item it in Catalog.Items)
            {
                ordered.Add(it);
                ListViewItem li = new ListViewItem(it.CategoryName);
                li.SubItems.Add(it.DisplayName);
                li.SubItems.Add("--");
                li.SubItems.Add(it.Target > 0 ? it.Target.ToString() : "—");
                li.SubItems.Add(Loc.T("等待读取", "Loading"));
                list.Items.Add(li);
            }

            footerLabel.ForeColor = Color.FromArgb(130, 143, 166);
            footerLabel.Font = new Font("Microsoft YaHei UI", 8.3f);
            footerLabel.Location = new Point(24, 773);
            footerLabel.Size = new Size(676, 68);
            footerLabel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            Controls.Add(footerLabel);

            timer.Interval = 500;
            timer.Tick += delegate { if (!busy) RefreshReadings(); };
            timer.Start();
            Shown += delegate { RefreshReadings(); };
            FormClosing += OnClosing;
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            Text = Loc.T("弹丸论破1 · 学院模式材料助手 v0.1.0", "Danganronpa 1 · School Mode Material Helper v0.1.0");
            titleLabel.Text = Loc.T("SCHOOL MODE  ·  材料助手", "SCHOOL MODE  ·  MATERIAL HELPER");
            subtitleLabel.Text = Loc.T("弹丸论破 1  ｜  学院模式背包修改器  ｜  by Sgwr9  ·  v0.1.0", "Danganronpa 1  |  School Mode inventory helper  |  by Sgwr9  ·  v0.1.0");
            languageButton.Text = Loc.English ? "简体中文" : "English";
            scopeGroup.Text = Loc.T(" 按钮①的补齐范围（按钮②不受这里的勾选影响） ", " Scope for button ① (button ② ignores these boxes) ");
            rawCheck.Text = Loc.T("采集素材：原始材料，按攻略需求补齐", "Raw materials - top up missing amounts for button ①");
            processedCheck.Text = Loc.T("加工品：可直接交付的成品，按攻略需求补齐", "Processed goods - top up missing amounts for button ①");
            list.Columns[0].Text = Loc.T("类别", "Type");
            list.Columns[1].Text = Loc.T("物品（中文 · 英文素材名）", "Item");
            list.Columns[2].Text = Loc.T("当前", "Now");
            list.Columns[3].Text = Loc.T("目标", "Goal");
            list.Columns[4].Text = Loc.T("状态", "Status");
            footerLabel.Text = Loc.T(
                "①按十只黑白熊的总需求只补不足。②将学院模式背包内所有可堆叠物品拉到游戏上限 99；拥有型工具设为 1。\r\n两者都只增不减。点已生效的按钮可取消更改：只还原仍保持写入值的条目，不覆盖已消耗或变动的数量。不修改体力、好感、目标或成就。",
                "① Tops up missing amounts toward the total requirement for all 10 bears. ② Sets every stackable School Mode item to the cap of 99; owned tools to 1.\r\nBoth only raise values. Click an active button again to undo: only values still equal to the written target are restored. HP, affection, goals and achievements are not modified.");
            for (int i = 0; i < ordered.Count; i++)
            {
                list.Items[i].Text = ordered[i].CategoryName;
                list.Items[i].SubItems[1].Text = ordered[i].DisplayName;
                if (!memory.Alive)
                {
                    list.Items[i].SubItems[4].Text = Loc.T("等待读取", "Waiting for game");
                    list.Items[i].ForeColor = Color.FromArgb(150, 162, 184);
                }
            }
            UpdateButtons();
        }

        private void SetStatus(string text, Color color) { statusLabel.Text = text; statusLabel.ForeColor = color; }

        private byte ExpectedTarget(Item item)
        {
            return appliedMode == 2 ? item.MaxValue : item.Target;
        }

        private bool IsChanged(Item item)
        {
            return applied && changes.Exists(delegate(Change c) { return c.Item == item; });
        }

        private bool EnsureConnected()
        {
            if (memory.Alive) return true;
            if (applied) { changes.Clear(); applied = false; appliedMode = 0; } // The game closed: its memory is gone, nothing to restore.
            try
            {
                memory.Dispose();
                memory.Connect();
                lastConnectionError = "";
                return true;
            }
            catch (Exception ex)
            {
                lastConnectionError = ex.Message;
                return false;
            }
        }

        private void RefreshReadings()
        {
            if (!EnsureConnected())
            {
                SetStatus(Loc.T("● 未连接游戏  ", "● Game not connected  ") + (lastConnectionError.Length > 0 ? lastConnectionError : ""), Color.FromArgb(242, 123, 123));
                infoLabel.Text = "";
                UpdateSummary(); UpdateButtons();
                return;
            }
            try
            {
                int day = memory.ReadRva(GameMemory.DayRva);
                int tickets = memory.ReadRva(GameMemory.TicketRva);
                int left = memory.ReadRva(GameMemory.DaysLeftRva);
                int clean = memory.ReadRva(GameMemory.CleanlinessRva);
                infoLabel.Text = string.Format(Loc.T("第 {0} 天   当前目标剩 {1} 天   清洁度 {2}/100   外出券 {3}", "Day {0}   goal deadline in {1} day(s)   cleanliness {2}/100   trip tickets {3}"), day, left, clean, tickets);
                for (int i = 0; i < ordered.Count; i++)
                {
                    Item it = ordered[i]; it.Current = memory.ReadRva(it.Rva);
                    ListViewItem li = list.Items[i];
                    li.SubItems[2].Text = it.Current.ToString();
                    li.SubItems[3].Text = appliedMode == 2 ? it.MaxValue.ToString() : (it.Target > 0 ? it.Target.ToString() : "—");
                    if (IsChanged(it))
                    {
                        if (it.Current == ExpectedTarget(it)) { li.SubItems[4].Text = Loc.T("已应用", "Applied"); li.ForeColor = Color.FromArgb(102, 201, 241); }
                        else { li.SubItems[4].Text = Loc.T("游戏中已变动", "Changed in game"); li.ForeColor = Color.FromArgb(190, 166, 223); }
                    }
                    else if (appliedMode == 2)
                    {
                        if (it.Current != 255 && it.Current >= it.MaxValue) { li.SubItems[4].Text = Loc.T("已到上限", "At cap"); li.ForeColor = Color.FromArgb(113, 207, 143); }
                        else { li.SubItems[4].Text = Loc.T("待拉满", "Can max"); li.ForeColor = Color.FromArgb(246, 195, 104); }
                    }
                    else if (!it.IsMaterial || it.Target == 0)
                    {
                        li.SubItems[4].Text = "—"; li.ForeColor = Color.FromArgb(125, 138, 160);
                    }
                    else if (!Catalog.NeedsSet(it, it.Current)) { li.SubItems[4].Text = Loc.T("已足够", "Enough"); li.ForeColor = Color.FromArgb(113, 207, 143); }
                    else if (it.Current == 255) { li.SubItems[4].Text = Loc.T("未解锁", "Locked"); li.ForeColor = Color.FromArgb(246, 195, 104); }
                    else { li.SubItems[4].Text = Loc.T("待补齐", "Needs fill"); li.ForeColor = Color.FromArgb(246, 195, 104); }
                }
                if (appliedMode != 0) SetStatus(Loc.T("● 已连接 · 修改正在生效（不锁定数值，可正常消耗）", "● Connected · changes active (values are not frozen and can be consumed)"), Color.FromArgb(247, 190, 87));
                else SetStatus(Loc.T("● 已连接 DR1_us.exe  ·  当前为原始库存", "● Connected to DR1_us.exe  ·  current inventory loaded"), Color.FromArgb(107, 214, 146));
                UpdateSummary(); UpdateButtons();
            }
            catch
            {
                memory.Dispose();
                if (applied) { changes.Clear(); applied = false; appliedMode = 0; }
                SetStatus(Loc.T("● 连接中断，请确认游戏仍停在学院模式", "● Connection lost. Make sure the game is still in School Mode."), Color.FromArgb(242, 123, 123));
                infoLabel.Text = "";
                UpdateSummary(); UpdateButtons();
            }
        }

        private int CountPendingNeeds()
        {
            int n = 0;
            foreach (Item it in ordered)
            {
                if (!it.IsMaterial) continue;
                if (it.Processed ? !processedCheck.Checked : !rawCheck.Checked) continue;
                if (it.Current < 0 || !Catalog.NeedsSet(it, it.Current)) continue;
                n++;
            }
            return n;
        }

        private int CountPendingMax()
        {
            int n = 0;
            foreach (Item it in ordered) if (it.Current >= 0 && !IsChanged(it) && Catalog.NeedsMax(it, it.Current)) n++;
            return n;
        }

        private int CountMaterials() { int n = 0; foreach (Item it in ordered) if (it.IsMaterial) n++; return n; }

        private void UpdateButtons()
        {
            if (busy) { needButton.Enabled = false; maxButton.Enabled = false; return; }
            if (appliedMode == 1)
            {
                needButton.Enabled = true; needButton.BackColor = ActiveColor;
                needButton.Text = Loc.T("↩ 取消更改 · 恢复修改前的数量\r\n（按钮①所需的材料）", "↩ Undo changes · restore previous counts\r\n(required materials from button ①)");
                maxButton.Enabled = false;
            }
            else if (appliedMode == 2)
            {
                maxButton.Enabled = true; maxButton.BackColor = ActiveColor;
                maxButton.Text = Loc.T("↩ 取消更改 · 恢复修改前的数量\r\n（按钮②拉满的全部物品）", "↩ Undo changes · restore previous counts\r\n(all items raised by button ②)");
                needButton.Enabled = false;
            }
            else
            {
                needButton.Enabled = true; needButton.BackColor = NeedColor;
                needButton.Text = Loc.T("① 补齐十只熊所需材料\r\n只补不足 · 按勾选范围补齐；已足够的库存不会减少", "① Top up materials for all 10 bears\r\nOnly missing amounts · selected categories · never lowers stock");
                maxButton.Enabled = true; maxButton.BackColor = MaxColor;
                maxButton.Text = Loc.T("② 全部物品拉满（游戏上限）\r\n采集 / 加工 / 消耗品 → 99　·　工具 → 1", "② Max out everything (game caps)\r\nRaw / processed / consumables → 99  ·  tools → 1");
            }
            rawCheck.Enabled = !busy && appliedMode == 0;
            processedCheck.Enabled = !busy && appliedMode == 0;
        }

        private void UpdateSummary()
        {
            if (busy) return;
            if (appliedMode == 1)
            {
                summaryLabel.ForeColor = Color.FromArgb(247, 190, 87);
                summaryLabel.Text = string.Format(Loc.T("已应用所需材料修改 {0} 项。再点一次①可取消并恢复原值。", "Applied {0} required-material changes. Click ① again to undo and restore the previous values."), changes.Count);
            }
            else if (appliedMode == 2)
            {
                summaryLabel.ForeColor = Color.FromArgb(247, 190, 87);
                summaryLabel.Text = string.Format(Loc.T("已将 {0} 项物品拉到上限（其余本来已够）。再点一次②可取消并恢复原值。", "Raised {0} items to their cap (the rest were already high enough). Click ② again to undo."), changes.Count);
            }
            else if (memory.Alive)
            {
                summaryLabel.ForeColor = Color.FromArgb(124, 217, 150);
                summaryLabel.Text = string.Format(Loc.T("① 当前可补 {0} 项所需材料 ｜ ② 可将 {1} 项背包物品拉到上限", "① {0} required-material items can be topped up  |  ② {1} inventory items can be raised to the cap"), CountPendingNeeds(), CountPendingMax());
            }
            else { summaryLabel.ForeColor = Color.FromArgb(150, 162, 184); summaryLabel.Text = Loc.T("请先启动游戏并进入学院模式。", "Start the game and enter School Mode first."); }
        }

        private void SetBusy(bool value)
        {
            busy = value; timer.Enabled = !value;
            if (value) { needButton.Enabled = false; maxButton.Enabled = false; rawCheck.Enabled = false; processedCheck.Enabled = false; }
            else UpdateButtons();
        }

        private void ButtonClicked(int mode)
        {
            if (!EnsureConnected()) { RefreshReadings(); return; }
            if (applied)
            {
                if (mode == appliedMode) RestoreChanges();
                return;
            }
            ApplyChanges(mode);
        }

        private void ApplyChanges(int mode)
        {
            if (mode == 1 && !rawCheck.Checked && !processedCheck.Checked)
            {
                MessageBox.Show(this, Loc.T("请至少勾选一类要补的材料。", "Select at least one material category to top up."), Loc.T("没有选中范围", "Nothing selected"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            List<Item> pending = new List<Item>();
            try
            {
                foreach (Item it in ordered)
                {
                    it.Current = memory.ReadRva(it.Rva);
                    if (mode == 1)
                    {
                        if (!it.IsMaterial) continue;
                        if (it.Processed ? !processedCheck.Checked : !rawCheck.Checked) continue;
                        if (Catalog.NeedsSet(it, it.Current)) pending.Add(it);
                    }
                    else if (Catalog.NeedsMax(it, it.Current)) pending.Add(it);
                }
            }
            catch (Exception ex) { memory.Dispose(); MessageBox.Show(this, ex.Message, Loc.T("读取失败", "Read failed"), MessageBoxButtons.OK, MessageBoxIcon.Error); RefreshReadings(); return; }
            if (pending.Count == 0)
            {
                MessageBox.Show(this,
                    mode == 1 ? Loc.T("所选范围已经达到全部黑白熊的总需求，无需修改。", "The selected categories already meet the total requirement for all bears. Nothing to change.")
                              : Loc.T("所有物品都已经达到或超过上限，无需修改。", "Every item is already at or above its cap. Nothing to change."),
                    Loc.T("库存已经足够", "Inventory already sufficient"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            SetBusy(true);
            List<Change> done = new List<Change>();
            try
            {
                foreach (Item it in pending)
                {
                    byte original = (byte)memory.ReadRva(it.Rva);
                    memory.WriteRva(it.Rva, mode == 1 ? it.Target : it.MaxValue);
                    done.Add(new Change(it, original));
                }
                changes.Clear(); changes.AddRange(done); applied = true; appliedMode = mode;
            }
            catch (Exception ex)
            {
                // Roll back anything already written, best effort.
                foreach (Change c in done) { try { memory.WriteRva(c.Item.Rva, c.Original); } catch { } }
                applied = false; appliedMode = 0; changes.Clear();
                MessageBox.Show(this, Loc.T("应用失败，已尽量回滚。\r\n", "Apply failed; attempted to roll back.\r\n") + ex.Message, Loc.T("写入失败", "Write failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            busy = false; timer.Enabled = true; UpdateButtons();
            RefreshReadings();
        }

        private void RestoreChanges()
        {
            int modeBefore = appliedMode;
            SetBusy(true);
            int restored = 0, kept = 0;
            List<Change> remaining = new List<Change>();
            string failure = null;
            foreach (Change c in changes)
            {
                try
                {
                    byte current = memory.ReadRva(c.Item.Rva);
                    byte expected = modeBefore == 2 ? c.Item.MaxValue : c.Item.Target;
                    if (current == expected)
                    {
                        memory.WriteRva(c.Item.Rva, c.Original);
                        restored++;
                    }
                    else { kept++; } // Gameplay changed/consumed it; do not erase that progress.
                }
                catch (Exception ex) { remaining.Add(c); failure = ex.Message; }
            }
            if (remaining.Count == 0) { changes.Clear(); applied = false; appliedMode = 0; }
            else changes.AddRange(remaining);
            SetBusy(false);
            RefreshReadings();
            if (failure != null)
                MessageBox.Show(this, Loc.T("部分条目还原失败，仍保持已应用状态。\r\n", "Some items could not be restored; changes remain active.\r\n") + failure, Loc.T("还原失败", "Undo failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            else if (kept > 0)
                MessageBox.Show(this, string.Format(Loc.T("已取消更改：恢复 {0} 项；另有 {1} 项已被游戏消耗或改动，保持现状，没有覆盖你的进度。", "Changes undone: restored {0} item(s); {1} item(s) were already consumed or changed by gameplay and were left as-is."), restored, kept), Loc.T("取消更改", "Undo changes"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (!applied || busy) return;
            timer.Stop();
            DialogResult r = MessageBox.Show(this,
                Loc.T("修改仍在生效。\r\n\r\n是：取消尚未消耗的修改并退出\r\n否：保留当前库存并退出（之后想还原需重新启动助手，无法恢复本次快照）\r\n取消：留在助手", "Changes are still active.\r\n\r\nYes: undo unused changes and exit\r\nNo: keep the current inventory and exit (the snapshot cannot be restored after restarting the helper)\r\nCancel: stay in the helper"),
                Loc.T("关闭材料助手", "Close the helper"), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) { timer.Start(); e.Cancel = true; return; }
            if (r == DialogResult.Yes) { busy = true; RestoreChanges(); }
            timer.Stop(); memory.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Dispose(); memory.Dispose(); base.Dispose(disposing); }
            else base.Dispose(disposing);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            foreach (string a in args)
            {
                if (a.StartsWith("--pid=", StringComparison.OrdinalIgnoreCase))
                {
                    int parsed; if (int.TryParse(a.Substring(6), out parsed)) GameMemory.PreferredPid = parsed;
                }
            }
            if (args.Length > 0 && args[0] == "--selftest") return SelfTest();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static int SelfTest()
        {
            string outPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest_result.txt");
            StringBuilder log = new StringBuilder();
            try
            {
                using (GameMemory mem = new GameMemory())
                {
                    mem.Connect();
                    log.AppendLine("SELFTEST START pid=" + mem.Pid + " day=" + mem.ReadRva(GameMemory.DayRva) + " daysLeft=" + mem.ReadRva(GameMemory.DaysLeftRva));
                    Dictionary<Item, byte> original = new Dictionary<Item, byte>();
                    List<Item> pending = new List<Item>();
                    foreach (Item it in Catalog.Items)
                    {
                        byte cur = mem.ReadRva(it.Rva); original[it] = cur;
                        if (Catalog.NeedsSet(it, cur)) pending.Add(it);
                    }
                    log.AppendLine("pending=" + pending.Count);
                    foreach (Item it in pending) mem.WriteRva(it.Rva, it.Target);
                    Thread.Sleep(1500);
                    int bad = 0;
                    foreach (Item it in pending)
                    {
                        byte got = mem.ReadRva(it.Rva);
                        bool ok = got == it.Target;
                        if (!ok) bad++;
                        log.AppendLine(string.Format("APPLIED {0}|{1}|orig={2}|target={3}|read={4}|{5}", it.Processed ? "P" : "R", it.Label, original[it], it.Target, got, ok ? "OK" : "BAD"));
                    }
                    foreach (Item it in pending)
                    {
                        if (mem.ReadRva(it.Rva) == it.Target) mem.WriteRva(it.Rva, original[it]);
                    }
                    Thread.Sleep(500);
                    int restoreBad = 0;
                    foreach (Item it in pending)
                    {
                        byte got = mem.ReadRva(it.Rva);
                        if (got != original[it]) { restoreBad++; log.AppendLine("RESTORE_BAD " + it.Label + " expected=" + original[it] + " got=" + got); }
                    }
                    log.AppendLine("write_bad=" + bad + " restore_bad=" + restoreBad + " result=" + ((bad == 0 && restoreBad == 0) ? "PASS" : "FAIL"));
                }
                File.WriteAllText(outPath, log.ToString(), Encoding.UTF8);
                return 0;
            }
            catch (Exception ex)
            {
                log.AppendLine("EXCEPTION " + ex);
                try { File.WriteAllText(outPath, log.ToString(), Encoding.UTF8); } catch { }
                return 1;
            }
        }
    }
}
