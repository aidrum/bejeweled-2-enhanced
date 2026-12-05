param(
    [string]$Repository='aidrum/bejeweled-2-enhanced',
    [string]$SigningProps=(Join-Path $PSScriptRoot '../Bejeweled2.Android/signing.local.props'),
    [switch]$EnablePages
)
$ErrorActionPreference='Stop'
if($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$'){throw 'Use an OWNER/REPOSITORY name.'}
# Upload the existing local key; never create a replacement or print secrets.
& gh auth status *> $null
if($LASTEXITCODE -ne 0){throw 'Sign in with gh auth login, then run this script again.'}
[xml]$signing=Get-Content -LiteralPath $SigningProps -Raw
function SigningValue([string]$Name) {
    $node=$signing.SelectSingleNode("//${Name}")
    if($null -eq $node -or [string]::IsNullOrWhiteSpace($node.InnerText)){throw "Missing $Name in local signing props."}
    $value=$node.InnerText
    if($value.StartsWith('env:')){$value=[Environment]::GetEnvironmentVariable($value.Substring(4))}
    elseif($value.StartsWith('file:')){$value=[IO.File]::ReadAllText($value.Substring(5)).TrimEnd("`r","`n")}
    if([string]::IsNullOrEmpty($value)){throw "Empty value for $Name."}
    return $value
}
$keyPath=SigningValue 'AndroidSigningKeyStore'
$keyPath=$keyPath.Replace('$(MSBuildThisFileDirectory)',((Split-Path -Parent (Resolve-Path -LiteralPath $SigningProps).Path)+[IO.Path]::DirectorySeparatorChar))
$values=@{
    ANDROID_KEYSTORE_BASE64=[Convert]::ToBase64String([IO.File]::ReadAllBytes($keyPath))
    ANDROID_KEYSTORE_PASSWORD=SigningValue 'AndroidSigningStorePass'
    ANDROID_KEY_ALIAS=SigningValue 'AndroidSigningKeyAlias'
    ANDROID_KEY_PASSWORD=SigningValue 'AndroidSigningKeyPass'
}
try {
    foreach($name in $values.Keys){
        $start=[Diagnostics.ProcessStartInfo]::new('gh',"secret set $name --repo $Repository")
        $start.UseShellExecute=$false;$start.CreateNoWindow=$true;$start.RedirectStandardInput=$true
        $start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true
        $process=[Diagnostics.Process]::Start($start)
        try {
            # Write exactly the credential bytes, without PowerShell's pipeline
            # newline or ever putting passwords in the process arguments.
            $process.StandardInput.Write($values[$name]);$process.StandardInput.Close();$process.WaitForExit()
            if($process.ExitCode -ne 0){throw "Could not set $name (gh exit $($process.ExitCode))."}
        } finally {$process.Dispose()}
    }
    if($EnablePages){
        $current=& gh api "repos/$Repository/pages" --jq .build_type 2>$null
        $exists=$LASTEXITCODE -eq 0
        if(!$exists -or $current -ne 'workflow'){
            $method=if($exists){'PUT'}else{'POST'}
            & gh api --method $method "repos/$Repository/pages" -f build_type=workflow > $null
            if($LASTEXITCODE -ne 0){throw 'Could not enable Pages; choose GitHub Actions in repository Pages settings.'}
        }
    }
    Write-Output "Configured Android signing secrets for $Repository using the existing local key."
} finally {$values.Clear()}
