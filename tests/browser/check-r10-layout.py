#!/usr/bin/env python3
"""Compatibility entry point: R10 has been superseded by the R11 layout smoke."""
from pathlib import Path
import runpy
runpy.run_path(str(Path(__file__).with_name('check-r11-layout.py')),run_name='__main__')
