#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Creates mqtt-broker.pfx and mqtt-broker.cer for the Sunnyheat embedded MQTT broker.
.PARAMETER Password
    PKCS#12 password (must match MqttBroker:Tls:CertificatePassword in appsettings).
.PARAMETER OutDir
    Target folder, typically the site App_Data directory.
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$Password,

    [Parameter(Mandatory = $false)]
    [string]$OutDir = "C:\inetpub\wwwroot\Sunnyheat\App_Data"
)

$ErrorActionPreference = "Stop"

function Write-Step([string]$Message)
{
    Write-Host "==> $Message"
}

function Get-AvailableDotNetTargetFramework
{
    $sdkLines = & dotnet --list-sdks 2>&1
    if ($LASTEXITCODE -ne 0)
    {
        return $null
    }

    foreach ($framework in @("net11.0", "net10.0", "net9.0", "net8.0"))
    {
        $major = $framework.Substring(3)
        foreach ($line in $sdkLines)
        {
            if ($line -match "\s$major\.")
            {
                return $framework
            }
        }
    }

    return $null
}

function Get-LocalIPv4SanSuffix
{
    $parts = @("DNS=localhost", "DNS=sunnyheat-mqtt", "DNS=$env:COMPUTERNAME", "IPAddress=127.0.0.1")
    foreach ($address in [System.Net.Dns]::GetHostAddresses($env:COMPUTERNAME))
    {
        if ($address.AddressFamily -eq [System.Net.Sockets.AddressFamily]::InterNetwork)
        {
            $parts += "IPAddress=$($address.ToString())"
        }
    }

    return ($parts -join "&")
}

