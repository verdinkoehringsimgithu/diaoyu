@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
title yiganbaohu - Unity
if not exist "%~dp0yiganbaohu.project" goto incomplete
if not exist "%~dp0Assets\QingLan\Editor\LakeSetup.cs" goto incomplete
if not exist "%~dp0ProjectSettings\ProjectVersion.txt" goto incomplete
set "QLUE="
set "QLBASE=%ProgramFiles%\Unity\Hub\Editor"
for %%V in (2021.3 2022.3 6000 2023 2022) do (
  if not defined QLUE (
    for /d %%D in ("%QLBASE%\%%V.*") do (
      if exist "%%~fD\Editor\Unity.exe" set "QLUE=%%~fD\Editor\Unity.exe"
    )
  )
)
if not defined QLUE goto manual
echo Unity   "%QLUE%"
echo Project "%~dp0."
echo 首次打开请等待导入。如果版本不同，可在 Unity 提示中确认升级此副本。
start "" "%QLUE%" -projectPath "%~dp0."
if errorlevel 1 goto manual
exit /b 0
:manual
echo 未能通过默认路径启动编辑器。请打开 Unity Hub，选择 Projects - Add - Add project from disk。
echo 选择此目录 "%~dp0."
echo 如有多个版本，可以在 Unity Hub 中自行选择。
pause
exit /b 1
:incomplete
echo 请先完整解压 ZIP，再运行启动器。
pause
exit /b 1
