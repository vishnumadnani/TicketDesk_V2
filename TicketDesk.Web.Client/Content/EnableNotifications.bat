@echo off
title TicketDesk - Desktop Notification Setup

echo ========================================================
echo   Configuring Chrome and Edge for TicketDesk Alerts...
echo ========================================================
echo.

:: Adding policy for Current User (No Admin Rights Needed)
REG ADD "HKCU\Software\Policies\Google\Chrome" /v "OverrideSecurityRestrictionsOnInsecureOrigin" /t REG_SZ /d "http://10.100.254.239:89" /f >nul 2>&1
REG ADD "HKCU\Software\Policies\Microsoft\Edge" /v "OverrideSecurityRestrictionsOnInsecureOrigin" /t REG_SZ /d "http://10.100.254.239:89" /f >nul 2>&1

:: Attempting policy for Local Machine (If run as Admin)
REG ADD "HKLM\SOFTWARE\Policies\Google\Chrome" /v "OverrideSecurityRestrictionsOnInsecureOrigin" /t REG_SZ /d "http://10.100.254.239:89" /f >nul 2>&1
REG ADD "HKLM\SOFTWARE\Policies\Microsoft\Edge" /v "OverrideSecurityRestrictionsOnInsecureOrigin" /t REG_SZ /d "http://10.100.254.239:89" /f >nul 2>&1

echo.
echo ========================================================
echo   [SUCCESS] Notifications Enabled for TicketDesk!
echo.
echo   Please completely close and RESTART your Chrome or
echo   Edge browser for the changes to take effect.
echo ========================================================
echo.
pause
