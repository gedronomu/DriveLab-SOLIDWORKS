#Requires -RunAsAdministrator
param([switch]$Uninstall)
$ErrorActionPreference='Stop'
if(![Environment]::Is64BitProcess){throw 'Use 64-bit PowerShell.'}
if(Get-Process SLDWORKS -ErrorAction SilentlyContinue){throw 'Close SOLIDWORKS before setup.'}
$folder=Join-Path $env:ProgramFiles 'DriveLab'
$assembly=Join-Path $folder 'DriveLab.dll'
$regasm="$env:windir\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe"
$names='Spur Pair','Shaft Sizing','Cycloidal Cam'
$files='DriveLab.dll','SolidWorks.Interop.sldworks.dll','SolidWorks.Interop.swconst.dll','SolidWorks.Interop.swpublished.dll'
if(!$Uninstall){
    & "$PSScriptRoot\build.ps1"
    New-Item -Path $folder -ItemType Directory -Force | Out-Null
    foreach($file in $files){Copy-Item -LiteralPath "$PSScriptRoot\bin\$file" -Destination $folder -Force}
    & $regasm $assembly /codebase
    if($LASTEXITCODE){throw 'COM registration failed'}
} elseif(Test-Path $assembly){
    & $regasm $assembly /unregister
    if($LASTEXITCODE){throw 'Unregistration failed'}
}
for($i=0;$i -lt 3;$i++){
    $id='{46432F74-5049-4B86-B3F3-195DC21FFC0'+($i+1)+'}'
    $key="HKLM:\SOFTWARE\SolidWorks\Addins\$id"
    $startup="HKCU:\Software\SolidWorks\AddInsStartup\$id"
    if($Uninstall){
        foreach($k in $key,$startup){if(Test-Path -LiteralPath $k){Remove-Item -LiteralPath $k}}
    }else{
        New-Item -Path $key -Force | Out-Null
        $entry=Get-Item -LiteralPath $key
        $entry.SetValue('',0,[Microsoft.Win32.RegistryValueKind]::DWord)
        $entry.SetValue('Title','DriveLab '+$names[$i])
        $entry.SetValue('Description','Calculate and create '+$names[$i]+' parts')
    }
}
if($Uninstall){
    foreach($file in $files){
        $path=Join-Path $folder $file
        if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path}
    }
    Write-Output 'DriveLab unregistered.'
}else{ Write-Output 'Enable DriveLab under Tools > Add-Ins.' }
