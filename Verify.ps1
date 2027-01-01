$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if ([IntPtr]::Size -ne 4) {throw '32-bit PowerShell required'}
$folder='Rebuilt-x86'
$project=[xml](Get-Content Plugin/ShiftLab.csproj -Raw)
$version=$project.Project.PropertyGroup.Version+'.0'
$a=[Reflection.AssemblyName]::GetAssemblyName((Resolve-Path "$folder\ShiftLab.dll").Path)
if ($a.Name -ne 'ShiftLab' -or $a.ProcessorArchitecture.ToString() -ne 'X86' -or $a.Version.ToString() -ne $version) {throw "Wrong plugin $a"}
$dll=(Resolve-Path "$folder\ShiftLabNative.dll").Path
Add-Type -TypeDefinition @"
using System.Runtime.InteropServices;
public static class ShiftCheck {
 [DllImport(@"$dll", CallingConvention=CallingConvention.Cdecl, ExactSpelling=true)]
 public static extern int SlAbi();
}
"@
if ([ShiftCheck]::SlAbi() -ne 204) {throw 'Wrong native ABI'}
Write-Host "Matched $a and ABI 204. Device not opened."
