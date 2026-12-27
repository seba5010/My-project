# Instala fachada y dibujos de pantalla del casino (los que instalo este mismo script se pueden repetir)
import sys,os,glob,shutil,re,uuid
sys.argv=['x']; exec(open('Reports/Dispatch/arte/interiores/instala.py',encoding='utf-8').read().split('for i in sys.argv')[0])
U='Assets/_Projet/Resources/UI/Casino/'
if not os.path.isdir(U):
    os.makedirs(U); open(U.rstrip('/')+'.meta','w',newline='\n').write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
for f in glob.glob(D+'ui_casino/*.png'): shutil.copy(f,U+os.path.basename(f)); meta(U+os.path.basename(f),BASE); print(f)
A='Assets/_Projet/Art/Exterior/Facades/'; R='Assets/_Projet/Resources/Exterior/'
for f in glob.glob('Reports/Dispatch/arte/fachadas/facade_casino_peso_vicuna*.png'):
    for d in (A,R): shutil.copy(f,d+os.path.basename(f)); meta(d+os.path.basename(f),A+'facade_zapateria_vicuna.png.meta')
