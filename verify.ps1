$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
foreach($t in 'Test','SceneCheck'){
& $csc /nologo /target:exe /main:$t /codepage:65001 /out:$t.exe /platform:x64 /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /resource:checks.txt,checks Patch.cs Window.cs Scenes.cs "$t.cs"
if($LASTEXITCODE -ne 0){break}
& ".\$t.exe" *> "$t.log"
if($LASTEXITCODE -ne 0){break}
}
