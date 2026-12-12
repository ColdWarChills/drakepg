@echo off
rem Double-click to open the Review page (the Review tab of the codex): starts the game's dev server and opens the page in the browser.
rem The page needs the server to read the entries and save your reactions; closing this window stops it.
title drakepg review - close this window when you're done
cd /d "%~dp0"
npm run dev -- --open /codex.html#review
