# Compila tudo em um unico MyDockGlass.exe usando o compilador que ja vem no Windows.
# Sem -Versao, usa a versao do topo do CHANGELOG.md.
param([string]$Versao)
$ErrorActionPreference = 'Stop'

if (-not $Versao) {
  $topo = Select-String -Path "$PSScriptRoot\CHANGELOG.md" -Pattern '^## (\S+)' | Select-Object -First 1
  if ($topo) { $Versao = $topo.Matches[0].Groups[1].Value }
}
if ($Versao -notmatch '^(\d+\.\d+\.\d+)(-[0-9A-Za-z.-]+)?$') { throw "Versao invalida: '$Versao'. Use algo como 0.1.0 ou 0.1.0-teste." }
$numero = $Matches[1]

$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"
if (-not (Test-Path "$fw\csc.exe")) { throw "Compilador do .NET Framework 4 nao encontrado em $fw." }

$info = Join-Path ([IO.Path]::GetTempPath()) "MyDockGlass.versao.$PID.cs"
Set-Content $info -Encoding UTF8 -Value @"
using System.Reflection;
[assembly: AssemblyTitle("MyDockGlass")]
[assembly: AssemblyProduct("MyDockGlass")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Anderson Bellissimo")]
[assembly: AssemblyVersion("$numero.0")]
[assembly: AssemblyFileVersion("$numero.0")]
[assembly: AssemblyInformationalVersion("$Versao")]
"@
try {
  $src = Get-ChildItem "$PSScriptRoot\src\*.cs" | ForEach-Object FullName
  & "$fw\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 `
    "/out:$PSScriptRoot\MyDockGlass.exe" `
    "/r:$wpf\PresentationFramework.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\WindowsBase.dll" `
    "/r:$fw\System.Xaml.dll" "/r:$fw\System.Windows.Forms.dll" "/r:$fw\Microsoft.CSharp.dll" `
    "/r:$fw\System.Core.dll" "/r:$fw\System.Drawing.dll" $src $info
  $codigo = $LASTEXITCODE
}
finally { Remove-Item $info -ErrorAction SilentlyContinue }
if ($codigo -eq 0) { "MyDockGlass $Versao pronto." }
exit $codigo