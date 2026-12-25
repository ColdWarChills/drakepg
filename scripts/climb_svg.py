#!/usr/bin/env python3
"""A drawing in SVG as a picture: Edge (or Chrome) without a window paints it. The scripts that draw with lines and curves use it
(climb_kit.py, climb_day.py, climb_cards.py)."""
import os
import pathlib
import subprocess
import tempfile

BROWSERS = (r"C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe", r"C:/Program Files/Google/Chrome/Application/chrome.exe")


def shoot(svg, out, w=1280, h=720, scale=2, clear=False):
    """`svg`, w x h px, painted `scale` times as big into `out` (a PNG); `clear`: without a ground."""
    out = pathlib.Path(out).resolve()
    exe = next(p for p in BROWSERS if os.path.exists(p))
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as t:
        page = pathlib.Path(t) / "p.html"
        page.write_text("<!doctype html><style>*{margin:0}body{overflow:hidden}svg{display:block}</style>" + svg, encoding="utf-8")
        subprocess.run([exe, "--headless=new", "--disable-gpu", "--no-first-run", "--hide-scrollbars", "--allow-file-access-from-files", f"--user-data-dir={t}/u",
                        f"--force-device-scale-factor={scale}", f"--window-size={w},{h}"] + (["--default-background-color=00000000"] if clear else []) +
                       [f"--screenshot={out}", page.as_uri()], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=90)
    return out.exists()
