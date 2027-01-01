"""Arma la carpeta lista para copiar al mini PC. Uso: empaquetar.py DESTINO RUEDA.whl [DOMINIO]"""
import shutil
import sqlite3
import sys
from pathlib import Path

API = Path(__file__).resolve().parent.parent
APPS = ['accounts', 'ciudad', 'contenido', 'matches', 'panel', 'progress', 'remote_config', 'saves', 'social',
        'stats', 'telemetry', 'villa_chef_api', 'web']
destino, rueda = Path(sys.argv[1]), Path(sys.argv[2])
destino.mkdir(parents=True, exist_ok=True)
for app in APPS:
    shutil.copytree(API / app, destino / app, dirs_exist_ok=True, ignore=shutil.ignore_patterns('__pycache__', '*.pyc'))
for archivo in ('manage.py', 'requirements.txt', 'CONTENIDO.md'):
    shutil.copy2(API / archivo, destino)
for archivo in (API / 'mini_pc').iterdir():
    if archivo.is_file() and archivo.name != 'empaquetar.py':
        shutil.copy2(archivo, destino)
for carpeta in ('ruedas', 'caddy'):
    (destino / carpeta).mkdir(exist_ok=True)
shutil.copy2(rueda, destino / 'ruedas')
if (API / 'media').exists():
    shutil.copytree(API / 'media', destino / 'media', dirs_exist_ok=True)
if not (destino / 'db.sqlite3').exists():  # nunca pisa una base que ya este en uso
    a, b = sqlite3.connect(API / 'db.sqlite3'), sqlite3.connect(destino / 'db.sqlite3')
    a.backup(b); b.close(); a.close()
if len(sys.argv) > 3:
    (destino / 'dominio.txt').write_text(sys.argv[3], encoding='utf-8')
print('Listo:', destino)
