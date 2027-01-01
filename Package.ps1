$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$project=[xml](Get-Content Plugin/ShiftLab.csproj -Raw)
$version=[Version]$project.Project.PropertyGroup.Version
$assembly=[Reflection.AssemblyName]::GetAssemblyName((Resolve-Path Rebuilt-x86/ShiftLab.dll).Path)
if ($assembly.Name -ne 'ShiftLab' -or $assembly.Version.ToString(3) -ne $version.ToString(3)) {throw 'Rebuild ShiftLab before packaging'}
$tag=$version.ToString(2)
if ($version.Build -gt 0) {$tag=$version.ToString(3)}
New-Item -ItemType Directory -Force Release | Out-Null
$stage=Join-Path $PSScriptRoot ("Rebuilt-x86/stage-"+[Guid]::NewGuid().ToString('N'))
$zip=Join-Path $PSScriptRoot "Release/ShiftLab-AB9-$tag-x86.zip"
try {
    New-Item -ItemType Directory "$stage/Install-x86","$stage/Licences" -Force | Out-Null
    Copy-Item Rebuilt-x86/ShiftLab.dll,Rebuilt-x86/ShiftLabNative.dll "$stage/Install-x86"
    Copy-Item DashTemplates "$stage/Install-x86" -Recurse
    Copy-Item Notices "$stage/Licences" -Recurse
    Copy-Item LICENSE.txt,THIRD_PARTY_NOTICES.md "$stage/Licences"
    foreach ($file in 'START-HERE.txt','restore-ab9-visibility.cmd') {
        $text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot $file)) 
        if ($file -eq 'START-HERE.txt') { $text=$text -replace '^ShiftLab AB9 ', "ShiftLab AB9 $tag " }
        [IO.File]::WriteAllText("$stage/$file",($text -replace '\r?\n',"`r`n"))
    }
    $hashes=Get-ChildItem -LiteralPath $stage -File -Recurse | Sort-Object FullName | ForEach-Object {
        $rel=$_.FullName.Substring($stage.Length+1).Replace('\','/')
        $hash=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $rel"
    }
    [IO.File]::WriteAllLines("$stage/SHA256SUMS.txt",[string[]]$hashes)
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    if (Test-Path -LiteralPath $zip) {Remove-Item -LiteralPath $zip}
    [IO.Compression.ZipFile]::CreateFromDirectory($stage,$zip)
    Write-Host "Created $zip"
} finally {
    if (Test-Path -LiteralPath $stage) {Remove-Item -LiteralPath $stage -Recurse -Force}
}
