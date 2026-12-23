@echo off
rem Double-click to open the rules page (docs/rules): read the rules, write notes under them.
rem The page needs this window to save the notes; closing it stops saving (the page then keeps the words until it is back).
title rules - close this window when you're done
cd /d "%~dp0"
node scripts\rules_page.mjs --open
if errorlevel 1 pause
