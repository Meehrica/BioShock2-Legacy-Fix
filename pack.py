import zipfile,shutil
from pathlib import Path
exe='BioShock2-Legacy-Fix.exe'
shutil.copyfile('Launcher.exe',exe)
with zipfile.ZipFile(exe,'a',zipfile.ZIP_STORED,allowZip64=False) as z:
 for line in Path('checks.txt').read_text().splitlines():
  k,f,a,b=line.split('|')
  if b!='-':z.write(Path('delta')/f,f)
