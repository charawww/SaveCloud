"""Isolated installer tests. No real Steam, registry or OneDrive access."""
from pathlib import Path
import subprocess, tempfile, json

def run(root, action="install", success=True):
    p = subprocess.run(["work/setup-test.exe", str(root), action],capture_output=True)
    assert (p.returncode == 0) == success, (action, p.stderr)

with tempfile.TemporaryDirectory(dir="work") as temp:
    root = Path(temp) / "路径 with spaces"
    steam = root / "Steam"
    local = root / "Local/SaveCloud"
    vdf = steam / "userdata/123/config/localconfig.vdf"
    vdf.parent.mkdir(parents=True)
    (steam / "config").mkdir()
    uid = 76561197960265728 + 123
    (steam / "config/loginusers.vdf").write_text(
        f'"{uid-1}"\n{{\n"timestamp" "1"\n}}\n"{uid}"\n{{\n"timestamp" "2"\n}}')
    original = b'"apps"\r\n{\r\n\t"335300"\r\n\t{\r\n\t}\r\n\t"374320"\r\n\t{\r\n\t}\r\n\t"99"\r\n\t{\r\n\t\t"LaunchOptions" "keep"\r\n\t}\r\n}\r\n'
    vdf.write_bytes(original)
    run(root, success=False)
    a = root / "Roaming/DarkSoulsII" / f"{uid:016x}" / "DS2SOFS0000.sl2"
    a.parent.mkdir(parents=True)
    a.write_bytes(b"fake")
    dll = steam / "wsock32.dll"
    dll.write_bytes(b"other")
    run(root,success=False)
    assert dll.read_bytes()==b"other" and vdf.read_bytes()==original
    dll.unlink()
    vdf.write_bytes(original.replace(b'"335300"\r\n\t{',b'"335300"\r\n\t{\r\n\t\t"LaunchOptions" "custom"'))
    run(root,success=False)
    assert b"custom" in vdf.read_bytes() and not dll.exists()
    vdf.write_bytes(original)
    run(root)
    assert vdf.read_bytes().count(b"%command%")==1
    assert (local / "SaveCloud.exe").read_bytes()==Path("work/SaveCloud.exe").read_bytes()
    assert dll.exists()
    cfg=steam / "millennium/config/config.json"
    options=json.loads(cfg.read_text())
    options["plugins"]["enabledPlugins"].append("another")
    options["extra"]={"nested":True}
    cfg.write_text(json.dumps(options))
    b=root / "OneDrive/SoulsCloud" / f"{uid:016x}" / "374320/DS30000.sl2"
    b.parent.mkdir(parents=True)
    b.write_bytes(b"fake2")
    run(root)
    updated=vdf.read_bytes()
    assert updated.count(b"%command%")==2 and b'"keep"' in updated
    # Recreate the previous install including state that must survive a rename.
    old = local.with_name("SoulsCloud")
    local.rename(old)
    (old/"SaveCloud.exe").rename(old/"SoulsCloud.exe")
    previous=updated.replace(b"SaveCloud",b"SoulsCloud")
    vdf.write_bytes(previous)
    plugins=steam/"millennium/plugins"
    (plugins/"local.savecloud.star").rename(plugins/"local.soulscloud.star")
    cfg.write_bytes(cfg.read_bytes().replace(b"local.savecloud",b"local.soulscloud"))
    history=Path("335300/history/test.sl2")
    (old/history).parent.mkdir(parents=True)
    (old/history).write_bytes(b"protected")
    local.mkdir()
    run(root,success=False)
    assert (old/history).read_bytes()==b"protected" and previous==vdf.read_bytes()
    local.rmdir()
    run(root)
    assert not old.exists() and (local/history).read_bytes()==b"protected"
    assert not (local/"SoulsCloud.exe").exists() and (local/"SaveCloud.exe").exists()
    assert not (plugins/"local.soulscloud.star").exists() and (plugins/"local.savecloud.star").exists()
    assert sorted(json.loads(cfg.read_text())["plugins"]["enabledPlugins"])==["another","local.savecloud"]
    assert updated==vdf.read_bytes()
    print("SoulsCloud upgrade, collision protection, launch options and history OK")
    run(root)
    assert updated==vdf.read_bytes()
    run(root,"remove")
    assert vdf.read_bytes()==original and not (local/"SaveCloud.exe").exists()
    assert json.loads(cfg.read_text())=={"plugins":{"enabledPlugins":["another"]},"extra":{"nested":True}}
    assert a.read_bytes()==b"fake" and b.read_bytes()==b"fake2" and dll.exists()
    print("Setup, update, both games, conflicts, uninstall and preservation OK")

for game, other in [("335300","374320"),("374320","335300")]:
    with tempfile.TemporaryDirectory(dir="work") as temp:
        root=Path(temp)
        steam=root/"Steam"
        (steam/"config").mkdir(parents=True)
        (steam/"config/loginusers.vdf").write_text(f'"{uid}"\n{{\n"timestamp" "1"\n}}')
        (steam/"steamapps").mkdir()
        (steam/"steamapps/libraryfolders.vdf").write_text(f'"apps"\n{{\n\t"{game}"\t\t"123"\n}}\n')
        vdf=steam/"userdata/123/config/localconfig.vdf"
        vdf.parent.mkdir(parents=True)
        vdf.write_bytes(b'\t"Steam"\r\n\t{\r\n\t\t"apps"\r\n\t\t{\r\n\t\t}\r\n\t}\r\n"apps"\r\n{\r\n}\r\n')
        run(root)
        text=vdf.read_text()
        assert text.count("%command%")==1 and game+" %command%" in text and other not in text
        run(root)
        assert text==vdf.read_text()
        run(root,"remove")
        assert "%command%" not in vdf.read_text()
        print(game,"only, no save or prior launch: OK")

