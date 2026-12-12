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

try {
    $Host.UI.RawUI.WindowTitle = "Raft Simplified - Windows Kurulum Yardimcisi"
} catch { }

$script:BoxInnerWidth = 68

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

function Format-BoxRow {
    param(
        [string]$Text,
        [int]$InnerWidth = 64
    )
    if ($null -eq $Text) { $Text = "" }
    $contentWidth = $InnerWidth - 2
    if ($Text.Length -gt $contentWidth) {
        $Text = $Text.Substring(0, $contentWidth - 3) + "..."
    }
    $pad = $contentWidth - $Text.Length
    return "│ " + $Text + (" " * $pad) + " │"
}

function Write-BoxCard {
    param(
        [string[]]$Lines,
        [ConsoleColor]$BorderColor = [ConsoleColor]::Cyan,
        [ConsoleColor]$TitleColor = [ConsoleColor]::White,
        [ConsoleColor]$BodyColor = [ConsoleColor]::Gray
    )
    $w = $script:BoxInnerWidth
    $rule = "─" * $w
    Write-Host ("┌" + $rule + "┐") -ForegroundColor $BorderColor
    for ($i = 0; $i -lt $Lines.Count; $i++) {
        $lineText = $Lines[$i]
        if ($lineText -eq "---") {
            Write-Host ("├" + $rule + "┤") -ForegroundColor $BorderColor
        } else {
            $color = if ($i -eq 0) { $TitleColor } else { $BodyColor }
            Write-Host (Format-BoxRow -Text $lineText -InnerWidth $w) -ForegroundColor $color
        }
    }
    Write-Host ("└" + $rule + "┘") -ForegroundColor $BorderColor
}

function Write-HeaderCard {
    param(
        [string]$ModeLabel,
        [string]$PurposeLine
    )
    Write-Host ""
    Write-BoxCard -BorderColor Cyan -TitleColor Cyan -BodyColor Gray -Lines @(
        "RAFT SIMPLIFIED  |  Windows Kurulum Yardimcisi",
        "---",
        ("Islem Modu : " + $ModeLabel),
        ("Amac       : " + $PurposeLine)
    )
}

function Write-StepHeader {
    param(
        [int]$Step,
        [int]$Total,
        [string]$Title
    )
    Write-Host ""
    Write-Host ("[{0}/{1}] {2}" -f $Step, $Total, $Title) -ForegroundColor Cyan
    Write-Host ("─" * ($script:BoxInnerWidth + 2)) -ForegroundColor DarkGray
}

function Write-KvRow {
    param(
        [string]$Label,
        [string]$Value,
        [ConsoleColor]$ValueColor = [ConsoleColor]::White
    )
    $paddedLabel = $Label.PadRight(18)
    Write-Host ("  " + $paddedLabel + ": ") -ForegroundColor DarkGray -NoNewline
    Write-Host $Value -ForegroundColor $ValueColor
}

function Wrap-BoxText {
    param(
        [string]$Text,
        [int]$MaxWidth = 60
    )
    $result = New-Object System.Collections.Generic.List[string]
    if ([string]::IsNullOrWhiteSpace($Text)) {
        $result.Add("")
        return @($result)
    }
    $words = $Text -split "\s+"
    $current = ""
    foreach ($word in $words) {
        if ([string]::IsNullOrEmpty($word)) { continue }
        if ($current.Length -eq 0) {
            if ($word.Length -le $MaxWidth) {
                $current = $word
            } else {
                $idx = 0
                while ($idx -lt $word.Length) {
                    $take = [math]::Min($MaxWidth, $word.Length - $idx)
                    $chunk = $word.Substring($idx, $take)
                    if ($idx + $take -lt $word.Length) {
                        $result.Add($chunk)
                    } else {
                        $current = $chunk
                    }
                    $idx += $take
                }
            }
        } elseif (($current.Length + 1 + $word.Length) -le $MaxWidth) {
            $current = $current + " " + $word
        } else {
            $result.Add($current)
            if ($word.Length -le $MaxWidth) {
                $current = $word
            } else {
                $current = ""
                $idx = 0
                while ($idx -lt $word.Length) {
                    $take = [math]::Min($MaxWidth, $word.Length - $idx)
                    $chunk = $word.Substring($idx, $take)
                    if ($idx + $take -lt $word.Length) {
                        $result.Add($chunk)
                    } else {
                        $current = $chunk
                    }
                    $idx += $take
                }
            }
        }
    }
    if ($current.Length -gt 0) {
        $result.Add($current)
    }
    return @($result)
}

