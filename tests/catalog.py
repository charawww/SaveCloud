"""Exercise catalog generation in a temporary directory, never in the release catalog."""
import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "Installer"))
from catalog import definitions, generate

games = definitions(ROOT / "Games")
compiled = (ROOT / "work/Catalog.g.cs").read_text(encoding="utf8")
patch = (ROOT / "work/Plugin/backend/main.lua").read_text(encoding="utf8")
assert compiled.count('new GameSpec(') == len(games)
assert patch.count("e.details.unAppID===") == len(games)
for game in games:
    key = str(game["appId"])
    assert 'new GameSpec("' + key + '"' in compiled
    assert 'id == "' + key + '"' in patch and "e.details.unAppID===" + key in patch

with tempfile.TemporaryDirectory(dir=ROOT / "work") as temp:
    base = Path(temp)
    folder = base / "Games"
    folder.mkdir()
    for path in (ROOT / "Games").glob("*.json"):
        (folder / path.name).write_bytes(path.read_bytes())
    extra = folder / "Example.json"
    specimen = dict(name="Fixture", appId=91726541, process="GameApp.exe",
                    savePath="%APPDATA%/Vendor/Progress/{SteamID}", saveFiles=["Slot.sav"], sizeBytes=1234)
    for invalid in [dict(appId=games[0]["appId"]), dict(name=games[0]["name"].lower()),
                    dict(savePath=games[0]["savePath"],saveFiles=games[0]["saveFiles"]),
                    dict(savePath="%APPDATA%/../Secrets"), dict(savePath="C:/Bad"),
                    dict(process="invalid"), dict(saveFiles=["*.sav"]), dict(saveFiles=[]),
                    dict(saveFiles=["one.sav","two.sav"]),dict(sizeBytes=0), dict(appId=True)]:
        extra.write_text(json.dumps({**specimen, **invalid}),encoding="utf8")
        try:
            definitions(folder)
        except ValueError:
            continue
        raise AssertionError(invalid)
    extra.write_text(json.dumps(specimen),encoding="utf8")
    generate(folder,base)
    lua=(base/"Plugin/backend/main.lua").read_text(encoding="utf8")
    assert 'id == "91726541"' in lua and 'e.details.unAppID===91726541' in lua
    assert "91726541" not in compiled and "91726541" not in patch
    probe=base/"Probe.cs"
    probe.write_text(r'''using System;
using System.IO;
using System.Linq;
class Probe {
    static int Main() {
        var game = GameSpec.All.Single(g => g.Id=="91726541");
        return game.Process=="GameApp" && game.Size==1234 &&
            game.SavePath("sandbox","abc")==@"sandbox\Vendor\Progress\abc\Slot.sav" &&
            game.CloudDir("cloudroot","abc")==@"cloudroot\cloud\Fixture\存档\abc" ? 0 : 1;
    }
}''',encoding="utf8")
    csc=Path(os.environ["WINDIR"])/"Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    for source,exe in [(probe,"probe.exe"),(ROOT/"Core/SoulsCloud.cs","sync.exe")]:
        subprocess.run([csc,"/nologo","/codepage:65001","/define:TEST","/out:"+str(base/exe),
                        source,ROOT/"Core/GameSpec.cs",base/"Catalog.g.cs"],check=True)
    subprocess.run([base/"probe.exe"],check=True)
    local=base/"local/91726541"
    local.mkdir(parents=True)
    (local/"Slot.sav").write_bytes(b"SAVE")
    subprocess.run([base/"sync.exe","91726541","seed",base],check=True)
    assert (base/"cloud/Fixture/存档/test/Slot.sav").read_bytes()==b"SAVE"
    assert len(list((local/"history").glob("*.sav")))==1
print("Catalog constraints, path resolution, Steam filters, isolated .sav adapter OK")
