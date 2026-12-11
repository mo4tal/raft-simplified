﻿<#
.SYNOPSIS
Raft Simplified — Windows için sıfır bağımlılıklı otomatik kurucu ve kaldırıcı.
#>
[CmdletBinding()]
param(
    [string]$RaftDir = "",
    [switch]$Uninstall,
    [switch]$FullUninstall,
    [switch]$SkipBackup,
    [switch]$ForceConfig,
    [switch]$NonInteractive
)

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

function Write-Banner {
    Write-Host "==========================================================" -ForegroundColor Cyan
    Write-Host "  Raft Simplified — Windows Otomatik Kurulum Yardimcisi" -ForegroundColor Cyan
    Write-Host "==========================================================" -ForegroundColor Cyan
    Write-Host ""
}

function Test-ValidRaftDir {
    param([string]$PathToCheck)
    if ([string]::IsNullOrWhiteSpace($PathToCheck)) { return $false }
    $exe = Join-Path $PathToCheck "Raft.exe"
    $dll = Join-Path $PathToCheck "Raft_Data\Managed\Assembly-CSharp.dll"
    return (Test-Path -LiteralPath $exe -PathType Leaf) -or (Test-Path -LiteralPath $dll -PathType Leaf)
}

function Get-SteamLibraryPaths {
    $roots = New-Object System.Collections.Generic.List[string]
    $regQueries = @(
        @{ Path = "HKCU:\Software\Valve\Steam"; Name = "SteamPath" },
        @{ Path = "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam"; Name = "InstallPath" },
        @{ Path = "HKLM:\SOFTWARE\Valve\Steam"; Name = "InstallPath" }
    )
    foreach ($q in $regQueries) {
        try {
            $item = Get-ItemProperty -Path $q.Path -Name $q.Name -ErrorAction SilentlyContinue
            if ($null -ne $item) {
                $val = $item.$($q.Name)
                if (-not [string]::IsNullOrWhiteSpace($val)) {
                    $roots.Add(($val -replace '/', '\'))
                }
            }
        } catch { }
    }

    $defaults = @(
        "C:\Program Files (x86)\Steam",
        "C:\Program Files\Steam",
        "D:\Steam",
        "D:\SteamLibrary",
        "E:\Steam",
        "E:\SteamLibrary",
        "F:\SteamLibrary"
    )
    foreach ($d in $defaults) {
        $roots.Add($d)
    }

    $libs = New-Object System.Collections.Generic.List[string]
    $seen = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)

    foreach ($r in $roots) {
        if ([string]::IsNullOrWhiteSpace($r)) { continue }
        if ($seen.Add($r)) { $libs.Add($r) }

        $vdf = Join-Path $r "steamapps\libraryfolders.vdf"
        if (Test-Path -LiteralPath $vdf -PathType Leaf) {
            try {
                $content = Get-Content -LiteralPath $vdf -Raw -Encoding UTF8
                $matches = [regex]::Matches($content, '"path"\s+"([^"]+)"')
                foreach ($m in $matches) {
                    $libPath = ($m.Groups[1].Value -replace '\\\\', '\').Trim()
                    if (-not [string]::IsNullOrWhiteSpace($libPath) -and $seen.Add($libPath)) {
                        $libs.Add($libPath)
                    }
                }
            } catch { }
        }
    }
    return $libs
}

function Find-RaftDirectory {
    param([string]$ExplicitDir)

    if (-not [string]::IsNullOrWhiteSpace($ExplicitDir)) {
        if (Test-ValidRaftDir $ExplicitDir) {
            return (Resolve-Path -LiteralPath $ExplicitDir).Path
        }
        throw "Belirtilen Raft klasörü geçerli değil (Raft.exe bulunamadı): $ExplicitDir"
    }

    if (-not [string]::IsNullOrWhiteSpace($env:RAFT_DIR)) {
        if (Test-ValidRaftDir $env:RAFT_DIR) {
            return (Resolve-Path -LiteralPath $env:RAFT_DIR).Path
        }
    }

    foreach ($lib in (Get-SteamLibraryPaths)) {
        $candidate = Join-Path $lib "steamapps\common\Raft"
        if (Test-ValidRaftDir $candidate) {
            return (Resolve-Path -LiteralPath $candidate).Path
        }
    }

    if ($NonInteractive) {
        throw "Raft kurulum klasörü otomatik bulunamadı. Lütfen -RaftDir parametresi ile belirtin."
    }

    Write-Host "[UYARI] Raft kurulum klasörü otomatik bulunamadı." -ForegroundColor Yellow
    Write-Host "Klasörü bulmak için: Steam -> Raft (Sağ Tık) -> Yönet -> Yerel dosyalara göz at" -ForegroundColor Gray
    Write-Host "Açılan klasörün adres çubuğundaki yolu kopyalayıp aşağıya yapıştırın." -ForegroundColor Gray
    Write-Host ""

    while ($true) {
        $entered = Read-Host "Raft klasör yolu (çıkmak için boş bırakıp Enter)"
        if ([string]::IsNullOrWhiteSpace($entered)) {
            throw "Kurulum kullanıcı tarafından iptal edildi."
        }
        $cleaned = $entered.Trim().Trim('"')
        if (Test-ValidRaftDir $cleaned) {
            return (Resolve-Path -LiteralPath $cleaned).Path
        }
        Write-Host "[HATA] Bu klasörde Raft.exe bulunamadı: $cleaned" -ForegroundColor Red
    }
}

function Backup-RaftSaves {
    $saveDir = Join-Path $env:USERPROFILE "AppData\LocalLow\Redbeet Interactive\Raft\User"
    if (-not (Test-Path -LiteralPath $saveDir -PathType Container)) {
        Write-Host "[BİLGİ] Kayıt klasörü henüz yok (oyun ilk kez açılmamış olabilir); yedekleme atlandı." -ForegroundColor DarkGray
        return
    }

    try {
        $backupRoot = Join-Path $env:USERPROFILE "Documents\RaftSimplified-Backups"
        New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
        $stamp = Get-Date -Format "yyyyMMdd-HHmmss"
        $zipDest = Join-Path $backupRoot "raft-saves-$stamp.zip"
        Compress-Archive -Path $saveDir -DestinationPath $zipDest -CompressionLevel Optimal -Force
        Write-Host "[OK] Kayıt yedeği alındı -> $zipDest" -ForegroundColor Green
    } catch {
        Write-Host "[UYARI] Kayıt yedeği alınırken hata oluştu (kuruluma devam ediliyor): $($_.Exception.Message)" -ForegroundColor Yellow
    }
}

function Expand-ZipSafely {
    param(
        [string]$ZipPath,
        [string]$DestDir
    )
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $destFull = [System.IO.Path]::GetFullPath($DestDir)
    if (-not $destFull.EndsWith([System.IO.Path]::DirectorySeparatorChar)) {
        $destFull += [System.IO.Path]::DirectorySeparatorChar
    }

    $archive = [System.IO.Compression.ZipFile]::OpenRead($ZipPath)
    try {
        foreach ($entry in $archive.Entries) {
            if ([string]::IsNullOrEmpty($entry.Name)) { continue }
            $targetPath = [System.IO.Path]::GetFullPath((Join-Path $DestDir $entry.FullName))
            if (-not $targetPath.StartsWith($destFull, [System.StringComparison]::OrdinalIgnoreCase)) {
                throw "Güvenli olmayan ZIP yolu engellendi: $($entry.FullName)"
            }
            $parent = Split-Path -Parent $targetPath
            if (-not (Test-Path -LiteralPath $parent)) {
                New-Item -ItemType Directory -Path $parent -Force | Out-Null
            }
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $targetPath, $true)
        }
    } finally {
        $archive.Dispose()
    }
}

function Copy-PackageTree {
    param(
        [string]$SourceRoot,
        [string]$TargetRaftDir,
        [bool]$OverwriteConfig
    )
    $copied = 0
    $preserved = 0

    foreach ($rootFile in @("winhttp.dll", "doorstop_config.ini", ".doorstop_version", "changelog.txt")) {
        $srcFile = Join-Path $SourceRoot $rootFile
        if (Test-Path -LiteralPath $srcFile -PathType Leaf) {
            Copy-Item -LiteralPath $srcFile -Destination (Join-Path $TargetRaftDir $rootFile) -Force
            $copied++
        }
    }

    $srcBepInEx = Join-Path $SourceRoot "BepInEx"
    if (Test-Path -LiteralPath $srcBepInEx -PathType Container) {
        $srcBepFull = [System.IO.Path]::GetFullPath($srcBepInEx)
        $files = Get-ChildItem -LiteralPath $srcBepInEx -Recurse -File
        foreach ($file in $files) {
            $rel = $file.FullName.Substring($srcBepFull.Length).TrimStart('\', '/')
            $dest = Join-Path (Join-Path $TargetRaftDir "BepInEx") $rel
            $isCfg = $rel.StartsWith("config\", [System.StringComparison]::OrdinalIgnoreCase) -or
                     $rel.StartsWith("config/", [System.StringComparison]::OrdinalIgnoreCase)

            if ($isCfg -and (Test-Path -LiteralPath $dest -PathType Leaf) -and (-not $OverwriteConfig)) {
                $preserved++
                continue
            }

            $destParent = Split-Path -Parent $dest
            if (-not (Test-Path -LiteralPath $destParent)) {
                New-Item -ItemType Directory -Path $destParent -Force | Out-Null
            }
            Copy-Item -LiteralPath $file.FullName -Destination $dest -Force
            $copied++
        }
    }

    return @{ Copied = $copied; Preserved = $preserved }
}

function Install-FromGitRepo {
    param(
        [string]$RepoRoot,
        [string]$TargetRaftDir
    )
    $hasWinhttp = Test-Path -LiteralPath (Join-Path $TargetRaftDir "winhttp.dll") -PathType Leaf
    $hasBepDll = Test-Path -LiteralPath (Join-Path $TargetRaftDir "BepInEx\core\BepInEx.dll") -PathType Leaf

    if (-not ($hasWinhttp -and $hasBepDll)) {
        $cacheDir = Join-Path $RepoRoot "cache\bepinex"
        $bepZip = $null
        if (Test-Path -LiteralPath $cacheDir -PathType Container) {
            $bepZip = Get-ChildItem -LiteralPath $cacheDir -Filter "BepInEx_win_x64_*.zip" | Sort-Object Name | Select-Object -Last 1
        }
        if ($null -eq $bepZip) {
            Write-Host "[BİLGİ] Resmi BepInEx 5 (win_x64) GitHub üzerinden indiriliyor..." -ForegroundColor Cyan
            [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
            $headers = @{ "User-Agent" = "RaftSimplified/1.0" }
            $releases = Invoke-RestMethod -Uri "https://api.github.com/repos/BepInEx/BepInEx/releases?per_page=20" -Headers $headers -TimeoutSec 20
            $asset = $null
            foreach ($rel in $releases) {
                if ($rel.prerelease -or $rel.draft) { continue }
                if (-not ($rel.tag_name -like "v5.*")) { continue }
                $asset = $rel.assets | Where-Object { $_.name -like "BepInEx_win_x64_5.*.zip" } | Select-Object -First 1
                if ($null -ne $asset) { break }
            }
            if ($null -eq $asset) {
                throw "GitHub üzerinde kararlı BepInEx 5 win_x64 arşivi bulunamadı."
            }
            New-Item -ItemType Directory -Path $cacheDir -Force | Out-Null
            $dlPath = Join-Path $cacheDir $asset.name
            Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $dlPath -Headers $headers -TimeoutSec 60
            $bepZip = Get-Item -LiteralPath $dlPath
        }
        Write-Host "[OK] BepInEx 5 açılıyor: $($bepZip.Name)" -ForegroundColor Green
        Expand-ZipSafely -ZipPath $bepZip.FullName -DestDir $TargetRaftDir
    }

    $modsRoot = Join-Path $RepoRoot "mods"
    $pluginDestDir = Join-Path $TargetRaftDir "BepInEx\plugins\RaftSimplified"
    New-Item -ItemType Directory -Path $pluginDestDir -Force | Out-Null

    $dllCount = 0
    foreach ($modDir in (Get-ChildItem -LiteralPath $modsRoot -Directory)) {
        $dllPath = Join-Path $modDir.FullName ("bin\Release\" + $modDir.Name + ".dll")
        if (Test-Path -LiteralPath $dllPath -PathType Leaf) {
            Copy-Item -LiteralPath $dllPath -Destination (Join-Path $pluginDestDir ($modDir.Name + ".dll")) -Force
            $dllCount++
        }
    }

    if ($dllCount -eq 0) {
        throw "Derlenmiş mod DLL'i bulunamadı. Önce 'dotnet build RaftSimplified.sln -c Release' çalıştırın veya GitHub Releases'tan hazır ZIP indirin."
    }
    Write-Host "[OK] $dllCount mod DLL kopyalandı -> $pluginDestDir" -ForegroundColor Green
}

function Invoke-Uninstall {
    param(
        [string]$TargetRaftDir,
        [bool]$RemoveBepInEx
    )
    $pluginsDir = Join-Path $TargetRaftDir "BepInEx\plugins\RaftSimplified"
    if (Test-Path -LiteralPath $pluginsDir -PathType Container) {
        Remove-Item -LiteralPath $pluginsDir -Recurse -Force
        Write-Host "[OK] Mod klasörü kaldırıldı: $pluginsDir" -ForegroundColor Green
    } else {
        Write-Host "[BİLGİ] Mod klasörü zaten kurulu değil: $pluginsDir" -ForegroundColor DarkGray
    }

    if ($RemoveBepInEx) {
        foreach ($f in @("winhttp.dll", "doorstop_config.ini", ".doorstop_version", "changelog.txt")) {
            $p = Join-Path $TargetRaftDir $f
            if (Test-Path -LiteralPath $p -PathType Leaf) {
                Remove-Item -LiteralPath $p -Force
            }
        }
        foreach ($sub in @("BepInEx\core", "BepInEx\cache")) {
            $p = Join-Path $TargetRaftDir $sub
            if (Test-Path -LiteralPath $p -PathType Container) {
                Remove-Item -LiteralPath $p -Recurse -Force
            }
        }
        $logFile = Join-Path $TargetRaftDir "BepInEx\LogOutput.log"
        if (Test-Path -LiteralPath $logFile -PathType Leaf) {
            Remove-Item -LiteralPath $logFile -Force
        }
        Write-Host "[OK] BepInEx altyapısı kaldırıldı (BepInEx\config ayarlarınız korundu)." -ForegroundColor Green
    } else {
        Write-Host "[BİLGİ] Raft artık vanilla olarak açılacaktır. Ayar dosyalarınız korundu." -ForegroundColor Gray
    }
}

$exitCode = 0
try {
    Write-Banner

    $running = Get-Process -Name "Raft" -ErrorAction SilentlyContinue
    if ($null -ne $running) {
        Write-Host "[UYARI] Raft şu anda çalışıyor görünüyor. Dosyaların kilitlenmemesi için oyunu kapatmanız önerilir." -ForegroundColor Yellow
        if ($NonInteractive) {
            throw "Raft çalışırken kurulum yapılamaz."
        }
        $ans = Read-Host "Oyunu kapattıktan sonra devam etmek için Enter'a basın (iptal: Ctrl+C)"
    }

    $targetRaft = Find-RaftDirectory -ExplicitDir $RaftDir
    Write-Host "[OK] Raft klasörü bulundu: $targetRaft" -ForegroundColor Green

    if ($Uninstall -or $FullUninstall) {
        Invoke-Uninstall -TargetRaftDir $targetRaft -RemoveBepInEx:([bool]$FullUninstall)
    } else {
        if (-not $SkipBackup) {
            Backup-RaftSaves
        }

        $scriptDirResolved = (Resolve-Path -LiteralPath $PSScriptRoot).Path.TrimEnd('\')
        $raftDirResolved = (Resolve-Path -LiteralPath $targetRaft).Path.TrimEnd('\')

        if ([string]::Equals($scriptDirResolved, $raftDirResolved, [System.StringComparison]::OrdinalIgnoreCase)) {
            Write-Host "[BİLGİ] Kurucu doğrudan Raft klasörünün içinde; dosya kopyalama atlanıp kurulum doğrulanıyor..." -ForegroundColor Cyan
        } elseif (Test-Path -LiteralPath (Join-Path $PSScriptRoot "BepInEx") -PathType Container) {
            $res = Copy-PackageTree -SourceRoot $PSScriptRoot -TargetRaftDir $targetRaft -OverwriteConfig:([bool]$ForceConfig)
            Write-Host "[OK] Paket dosyaları kopyalandı ($($res.Copied) dosya)." -ForegroundColor Green
            if ($res.Preserved -gt 0) {
                Write-Host "[BİLGİ] Mevcut $($res.Preserved) yapılandırma (.cfg) dosyanız korundu." -ForegroundColor DarkGray
            }
        } elseif (Test-Path -LiteralPath (Join-Path $PSScriptRoot "..\mods") -PathType Container) {
            $repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot "..")).Path
            Install-FromGitRepo -RepoRoot $repoRoot -TargetRaftDir $targetRaft
        } else {
            throw "Kurulacak mod kaynağı bulunamadı (BepInEx\ veya ..\mods\ mevcut değil)."
        }

        Write-Host ""
        Write-Host "--- Kurulum Doğrulaması ---" -ForegroundColor Cyan
        $winhttpOk = Test-Path -LiteralPath (Join-Path $targetRaft "winhttp.dll") -PathType Leaf
        $bepCoreOk = Test-Path -LiteralPath (Join-Path $targetRaft "BepInEx\core\BepInEx.dll") -PathType Leaf
        $pluginDir = Join-Path $targetRaft "BepInEx\plugins\RaftSimplified"
        $plugins = if (Test-Path -LiteralPath $pluginDir -PathType Container) {
            Get-ChildItem -LiteralPath $pluginDir -Filter "*.dll" -File
        } else { @() }

        if (-not ($winhttpOk -and $bepCoreOk)) {
            Write-Host "[HATA] BepInEx 5 çekirdek dosyaları eksik (winhttp.dll=$winhttpOk, BepInEx.dll=$bepCoreOk)!" -ForegroundColor Red
            Write-Host "Eğer ilk kez kurulum yapıyorsanız 'ModOnly' yerine 'Full' ZIP paketini indirmelisiniz." -ForegroundColor Yellow
            $exitCode = 1
        } elseif ($plugins.Count -eq 0) {
            Write-Host "[HATA] BepInEx\plugins\RaftSimplified içinde hiç mod DLL'i bulunamadı!" -ForegroundColor Red
            $exitCode = 1
        } else {
            Write-Host "[OK] BepInEx 5 çekirdeği hazır (winhttp.dll + BepInEx.dll)" -ForegroundColor Green
            foreach ($p in $plugins) {
                Write-Host "[OK] Yüklü mod: $($p.Name)" -ForegroundColor Green
            }
            Write-Host ""
            Write-Host "==========================================================" -ForegroundColor Green
            Write-Host "  KURULUM TAMAMLANDI!" -ForegroundColor Green
            Write-Host "==========================================================" -ForegroundColor Green
            Write-Host "1. Windows'ta Steam Başlatma Seçeneği eklemenize GEREK YOKTUR."
            Write-Host "2. Steam'den Raft'ı normal şekilde başlatabilirsiniz."
            Write-Host "3. Kontrol için oyun açıldıktan sonra şu dosyaya bakabilirsiniz:"
            Write-Host "   $targetRaft\BepInEx\LogOutput.log"
            Write-Host "4. Ayarlar (ilk açılış sonrası oluşur):"
            Write-Host "   $targetRaft\BepInEx\config\com.mo4tal.raft.barrel-loot-boost.cfg"
        }
    }
} catch {
    Write-Host ""
    Write-Host "[HATA] $($_.Exception.Message)" -ForegroundColor Red
    $exitCode = 1
}

if (-not $NonInteractive) {
    Write-Host ""
    Read-Host "Pencereyi kapatmak için Enter tuşuna basın"
}
exit $exitCode
