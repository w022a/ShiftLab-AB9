$ErrorActionPreference='Stop'
$s=[IO.File]::ReadAllText((Resolve-Path "$PSScriptRoot/../restore-ab9-visibility.cmd"))
$src=($s -split '(?m)^#RECOVERY\r?$',2)[1]
[void][scriptblock]::Create($src)
$lib=$src.Substring(0,$src.IndexOf('$failed=0'))
$lib=$lib.Replace('[Microsoft.Win32.Registry]::GetValue($key,''OEMName'',$null)','$script:oem').Replace('[void][Reflection.Assembly]::LoadFrom("$folder\HidSharp.dll")','').Replace('[HidSharp.DeviceList]::Local.GetHidDevices()','$script:devices')
if ($lib -match 'HidSharp|Microsoft.Win32.Registry|LoadFrom') { throw 'Update the test doubles before running this test.' }
. ([scriptblock]::Create($lib))
function Find-SimHubFolder {return '/SimHub'}
function Test-Path {return $true}
function Get-Process {if ($script:running) {return 'SimHubWPF'}}
function Read-Host {if ($script:swap){$script:oem='Another controller'};return $script:answer}
function Start-Sleep {}
function Start-Process {
    param($FilePath,$WorkingDirectory,$ArgumentList,$Verb,[switch]$Wait,[switch]$PassThru)
    if($ArgumentList -cne 'apply 4=' -or $Verb -ne 'RunAs' -or !$Wait -or !$PassThru -or !$FilePath.EndsWith('SimHubVirtualControllers.exe')){throw 'Bad arguments'}
    $script:calls++
    if(!$script:keep){$script:devices=@($script:other)}
    return @{ExitCode=$script:code}
}
function New-FakeDevice($id,$name) {
    $device=[pscustomobject]@{VendorID=0x8888;ProductID=$id;Name=$name}
    $device|Add-Member ScriptMethod GetProductName {return $this.Name}
    return $device
}
function Check($title,$expected,$match){
    $script:calls=0
    $response=try {Assert-SimHubClosed;Remove-ShiftLabController 6>&1|Out-String}catch{$_.Exception.Message}
    if($script:calls -ne $expected -or $response -notmatch $match){throw "$title $script:calls $response"}
    Write-Host "PASS $title"
}
$other=New-FakeDevice 0x9783 'Other'
$ab=New-FakeDevice 0x9784 'ShiftLab AB9'
$devices=@($other)
$answer='y';$code=0;$oem='ShiftLab AB9'
Check 'different slot' 0 'No active'
$devices=@($other,$ab);$running=$true
Check 'running SimHub' 0 'Exit SimHub'
$running=$false;$answer='N'
Check 'cancel' 0 'cancelled'
$answer='Y';$oem='Custom'
Check 'different registered name' 0 'registration'
$oem='ShiftLab AB9';$ab.Name='Other'
Check 'different HID name' 0 'device name'
$ab.Name='ShiftLab AB9';$swap=$true
Check 'slot changed during confirmation' 0 'registration'
$swap=$false;$oem='ShiftLab AB9';$code=3010;$keep=$true
Check 'pending restart' 1 'Restart Windows'
$code=123
Check 'setup failure' 1 'code 123'
$code=0
Check 'still present after removal' 1 'still detected'
$keep=$false
Check 'remove verified slot 4 only' 1 'AB9 removed'
Check 'rerun' 0 'No active'
