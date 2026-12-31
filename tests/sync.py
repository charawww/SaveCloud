import subprocess as sp,tempfile,pathlib as pl
for i,n in [('335300','DS2SOFS0000.sl2'),('374320','DS30000.sl2')]:
 with tempfile.TemporaryDirectory(dir='work') as d:
  a=pl.Path(d)/'local'/i/n;b=pl.Path(d)/'cloud'/i/n
  a.parent.mkdir(parents=True)
  def run(m='check',ret=0):
   r=sp.run(['work/test.exe',i,m,d]);assert r.returncode==ret,(r.returncode, (a.parent/'error.txt').read_text() if (a.parent/'error.txt').exists() else m)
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
  print(i,'OK')
assert sp.run(['work/test.exe','42','check','work']).returncode==2

