@echo off
title SentinelCore - Painel legado
rem Abre o painel no navegador (pede permissao de administrador). Basta dar dois cliques.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0StationCare.ps1" %*
if errorlevel 1 pause
