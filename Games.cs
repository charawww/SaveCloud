using System.IO;

// Folder names are persistent storage keys. Renaming one requires migration.
internal sealed class GameSpec
{
    internal readonly string Id, Folder, Process, FileName;
    internal readonly long Size;
    internal static readonly GameSpec[] All = {
        new GameSpec("335300", "DARK SOULS II Scholar of the First Sin", "DarkSoulsII", "DS2SOFS0000.sl2", 8251680),
        new GameSpec("374320", "DARK SOULS III", "DarkSoulsIII", "DS30000.sl2", 9307472)
    };
    GameSpec(string id, string folder, string process, string fileName, long size)
    {
        Id = id; Folder = folder; Process = process; FileName = fileName; Size = size;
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
        return Path.Combine(roaming, Process, account, FileName);
    }
}
