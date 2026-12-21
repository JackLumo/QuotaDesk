# Build-time only. Runtime libraries are embedded. No extraction, installation or network is needed at launch.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$lib=Join-Path $PSScriptRoot 'obj\packages'
function Assert-QuotaDeskOrdinaryPath([string] $Path) {
    if ((Test-Path -LiteralPath $Path) -and
        ([IO.File]::GetAttributes($Path) -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Build cache paths may not point to other folders.'
    }
}
Assert-QuotaDeskOrdinaryPath (Join-Path $PSScriptRoot 'obj')
Assert-QuotaDeskOrdinaryPath $lib
[IO.Directory]::CreateDirectory($lib) | Out-Null
$packages=@(
    @('ZstdSharp.Port','0.9.1','41620B6EF74E5E474CB73799081636324C668AB58FD126986A769A3B5E1479F6','net462','ZstdSharp'),
    @('System.Memory','4.6.0','3A10042B350CE9E11A1FDF4370668CCF6A452C6FEAFCDE0A556AAA881614385A','net462'),
    @('System.Runtime.CompilerServices.Unsafe','6.1.0','372AAAA51707BA6CD2C69B2044382E0F9486C1D50D1C16E8D0E39DCCB4C8CC25','net462'),
    @('System.Buffers','4.6.0','736425805075E8895F066B3960BB1308543F41E2A84BAA61D5AF6675192AFC97','net462'),
    @('System.Numerics.Vectors','4.6.0','7CA4B7B964361E647AF6F3610C7A8F2D834EB77AA98E25903976431EF444D475','net462'),
    @('System.Threading.Tasks.Extensions','4.5.4','A304A963CC0796C5179F9C6B7D8022BBCE3B2FA7C029EB6196F631F7B462D678','net461')
)
$ProgressPreference='SilentlyContinue'
foreach($pkg in $packages) {
    $name,$version,$digest,$framework,$binary=$pkg
    if(!$binary){$binary=$name}
    $id=$name.ToLowerInvariant()
    $fileName="$id.$version.nupkg"
    $cache=Join-Path $lib $fileName
    Assert-QuotaDeskOrdinaryPath $cache
    if(!(Test-Path -LiteralPath $cache -PathType Leaf)){
        if($PSVersionTable.PSVersion.Major -lt 6){
            [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
        }
        $download=Join-Path $lib ([Guid]::NewGuid().ToString('N')+'.tmp')
        try {
            Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/$id/$version/$fileName" -OutFile $download -TimeoutSec 75
            if((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $digest){throw "Invalid NuGet download $id"}
            [IO.File]::Move($download,$cache)
        } finally { if([IO.File]::Exists($download)){[IO.File]::Delete($download)} }
    }
    if((Get-FileHash -LiteralPath $cache -Algorithm SHA256).Hash -ne $digest){throw "Unexpected NuGet cache checksum $fileName"}
    $zip=[IO.Compression.ZipFile]::OpenRead($cache)
    try {
        $entry=$zip.GetEntry("lib/$framework/$binary.dll")
        if(!$entry){throw "No library for $binary"}
        $target=Join-Path $lib "$binary.dll"
        Assert-QuotaDeskOrdinaryPath $target
        $temp=Join-Path $lib ([Guid]::NewGuid().ToString('N')+'.tmp')
        try {
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$temp,$false)
            if([IO.File]::Exists($target)){ [IO.File]::Delete($target) }
            [IO.File]::Move($temp,$target)
        } finally { if([IO.File]::Exists($temp)){ [IO.File]::Delete($temp) } }
        $resource=Resolve-Path -LiteralPath $target -Relative
        "/resource:$resource,QuotaDesk.Embedded.$binary.dll"
    } finally { $zip.Dispose() }
}
$notice=Resolve-Path -LiteralPath "$PSScriptRoot\THIRD-PARTY-NOTICES.txt" -Relative
"/resource:$notice,QuotaDesk.ThirdPartyNotices"
