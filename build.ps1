# Compila tudo em um unico DockMac.exe usando o compilador que ja vem no Windows.
$fw  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"
$src = Get-ChildItem "$PSScriptRoot\src\*.cs" | ForEach-Object FullName
& "$fw\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
  "/out:$PSScriptRoot\DockMac.exe" `
  "/r:$wpf\PresentationFramework.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\WindowsBase.dll" `
  "/r:$fw\System.Xaml.dll" "/r:$fw\System.Windows.Forms.dll" "/r:$fw\Microsoft.CSharp.dll" `
  "/r:$fw\System.Core.dll" "/r:$fw\System.Drawing.dll" $src
exit $LASTEXITCODE
