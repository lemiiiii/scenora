param(
    [ValidateSet('status','prepare','import')][string]$Action='status',
    [string]$Path, [string]$Title, [string]$SourceKey, [string]$SourceUrl, [string]$SourceDate,
    [switch]$Move, [switch]$Daily
)
$ErrorActionPreference='Stop'
$request=Join-Path $env:TEMP ('shijing-'+[Guid]::NewGuid().ToString('N')+'.json')
$result=$request+'.result'
try {
    @{Action=$Action;Path=$Path;Title=$Title;SourceKey=$SourceKey;SourceUrl=$SourceUrl;SourceDate=$SourceDate;Move=[bool]$Move;Daily=[bool]$Daily} | ConvertTo-Json | Set-Content -LiteralPath $request -Encoding UTF8
    $argsText='--catalog "'+$request+'" "'+$result+'"'
    $p=Start-Process -FilePath (Join-Path $PSScriptRoot 'Shijing.exe') -ArgumentList $argsText -PassThru -Wait -WindowStyle Hidden
    if(-not (Test-Path -LiteralPath $result)){throw '图库工具未返回结果'}
    $content=Get-Content -LiteralPath $result -Raw
    if($p.ExitCode -ne 0){throw $content}
    $content
} finally {
    foreach($file in @($request,$result)){if(Test-Path -LiteralPath $file){Remove-Item -LiteralPath $file -Force}}
}
