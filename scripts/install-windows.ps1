<#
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

function Join-PathSafe {
    param(
        [string]$BasePath,
        [string]$ChildPath
    )
    if ([string]::IsNullOrWhiteSpace($BasePath)) { return $ChildPath }
    if ([string]::IsNullOrWhiteSpace($ChildPath)) { return $BasePath }
    return [System.IO.Path]::Combine($BasePath, $ChildPath)
}

function Test-FileSafe {
    param([string]$PathToCheck)
    if ([string]::IsNullOrWhiteSpace($PathToCheck)) { return $false }
    try {
        return [System.IO.File]::Exists($PathToCheck)
    } catch {
        return $false
    }
}

function Test-DirSafe {
    param([string]$PathToCheck)
    if ([string]::IsNullOrWhiteSpace($PathToCheck)) { return $false }
    try {
        return [System.IO.Directory]::Exists($PathToCheck)
    } catch {
        return $false
    }
}

function Get-FullPathSafe {
    param([string]$PathToResolve)
    if ([string]::IsNullOrWhiteSpace($PathToResolve)) { return $PathToResolve }
    try {
        return [System.IO.Path]::GetFullPath($PathToResolve)
    } catch {
        return $PathToResolve
    }
}

function Unblock-FileSafe {
    param([string]$FilePath)
    if (Test-FileSafe $FilePath) {
        try {
            Unblock-File -LiteralPath $FilePath -ErrorAction SilentlyContinue
        } catch { }
    }
}

function Write-Banner {
    Write-Host "==========================================================" -ForegroundColor Cyan
    Write-Host "  Raft Simplified — Windows Otomatik Kurulum Yardımcısı" -ForegroundColor Cyan
    Write-Host "==========================================================" -ForegroundColor Cyan
    Write-Host ""
}

function Test-ValidRaftDir {
    param([string]$PathToCheck)
    if ([string]::IsNullOrWhiteSpace($PathToCheck)) { return $false }
    try {
        $exe = Join-PathSafe $PathToCheck "Raft.exe"
        $dll = Join-PathSafe $PathToCheck "Raft_Data\Managed\Assembly-CSharp.dll"
        return (Test-FileSafe $exe) -or (Test-FileSafe $dll)
    } catch {
        return $false
    }
}

