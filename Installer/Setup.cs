using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using P = System.IO.Path;

class Setup
{
    const string Title = "SaveCloud 1.4 · Steam / OneDrive";
    const string Plugin = "local.savecloud";
    static string steam, home, od, roam, account, vdf, exe, originalVdf;
    static bool remove, migrating;
    static string oldHome;
    static string ExistingHome { get { return migrating ? oldHome : home; } }
    static void DetectPreviousVersion()
    {
        oldHome = J(P.GetDirectoryName(home), "SoulsCloud");
        migrating = File.Exists(J(oldHome, "account.txt"));
        Require(!migrating || !Directory.Exists(home), "新旧目录同时存在，请先核对两个目录的存档和备份。未修改文件。");
        Require(!Directory.Exists(home) || File.Exists(J(home, "account.txt")) ||
            !Directory.EnumerateFileSystemEntries(home).Any(), "SaveCloud 目录已被其他程序使用。");
    }
    static List<string> ids = new List<string>();
    static Dictionary<string, byte[]> changes = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
    static UTF8Encoding utf = new UTF8Encoding(false, true);
    static string J(params string[] parts) { return P.Combine(parts); }
    static void Require(bool ok, string text) { if (!ok) throw new Exception(text); }
    static bool Running(string n) { return Process.GetProcessesByName(n).Length > 0; }
    static void Closed()
    {
#if !TEST
        foreach (var n in GameSpec.All.Select(g => g.Process).Concat(new[] { "steam", "SaveCloud", "SoulsCloud" }))
            Require(!Running(n), "请先退出游戏，从 Steam 左上角选择「Steam → 退出」，等同步完成后再运行安装程序。");
#endif
    }
    static byte[] Resource(string key)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(key))
        using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
    }
    static void Put(string path, string text) { changes[path] = utf.GetBytes(text); }
    static string Read(string p) { return utf.GetString(File.ReadAllBytes(p)); }
    static void Write(string file, byte[] data)
    {
        if (data == null) { File.Delete(file); return; }
        Directory.CreateDirectory(P.GetDirectoryName(file));
        string tmp = file + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllBytes(tmp, data);
            if (File.Exists(file)) File.Replace(tmp, file, null); else File.Move(tmp, file);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    static void Account()
    {
        string binding = J(ExistingHome, "account.txt");
        if (remove && File.Exists(binding)) account = Read(binding).Trim();
        else
        {
            var users = Regex.Matches(Read(J(steam, "config", "loginusers.vdf")), "\"(7656[0-9]{13})\"\\s*\\{([^{}]+)\\}").Cast<Match>();
            var latest = users.OrderByDescending(x => long.Parse("0" + Regex.Match(x.Groups[2].Value, "(?i)\"timestamp\"\\s*\"([0-9]+)\"").Groups[1].Value)).FirstOrDefault();
            Require(latest != null, "请先登录 Steam 并正常退出。");
            account = long.Parse(latest.Groups[1].Value).ToString("x16");
            Require(!File.Exists(binding) || Read(binding).Trim() == account, "已绑定其他账号，请切回原账号。");
        }
        Require(Regex.IsMatch(account, "^[0-9a-f]{16}$"), "本机账号配置异常。");
        long uid = Convert.ToInt64(account, 16) - 76561197960265728L;
        vdf = J(steam, "userdata", uid.ToString(), "config", "localconfig.vdf");
        Require(File.Exists(vdf), "请先启动 Steam 并登录要使用的账号。");
    }
    static void LaunchOptions()
    {
        string original = originalVdf = Read(vdf), v = original, nl = v.Contains("\r\n") ? "\r\n" : "\n";
        string libraries = J(steam, "steamapps", "libraryfolders.vdf");
        string installed = File.Exists(libraries) ? Read(libraries) : null;
        foreach (GameSpec spec in GameSpec.All)
        {
            string id = spec.Id, name = spec.FileName;
            string folder = spec.Process;
            var blocks = Regex.Matches(v, "(?m)^([\\t ]*)\"" + id + "\"\\s*\\{[\\s\\S]*?^\\1\\}");
            bool exists = File.Exists(spec.SavePath(roam, account)) || File.Exists(J(spec.CloudDir(od, account), name)) || File.Exists(J(spec.LegacyDir(od, account), name));
            if (installed != null) exists = Regex.IsMatch(installed, "(?m)^\\s*\"" + id + "\"\\s+\"[0-9]+\"\\s*$");
            if (!remove && !exists && (!migrating || blocks.Count == 0)) continue;
            if (blocks.Count == 0 && !remove)
            {
                var apps = Regex.Matches(v, "(?im)^\\s*\"Steam\"\\s*\\{\\s*?\\n([\\t ]*)\"apps\"\\s*\\{");
                Require(apps.Count == 1, "无法定位 Steam 应用配置，请先启动一次游戏再重试。");
                var indent = apps[0].Groups[1].Value + "\t";
                v = v.Insert(apps[0].Index + apps[0].Length, nl + indent + "\"" + id + "\"" + nl + indent + "{" + nl + indent + "}");
                blocks = Regex.Matches(v, "(?m)^([\\t ]*)\"" + id + "\"\\s*\\{[\\s\\S]*?^\\1\\}");
            }
            if (blocks.Count == 0) continue;
            Require(blocks.Count == 1, "无法唯一定位 " + folder + " 的配置，未修改 Steam。");
            Match block = blocks[0];
            string arg = "\\\"" + exe.Replace("\\", "\\\\") + "\\\" " + id + " %command%";
            string line = block.Groups[1].Value + "\t\"LaunchOptions\"\t\t\"" + arg + "\"";
            Match opt = Regex.Match(block.Value, "(?im)^[\\t ]*\"LaunchOptions\"[\\t ]*\"(.*)\"[\\t ]*\\r?$");
            bool ours = opt.Success && opt.Groups[1].Value == arg;
            string legacyArg = "\\\"" + J(oldHome, "SoulsCloud.exe").Replace("\\", "\\\\") + "\\\" " + id + " %command%";
            bool legacy = migrating && opt.Success && opt.Groups[1].Value == legacyArg;
            if (!exists && !remove && !legacy) continue;
            if (remove)
            {
                if (!ours && !legacy) continue;
                int start = block.Index + opt.Index;
                v = v.Remove(start, v.IndexOf('\n', start) - start + 1);
            }
            else
            {
                Require(!opt.Success || ours || legacy || opt.Groups[1].Length == 0, folder + " 已有自定义启动项。请先自行保存并清空，安装程序不会覆盖。");
                if (!ours)
                {
                    if (opt.Success) v = v.Remove(block.Index + opt.Index, opt.Length).Insert(block.Index + opt.Index, line + (opt.Value.EndsWith("\r") ? "\r" : ""));
                    else v = v.Insert(block.Index + block.Value.IndexOf('{') + 1, nl + line);
                }
            }
            ids.Add(id);
        }
        Require(!migrating || v.IndexOf("SoulsCloud.exe", StringComparison.OrdinalIgnoreCase) < 0,
            "自定义启动项仍引用旧版，请先检查。未修改文件。");
        Require(!remove || v.IndexOf("SaveCloud.exe", StringComparison.OrdinalIgnoreCase) < 0,
            "有启动项仍引用 SaveCloud.exe。请检查自定义启动项，未卸载任何文件。");
        Require(remove || ids.Count > 0, "未检测到可配置的游戏。请先在 Steam 中运行游戏并存档，退出后重试。换机时请先等 OneDrive 下载完成。");
        if (v != original)
        {
            Put(J(home, "config-backups", DateTime.UtcNow.Ticks + ".vdf"), original);
            Put(vdf, v);
        }
    }
    static void Framework()
    {
        string root = J(steam, "millennium"), dll = J(steam, "wsock32.dll"), cfg = J(root, "config", "config.json"), star = J(root, "plugins", Plugin + ".star");
        bool found = File.Exists(J(root, "lib", "millennium.dll")) && File.Exists(dll);
        if (!remove && !found)
        {
            Require(!File.Exists(dll) && !File.Exists(J(root, "lib", "millennium.dll")), "检测到其他加载器或不完整的 Millennium，已停止。");
            using (var z = new ZipArchive(new MemoryStream(Resource("framework")), ZipArchiveMode.Read))
            {
                foreach (var f in z.Entries)
                {
                    if (f.Name == "") continue;
                    string p = P.GetFullPath(J(steam, f.FullName));
                    Require((p == dll || p.StartsWith(root + P.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) && !File.Exists(p), "框架文件冲突：" + f.Name);
                    using (var m = new MemoryStream()) { using (var s = f.Open()) s.CopyTo(m); changes[p] = m.ToArray(); }
                }
            }
            Put(J(root, "SaveCloud-Millennium-LICENSE.txt"), utf.GetString(Resource("license")));
        }
        if (!remove || File.Exists(cfg))
        {
            var js = new JavaScriptSerializer();
            var conf = js.Deserialize<Dictionary<string, object>>(File.Exists(cfg) ? Read(cfg).TrimStart('\ufeff') : "{}");
            if (!conf.ContainsKey("plugins")) conf["plugins"] = new Dictionary<string, object>();
            var plugins = (Dictionary<string, object>)conf["plugins"];
            var enabled = plugins.ContainsKey("enabledPlugins") ? js.ConvertToType<List<string>>(plugins["enabledPlugins"]) : new List<string>();
            bool removedOld = migrating && enabled.RemoveAll(n => n == "local.soulscloud") > 0;
            bool has = enabled.Contains(Plugin);
            if (has == remove || removedOld)
            {
                if (remove) enabled.RemoveAll(n => n == Plugin); else if (!has) enabled.Add(Plugin);
                plugins["enabledPlugins"] = enabled;
                if (File.Exists(cfg)) Put(J(home, "config-backups", DateTime.UtcNow.Ticks + ".json"), Read(cfg));
                Put(cfg, js.Serialize(conf));
            }
        }
        if (migrating)
        {
            string oldPlugin = J(root, "plugins", "local.soulscloud.star");
            if (File.Exists(oldPlugin)) changes[oldPlugin] = null;
            if (File.Exists(J(oldHome, "SoulsCloud.exe"))) changes[J(home, "SoulsCloud.exe")] = null;
        }
        if (remove)
        {
            foreach (string p in new[] { star, exe, J(home, "enabled.txt") }) if (File.Exists(p)) changes[p] = null;
        }
        else
        {
#if !TEST
            string cid = Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\OneDrive\Accounts\Personal", "cid", ""));
            Require(!String.IsNullOrWhiteSpace(cid), "无法确认个人 OneDrive 账号，请检查登录状态。");
            string binding = J(ExistingHome, "drive.txt");
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                string fingerprint = BitConverter.ToString(sha.ComputeHash(utf.GetBytes(cid.ToUpperInvariant())));
                Require(!File.Exists(binding) || Read(binding) == fingerprint, "个人 OneDrive 账号已变化，请切回原账号。");
                Put(J(home, "drive.txt"), fingerprint);
            }
#endif
            changes[star] = Resource("plugin"); changes[exe] = Resource("launcher");
            Put(J(home, "account.txt"), account); Put(J(home, "enabled.txt"), "OneDrive Personal");
        }
    }
    static void Commit()
    {
        Closed();
        Require(Read(vdf) == originalVdf, "Steam 配置刚刚发生变化，请关闭 Steam 后重新安装。");
        var rollback = new Stack<Action>();
        try
        {
            if (migrating)
            {
                Directory.Move(oldHome, home);
                rollback.Push(() => Directory.Move(home, oldHome));
            }
            foreach (var pair in changes)
            {
                string path = pair.Key;
                byte[] old = File.Exists(path) ? File.ReadAllBytes(path) : null;
                Write(path, pair.Value);
                rollback.Push(() => Write(path, old));
                Require(pair.Value == null ? !File.Exists(path) : File.ReadAllBytes(path).SequenceEqual(pair.Value), "写入校验失败。");
            }
        }
        catch
        {
            var failed = new List<string>();
            foreach (var action in rollback) try { action(); } catch (Exception e) { failed.Add(e.Message); }
            if (failed.Count > 0) throw new Exception("部分文件未能回滚，请检查：" + string.Join("\n", failed));
            throw;
        }
    }
    [STAThread]
    static int Main(string[] args)
    {
        try
        {
#if TEST
   string root=P.GetFullPath(args[0]);steam=J(root,"Steam");home=J(root,"Local","SaveCloud");roam=J(root,"Roaming");od=J(root,"OneDrive");remove=args[1]=="remove"; DetectPreviousVersion();
#else
            Require(Environment.Is64BitOperatingSystem, "仅支持 64 位 Windows。");
            steam = P.GetFullPath((string)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", "") ?? "").TrimEnd('\\');
            home = J(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SaveCloud");
            roam = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            od = (string)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\OneDrive\Accounts\Personal", "UserFolder", "") ?? "";
            Require(File.Exists(J(steam, "steam.exe")), "找不到 Steam，请先登录一次。");
            DetectPreviousVersion();
            if (File.Exists(J(home, "SaveCloud.exe")) || migrating)
            {
                var choice = MessageBox.Show("是  ·  安装或更新\n否  ·  卸载 SaveCloud，保留存档、备份和共享的 Millennium\n取消  ·  退出", Title, MessageBoxButtons.YesNoCancel);
                if (choice == DialogResult.Cancel) return 0;
                remove = choice == DialogResult.No;
            }
            Require(remove || (Directory.Exists(od) && Running("OneDrive")), "请先启动并登录个人版 OneDrive。");
#endif
            Closed(); exe = J(home, "SaveCloud.exe"); Account(); LaunchOptions(); Framework();
#if !TEST
            string games = string.Join("、", GameSpec.All.Where(g => ids.Contains(g.Id)).Select(g => g.Folder));
            string msg = remove ? "移除 SaveCloud 插件和它添加的启动项？\n保留存档、历史、账号绑定和 Millennium。" :
             "为 " + games + " 配置启动项，并启用 Millennium 界面插件？\n\nSteam ID 尾号 " + Convert.ToInt64(account, 16).ToString().Substring(13) + "\n个人 OneDrive：" + J(od, "cloud") + "\n\n将备份 Steam 配置并同步游戏存档。请先确认 OneDrive 已同步。Millennium 会加载到 Steam 客户端。";
            if (MessageBox.Show(msg, Title, MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return 0;
#endif
            Commit();
#if !TEST
            if (remove) { MessageBox.Show("已卸载 SaveCloud。存档和备份已保留。", Title); return 0; }
            string summary = "";
            foreach (var id in ids)
            {
                using (var p = Process.Start(new ProcessStartInfo(exe, id + " seed") { UseShellExecute = false }))
                {
                    p.WaitForExit();
                    var state = J(home, id, "status.txt");
                    string value = File.Exists(state) ? Read(state) : "";
                    string label = p.ExitCode == 1 ? "同步失败，请检查本机 error.txt" : value == "conflict" ? "存档冲突，启动时选择" :
                        value == "offline" ? "OneDrive 未运行" : value == "empty" ? "等待首次存档" :
                        p.ExitCode != 0 ? "首次启动时检查存档" : value == "ok" ? "已是最新" : "等待 OneDrive 同步";
                    summary += GameSpec.All.Single(g => g.Id == id).Folder + " · " + label + "\n";
                }
            }
            if (MessageBox.Show("配置已写入。\n" + summary + "\n现在打开 Steam 吗？", Title, MessageBoxButtons.YesNo) == DialogResult.Yes) Process.Start(J(steam, "steam.exe"));
#endif
            return 0;
        }
        catch (Exception e)
        {
#if TEST
   Console.Error.WriteLine(e.Message);
#else
            MessageBox.Show(e.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
#endif
            return 1;
        }
    }
}
