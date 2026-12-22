@echo off
title SentinelCore - Manutencao automatica
rem Modo automatico suspenso durante FND-05A; retorna codigo 3 sem iniciar manutencao.
rem Codigo de saida: 0 = saudavel, 1 = avisos, 2 = critico, 3 = falha ou execucao incompleta.
rem Relatorios em pasta de rede: StationCare_Automatico.bat -PastaRelatorio "\\servidor\ti\relatorios"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0StationCare.ps1" -Automatico %*
exit /b %errorlevel%
