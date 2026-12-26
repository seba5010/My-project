"""Copia la interfaz de la pelea a Resources/UI/VS y le crea su .meta a las piezas nuevas (nunca pisa un .meta).
Uso: pasa_interfaz.py CARPETA_CON_PNG"""
import sys, os, re, uuid, shutil, glob
SAL = 'Assets/_Projet/Resources/UI/VS'
META = open('Assets/_Projet/Resources/Characters/Pelea/camilo_negro.png.meta', encoding='utf-8').read()
CARP = "fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
os.makedirs(SAL, exist_ok=True)
if not os.path.exists(SAL + '.meta'): open(SAL + '.meta', 'w', newline='\n').write(CARP % uuid.uuid4().hex)
for f in sorted(glob.glob(sys.argv[1] + '/*.png')):
    p = SAL + '/' + os.path.basename(f); shutil.copyfile(f, p)
    if not os.path.exists(p + '.meta'): open(p + '.meta', 'w', encoding='utf-8', newline='\n').write(re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, META.replace('isReadable: 1', 'isReadable: 0'), count=1))
    print(p)
