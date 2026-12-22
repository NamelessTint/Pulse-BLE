$f="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$refs=Get-ChildItem work/sdk/ref/netstandard2.0/*.winmd | ForEach-Object { "/r:"+$_.FullName }
& "$f\csc.exe" /utf8output /nologo /resource:friends.png,friends.png /resource:cat.ico,brand.ico /target:winexe /win32icon:cat.ico /platform:anycpu /optimize+ /out:outputs\Pulse.exe /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll @refs Pulse.cs




