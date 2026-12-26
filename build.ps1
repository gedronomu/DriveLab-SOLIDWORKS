param([string]$Api="$env:ProgramFiles\SOLIDWORKS Corp\SOLIDWORKS\api\redist")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item bin -ItemType Directory -Force | Out-Null
$refs=foreach($name in 'sldworks','swconst','swpublished'){
    $dll="SolidWorks.Interop.$name.dll"
    Copy-Item (Join-Path $Api $dll) bin -Force
    "/reference:bin\$dll"
}
$keyPath=Join-Path $PSScriptRoot 'bin\signature.snk'
if(!(Test-Path -LiteralPath $keyPath)){
    $parameters=New-Object System.Security.Cryptography.CspParameters
    $parameters.KeyNumber=2
    $rsa=New-Object System.Security.Cryptography.RSACryptoServiceProvider -ArgumentList 2048,$parameters
    try {
        $rsa.PersistKeyInCsp=$false
        [IO.File]::WriteAllBytes($keyPath,$rsa.ExportCspBlob($true))
    } finally { $rsa.Dispose() }
}
& $csc /nologo /platform:x64 /target:library /keyfile:bin\signature.snk /out:bin\DriveLab.dll @refs Design.cs Cad.cs Addins.cs
if($LASTEXITCODE){throw 'Build failed'}
& $csc /nologo /platform:x64 /out:bin\Tests.exe /reference:bin\DriveLab.dll @refs Tests.cs
if($LASTEXITCODE){throw 'Test compilation failed'}
& .\bin\Tests.exe
if($LASTEXITCODE){throw 'Tests failed'}


