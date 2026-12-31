using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using P = System.IO.Path;
class SoulsCloud
{
    static string id, game, save, dir, cloud, local, baseline, status, extension;
    static long size;
    static bool test = false;
    static string Join(params string[] p) { return P.Combine(p); }
    static string Hash(string p)
    {
        if (!File.Exists(p)) return "";
        using (var f = File.Open(p, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (f.Length != size) throw new Exception("存档大小异常，已停止同步。");
            using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "");
        }
    }
    static void Write(string p, string src, string hash, string expected = null)
    {
        var tmp = p + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.Copy(src, tmp);
            if (Hash(tmp) != hash) throw new Exception("复制校验失败");
            if (expected != null && (Hash(p) != expected || Hash(src) != hash || (!test && Running(game))))
                throw new Exception("写入期间文件发生变化，已暂停。");
            if (expected == "" || !File.Exists(p)) File.Move(tmp, p); else File.Replace(tmp, p, null);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    static void Mark(string p, string value)
    {
        var t = p + ".new"; File.WriteAllText(t, value);
        if (File.Exists(p)) File.Replace(t, p, null); else File.Move(t, p);
    }
    static void Backup(string p, string h)
    {
        if (h == "") return;
        var b = Join(local, "history"); Directory.CreateDirectory(b);
        var files = Directory.GetFiles(b, "*" + extension).Where(x => System.Text.RegularExpressions.Regex.IsMatch(P.GetFileName(x), @"^\d{8}-\d{6}-\d{7}-[A-F0-9]{64}" + System.Text.RegularExpressions.Regex.Escape(extension) + "$")).OrderByDescending(x => x).ToArray();
        // Compare all matching names, not just the newest. Otherwise every upload
        // archives the old cloud copy and the new local copy twice.
        if (files.Any(x => x.EndsWith("-" + h + extension, StringComparison.Ordinal)
            && new FileInfo(x).Length == size && Hash(x) == h)) return;
        Write(Join(b, DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff") + "-" + h + extension), p, h);
        foreach (var f in files.Skip(19)) File.Delete(f);
    }
    [DllImport("cldapi.dll")] static extern uint CfGetPlaceholderStateFromFindData(IntPtr info);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindFirstFile(string name, IntPtr data);
    [DllImport("kernel32.dll")] static extern bool FindClose(IntPtr h);
    [DllImport("ntdll.dll")] static extern sbyte RtlSetProcessPlaceholderCompatibilityMode(sbyte mode);
    static bool Synced(string path = null)
    {
        #if TEST
        return !(File.Exists(pending) && File.Exists(Join(root, "pending")));
#else
        RtlSetProcessPlaceholderCompatibilityMode(2);
        IntPtr data = Marshal.AllocHGlobal(1024);
        try
        {
            var f = FindFirstFile(path ?? cloud, data); if (f == new IntPtr(-1)) return false;
            FindClose(f);
            uint state = CfGetPlaceholderStateFromFindData(data);
            return state != uint.MaxValue && (state & 9) == 9;
        }
        finally { Marshal.FreeHGlobal(data); }
#endif
    }
    static bool Running(string n) { return Process.GetProcessesByName(n).Length > 0; }
    static string pending, root, legacy;
    static bool Offline()
    {
#if TEST
        return File.Exists(Join(root, "offline"));
#else
        return !Running("OneDrive");
#endif
    }
    static void CheckAccount()
    {
#if TEST
        if (File.Exists(Join(root, "switched"))) throw new Exception("OneDrive 账号不匹配");
#else
        const string key = @"HKEY_CURRENT_USER\Software\Microsoft\OneDrive\Accounts\Personal";
        var cid = Convert.ToString(Registry.GetValue(key, "cid", ""));
        var path = Convert.ToString(Registry.GetValue(key, "UserFolder", ""));
        if (String.IsNullOrWhiteSpace(cid) || !String.Equals(path, root, StringComparison.OrdinalIgnoreCase))
            throw new Exception("请检查个人 OneDrive 登录状态和目录。");
        string binding = Join(AppDomain.CurrentDomain.BaseDirectory, "drive.txt");
        using (var sha = SHA256.Create())
        {
            string fingerprint = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(cid.ToUpperInvariant())));
            if (!File.Exists(binding) || File.ReadAllText(binding) != fingerprint)
                throw new Exception("个人 OneDrive 账号未绑定或已变化，已暂停同步。请切回原账号。");
        }
#endif
    }
    static void CheckFolder()
    {
        CheckAccount();
        if (Offline()) throw new Exception("请启动 OneDrive 后重试。");
        if (Directory.GetFiles(dir, "*" + extension).Any(x => !x.Equals(cloud, StringComparison.OrdinalIgnoreCase)))
            throw new Exception("发现 OneDrive 冲突副本，请先核对同步目录。");
    }
    static void Migrate()
    {
        string marker = Join(local, "layout-v2.txt");
        if (File.Exists(marker)) return;
        string old = Join(legacy, P.GetFileName(cloud));
        if (Directory.Exists(legacy) && Directory.GetFiles(legacy, "*" + extension).Any(x => !x.Equals(old, StringComparison.OrdinalIgnoreCase)))
            throw new Exception("旧目录存在 OneDrive 冲突副本，请先核对。");
        if (File.Exists(old) && !File.Exists(cloud))
        {
            if (!Synced(old)) throw new Exception("请等旧目录的 OneDrive 存档同步完成。");
            string hash = Hash(old);
            // Create only. A concurrent download must never be replaced.
            Write(cloud, old, hash, "");
            if (Hash(cloud) != hash || Hash(old) != hash) throw new Exception("迁移期间文件有变化，已保留旧目录。");
        }
        Mark(marker, "2");
    }
    static void Stable(string a, string b)
    {
        CheckFolder();
        if ((!test && Running(game)) || Hash(save) != a || Hash(cloud) != b)
            throw new Exception("存档已变化，暂停同步。请重新检查。");
    }
    static void Confirm(string expected)
    {
        if (!Synced()) return;
        Stable(expected, expected);
        if (!Synced()) return;
        Mark(baseline, expected);
        if (File.Exists(pending)) File.Delete(pending);
        Mark(status, "ok");
    }
    static string Stamp(string path, string h)
    {
        return h == "" ? "文件缺失" : File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm:ss");
    }
    static void Sync(string mode)
    {
        if (!test && Running(game)) throw new Exception("请先退出游戏。");
        string previous = File.Exists(status) ? File.ReadAllText(status) : "idle";
        string c = File.Exists(baseline) ? File.ReadAllText(baseline) : "";
        // In 1.1 a timeout could leave an unconfirmed hash in base.txt.
        if (previous == "pending" && !File.Exists(pending) && c != "") Mark(pending, c);
        string waiting = File.Exists(pending) ? File.ReadAllText(pending) : "";
        Mark(status, "checking");
        string a = Hash(save);
        Backup(save, a);
        if (Offline())
        {
            Mark(status, "offline");
            if (mode == "after" || mode == "seed") return;
            if (!test && a != "" && String.Equals(P.GetFileName(mode), game + ".exe", StringComparison.OrdinalIgnoreCase)
                && MessageBox.Show("OneDrive 未运行。只能使用本机进度，可能落后于其他电脑。继续离线游玩吗？",
                    game, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            { Mark(status, "localplay"); return; }
            throw new Exception("OneDrive 未运行，已保留本地存档。请启动 OneDrive 后重试。");
        }
        CheckAccount();
        Directory.CreateDirectory(dir);
        CheckFolder();
        Migrate();
        string b = Hash(cloud);
        if (a == "" && b == "" && mode != "restore")
        {
            if (c != "" || waiting != "") throw new Exception("之前的存档已找不到，请检查 OneDrive 或恢复历史存档。");
            Mark(status, "empty"); return;
        }
        if (mode == "seed" && b != "" && a != b)
        {
            Mark(status, a == "" ? "idle" : "conflict"); return;
        }
        if (mode == "restore")
        {
            string chosen;
#if TEST
            chosen = File.ReadAllText(Join(root, "chosen"));
#else
            using (var d = new OpenFileDialog { InitialDirectory = Join(local, "history"), Filter = "存档|*" + extension })
            {
                if (d.ShowDialog() != DialogResult.OK) { Mark(status, previous); return; }
                chosen = d.FileName;
            }
#endif
            if (!String.Equals(P.GetDirectoryName(P.GetFullPath(chosen)), P.GetFullPath(Join(local, "history")), StringComparison.OrdinalIgnoreCase))
                throw new Exception("请选择本机历史备份。");
            var h = Hash(chosen);
            if (h == "" || !chosen.EndsWith("-" + h + extension, StringComparison.Ordinal)) throw new Exception("历史文件校验失败。");
            if (!test && MessageBox.Show("将此历史版本恢复到游戏和 OneDrive？", game, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            { Mark(status, previous); return; }
            byte[] bytes = File.ReadAllBytes(chosen);
            Backup(cloud, b);
            string tmp = Join(local, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllBytes(tmp, bytes);
                Stable(a, b);
                if (b != "" && !Synced()) throw new Exception("请等 OneDrive 同步完成再回档。");
                Mark(pending, h);
                Write(save, tmp, h, a);
                a = h; c = b; waiting = "";
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        if (a != b)
        {
            bool pendingChanged = waiting != "" && b != waiting;
            bool pull = waiting == "" && a == c && b != "" && mode != "after";
            bool push = !pendingChanged && (b == c || (waiting != "" && b == waiting)) && a != "";
            if (!pull && !push)
            {
                Mark(status, "conflict");
                if (test || mode == "after" || mode == "seed") throw new Exception("两端进度有冲突，已暂停。下次启动时请选择。");
                var choice = MessageBox.Show("两端进度不同。保留哪一份？\n是 = 本机 " + Stamp(save,a) +
                    "\n否 = OneDrive " + Stamp(cloud,b) + "\n取消 = 暂停同步", game, MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button3);
                if (choice == DialogResult.Cancel) return;
                pull = choice == DialogResult.No;
            }
            Backup(cloud, b);
            Stable(a, b);
            if (b != "" && !Synced()) throw new Exception("请等 OneDrive 同步完成后再试。已保留本机进度。");
            if (pull)
            {
                if (b == "") throw new Exception("没有 OneDrive 存档。");
                Mark(pending, b);
                Write(save, cloud, b, a);
            }
            else
            {
                if (a == "") throw new Exception("没有本机存档。");
                Mark(pending, a);
                Write(cloud, save, a, b);
            }
        }
        string final = Hash(save);
        if (final == "" || Hash(cloud) != final) throw new Exception("同步校验失败");
        Backup(save, final);
        Mark(pending, final);
        Mark(status, "pending");
        int seconds = test ? 0 : (mode == "after" || mode == "restore" ? 12 : 2);
        for (int i = 0; i <= seconds; ++i)
        {
            if (Synced()) { Confirm(final); break; }
            if (i < seconds) Thread.Sleep(1000);
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            if (args.Length < 2) return 2;
            id = args[0];
            var spec = GameSpec.All.SingleOrDefault(g => g.Id == id);
            if (spec == null) return 2;
            game = spec.Process; size = spec.Size;
            string name = spec.FileName;
            extension = P.GetExtension(name);
            string mode = args[1];
#if TEST
   test=true;size=4;
   root=args[2];local=Join(root,"local",id);string user="test";save=Join(local,name);
#else
            if (!File.Exists(Join(AppDomain.CurrentDomain.BaseDirectory, "enabled.txt"))) { if (mode == "seed" || mode == "restore" || mode == "check") return 5; if (!String.Equals(P.GetFileName(mode), game + ".exe", StringComparison.OrdinalIgnoreCase)) return 2; using (var proc = Process.Start(mode, string.Join(" ", args.Skip(2)))) proc.WaitForExit(); return 0; }
            string user = File.ReadAllText(Join(AppDomain.CurrentDomain.BaseDirectory, "account.txt")).Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(user, "^[0-9a-f]{16}$")) return 2;
            if (mode != "seed")
            {
                long active = Convert.ToInt64(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess", "ActiveUser", 0));
                if ((76561197960265728L + active).ToString("x16") != user) throw new Exception("当前 Steam 账号与配置不符。");
            }
            root = (string)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\OneDrive\Accounts\Personal", "UserFolder", null);
            if (!Directory.Exists(root)) throw new Exception("未找到个人 OneDrive。");

            local = Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SoulsCloud", id);
            save = spec.SavePath(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), user);
#endif
            dir = spec.CloudDir(root, user);
            legacy = spec.LegacyDir(root, user);
            Directory.CreateDirectory(local); pending = Join(local, "pending.txt"); Directory.CreateDirectory(P.GetDirectoryName(save));
            status = Join(local, "status.txt"); baseline = Join(local, "base.txt"); cloud = Join(dir, name);
            using (var m = new Mutex(false, "Local\\SoulsCloud" + id))
            {
                if (!m.WaitOne(0)) return 3;
                try
                {
                    if (mode == "confirm")
                    {
                        if (File.Exists(pending) && File.Exists(status) && File.ReadAllText(status) == "pending"
                            && !Offline() && !Running(game)) Confirm(File.ReadAllText(pending));
                        return 0;
                    }
                    bool launch = mode != "seed" && mode != "restore" && mode != "check" && mode != "after";
                    if (launch && !String.Equals(P.GetFileName(mode), game + ".exe", StringComparison.OrdinalIgnoreCase)) throw new Exception("游戏启动路径不匹配。");
                    Sync(mode);
                    if (File.ReadAllText(status) == "offline" || File.ReadAllText(status) == "conflict" || File.ReadAllText(status) == "idle") return 4;
                    if (launch)
                    {
                        bool offlinePlay = File.ReadAllText(status) == "localplay";
                        Mark(status, offlinePlay ? "offline" : "playing");
                        var psi = new ProcessStartInfo(mode, string.Join(" ", args.Skip(2).Select(v => "\"" + v.Replace("\"", "\\\"") + "\""))) { UseShellExecute = false, WorkingDirectory = P.GetDirectoryName(P.GetFullPath(mode)) };
                        using (var p = Process.Start(psi)) { p.WaitForExit(); }
                        Thread.Sleep(1800);
                        if (offlinePlay) Backup(save, Hash(save));
                        else Sync("after");
                    }
                }
                finally { m.ReleaseMutex(); }
            }
            return 0;
        }
        catch (Exception e)
        {
            if (status != null)
            {
                if (!File.Exists(status) || (File.ReadAllText(status) != "conflict" && File.ReadAllText(status) != "offline")) Mark(status, "error");
                File.WriteAllText(Join(local, "error.txt"), e.Message);
            }
            if (!test && args.Length > 1 && args[1] != "seed" && args[1] != "confirm") MessageBox.Show(e.Message, game + " · OneDrive");
            return 1;
        }
    }
}
