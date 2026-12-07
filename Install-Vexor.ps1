$ErrorActionPreference='Stop'
if(Get-Process Vexor -ErrorAction SilentlyContinue){throw 'Close VEXOR normally before installing / Encerre o VEXOR normalmente antes de instalar.'}
$project=Join-Path $PSScriptRoot 'Vexor.csproj'
$target=Join-Path $env:LOCALAPPDATA 'Programs\Vexor'
$stage=Join-Path $env:TEMP ('Vexor-publish-'+[Guid]::NewGuid().ToString('N'))
dotnet publish $project -c Release --self-contained false -o $stage
if($LASTEXITCODE -ne 0){throw 'Publish failed.'}
$exe=Join-Path $stage 'Vexor.exe'
if(!(Test-Path -LiteralPath $exe)){throw 'Missing Vexor executable.'}
if(Get-Process Vexor -ErrorAction SilentlyContinue){throw 'VEXOR started during publish.'}
$parent=Split-Path $target
New-Item -ItemType Directory $parent -Force|Out-Null
$backup=$target+'-previous-'+[Guid]::NewGuid().ToString('N')
$incoming=$target+'-incoming-'+[Guid]::NewGuid().ToString('N')
Copy-Item -LiteralPath $stage -Destination $incoming -Recurse
if((Get-FileHash -LiteralPath (Join-Path $incoming 'Vexor.exe')).Hash -ne (Get-FileHash -LiteralPath $exe).Hash){throw 'Executable hash mismatch.'}
if(Test-Path -LiteralPath $target){Move-Item -LiteralPath $target -Destination $backup}
try{Move-Item -LiteralPath $incoming -Destination $target}catch{if(Test-Path -LiteralPath $backup){Move-Item -LiteralPath $backup -Destination $target};throw}
$programs=[Environment]::GetFolderPath('Programs')
New-Item -ItemType Directory $programs -Force|Out-Null
$linkPath=Join-Path $programs 'VEXOR.lnk'
$w=New-Object -ComObject WScript.Shell
$link=$w.CreateShortcut($linkPath);$link.TargetPath=Join-Path $target 'Vexor.exe';$link.WorkingDirectory=$target;$link.IconLocation=$link.TargetPath+',0';$link.Description='VEXOR - Universal Runtime Manager';$link.Save()
Write-Output "Installed: $($link.TargetPath)"
Write-Output "Start menu: $linkPath"
# The per-user data directory is not changed. Windows controls Start pinning.