function Get-SteamLibraryPaths {
    $roots = New-Object System.Collections.Generic.List[string]

    if (-not [string]::IsNullOrWhiteSpace($env:STEAM_ROOT)) {
        $roots.Add(($env:STEAM_ROOT.Trim() -replace '/', '\'))
    }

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

    $driveScanned = $false
    try {
        $drives = @([System.IO.DriveInfo]::GetDrives())
        foreach ($d in $drives) {
            try {
                if (-not $d.IsReady) { continue }
                if ($d.DriveType -ne [System.IO.DriveType]::Fixed -and $d.DriveType -ne [System.IO.DriveType]::Removable) {
                    continue
                }
                $rootDrive = $d.RootDirectory.FullName.TrimEnd('\', '/')
                if ([string]::IsNullOrWhiteSpace($rootDrive)) { continue }
                $driveScanned = $true

                if ([string]::Equals($rootDrive, "C:", [System.StringComparison]::OrdinalIgnoreCase)) {
                    $roots.Add((Join-PathSafe $rootDrive "Program Files (x86)\Steam"))
                    $roots.Add((Join-PathSafe $rootDrive "Program Files\Steam"))
                }
                $roots.Add((Join-PathSafe $rootDrive "Steam"))
                $roots.Add((Join-PathSafe $rootDrive "SteamLibrary"))
                $roots.Add((Join-PathSafe $rootDrive "Games\Steam"))
                $roots.Add((Join-PathSafe $rootDrive "Games\SteamLibrary"))
            } catch { }
        }
    } catch { }

    if (-not $driveScanned) {
        $roots.Add("C:\Program Files (x86)\Steam")
        $roots.Add("C:\Program Files\Steam")
    }

    $libs = New-Object System.Collections.Generic.List[string]
    $seen = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)

    foreach ($r in $roots) {
        if ([string]::IsNullOrWhiteSpace($r)) { continue }
        $normalizedRoot = ($r.Trim() -replace '/', '\').TrimEnd('\')
        if ([string]::IsNullOrWhiteSpace($normalizedRoot)) { continue }
        if ($seen.Add($normalizedRoot)) { $libs.Add($normalizedRoot) }

        $vdf = Join-PathSafe $normalizedRoot "steamapps\libraryfolders.vdf"
        if (Test-FileSafe $vdf) {
            try {
                $content = [System.IO.File]::ReadAllText($vdf, [System.Text.Encoding]::UTF8)
                $matches = [regex]::Matches(
                    $content,
                    '"path"\s+"([^"]+)"',
                    [System.Text.RegularExpressions.RegexOptions]::IgnoreCase
                )
                foreach ($m in $matches) {
                    $libPath = ($m.Groups[1].Value -replace '\\\\', '\' -replace '/', '\').Trim().TrimEnd('\')
                    if (-not [string]::IsNullOrWhiteSpace($libPath) -and $seen.Add($libPath)) {
                        $libs.Add($libPath)
                    }
                }
            } catch { }
        }
    }
    return @($libs)
}

function Find-RaftDirectory {
    param([string]$ExplicitDir)

    if (-not [string]::IsNullOrWhiteSpace($ExplicitDir)) {
        if (Test-ValidRaftDir $ExplicitDir) {
            return (Get-FullPathSafe $ExplicitDir)
        }
        throw "Belirtilen Raft klasörü geçerli değil (Raft.exe bulunamadı): $ExplicitDir"
    }

    if (-not [string]::IsNullOrWhiteSpace($env:RAFT_DIR)) {
        if (Test-ValidRaftDir $env:RAFT_DIR) {
            return (Get-FullPathSafe $env:RAFT_DIR)
        }
    }

    foreach ($lib in @(Get-SteamLibraryPaths)) {
        $candidate = Join-PathSafe $lib "steamapps\common\Raft"
        if (Test-ValidRaftDir $candidate) {
            return (Get-FullPathSafe $candidate)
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
            return (Get-FullPathSafe $cleaned)
        }
        Write-Host "[HATA] Bu klasörde Raft.exe bulunamadı: $cleaned" -ForegroundColor Red
    }
}

function Backup-RaftSaves {
    $saveDir = Join-PathSafe $env:USERPROFILE "AppData\LocalLow\Redbeet Interactive\Raft\User"
    if (-not (Test-DirSafe $saveDir)) {
        Write-Host "[BİLGİ] Kayıt klasörü henüz yok (oyun ilk kez açılmamış olabilir); yedekleme atlandı." -ForegroundColor DarkGray
        return
    }

    $zipDest = $null
    try {
        $docsDir = [Environment]::GetFolderPath("MyDocuments")
        if ([string]::IsNullOrWhiteSpace($docsDir)) {
            $docsDir = Join-PathSafe $env:USERPROFILE "Documents"
        }
        $backupRoot = Join-PathSafe $docsDir "RaftSimplified-Backups"
        if (-not (Test-DirSafe $backupRoot)) {
            New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
        }
        $stamp = Get-Date -Format "yyyyMMdd-HHmmss"
        $zipDest = Join-PathSafe $backupRoot "raft-saves-$stamp.zip"
        if (Test-FileSafe $zipDest) {
            Remove-Item -LiteralPath $zipDest -Force
        }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [System.IO.Compression.ZipFile]::CreateFromDirectory(
            $saveDir,
            $zipDest,
            [System.IO.Compression.CompressionLevel]::Optimal,
            $true
        )
        Write-Host "[OK] Kayıt yedeği alındı -> $zipDest" -ForegroundColor Green
    } catch {
        if (-not [string]::IsNullOrWhiteSpace($zipDest) -and (Test-FileSafe $zipDest)) {
            try { Remove-Item -LiteralPath $zipDest -Force -ErrorAction SilentlyContinue } catch { }
        }
        Write-Host "[UYARI] Kayıt yedeği alınırken hata oluştu (kuruluma devam ediliyor): $($_.Exception.Message)" -ForegroundColor Yellow
    }
}

function Expand-ZipSafely {
    param(
        [string]$ZipPath,
        [string]$DestDir
    )
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $destFull = Get-FullPathSafe $DestDir
    if (-not $destFull.EndsWith([System.IO.Path]::DirectorySeparatorChar)) {
        $destFull += [System.IO.Path]::DirectorySeparatorChar
    }

    $archive = [System.IO.Compression.ZipFile]::OpenRead($ZipPath)
    try {
        foreach ($entry in $archive.Entries) {
            if ([string]::IsNullOrEmpty($entry.Name)) { continue }
            $targetPath = Get-FullPathSafe (Join-PathSafe $DestDir $entry.FullName)
            if (-not $targetPath.StartsWith($destFull, [System.StringComparison]::OrdinalIgnoreCase)) {
                throw "Güvenli olmayan ZIP yolu engellendi: $($entry.FullName)"
            }
            $parent = Split-Path -Parent $targetPath
            if (-not (Test-DirSafe $parent)) {
                New-Item -ItemType Directory -Path $parent -Force | Out-Null
            }
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $targetPath, $true)
            Unblock-FileSafe $targetPath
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
        $srcFile = Join-PathSafe $SourceRoot $rootFile
        if (Test-FileSafe $srcFile) {
            $destRootFile = Join-PathSafe $TargetRaftDir $rootFile
            Copy-Item -LiteralPath $srcFile -Destination $destRootFile -Force
            Unblock-FileSafe $destRootFile
            $copied++
        }
    }

    $srcBepInEx = Join-PathSafe $SourceRoot "BepInEx"
    if (Test-DirSafe $srcBepInEx) {
        $srcBepFull = (Get-FullPathSafe $srcBepInEx).TrimEnd('\', '/')
        $targetBepDir = Join-PathSafe $TargetRaftDir "BepInEx"
        $files = @(Get-ChildItem -LiteralPath $srcBepInEx -Recurse -File)
        foreach ($file in $files) {
            $rel = $file.FullName.Substring($srcBepFull.Length).TrimStart('\', '/')
            $dest = Join-PathSafe $targetBepDir $rel
            $isCfg = $rel.StartsWith("config\", [System.StringComparison]::OrdinalIgnoreCase) -or
                     $rel.StartsWith("config/", [System.StringComparison]::OrdinalIgnoreCase)

            if ($isCfg -and (Test-FileSafe $dest) -and (-not $OverwriteConfig)) {
                $preserved++
                continue
            }

            $destParent = Split-Path -Parent $dest
            if (-not (Test-DirSafe $destParent)) {
                New-Item -ItemType Directory -Path $destParent -Force | Out-Null
            }
            Copy-Item -LiteralPath $file.FullName -Destination $dest -Force
            Unblock-FileSafe $dest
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
    $hasWinhttp = Test-FileSafe (Join-PathSafe $TargetRaftDir "winhttp.dll")
    $hasBepDll = Test-FileSafe (Join-PathSafe $TargetRaftDir "BepInEx\core\BepInEx.dll")

    if (-not ($hasWinhttp -and $hasBepDll)) {
        $cacheDir = Join-PathSafe $RepoRoot "cache\bepinex"
        $bepZip = $null
        if (Test-DirSafe $cacheDir) {
            $bepZip = @(Get-ChildItem -LiteralPath $cacheDir -Filter "BepInEx_win_x64_*.zip" | Sort-Object Name) | Select-Object -Last 1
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
                $asset = @($rel.assets | Where-Object { $_.name -like "BepInEx_win_x64_5.*.zip" }) | Select-Object -First 1
                if ($null -ne $asset) { break }
            }
            if ($null -eq $asset) {
                throw "GitHub üzerinde kararlı BepInEx 5 win_x64 arşivi bulunamadı."
            }
            if (-not (Test-DirSafe $cacheDir)) {
                New-Item -ItemType Directory -Path $cacheDir -Force | Out-Null
            }
            $dlPath = Join-PathSafe $cacheDir $asset.name
            Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $dlPath -Headers $headers -TimeoutSec 60
            $bepZip = Get-Item -LiteralPath $dlPath
        }
        Write-Host "[OK] BepInEx 5 açılıyor: $($bepZip.Name)" -ForegroundColor Green
        Expand-ZipSafely -ZipPath $bepZip.FullName -DestDir $TargetRaftDir
    }

    $modsRoot = Join-PathSafe $RepoRoot "mods"
    $pluginDestDir = Join-PathSafe $TargetRaftDir "BepInEx\plugins\RaftSimplified"
    if (-not (Test-DirSafe $pluginDestDir)) {
        New-Item -ItemType Directory -Path $pluginDestDir -Force | Out-Null
    }

    $dllCount = 0
    foreach ($modDir in @(Get-ChildItem -LiteralPath $modsRoot -Directory)) {
        $dllPath = Join-PathSafe $modDir.FullName ("bin\Release\" + $modDir.Name + ".dll")
        if (Test-FileSafe $dllPath) {
            $destDll = Join-PathSafe $pluginDestDir ($modDir.Name + ".dll")
            Copy-Item -LiteralPath $dllPath -Destination $destDll -Force
            Unblock-FileSafe $destDll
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
    $pluginsDir = Join-PathSafe $TargetRaftDir "BepInEx\plugins\RaftSimplified"
    if (Test-DirSafe $pluginsDir) {
        Remove-Item -LiteralPath $pluginsDir -Recurse -Force
        Write-Host "[OK] Mod klasörü kaldırıldı: $pluginsDir" -ForegroundColor Green
    } else {
        Write-Host "[BİLGİ] Mod klasörü zaten kurulu değil: $pluginsDir" -ForegroundColor DarkGray
    }

    if ($RemoveBepInEx) {
        foreach ($f in @("winhttp.dll", "doorstop_config.ini", ".doorstop_version", "changelog.txt")) {
            $p = Join-PathSafe $TargetRaftDir $f
            if (Test-FileSafe $p) {
                Remove-Item -LiteralPath $p -Force
            }
        }
        foreach ($sub in @("BepInEx\core", "BepInEx\cache")) {
            $p = Join-PathSafe $TargetRaftDir $sub
            if (Test-DirSafe $p) {
                Remove-Item -LiteralPath $p -Recurse -Force
            }
        }
        $logFile = Join-PathSafe $TargetRaftDir "BepInEx\LogOutput.log"
        if (Test-FileSafe $logFile) {
            Remove-Item -LiteralPath $logFile -Force
        }
        Write-Host "[OK] BepInEx altyapısı kaldırıldı (BepInEx\config ayarlarınız korundu)." -ForegroundColor Green
    } else {
        Write-Host "[BİLGİ] Raft artık vanilla olarak açılacaktır. Ayar dosyalarınız korundu." -ForegroundColor Gray
    }
}

function Ensure-BepInExCoreConfig {
    param([string]$TargetRaftDir)

    $cfgDir = Join-PathSafe $TargetRaftDir "BepInEx\config"
    if (-not (Test-DirSafe $cfgDir)) {
        New-Item -ItemType Directory -Path $cfgDir -Force | Out-Null
    }

    $bepCfg = Join-PathSafe $cfgDir "BepInEx.cfg"
    if (-not (Test-FileSafe $bepCfg)) {
        $freshContent = "[Chainloader]`r`n`r`nHideManagerGameObject = true`r`n"
        [System.IO.File]::WriteAllText($bepCfg, $freshContent, [System.Text.UTF8Encoding]::new($false))
        Write-Host "[OK] BepInEx.cfg oluşturuldu (HideManagerGameObject = true)." -ForegroundColor Green
    } else {
        $rawText = [System.IO.File]::ReadAllText($bepCfg, [System.Text.Encoding]::UTF8)
        $eol = if ($rawText.Contains("`r`n")) { "`r`n" } else { "`n" }
        $rawLines = [System.Text.RegularExpressions.Regex]::Split($rawText, "(?<=\r?\n)")
        $lines = New-Object System.Collections.Generic.List[string]
        foreach ($ln in $rawLines) {
            if ($ln.Length -gt 0) {
                $lines.Add($ln)
            }
        }

        $inChainloader = $false
        $seenChainloader = $false
        $seenKey = $false
        $chainloaderEndIdx = $lines.Count
        $changed = $false

        for ($i = 0; $i -lt $lines.Count; $i++) {
            $line = $lines[$i]
            $noEol = $line -replace "[\r\n]+$", ""
            if ($noEol -match "^\s*\[([^\]]+)\]\s*(?:[;#].*)?$") {
                if ($inChainloader) {
                    $chainloaderEndIdx = $i
                    $inChainloader = $false
                }
                if ($Matches[1].Trim().Equals("Chainloader", [System.StringComparison]::OrdinalIgnoreCase)) {
                    $inChainloader = $true
                    $seenChainloader = $true
                }
                continue
            }

            if ($inChainloader -and $line -match "^(\s*HideManagerGameObject\s*=\s*)([^\r\n]*?)(\r?\n?)$") {
                $seenKey = $true
                $curVal = $Matches[2].Trim()
                if (-not $curVal.Equals("true", [System.StringComparison]::OrdinalIgnoreCase)) {
                    $lineEol = if ([string]::IsNullOrEmpty($Matches[3])) { $eol } else { $Matches[3] }
                    $lines[$i] = $Matches[1] + "true" + $lineEol
                    $changed = $true
                }
                break
            }
        }

        if (-not $seenChainloader) {
            if ($lines.Count -gt 0 -and -not ($lines[$lines.Count - 1] -match "[\r\n]$")) {
                $lines[$lines.Count - 1] = $lines[$lines.Count - 1] + $eol
            }
            if ($lines.Count -gt 0 -and ($lines[$lines.Count - 1] -replace "[\r\n]+$", "") -ne "") {
                $lines.Add($eol)
            }
            $lines.Add("[Chainloader]" + $eol)
            $lines.Add("HideManagerGameObject = true" + $eol)
            $changed = $true
        } elseif (-not $seenKey) {
            $insertIdx = $chainloaderEndIdx
            while ($insertIdx -gt 0 -and (($lines[$insertIdx - 1] -replace "[\r\n]+$", "") -eq "")) {
                $insertIdx--
            }
            if ($insertIdx -gt 0 -and -not ($lines[$insertIdx - 1] -match "[\r\n]$")) {
                $lines[$insertIdx - 1] = $lines[$insertIdx - 1] + $eol
            }
            $lines.Insert($insertIdx, "HideManagerGameObject = true" + $eol)
            $changed = $true
        }

        if ($changed) {
            $updatedText = [string]::Join("", $lines)
            [System.IO.File]::WriteAllText($bepCfg, $updatedText, [System.Text.UTF8Encoding]::new($false))
            Write-Host "[OK] BepInEx.cfg güncellendi (HideManagerGameObject = true)." -ForegroundColor Green
        }
    }

    $barrelCfg = Join-PathSafe $cfgDir "com.mo4tal.raft.barrel-loot-boost.cfg"
    if (Test-FileSafe $barrelCfg) {
        $barrelText = [System.IO.File]::ReadAllText($barrelCfg, [System.Text.Encoding]::UTF8)
        $barrelLines = [System.Text.RegularExpressions.Regex]::Split($barrelText, "(?<=\r?\n)")
        $kept = New-Object System.Collections.Generic.List[string]
        $removedCount = 0
        foreach ($bl in $barrelLines) {
            if ($bl.Length -eq 0) { continue }
            if ($bl -match "^\s*Chance\s*=\s*") {
                $removedCount++
                continue
            }
            $kept.Add($bl)
        }
        if ($removedCount -gt 0) {
            [System.IO.File]::WriteAllText($barrelCfg, [string]::Join("", $kept), [System.Text.UTF8Encoding]::new($false))
            Write-Host "[OK] Eski BarrelLootBoost v1.0.0 Chance satırları temizlendi ($removedCount satır)." -ForegroundColor Green
        }
    }
}

$exitCode = 0
try {
    Write-Banner

    $running = @(Get-Process -Name "Raft" -ErrorAction SilentlyContinue)
    if ($running.Count -gt 0) {
        Write-Host "[UYARI] Raft şu anda çalışıyor görünüyor. Dosyaların kilitlenmemesi için oyunu kapatmanız önerilir." -ForegroundColor Yellow
        if ($NonInteractive) {
            throw "Raft çalışırken kurulum yapılamaz."
        }
        $null = Read-Host "Oyunu kapattıktan sonra devam etmek için Enter'a basın (iptal: Ctrl+C)"
    }

    $targetRaft = Find-RaftDirectory -ExplicitDir $RaftDir
    Write-Host "[OK] Raft klasörü bulundu: $targetRaft" -ForegroundColor Green

    if ($Uninstall -or $FullUninstall) {
        Invoke-Uninstall -TargetRaftDir $targetRaft -RemoveBepInEx:([bool]$FullUninstall)
    } else {
        if (-not $SkipBackup) {
            Backup-RaftSaves
        }

        $scriptDirResolved = (Get-FullPathSafe $PSScriptRoot).TrimEnd('\')
        $raftDirResolved = (Get-FullPathSafe $targetRaft).TrimEnd('\')

        if ([string]::Equals($scriptDirResolved, $raftDirResolved, [System.StringComparison]::OrdinalIgnoreCase)) {
            Write-Host "[BİLGİ] Kurucu doğrudan Raft klasörünün içinde; dosya kopyalama atlanıp doğrulanıyor..." -ForegroundColor Cyan
        } elseif (Test-DirSafe (Join-PathSafe $PSScriptRoot "BepInEx")) {
            $res = Copy-PackageTree -SourceRoot $PSScriptRoot -TargetRaftDir $targetRaft -OverwriteConfig:([bool]$ForceConfig)
            Write-Host "[OK] Paket dosyaları kopyalandı ($($res.Copied) dosya)." -ForegroundColor Green
            if ($res.Preserved -gt 0) {
                Write-Host "[BİLGİ] Mevcut $($res.Preserved) yapılandırma (.cfg) dosyanız korundu." -ForegroundColor DarkGray
            }
        } elseif (Test-DirSafe (Join-PathSafe $PSScriptRoot "..\mods")) {
            $repoRoot = Get-FullPathSafe (Join-PathSafe $PSScriptRoot "..")
            Install-FromGitRepo -RepoRoot $repoRoot -TargetRaftDir $targetRaft
        } elseif ($scriptDirResolved.IndexOf("\Temp", [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
            throw "Kurucuyu doğrudan ZIP penceresinin içinden çalıştırmış olabilirsiniz. Önce ZIP dosyasına sağ tıklayıp 'Tümünü Ayıkla...' ile bir klasöre çıkarın, ardından çıkarılan klasörden KUR-WINDOWS.bat dosyasını çalıştırın."
        } else {
            throw "Kurulacak mod kaynağı bulunamadı (BepInEx\ veya ..\mods\ mevcut değil)."
        }

        Ensure-BepInExCoreConfig -TargetRaftDir $targetRaft

        Write-Host ""
        Write-Host "--- Kurulum Doğrulaması ---" -ForegroundColor Cyan
        $winhttpOk = Test-FileSafe (Join-PathSafe $targetRaft "winhttp.dll")
        $bepCoreOk = Test-FileSafe (Join-PathSafe $targetRaft "BepInEx\core\BepInEx.dll")
        $pluginDir = Join-PathSafe $targetRaft "BepInEx\plugins\RaftSimplified"
        $plugins = @(if (Test-DirSafe $pluginDir) {
            Get-ChildItem -LiteralPath $pluginDir -Filter "*.dll" -File
        })

        if (-not ($winhttpOk -and $bepCoreOk)) {
            Write-Host "[HATA] BepInEx 5 çekirdek dosyaları eksik (winhttp.dll=$winhttpOk, BepInEx.dll=$bepCoreOk)!" -ForegroundColor Red
            Write-Host "Eğer ilk kez kurulum yapıyorsanız 'ModOnly' yerine 'Full' ZIP paketini indirmelisiniz." -ForegroundColor Yellow
            $exitCode = 1
        } elseif ($plugins.Count -eq 0) {
            Write-Host "[HATA] BepInEx\plugins\RaftSimplified içinde hiç mod DLL'i bulunamadı!" -ForegroundColor Red
            $exitCode = 1
        } else {
            Write-Host "[OK] BepInEx 5 çekirdeği hazır (winhttp.dll + BepInEx.dll)" -ForegroundColor Green
            Write-Host "[OK] BepInEx yasam dongusu zirhi aktif (HideManagerGameObject = true)" -ForegroundColor Green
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
            Write-Host "   $(Join-PathSafe $targetRaft 'BepInEx\LogOutput.log')"
            Write-Host "4. Ayarlar (ilk açılış sonrası oluşur):"
            Write-Host "   $(Join-PathSafe $targetRaft 'BepInEx\config')\com.mo4tal.raft.*.cfg"
            Write-Host "5. Varsayılan kısayollar: Insert=Türkçe dil geçişi | F6=Can barları | F7=Pusula | F8=Varil rehberi | F9=Çevre hasadı | F10=Minimap | F11=Ekip durum barları | M=Deniz Haritası"
        }
    }
} catch {
    Write-Host ""
    Write-Host "[HATA] $($_.Exception.Message)" -ForegroundColor Red
    $ex = $_.Exception
    $isAccessDenied = $false
    $isIoLock = $false
    while ($null -ne $ex) {
        if ($ex -is [System.UnauthorizedAccessException]) { $isAccessDenied = $true }
        elseif ($ex -is [System.IO.IOException]) { $isIoLock = $true }
        $ex = $ex.InnerException
    }
    if ($isAccessDenied) {
        Write-Host "[İPUCU] Hedef klasöre yazma izni yok (Program Files altında olabilir). KUR-WINDOWS.bat dosyasına sağ tıklayıp 'Yönetici olarak çalıştır' seçeneğini deneyin." -ForegroundColor Yellow
    } elseif ($isIoLock) {
        Write-Host "[İPUCU] Bir dosya başka bir program tarafından kilitli olabilir. Raft oyununun tamamen kapalı olduğundan ve antivirüsün dosyayı engellemediğinden emin olun." -ForegroundColor Yellow
    }
    $exitCode = 1
}

if (-not $NonInteractive) {
    Write-Host ""
    $null = Read-Host "Pencereyi kapatmak için Enter tuşuna basın"
}
exit $exitCode