function Test-MqttBrokerPfx([string]$PfxPath, [string]$PfxPassword)
{
    $storageFlags = [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::Exportable -bor
        [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::PersistKeySet

    $loaderType = [Type]::GetType(
        "System.Security.Cryptography.X509Certificates.X509CertificateLoader, System.Security.Cryptography")
    if ($null -ne $loaderType)
    {
        $ephemeral = [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet
        $loadMethod = $loaderType.GetMethod(
            "LoadPkcs12FromFile",
            [Type[]]@([string], [string], [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]))
        $loaded = $loadMethod.Invoke($null, @($PfxPath, $PfxPassword, $storageFlags -bor $ephemeral))
    }
    else
    {
        $loaded = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new(
            $PfxPath,
            $PfxPassword,
            $storageFlags)
    }

    try
    {
        if (-not $loaded.HasPrivateKey)
        {
            throw "PFX has no private key."
        }

        Write-Host "PFX OK: thumbprint $($loaded.Thumbprint), RSA private key present."
        return $loaded.Thumbprint
    }
    finally
    {
        $loaded.Dispose()
    }
}

function Write-MqttBrokerPem([string]$CerPath, [string]$PemPath)
{
    $raw = [System.IO.File]::ReadAllBytes($CerPath)
    $base64 = [Convert]::ToBase64String($raw, [Base64FormattingOptions]::InsertLineBreaks)
    $pem = "-----BEGIN CERTIFICATE-----`r`n$base64`r`n-----END CERTIFICATE-----`r`n"
    [System.IO.File]::WriteAllText($PemPath, $pem, [System.Text.UTF8Encoding]::new($false))
}

function Write-MqttBrokerConfigHint([string]$PfxPassword)
{
    Write-Host ""
    Write-Host 'appsettings.Production.json:'
    Write-Host @"
  "MqttBroker": {
    "BindAddress": "0.0.0.0",
    "Tls": {
      "CertificatePassword": "$PfxPassword"
    }
  }
"@
    Write-Host "App-Pool recycle. Log: MQTT TLS endpoint started. Heizung: PEM aus mqtt-broker.pem."
}

function New-MqttCertificateWithWindowsTools([string]$TargetOutDir, [string]$TargetPassword)
{
    $targetPfx = Join-Path $TargetOutDir "mqtt-broker.pfx"
    $targetCer = Join-Path $TargetOutDir "mqtt-broker.cer"

    Get-ChildItem Cert:\LocalMachine\My |
        Where-Object { $_.Subject -eq "CN=sunnyheat-mqtt" } |
        Remove-Item -Force -ErrorAction SilentlyContinue

    $sanText = Get-LocalIPv4SanSuffix
    $cert = New-SelfSignedCertificate `
        -Subject "CN=sunnyheat-mqtt" `
        -KeyAlgorithm RSA `
        -KeyLength 2048 `
        -HashAlgorithm SHA256 `
        -KeyExportPolicy Exportable `
        -KeyUsage DigitalSignature, KeyEncipherment `
        -NotAfter (Get-Date).AddYears(5) `
        -CertStoreLocation "Cert:\LocalMachine\My" `
        -Provider "Microsoft Software Key Storage Provider" `
        -TextExtension @(
            "2.5.29.37={text}1.3.6.1.5.5.7.3.1",
            "2.5.29.17={text}$sanText")

    Export-Certificate -Cert $cert -FilePath $targetCer | Out-Null

    $securePassword = ConvertTo-SecureString $TargetPassword -Force -AsPlainText
    try
    {
        Export-PfxCertificate -Cert $cert -FilePath $targetPfx -Password $securePassword -ErrorAction Stop | Out-Null
    }
    catch
    {
        $thumb = $cert.Thumbprint
        $tempPfx = Join-Path $env:TEMP "mqtt-broker-export.pfx"
        Remove-Item $tempPfx -Force -ErrorAction SilentlyContinue

        $certutilArgs = @("-exportPFX", "-p", $TargetPassword, "My", $thumb, $tempPfx)
        $certutilProcess = Start-Process -FilePath "certutil.exe" -ArgumentList $certutilArgs -Wait -PassThru -NoNewWindow
        if ($certutilProcess.ExitCode -ne 0 -or -not (Test-Path $tempPfx))
        {
            throw "PFX-Export fehlgeschlagen (Export-PfxCertificate + certutil, ExitCode $($certutilProcess.ExitCode))."
        }

        Move-Item -Force $tempPfx $targetPfx
    }

    Remove-Item "Cert:\LocalMachine\My\$($cert.Thumbprint)" -Force -ErrorAction SilentlyContinue
}

function Write-Utf8NoBom([string]$Path, [string]$Content)
{
    [System.IO.File]::WriteAllText($Path, $Content, [System.Text.UTF8Encoding]::new($false))
}

Write-Step "Zielordner: $OutDir"
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$pfxPath = Join-Path $OutDir "mqtt-broker.pfx"
$cerPath = Join-Path $OutDir "mqtt-broker.cer"
$pwdPath = $pfxPath + ".pwd"

Remove-Item $pfxPath, $cerPath, $pwdPath -Force -ErrorAction SilentlyContinue

$targetFramework = Get-AvailableDotNetTargetFramework
$useDotNet = -not [string]::IsNullOrWhiteSpace($targetFramework)
if ($useDotNet)
{
    Write-Step "Verwende dotnet SDK ($targetFramework)"
}
else
{
    Write-Step "Kein .NET SDK — Fallback: New-SelfSignedCertificate + certutil"
    New-MqttCertificateWithWindowsTools -TargetOutDir $OutDir -TargetPassword $Password
    $null = Test-MqttBrokerPfx -PfxPath $pfxPath -PfxPassword $Password
    Write-MqttBrokerPem -CerPath $cerPath -PemPath (Join-Path $OutDir "mqtt-broker.pem")
    Get-Item $pfxPath, $cerPath, (Join-Path $OutDir "mqtt-broker.pem") | Format-Table Name, Length, LastWriteTime -AutoSize
    Write-MqttBrokerConfigHint -PfxPassword $Password
    return
}

$work = Join-Path $env:TEMP ("SunnyheatCertGen_" + [guid]::NewGuid().ToString("N"))
$publish = Join-Path $work "publish"
New-Item -ItemType Directory -Path $work | Out-Null

$csproj = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>$targetFramework</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
"@

$program = @'
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

if (args.Length < 1)
{
    Console.Error.WriteLine("Usage: GenMqttCert <outDir>  (password in env SUNNYHEAT_MQTT_PFX_PASSWORD)");
    return 1;
}

string outDir = args[0];
string? password = Environment.GetEnvironmentVariable("SUNNYHEAT_MQTT_PFX_PASSWORD");
if (string.IsNullOrEmpty(password))
{
    Console.Error.WriteLine("Environment variable SUNNYHEAT_MQTT_PFX_PASSWORD is not set.");
    return 1;
}
Directory.CreateDirectory(outDir);

string pfxPath = Path.Combine(outDir, "mqtt-broker.pfx");
string cerPath = Path.Combine(outDir, "mqtt-broker.cer");

foreach (string path in new[] { pfxPath, cerPath, pfxPath + ".pwd" })
{
    if (File.Exists(path))
    {
        File.Delete(path);
    }
}

using RSA key = RSA.Create(2048);
CertificateRequest request = new("CN=sunnyheat-mqtt", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
request.CertificateExtensions.Add(new X509KeyUsageExtension(
    X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, false));
request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
    [new Oid("1.3.6.1.5.5.7.3.1")], false));

SubjectAlternativeNameBuilder san = new();
san.AddDnsName("localhost");
san.AddDnsName("sunnyheat-mqtt");
san.AddDnsName(Environment.MachineName);
san.AddIpAddress(IPAddress.Loopback);
foreach (IPAddress address in Dns.GetHostAddresses(Environment.MachineName))
{
    if (address.AddressFamily == AddressFamily.InterNetwork)
    {
        san.AddIpAddress(address);
    }
}

request.CertificateExtensions.Add(san.Build());

DateTimeOffset notBefore = DateTimeOffset.UtcNow.AddDays(-1);
using X509Certificate2 generated = request.CreateSelfSigned(notBefore, notBefore.AddYears(5));

byte[] pfxBytes;
try
{
    pfxBytes = generated.Export(X509ContentType.Pfx, password);
}
catch (CryptographicException)
{
    using X509Certificate2 exportable = generated.CopyWithPrivateKey(key);
    pfxBytes = exportable.Export(X509ContentType.Pfx, password);
}

File.WriteAllBytes(pfxPath, pfxBytes);
File.WriteAllBytes(cerPath, generated.Export(X509ContentType.Cert));

Console.WriteLine(pfxPath);
Console.WriteLine(cerPath);
return 0;
'@

try
{
    Write-Utf8NoBom (Join-Path $work "GenMqttCert.csproj") $csproj
    Write-Utf8NoBom (Join-Path $work "Program.cs") $program

    Write-Step "dotnet publish (das kann einige Sekunden dauern)"
    Push-Location $work
    try
    {
        & dotnet publish -c Release -o $publish
        if ($LASTEXITCODE -ne 0)
        {
            throw "dotnet publish fehlgeschlagen (ExitCode $LASTEXITCODE)."
        }
    }
    finally
    {
        Pop-Location
    }

    $exe = Join-Path $publish "GenMqttCert.exe"
    if (-not (Test-Path $exe))
    {
        $exe = Get-ChildItem -Path $publish -Filter "GenMqttCert.exe" -Recurse | Select-Object -First 1 -ExpandProperty FullName
    }

    if ([string]::IsNullOrWhiteSpace($exe) -or -not (Test-Path $exe))
    {
        throw "GenMqttCert.exe nach publish nicht gefunden unter $publish"
    }

    Write-Step "Zertifikat erzeugen"
    $previousPassword = $env:SUNNYHEAT_MQTT_PFX_PASSWORD
    $env:SUNNYHEAT_MQTT_PFX_PASSWORD = $Password
    try
    {
        & $exe $OutDir
    }
    finally
    {
        $env:SUNNYHEAT_MQTT_PFX_PASSWORD = $previousPassword
    }

    if ($LASTEXITCODE -ne 0)
    {
        throw "GenMqttCert.exe fehlgeschlagen (ExitCode $LASTEXITCODE)."
    }

    if (-not (Test-Path $pfxPath) -or -not (Test-Path $cerPath))
    {
        throw "Dateien fehlen nach GenMqttCert. Erwartet: $pfxPath und $cerPath"
    }

    $null = Test-MqttBrokerPfx -PfxPath $pfxPath -PfxPassword $Password
    Write-MqttBrokerPem -CerPath $cerPath -PemPath (Join-Path $OutDir "mqtt-broker.pem")

    Write-Step "Fertig"
    Get-Item $pfxPath, $cerPath, (Join-Path $OutDir "mqtt-broker.pem") | Format-Table Name, Length, LastWriteTime -AutoSize
    Write-MqttBrokerConfigHint -PfxPassword $Password
}
finally
{
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}