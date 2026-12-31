using System;
using System.IO;

// Folder names are persistent storage keys. Renaming one requires migration.
internal sealed partial class GameSpec
{
    internal readonly string Id, Folder, Process, FileName;
    internal readonly long Size;
    readonly string SaveTemplate;
    GameSpec(string id, string folder, string process, string saveTemplate, string fileName, long size)
    {
        Id = id;
        Folder = folder;
        Process = process;
        SaveTemplate = saveTemplate;
        FileName = fileName;
        Size = size;
    }
    internal string CloudDir(string root, string account)
    {
        return Path.Combine(root, "cloud", Folder, "存档", account);
    }
    internal string LegacyDir(string root, string account)
    {
        return Path.Combine(root, "SoulsCloud", account, Id);
    }
    internal string SavePath(string roaming, string account)
    {
        var segments = SaveTemplate.Split('/');
        switch (segments[0])
        {
            case "%APPDATA%": segments[0] = roaming; break;
            case "%LOCALAPPDATA%": segments[0] = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); break;
            case "%DOCUMENTS%": segments[0] = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments); break;
            default: throw new InvalidDataException("无法识别存档根目录。");
        }
        if (String.IsNullOrEmpty(segments[0])) throw new DirectoryNotFoundException("找不到存档根目录。");
        for (int i = 1; i < segments.Length; ++i)
            if (segments[i] == "{SteamID}") segments[i] = account;
        return Path.Combine(Path.Combine(segments), FileName);
    }
}
