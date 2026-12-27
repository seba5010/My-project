# Pone en el juego lo aprobado el 27-12: 9 fachadas, interior del Banco Patito y 18 nombres.
import os,re,glob,uuid,shutil
from PIL import Image
S='Reports/Dispatch/arte/fachadas/'; A='Assets/_Projet/Art/Exterior/Facades/'; R='Assets/_Projet/Resources/Exterior/'
F={'VIC-024':'hotel_viento','VIC-025':'hotel_siesta','VIC-026':'hotel_damasco','VIC-027':'hostal_cachurero','VIC-028':'restoran_cuchara','VIC-029':'hostal_sabana','VIC-030':'correo','VIC-035':'optica','VIC-036':'restaurante_reloj'}
def meta(base,ppu):
    t=open(base,encoding='utf-8').read()
    t=re.sub(r'^guid: \w+',f'guid: {uuid.uuid4().hex}',t,flags=re.M)
    t=re.sub(r'spriteID: \w+','spriteID: '+uuid.uuid4().hex,t)
    return re.sub(r'spritePixelsToUnits: \d+',f'spritePixelsToUnits: {ppu}',t)
def pon(src,dst,ppu=16):
    assert not os.path.exists(dst) and not os.path.exists(dst+'.meta'),dst
    shutil.copy(src,dst); open(dst+'.meta','w',encoding='utf-8',newline='\n').write(meta(A+'facade_zapateria_vicuna.png.meta',ppu))
n=0
for k in F.values():
    fs=glob.glob(f'{S}facade_{k}_vicuna*.png'); assert len(fs)==6,(k,fs)
    for f in fs:
        for d in (A,R): pon(f,d+os.path.basename(f)); n+=1
I='Assets/_Projet/Resources/Interiores/'
for f in glob.glob('Reports/Dispatch/arte/interiores/banco_patito_*.png'): pon(f,I+os.path.basename(f),32); n+=1
N={'Terral Hotel & Spa':'Hotel Viento Tibio','Hotel Halley':'Hotel La Siesta Larga','Solar Madariaga Hotel':'Hotel Casona del Damasco','Hostel Michel':'Hostal El Cachurero','Aloe Restorán':'Restorán Cuchara de Palo','Hostal Bayti':'Hostal Sábana Corta','Correos de Chile':'Correo del Pueblo','Óptica Valle del Elqui':'Óptica Ojo al Charqui','Restaurante La Torre':'Restaurante El Reloj Atrasado','Antawara Hostel':'Hostal Cielo Raso','Antawara Bar de Pisco':'Bar El Guatero','Hostal Donde Rita':'Hostal La Ñaña','Liceo Carlos R. Mondaca Cortés':'Liceo El Despertar','Colegio Antonio Varas':'Colegio Los Aplicados','Colegio Domingo Santa María':'Colegio El Recreo','Elki Magic':'Tienda El Cachivache','Escuela de Lenguaje San Guillermo':'Escuela de Lenguaje El Trabalenguas','Carnicería Corralero Elquino':'Carnicería El Huachalomo'}
def cam(p,C,todos=True):
    b=open(p,'rb').read(); s=b.decode('utf-8-sig'); bom=b[:3]==b'\xef\xbb\xbf'
    for a,c in C:
        k=s.count(a); assert k>=1 or not todos,(p,a); s=s.replace(a,c); print(os.path.basename(p),k,c[:60])
    with open(p,'r+b') as f: f.write((b'\xef\xbb\xbf' if bom else b'')+s.encode()); f.truncate()
J=[('"name": "'+a,'"name": "'+c) for a,c in N.items()]
cam('Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json',J)
cam('Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/OSM/vicuna_trama.json',J)
cam('Assets/_Projet/Resources/Characters/amelia.asset',[('Hotel Terral & Spa','Hotel Viento Tibio')])
cam('Assets/_Projet/Resources/DialogueModifiers/dialogue_mod_amelia.asset',[('Bienvenido al Terral','Bienvenido al Viento Tibio')])
cam('Assets/_Projet/Resources/Quests/story_13_amelia.asset',[('Alianza con el Terral','Alianza con el Viento Tibio'),('Hotel Terral','Hotel Viento Tibio')])
E_='Assets/_Projet/Scripts/Core/Editor/'
cam(E_+'MerchantCharacterSOGenerator.cs',[('Hotel Terral & Spa','Hotel Viento Tibio'),('Bienvenido al Terral','Bienvenido al Viento Tibio')])
cam(E_+'StoryQuestGenerator.cs',[('Alianza con el Terral','Alianza con el Viento Tibio'),('Hotel Terral','Hotel Viento Tibio')])
P='Assets/_Projet/Art/Exterior/Facades/facade_%s_vicuna.png'
filas=',\n'.join('                { "%s", "%s" }'%(i,P%k) for i,k in F.items())
s=open(E_+'PlazaCompositionBuilder.VicunaCity2026.cs',encoding='utf-8-sig',newline='').read(); nl='\r\n' if '\r\n' in s else '\n'
cam(E_+'PlazaCompositionBuilder.VicunaCity2026.cs',[('                { "VIC-024", "Assets/_Projet/Art/Exterior/Facades/facade_hotel_terral_left.png" }',filas.replace('\n',nl))])
s=open(E_+'VicunaCity2026EditModeTests.cs',encoding='utf-8-sig',newline='').read(); nl='\r\n' if '\r\n' in s else '\n'
cam(E_+'VicunaCity2026EditModeTests.cs',[('"facade_hotel_terral_left",',(','+nl+'                ').join('"facade_%s_vicuna"'%k for k in F.values())+',')])
s=open(E_+'CiudadFachadas243EditModeTests.cs',encoding='utf-8-sig',newline='').read(); nl='\r\n' if '\r\n' in s else '\n'
cam(E_+'CiudadFachadas243EditModeTests.cs',[('            ("VIC-023", "facade_bodega_vicuna")','            ("VIC-023", "facade_bodega_vicuna"),'+nl+(','+nl).join('            ("%s", "facade_%s_vicuna")'%x for x in F.items()))])
print(n,'archivos')
