# اسکریپت نصب رسمی استودیوی ریدورس‌پک ماینکرفت در ویندوز
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$sourceDir = $PSScriptRoot
$appName = "MinecraftPackStudio"
$shortcutName = "Minecraft Resource Pack Studio"
$installDir = Join-Path $env:LOCALAPPDATA "Programs\$appName"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "    نصاب استودیوی ساخت و طراحی ریدورس‌پک ماینکرفت" -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "در حال آماده‌سازی و کپی فایل‌ها در مسیر برنامه..." -ForegroundColor Yellow

# ۱. ساخت پوشه مقصد
if (-not (Test-Path $installDir)) {
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
}

# ۲. کپی تمام فایل‌های برنامه
$itemsToCopy = @("MinecraftPackStudio.exe", "app.ico", "index.html", "run.bat", "README.md")
foreach ($item in $itemsToCopy) {
    $srcPath = Join-Path $sourceDir $item
    if (Test-Path $srcPath) {
        Copy-Item -Path $srcPath -Destination $installDir -Force
    }
}

$dirsToCopy = @("css", "js", "lib")
foreach ($dir in $dirsToCopy) {
    $srcDir = Join-Path $sourceDir $dir
    if (Test-Path $srcDir) {
        Copy-Item -Path $srcDir -Destination $installDir -Recurse -Force
    }
}

# ۳. ایجاد میانبر دسکتاپ با نام استاندارد و آیکون اختصاصی
$wsh = New-Object -ComObject WScript.Shell
$desktopPath = [Environment]::GetFolderPath("Desktop")

# اطمینان از وجود مسیر دسکتاپ
if (-not (Test-Path $desktopPath)) {
    $desktopPath = Join-Path $env:USERPROFILE "Desktop"
}

$desktopShortcutPath = Join-Path $desktopPath "$shortcutName.lnk"
try {
    $shortcut = $wsh.CreateShortcut($desktopShortcutPath)
    $shortcut.TargetPath = Join-Path $installDir "MinecraftPackStudio.exe"
    $shortcut.WorkingDirectory = $installDir
    $shortcut.IconLocation = (Join-Path $installDir "app.ico") + ", 0"
    $shortcut.Description = "Minecraft Resource Pack Studio"
    $shortcut.Save()
    Write-Host "میانبر دسکتاپ ایجاد شد: $desktopShortcutPath" -ForegroundColor Green
} catch {
    Write-Warning "خطا در ایجاد میانبر دسکتاپ: $_"
}

# ۴. ایجاد میانبر در منوی استارت ویندوز
$startMenuPrograms = [Environment]::GetFolderPath("Programs")
$appStartMenuDir = Join-Path $startMenuPrograms $appName
if (-not (Test-Path $appStartMenuDir)) {
    New-Item -ItemType Directory -Force -Path $appStartMenuDir | Out-Null
}

$startShortcutPath = Join-Path $appStartMenuDir "$shortcutName.lnk"
try {
    $startShortcut = $wsh.CreateShortcut($startShortcutPath)
    $startShortcut.TargetPath = Join-Path $installDir "MinecraftPackStudio.exe"
    $startShortcut.WorkingDirectory = $installDir
    $startShortcut.IconLocation = (Join-Path $installDir "app.ico") + ", 0"
    $startShortcut.Description = "Minecraft Resource Pack Studio"
    $startShortcut.Save()
    Write-Host "میانبر منوی استارت ایجاد شد: $startShortcutPath" -ForegroundColor Green
} catch {
    Write-Warning "خطا در ایجاد میانبر استارت: $_"
}

# ۵. ساخت اسکریپت حذف برنامه (Uninstaller)
$uninstallBat = Join-Path $installDir "Uninstall.bat"
$uninstallContent = @"
@echo off
chcp 65001 >nul
title Uninstall Minecraft Resource Pack Studio
echo ==========================================================
echo      حذف استودیوی ساخت ریدورس‌پک ماینکرفت
echo ==========================================================
echo.
set /p confirm=آیا از حذف کامل برنامه اطمینان دارید؟ (Y/N): 
if /i not "%confirm%"=="Y" goto end

echo در حال حذف میانبرها...
del /f /q "$desktopShortcutPath" 2>nul
rmdir /s /q "$appStartMenuDir" 2>nul

echo در حال حذف پوشه برنامه...
cd /d "%temp%"
start /b cmd /c "timeout /t 1 >nul & rmdir /s /q `"$installDir`""
echo برنامه با موفقیت از سیستم حذف شد.
pause
exit

:end
echo عملیات لغو شد.
pause
"@

[System.IO.File]::WriteAllText($uninstallBat, $uninstallContent, [System.Text.Encoding]::UTF8)

# میانبر حذف در منوی استارت
$uninstallerShortcutPath = Join-Path $appStartMenuDir "Uninstall Minecraft Pack Studio.lnk"
try {
    $uninstShortcut = $wsh.CreateShortcut($uninstallerShortcutPath)
    $uninstShortcut.TargetPath = $uninstallBat
    $uninstShortcut.WorkingDirectory = $installDir
    $uninstShortcut.Save()
} catch {}

Write-Host ""
Write-Host "==========================================================" -ForegroundColor Green
Write-Host "  ✔ نرم‌افزار با موفقیت روی سیستم شما نصب شد!" -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Green
Write-Host ""
Write-Host "مسیر نصب: $installDir" -ForegroundColor White
Write-Host "فایل اجرایی: $installDir\MinecraftPackStudio.exe" -ForegroundColor Cyan
Write-Host "آیکون برنامه روی دسکتاپ (Desktop) قرار گرفت." -ForegroundColor Cyan
Write-Host "آیکون برنامه در منوی استارت (Start Menu) اضافه شد." -ForegroundColor Cyan
Write-Host ""
