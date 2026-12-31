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
    static string id, game, save, dir, cloud, local, baseline, status;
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
    static void Write(string p, string src, string hash)
    {
        var tmp = p + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.Copy(src, tmp);
            if (Hash(tmp) != hash) throw new Exception("复制校验失败");
            if (File.Exists(p)) File.Replace(tmp, p, null); else File.Move(tmp, p);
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
        var files = Directory.GetFiles(b, "*.sl2").OrderByDescending(x => x).ToArray();
        if (files.Length > 0 && files[0].EndsWith(h + ".sl2") && Hash(files[0]) == h) return;
        Write(Join(b, DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff") + "-" + h + ".sl2"), p, h);
        foreach (var f in files.Skip(19)) if (System.Text.RegularExpressions.Regex.IsMatch(P.GetFileName(f), @"^\d{8}-\d{6}-\d{7}-[A-F0-9]{64}\.sl2$")) File.Delete(f);
    }
    [DllImport("cldapi.dll")] static extern uint CfGetPlaceholderStateFromFindData(IntPtr info);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindFirstFile(string name, IntPtr data);
    [DllImport("kernel32.dll")] static extern bool FindClose(IntPtr h);
    [DllImport("ntdll.dll")] static extern sbyte RtlSetProcessPlaceholderCompatibilityMode(sbyte mode);
    static bool Synced()
    {
        if (test) return true;
        RtlSetProcessPlaceholderCompatibilityMode(2);
        IntPtr data = Marshal.AllocHGlobal(1024);
        try
        {
            var f = FindFirstFile(cloud, data); if (f == new IntPtr(-1)) return false;
            FindClose(f);
            uint state = CfGetPlaceholderStateFromFindData(data);
            return state != uint.MaxValue && (state & 9) == 9;
        }
        finally { Marshal.FreeHGlobal(data); }
    }
    static bool Running(string n) { return Process.GetProcessesByName(n).Length > 0; }
    static void Sync(string mode)
    {
        if (!test && Running(game)) throw new Exception("请先退出游戏。");
        var previous = File.Exists(status) ? File.ReadAllText(status) : "idle"; Mark(status, "checking");
        string a = Hash(save), b = Hash(cloud), c = File.Exists(baseline) ? File.ReadAllText(baseline) : "";
        if (!test && !Running("OneDrive")) { Backup(save, a); throw new Exception("请打开 OneDrive 后重试。"); }
        if (Directory.GetFiles(dir, "*.sl2").Any(x => !x.Equals(cloud, StringComparison.OrdinalIgnoreCase))) throw new Exception("发现 OneDrive 冲突副本，请先核对同步目录。");
        if (a == "" && b == "" && c == "" && mode != "restore") { Mark(status, "empty"); return; }
        if (a == "" && b == "" && mode != "restore") throw new Exception("之前的存档已找不到，请先检查 OneDrive 或恢复历史存档。");
        if (mode == "seed" && b != "" && a != b)
        {
            Mark(status, a == "" ? "idle" : "conflict");
            return;
        }
        if (mode == "restore")
        {
            using (var d = new OpenFileDialog { InitialDirectory = Join(local, "history"), Filter = "存档|*.sl2" })
            {
                if (d.ShowDialog() != DialogResult.OK) { Mark(status, previous); return; }
                var h = Hash(d.FileName);
                if (!d.FileName.EndsWith(h + ".sl2") || P.GetDirectoryName(d.FileName) != Join(local, "history")) throw new Exception("请选择本机历史备份。");
                if (MessageBox.Show("将选中的历史存档恢复到游戏和 OneDrive？", game, MessageBoxButtons.YesNo) != DialogResult.Yes) { Mark(status, previous); return; }
                byte[] bytes = File.ReadAllBytes(d.FileName);
                Backup(save, a); Backup(cloud, b);
                string t = Join(local, "restore.tmp"); File.WriteAllBytes(t, bytes);
                if (Hash(save) != a || Hash(cloud) != b || Running(game)) throw new Exception("存档状态已变化，请重试。");
                Write(save, t, h); File.Delete(t); a = h; c = b;
            }
        }
        if (a != b)
        {
            bool pull = a == c && b != "" && mode != "after", push = b == c && a != "";
            if (!pull && !push)
            {
                Mark(status, "conflict");
                if (test || mode == "after") throw new Exception("两端进度有冲突，已暂停。下次启动时请选择。");
                var r = MessageBox.Show("两边进度不同。保留哪一份？\n是 = 本机 " + File.GetLastWriteTime(save) + "\n否 = OneDrive " + File.GetLastWriteTime(cloud) + "\n取消 = 暂停同步", game, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button3);
                if (r == DialogResult.Cancel) return;
                pull = r == DialogResult.No;
            }
            Backup(save, a); Backup(cloud, b);
            if (Hash(save) != a || Hash(cloud) != b || (!test && Running(game))) throw new Exception("存档状态已变化，请重试。");
            if (pull) { if (b == "" || !Synced()) throw new Exception("请等 OneDrive 同步完成。"); Write(save, cloud, b); }
            else { if (a == "") throw new Exception("没有本机存档。"); Write(cloud, save, a); }
        }
        string final = Hash(save);
        if (final == "" || Hash(cloud) != final) throw new Exception("同步校验失败");
        Backup(save, final); Mark(baseline, final);
        Mark(status, "pending");
        for (int i = 0; i <= (mode == "after" || mode == "restore" ? 90 : 2); i++)
        {
            if (Synced()) { Mark(status, "ok"); break; }
            Thread.Sleep(1000);
        }
    }
    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            id = args[0]; if (id != "335300" && id != "374320") return 2;
            bool ds2 = id == "335300"; game = ds2 ? "DarkSoulsII" : "DarkSoulsIII";
            size = ds2 ? 8251680 : 9307472;
            string name = ds2 ? "DS2SOFS0000.sl2" : "DS30000.sl2";
            string mode = args[1];
#if TEST
   test=true;size=4;
   string root=args[2];local=Join(root,"local",id);dir=Join(root,"cloud",id);save=Join(local,name);
#else
            if (!File.Exists(Join(AppDomain.CurrentDomain.BaseDirectory, "enabled.txt"))) { if (mode == "seed" || mode == "restore" || mode == "check") return 5; if (!String.Equals(P.GetFileName(mode), game + ".exe", StringComparison.OrdinalIgnoreCase)) return 2; using (var proc = Process.Start(mode, string.Join(" ", args.Skip(2)))) proc.WaitForExit(); return 0; }
            string user = File.ReadAllText(Join(AppDomain.CurrentDomain.BaseDirectory, "account.txt")).Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(user, "^[0-9a-f]{16}$")) return 2;
            if (mode != "seed")
            {
                long active = Convert.ToInt64(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess", "ActiveUser", 0));
                if ((76561197960265728L + active).ToString("x16") != user) throw new Exception("当前 Steam 账号与配置不符。");
            }
            string od = (string)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\OneDrive\Accounts\Personal", "UserFolder", null);
            if (!Directory.Exists(od)) throw new Exception("未找到个人 OneDrive。");
            dir = Join(od, "SoulsCloud", user, id);
            local = Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SoulsCloud", id);
            save = Join(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), game, user, name);
#endif
            Directory.CreateDirectory(local); Directory.CreateDirectory(dir); Directory.CreateDirectory(P.GetDirectoryName(save));
            status = Join(local, "status.txt"); baseline = Join(local, "base.txt"); cloud = Join(dir, name);
            using (var m = new Mutex(false, "Local\\SoulsCloud" + id))
            {
                if (!m.WaitOne(0)) return 3;
                try
                {
                    bool launch = mode != "seed" && mode != "restore" && mode != "check" && mode != "after";
                    if (launch && !String.Equals(P.GetFileName(mode), game + ".exe", StringComparison.OrdinalIgnoreCase)) throw new Exception("游戏启动路径不匹配。");
                    Sync(mode);
                    if (File.ReadAllText(status) == "conflict" || File.ReadAllText(status) == "idle") return 4;
                    if (launch)
                    {
                        Mark(status, "playing");
                        var psi = new ProcessStartInfo(mode, string.Join(" ", args.Skip(2).Select(v => "\"" + v.Replace("\"", "\\\"") + "\""))) { UseShellExecute = false, WorkingDirectory = P.GetDirectoryName(P.GetFullPath(mode)) };
                        using (var p = Process.Start(psi)) { p.WaitForExit(); }
                        Thread.Sleep(1800); Sync("after");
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
                if (!File.Exists(status) || File.ReadAllText(status) != "conflict") Mark(status, "error");
                File.WriteAllText(Join(local, "error.txt"), e.Message);
            }
            if (!test && args.Length > 1 && args[1] != "seed") MessageBox.Show(e.Message, game + " · OneDrive");
            return 1;
        }
    }
}