function Write-ErrorBox {
    param(
        [string]$Message,
        [string[]]$Hints
    )
    $w = $script:BoxInnerWidth
    $rule = "─" * $w
    $wrapped = @(Wrap-BoxText -Text ("[HATA] " + $Message) -MaxWidth ($w - 2))
    Write-Host ""
    Write-Host ("┌" + $rule + "┐") -ForegroundColor Red
    Write-Host (Format-BoxRow -Text "KURULUM HATASI" -InnerWidth $w) -ForegroundColor Red
    Write-Host ("├" + $rule + "┤") -ForegroundColor Red
    foreach ($wl in $wrapped) {
        Write-Host (Format-BoxRow -Text $wl -InnerWidth $w) -ForegroundColor Red
    }
    Write-Host ("└" + $rule + "┘") -ForegroundColor Red
    if ($null -ne $Hints -and $Hints.Count -gt 0) {
        Write-Host ""
        Write-Host "Cozum Ipuclari:" -ForegroundColor Yellow
        foreach ($hint in $Hints) {
            Write-Host ("  - " + $hint) -ForegroundColor Gray
        }
    }
}

function Format-SizeKb {
    param([long]$Bytes)
    $kb = $Bytes / 1024.0
    return [string]::Format([System.Globalization.CultureInfo]::InvariantCulture, "{0,6:0.0} KB", $kb)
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
    Write-Host "        Steam -> Raft (Sağ Tık) -> Yönet -> Yerel dosyalara göz at" -ForegroundColor Gray
    Write-Host "        Açılan klasörün adres çubuğundaki yolu kopyalayıp aşağıya yapıştırın." -ForegroundColor Gray
    Write-Host ""

    while ($true) {
        $entered = Read-Host "Raft klasör yolu (iptal için boş bırakıp Enter)"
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
        Write-Host "[BİLGİ] Kayıt klasörü henüz yok (oyun ilk kez açılmamış olabilir); yedekleme atlandı." -ForegroundColor Gray
        return $null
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
        Write-Host "[OK] Kayıt yedeği alındı: $zipDest" -ForegroundColor Green
        return $zipDest
    } catch {
        if (-not [string]::IsNullOrWhiteSpace($zipDest) -and (Test-FileSafe $zipDest)) {
            try { Remove-Item -LiteralPath $zipDest -Force -ErrorAction SilentlyContinue } catch { }
        }
        Write-Host "[UYARI] Kayıt yedeği alınırken hata oluştu (kuruluma devam ediliyor): $($_.Exception.Message)" -ForegroundColor Yellow
        return $null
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
            Write-Host "[BİLGİ] Resmi BepInEx 5 (win_x64) GitHub üzerinden indiriliyor..." -ForegroundColor Gray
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
    foreach ($modDir in @(Get-ChildItem -LiteralPath $modsRoot -Directory | Sort-Object Name)) {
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
    Write-Host "[OK] $dllCount mod DLL kopyalandı: $pluginDestDir" -ForegroundColor Green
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
        Write-Host "[BİLGİ] Mod klasörü zaten kurulu değil: $pluginsDir" -ForegroundColor Gray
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
    }

    Write-Host ""
    $summaryTitle = if ($RemoveBepInEx) { "TAM KALDIRMA TAMAMLANDI" } else { "VANILLA'YA DONUS TAMAMLANDI" }
    $summaryBody = if ($RemoveBepInEx) {
        "Modlar ve BepInEx 5 cekirdegi kaldirildi."
    } else {
        "Raft Simplified modlari kaldirildi; Raft vanilla acilacak."
    }
    Write-BoxCard -BorderColor Green -TitleColor Green -BodyColor Gray -Lines @(
        $summaryTitle,
        "---",
        $summaryBody,
        "Kisisel ayarlariniz (BepInEx\config) guvenle korundu."
    )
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
$backupZipPath = $null
try {
    $isUninstallMode = [bool]($Uninstall -or $FullUninstall)
    if ($FullUninstall) {
        Write-HeaderCard -ModeLabel "Tam Kaldirma" -PurposeLine "Mod DLL dosyalari ve BepInEx 5 cekirdegi kaldirilir"
        $totalSteps = 3
    } elseif ($Uninstall) {
        Write-HeaderCard -ModeLabel "Vanilla'ya Donus" -PurposeLine "Mod DLL dosyalari kaldirilir, ayarlariniz korunur"
        $totalSteps = 3
    } else {
        Write-HeaderCard -ModeLabel "Kurulum / Guncelleme" -PurposeLine "BepInEx 5, mod kurulumu, yedekleme ve dogrulama"
        $totalSteps = 5
    }

    Write-StepHeader -Step 1 -Total $totalSteps -Title "On Denetim"
    $running = @(Get-Process -Name "Raft" -ErrorAction SilentlyContinue)
    if ($running.Count -gt 0) {
        Write-Host "[UYARI] Raft şu anda çalışıyor görünüyor. Dosyaların kilitlenmemesi için oyunu kapatmanız önerilir." -ForegroundColor Yellow
        if ($NonInteractive) {
            throw "Raft çalışırken kurulum yapılamaz."
        }
        $null = Read-Host "Oyunu kapattıktan sonra devam etmek için Enter'a basın (iptal: Ctrl+C)"
    } else {
        Write-Host "[OK] Raft süreci kapalı; dosya kilidi tespit edilmedi." -ForegroundColor Green
    }

    Write-StepHeader -Step 2 -Total $totalSteps -Title "Raft Klasor Tespiti"
    $targetRaft = Find-RaftDirectory -ExplicitDir $RaftDir
    Write-Host "[OK] Raft klasörü bulundu: $targetRaft" -ForegroundColor Green

    if ($isUninstallMode) {
        Write-StepHeader -Step 3 -Total $totalSteps -Title "Kaldirma Islemi"
        Invoke-Uninstall -TargetRaftDir $targetRaft -RemoveBepInEx:([bool]$FullUninstall)
    } else {
        Write-StepHeader -Step 3 -Total $totalSteps -Title "Kayit Yedegi"
        if ($SkipBackup) {
            Write-Host "[BİLGİ] Kayıt yedeklemesi atlandı (-SkipBackup)." -ForegroundColor Gray
        } else {
            $backupZipPath = Backup-RaftSaves
        }

        Write-StepHeader -Step 4 -Total $totalSteps -Title "Mod ve Cekirdek Dagitim"
        $scriptDirResolved = (Get-FullPathSafe $PSScriptRoot).TrimEnd('\')
        $raftDirResolved = (Get-FullPathSafe $targetRaft).TrimEnd('\')

        if ([string]::Equals($scriptDirResolved, $raftDirResolved, [System.StringComparison]::OrdinalIgnoreCase)) {
            Write-Host "[BİLGİ] Kurucu doğrudan Raft klasörünün içinde; dosya kopyalama atlanıp doğrulanıyor..." -ForegroundColor Gray
        } elseif (Test-DirSafe (Join-PathSafe $PSScriptRoot "BepInEx")) {
            $res = Copy-PackageTree -SourceRoot $PSScriptRoot -TargetRaftDir $targetRaft -OverwriteConfig:([bool]$ForceConfig)
            Write-Host "[OK] Paket dosyaları kopyalandı ($($res.Copied) dosya)." -ForegroundColor Green
            if ($res.Preserved -gt 0) {
                Write-Host "[BİLGİ] Mevcut $($res.Preserved) yapılandırma (.cfg) dosyanız korundu." -ForegroundColor Gray
            }
        } elseif (Test-DirSafe (Join-PathSafe $PSScriptRoot "..\mods")) {
            $repoRoot = Get-FullPathSafe (Join-PathSafe $PSScriptRoot "..")
            Install-FromGitRepo -RepoRoot $repoRoot -TargetRaftDir $targetRaft
        } elseif ($scriptDirResolved.IndexOf("\Temp", [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
            throw "Kurucuyu doğrudan ZIP penceresinin içinden çalıştırmış olabilirsiniz. Önce ZIP dosyasına sağ tıklayıp 'Tümünü Ayıkla...' ile bir klasöre çıkarın, ardından çıkarılan klasörden KUR-WINDOWS.bat dosyasını çalıştırın."
        } else {
            throw "Kurulacak mod kaynağı bulunamadı (BepInEx\ veya ..\mods\ mevcut değil)."
        }

        Write-StepHeader -Step 5 -Total $totalSteps -Title "Zirh ve Dogrulama"
        Ensure-BepInExCoreConfig -TargetRaftDir $targetRaft

        $winhttpOk = Test-FileSafe (Join-PathSafe $targetRaft "winhttp.dll")
        $bepCoreOk = Test-FileSafe (Join-PathSafe $targetRaft "BepInEx\core\BepInEx.dll")
        $pluginDir = Join-PathSafe $targetRaft "BepInEx\plugins\RaftSimplified"
        $plugins = @(if (Test-DirSafe $pluginDir) {
            Get-ChildItem -LiteralPath $pluginDir -Filter "*.dll" -File | Sort-Object Name
        })

        if (-not ($winhttpOk -and $bepCoreOk)) {
            Write-ErrorBox -Message "BepInEx 5 çekirdek dosyaları eksik (winhttp.dll=$winhttpOk, BepInEx.dll=$bepCoreOk)." -Hints @(
                "İlk kez kurulum yapıyorsanız 'ModOnly' yerine 'Full' ZIP paketini indirin.",
                "ZIP arşivini çalıştırmadan önce 'Tümünü Ayıkla...' ile gerçek bir klasöre çıkarın."
            )
            $exitCode = 1
        } elseif ($plugins.Count -eq 0) {
            Write-ErrorBox -Message "BepInEx\plugins\RaftSimplified içinde hiç mod DLL'i bulunamadı." -Hints @(
                "İndirilen ZIP dosyasının eksiksiz ayıklandığından emin olun.",
                "Antivirüs yazılımı DLL dosyalarını karantinaya almış olabilir; izin listesini kontrol edin."
            )
            $exitCode = 1
        } else {
            Write-Host "[OK] BepInEx 5 çekirdeği hazır (winhttp.dll + BepInEx.dll)" -ForegroundColor Green
            Write-Host "[OK] BepInEx yasam dongusu zirhi aktif (HideManagerGameObject = true)" -ForegroundColor Green
            foreach ($p in $plugins) {
                $padLen = [math]::Max(2, 32 - $p.Name.Length)
                $sizeTxt = Format-SizeKb -Bytes $p.Length
                Write-Host ("[OK] Yüklü mod: {0}{1}{2}" -f $p.Name, (" " * $padLen), $sizeTxt) -ForegroundColor Green
            }

            Write-Host ""
            Write-BoxCard -BorderColor Green -TitleColor Green -BodyColor White -Lines @(
                ("KURULUM TAMAMLANDI  ({0} mod aktif)" -f $plugins.Count),
                "---",
                "Windows'ta Steam Baslatma Secenegi eklemenize GEREK YOKTUR.",
                "Steam'den Raft'i normal sekilde baslatabilirsiniz."
            )

            Write-Host ""
            Write-Host "Ozet Yollar" -ForegroundColor Cyan
            Write-Host ("─" * ($script:BoxInnerWidth + 2)) -ForegroundColor DarkGray
            Write-KvRow -Label "Log Dosyasi" -Value (Join-PathSafe $targetRaft "BepInEx\LogOutput.log")
            Write-KvRow -Label "Ayar Dosyalari" -Value ((Join-PathSafe $targetRaft "BepInEx\config") + "\com.mo4tal.raft.*.cfg")
            $backupSummary = if ($SkipBackup) {
                "Atlandi (-SkipBackup)"
            } elseif (-not [string]::IsNullOrWhiteSpace($backupZipPath)) {
                $backupZipPath
            } else {
                "Olusturulmadi (kayit klasoru henuz yok)"
            }
            Write-KvRow -Label "Kayit Yedegi" -Value $backupSummary -ValueColor Gray

            Write-Host ""
            Write-Host "Varsayilan Oyun Ici Kisayollar" -ForegroundColor Cyan
            Write-Host ("─" * ($script:BoxInnerWidth + 2)) -ForegroundColor DarkGray
            Write-Host "  Insert=Türkçe dil geçişi       |  F9=Çevre hasadı" -ForegroundColor Gray
            Write-Host "  F6=Can barları                 |  F10=Minimap menzil/gizle" -ForegroundColor Gray
            Write-Host "  F7=Pusula                      |  F11=Ekip durum barları" -ForegroundColor Gray
            Write-Host "  F8=Varil rehberi               |  M=Deniz Haritası" -ForegroundColor Gray
        }
    }
} catch {
    $ex = $_.Exception
    $isAccessDenied = $false
    $isIoLock = $false
    while ($null -ne $ex) {
        if ($ex -is [System.UnauthorizedAccessException]) { $isAccessDenied = $true }
        elseif ($ex -is [System.IO.IOException]) { $isIoLock = $true }
        $ex = $ex.InnerException
    }
    $hints = New-Object System.Collections.Generic.List[string]
    if ($isAccessDenied) {
        $hints.Add("Hedef klasöre yazma izni yok (Program Files altında olabilir). KUR-WINDOWS.bat dosyasına sağ tıklayıp 'Yönetici olarak çalıştır' seçeneğini deneyin.")
    }
    if ($isIoLock) {
        $hints.Add("Bir dosya başka bir program tarafından kilitli olabilir. Raft oyununun tamamen kapalı olduğundan ve antivirüsün dosyayı engellemediğinden emin olun.")
    }
    if ($hints.Count -eq 0) {
        $hints.Add("ZIP dosyasını önce 'Tümünü Ayıkla...' ile bir klasöre çıkarıp KUR-WINDOWS.bat dosyasını oradan çalıştırın.")
        $hints.Add("Windows Defender SmartScreen uyarısı çıkarsa 'Ek bilgi' -> 'Yine de çalıştır' yolunu kullanın.")
        $hints.Add("Raft oyununun tamamen kapalı olduğundan emin olun.")
    }
    Write-ErrorBox -Message $_.Exception.Message -Hints @($hints)
    $exitCode = 1
}

if (-not $NonInteractive) {
    Write-Host ""
    $null = Read-Host "Pencereyi kapatmak için Enter tuşuna basın"
}
exit $exitCode
