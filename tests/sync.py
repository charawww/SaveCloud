import subprocess as sp,tempfile,pathlib as pl
for i,n in [('335300','DS2SOFS0000.sl2'),('374320','DS30000.sl2')]:
 with tempfile.TemporaryDirectory(dir='work') as d:
  a=pl.Path(d)/'local'/i/n;b=pl.Path(d)/'cloud'/('DARK SOULS III' if i=='374320' else 'DARK SOULS II Scholar of the First Sin')/'存档'/'test'/n
  a.parent.mkdir(parents=True)
  def run(m='check',ret=0):
   r=sp.run(['work/test.exe',i,m,d]);assert r.returncode==ret,(r.returncode, (a.parent/'error.txt').read_text(encoding='utf-8') if (a.parent/'error.txt').exists() else m)
  run('seed');assert (a.parent/'status.txt').read_text()=='empty'
  a.write_bytes(b'AAAA');run('after');assert b.read_bytes()==a.read_bytes()
  a.unlink();(a.parent/'base.txt').unlink()
  run('seed',4);assert not a.exists()
  run();assert a.read_bytes()==b'AAAA'
  b.write_bytes(b'BBBB');run();assert a.read_bytes()==b'BBBB'
  a.write_bytes(b'CCCC');run('after');assert b.read_bytes()==b'CCCC'
  a.write_bytes(b'DDDD');b.write_bytes(b'EEEE');run(ret=1);assert a.read_bytes()==b'DDDD' and b.read_bytes()==b'EEEE'
  b.write_bytes(b'X');run(ret=1);assert a.read_bytes()==b'DDDD'
  b.write_bytes(b'CCCC');run()
  for x in range(22):
   a.write_bytes(('%04d'%x).encode());run('after')
  assert len(list((a.parent/'history').glob('*.sl2')))==20
  # Delayed upload followed by a stale OneDrive download must not revert local progress.
  base=a.parent/'base.txt'; status=a.parent/'status.txt'; wait=pl.Path(d)/'pending'
  old_base=base.read_text(); old_bytes=b.read_bytes()
  wait.touch(); a.write_bytes(b'NEXT'); run('after')
  assert base.read_text()==old_base and status.read_text()=='pending'
  wait.unlink(); b.write_bytes(old_bytes);run(ret=1)
  assert status.read_text()=='conflict' and a.read_bytes()==b'NEXT'
  b.write_bytes(b'NEXT');run();assert status.read_text()=='ok'
  wait.touch();a.write_bytes(b'LATE');run('after');wait.unlink();run('confirm')
  assert status.read_text()=='ok' and not (a.parent/'pending.txt').exists()
  # Explicitly simulate a v1.1 unconfirmed baseline.
  status.write_text('pending');b.write_bytes(b'NEXT');run(ret=1)
  assert a.read_bytes()==b'LATE' and status.read_text()=='conflict'
  b.write_bytes(b'LATE');run()
  offline=pl.Path(d)/'offline';offline.touch();a.write_bytes(b'AWAY');run('after',4)
  assert b.read_bytes()==b'LATE' and status.read_text()=='offline'
  assert any(x.read_bytes()==b'AWAY' for x in (a.parent/'history').glob('*.sl2'))
  offline.unlink()
  switched=pl.Path(d)/'switched';switched.touch();run(ret=1)
  assert b.read_bytes()==b'LATE'
  switched.unlink();run()
  conflict=b.with_name('other.sl2');conflict.write_bytes(b'TWIN');run(ret=1)
  assert conflict.read_bytes()==b'TWIN';conflict.unlink()
  chosen=next(x for x in (a.parent/'history').glob('*.sl2') if x.read_bytes()==b'LATE')
  (pl.Path(d)/'chosen').write_text(str(chosen));run('restore')
  assert a.read_bytes()==b.read_bytes()==b'LATE'
  a.write_bytes(b'BAD');run(ret=1);assert b.read_bytes()==b'LATE'
  print(i,'delayed sync, legacy timeout, offline, account change, conflict and restore OK')
 for preexisting in (False,True):
  with tempfile.TemporaryDirectory(dir='work') as d:
   root=pl.Path(d);old=root/'SoulsCloud'/'test'/i/n
   old.parent.mkdir(parents=True);old.write_bytes(b'OLD!')
   dest=root/'cloud'/('DARK SOULS III' if i=='374320' else 'DARK SOULS II Scholar of the First Sin')/'存档'/'test'/n
   if preexisting:
    dest.parent.mkdir(parents=True);dest.write_bytes(b'NEW!')
   run('seed',4)
   assert old.read_bytes()==b'OLD!' and dest.read_bytes()==(b'NEW!' if preexisting else b'OLD!')
   run();assert (root/'local'/i/n).read_bytes()==dest.read_bytes()
   dest.unlink();run(ret=1);assert not dest.exists()
   print(i,'migration with preexisting target =',preexisting,'OK')

 # Exercise the actual start / wait / after path with a standalone fake game.
 with tempfile.TemporaryDirectory(dir="work") as tmp:
  d=str(pl.Path(tmp).resolve())
  root=pl.Path(d); a=root/'local'/i/n
  b=root/'cloud'/('DARK SOULS III' if i=='374320' else 'DARK SOULS II Scholar of the First Sin')/'存档'/'test'/n
  a.parent.mkdir(parents=True);a.write_bytes(b'PLAY')
  run('seed')
  b.write_bytes(b'PULL')
  child=root/('DarkSoulsIII.exe' if i=='374320' else 'DarkSoulsII.exe')
  cs=root/'stub.cs'
  cs.write_text('using System.IO;class Stub {static void Main(string[] args){if(File.ReadAllText(args[1])=="PULL")File.WriteAllText(args[1],"DONE");}}')
  import os
  csc=pl.Path(os.environ["WINDIR"])/"Microsoft.NET/Framework64/v4.0.30319/csc.exe"
  sp.run([str(csc),'/nologo','/out:'+str(child),str(cs)],check=True)
  sp.run(['work/test.exe',i,str(child),d,str(a)],check=True)
  assert a.read_bytes()==b.read_bytes()==b'DONE'
  assert (a.parent/'status.txt').read_text()=='ok'
  print(i,'real child process launched, downloaded before play, uploaded after exit OK')

assert sp.run(['work/test.exe','42','check','work']).returncode==2
