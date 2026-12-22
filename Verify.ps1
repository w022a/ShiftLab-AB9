param([switch]$Rebuilt)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if ([IntPtr]::Size -ne 4) {throw '32-bit PowerShell required'}
$folder='Install-x86'
if ($Rebuilt) { $folder='Rebuilt-x86' }
else {
    foreach($line in (Get-Content SHA256SUMS.txt)) {
        $h,$path=$line -split '  ',2
        if ((Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash -ne $h) {throw "Hash mismatch $path"}
    }
}
foreach ($exe in 'AB9-Visibility.exe','Probe32.exe','Probe64.exe') {
    if (!(Test-Path "$folder\AB9Visibility\$exe")) {throw "Missing $exe"}
}
$a=[Reflection.AssemblyName]::GetAssemblyName((Resolve-Path "$folder\ShiftLab.dll").Path)
if ($a.Name -ne 'ShiftLab' -or $a.ProcessorArchitecture.ToString() -ne 'X86' -or $a.Version.ToString() -ne '0.84.0.0') {throw "Wrong plugin $a"}
$dll=(Resolve-Path "$folder\ShiftLabNative.dll").Path
Add-Type -TypeDefinition @"
using System.Runtime.InteropServices;
public static class ShiftCheck {
 [DllImport(@"$dll", CallingConvention=CallingConvention.Cdecl, ExactSpelling=true)]
 public static extern int SlAbi();
}
"@
if ([ShiftCheck]::SlAbi() -ne 182) {throw 'Wrong native ABI'}
Write-Host "Matched $a and ABI 182. Device not opened."
