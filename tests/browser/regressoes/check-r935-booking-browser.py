#!/usr/bin/env python3
"""O contrato R9.3.5 (etapas cumulativas) foi substituído pela navegação R17."""
from pathlib import Path
import runpy
runpy.run_path(str(Path(__file__).with_name('check-r17-workflows.py')), run_name='__main__')
