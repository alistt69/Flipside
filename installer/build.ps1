# Packs dist\Flipside.exe into dist\Flipside-Setup.exe with Inno Setup, which is free: winget install JRSoftware.InnoSetup
$here = Split-Path $MyInvocation.MyCommand.Path; $root = Split-Path $here
$iscc = Get-Item "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $iscc) { Write-Host 'Flipside.exe is ready. The installer needs Inno Setup 6: winget install JRSoftware.InnoSetup'; return }
& $iscc.FullName /Qp "$here\Flipside.iss"; if ($LASTEXITCODE) { throw 'The installer did not build.' }
Get-Item "$root\dist\Flipside-Setup.exe" | Select-Object Name, Length
