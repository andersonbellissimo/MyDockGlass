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
$winrt = "$env:WINDIR\System32\WinMetadata" # APIs do Windows para Wi-Fi e Bluetooth
if (-not (Test-Path "$fw\csc.exe")) { throw "Compilador do .NET Framework 4 nao encontrado em $fw." }

# Todo texto usado com L.T precisa ter uma linha completa em src\Lang.cs.
$fontes = Get-ChildItem "$PSScriptRoot\src\*.cs"
$textoLang = [IO.File]::ReadAllText("$PSScriptRoot\src\Lang.cs")
$idiomas = ([regex]::Match($textoLang, 'Codes = \{([^}]*)\}').Groups[1].Value -split ',').Count
$linhas = @(($textoLang -split 'Rows = @"', 2)[1] -split "\r?\n" | Where-Object { $_.Contains('|') })
$chaves = @{}; $faltas = @()
foreach ($l in $linhas) {
  $c = $l.Split('|'); $chaves[$c[0]] = $true
  if ($c.Count -ne $idiomas -or ($c | Where-Object { -not $_.Trim() -or $_.Contains('{0}') -ne $c[0].Contains('{0}') })) { $faltas += "linha incompleta: $($c[0])" }
}
foreach ($f in $fontes | Where-Object Name -ne 'Lang.cs') {
  foreach ($m in [regex]::Matches([IO.File]::ReadAllText($f.FullName), 'L\.(?:T|Date)\((?:[^"()]*, )?"([^"]+)"')) {
    if (-not $chaves[$m.Groups[1].Value]) { $faltas += "$($f.Name): $($m.Groups[1].Value)" }
  }
}
if ($faltas) { throw "Traducoes faltando em src\Lang.cs:`n$($faltas -join "`n")" }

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
    "/r:$fw\System.Core.dll" "/r:$fw\System.Drawing.dll" "/r:$fw\System.Management.dll" `
    "/r:$fw\System.Runtime.dll" `
    "/r:$winrt\Windows.Foundation.winmd" "/r:$winrt\Windows.Devices.winmd" "/r:$winrt\Windows.Networking.winmd" $src $info
  $codigo = $LASTEXITCODE
}
finally { Remove-Item $info -ErrorAction SilentlyContinue }
if ($codigo -eq 0) { "MyDockGlass $Versao pronto." }
exit $codigo