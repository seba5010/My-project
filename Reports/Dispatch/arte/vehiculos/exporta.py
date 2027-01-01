# Deja en Resources los vehiculos, los letreros de los puntos y las piezas del terminal con su plano (terminal.json). PPU 21,33 = tamano calzado con la gente.
import sys,os,re,uuid,json,shutil; sys.path[:0]=['Reports/Dispatch/arte/fachadas','Reports/Dispatch/arte/vehiculos']
import terminal as T, autos as A
from piezas import *
_T=T
from terminal import *
T=_T
R='Assets/_Projet/Resources/'; TMP='D:/tmp_render_vdc/v_exp'; BASE=open('Assets/_Projet/Art/Exterior/Facades/facade_zapateria_vicuna.png.meta',encoding='utf-8').read()
def guarda(im,dst,ppu):
    os.makedirs(os.path.dirname(dst),exist_ok=True); im.save(dst); m=dst+'.meta'
    if not os.path.exists(m):
        t=re.sub(r'^guid: \w+',f'guid: {uuid.uuid4().hex}',BASE,flags=re.M); t=re.sub(r'spriteID: \w+','spriteID: '+uuid.uuid4().hex,t); t=re.sub(r'spritePixelsToUnits: \d+',f'spritePixelsToUnits: {ppu}',t); t=t.replace('alignment: 0','alignment: 7',1).replace('spritePivot: {x: 0.5, y: 0.5}','spritePivot: {x: 0.5, y: 0}',1) if 'Vehiculos' in dst else t; open(m,'w',encoding='utf-8',newline='\n').write(t)
PE='21.333334'; V=R+'Vehiculos/'; n=0
def veh(id,lado,eje):
    global n
    for vista,mk,gs in(('lado',lambda g:lado(g,0),(0,18,36,54)),('lado_izq',lambda g:lado(g,1),(0,18,36,54)),('frente',lambda g:eje(g,1),(0,1)),('atras',lambda g:eje(g,0),(0,1))):
        fr=[mk(g).variantes(TMP) for g in gs]; bb=[f[0].getbbox() for f in fr]; c0=(min(b[0] for b in bb),min(b[1] for b in bb),max(b[2] for b in bb),max(b[3] for b in bb))
        for i,f in enumerate(fr):
            for suf,j in(('',0),('_night',4)): guarda(f[j].crop(c0),f'{V}{id}_{vista}_{i}{suf}.png',PE); n+=1
def auto(id,mod,col,let=None,ej=None,**kw): veh(id,lambda g,i:A.lado(mod,col,g,let,izq=i),lambda g,fr:A.eje(col,letrero=ej,frente=fr,giro=g,**kw))
def bus(id,a,b,dos,nom,let,L): veh(id,lambda g,i:A.bus_lado(a,b,g,dos,nom,L,izq=i),lambda g,fr:A.bus_eje(a,b,fr,dos,let if fr else '',giro=g))
auto('taxi',A.SED,'amarillo','TAXI','TAXI'); auto('colectivo',A.SED,'negro','COLECTIVO','COL'); auto('colectivo_rural',A.SED,'amarillo','COLECTIVO','COL'); auto('auto_blanco',A.SED,'blanco'); auto('auto_gris',A.SED,'gris'); auto('auto_rojo',A.HAT,'rojo',W=34); auto('camioneta_azul',A.CAM,'azul')
bus('micro','rojo','blanco',0,'MICRO CENTRO','CENTRO',136); bus('bus_costa','lila','azul',1,'ULTIMO ASIENTO','LA SERENA',156); bus('bus_norte','verde','blanco',1,'EL NORTE','EL NORTE',156)
def poste(t,ks,letra):                                              # letrero de paradero
    w0=max(34,Fa(8,8).ancho(t,L3)+9) if False else 44; f=Fa(w0,60,760); c0=w0//2; f.G(c0-1,24,c0+1,54,NEG,.0,.4,.5); f.R(c0-1,24,c0-1,54,NEG[0]); f.R(c0-4,53,c0+4,55,GRC[2]); f.R(c0-4,53,c0+4,53,'ffffff')
    f.R(1,3,w0-2,26,NEG[4]); f.G(2,4,w0-3,25,ks,.1,.35,.3,.01); f.R(2,4,w0-3,4,ks[0]); f.R(2,17,w0-3,25,NEG[3]); f.txt(letra,c0-f.ancho(letra)//2,8,'2a2d34' if ks is AMA else 'ffffff',None); f.txt(t,c0-f.ancho(t,L3)//2,19,'ffffff',None,L3); f.LUZ|={(x,y) for x in range(2,w0-2) for y in range(4,26)}
    f.piso(c0-6,c0+6,57); return f
for id,t,k,l in(('letrero_taxis','$3.000',AMA,'TAXI'),('letrero_colectivos','$1.000',NEG,'COLETO')):
    q=poste(t,k,l).variantes(TMP)
    for suf,j in(('',0),('_night',4)): guarda(q[j],f'{V}{id}{suf}.png',PE); n+=1
print('vehiculos',n)
# ---------------- terminal: x,y = esquina inferior izquierda de la imagen, en casillas desde la esquina inferior izquierda del terreno; base = linea de apoyo para el orden
C=R+'Ciudad/Terminal/'; o=T.crea(); LAR,ALT=448,336; P=[]; SUF=('','_dawn','_sunset','_night','_night_lit','_night_unlit')
o['terminal_reja_lado_sur']=T.reja_lado(110).variantes(TMP); o['terminal_reja_lado_norte']=T.reja_lado(8).variantes(TMP)
def pz(id,x,base,off,col=(),k=.75,plano=False,solo=0):
    im=o['terminal_'+id][0]; ppu=16 if k==1 else PE
    for s_,q in zip(SUF,o['terminal_'+id]): guarda(q,f'{C}{id}{s_}.png',ppu)
    P.append(dict(id=id,x=round(x/16,4),y=round((ALT-(base+off*k))/16,4),base=round((ALT-base)/16,4),plano=plano,cuando=('siempre','abierto','cerrado')[solo],colisiones=[dict(x=round(a/16,3),y=round((ALT-d)/16,3),w=round((c_-a)/16,3),h=round((d-b)/16,3)) for a,b,c_,d in col]))
pz('piso',0,ALT,0,k=1,plano=True); pz('oficinas',206,56,4,[(206,0,352,56)]); pz('techo_anden',204,102,6,[(206,98,210,102),(253,98,257,102),(299,98,303,102)]); pz('galpon_colectivos',20,240,6,[(20,40,197,204),(22,234,27,240),(54,234,58,240),(89,234,93,240),(124,234,128,240),(159,234,163,240),(191,234,196,240)])
pz('ala_prat',346,150,10,[(346,16,446,150)]); pz('casa_reja',388,298,10,[(388,252,442,298)])
# porton: abierto y cerrado son dos piezas
o['terminal_porton_cerrado']=T.tramo_reja(76,52,1,1).variantes(TMP); o['terminal_porton']=T.tramo_reja(76,52,1).variantes(TMP)
pz('reja_oeste',-1,336,8,[(0,328,204,336)]); pz('reja_este',261,336,8,[(261,328,448,336)]); pz('porton',204,335,8,solo=1); pz('porton_cerrado',204,335,8,[(204,328,261,336)],solo=2)
pz('reja_lado_norte',442,166,0,[(443,150,447,166)]); pz('reja_lado_sur',442,322,0,[(443,218,447,336)])
P.append(dict(id='',x=0,y=0,base=0,plano=False,cuando='cerrado',colisiones=[dict(x=443/16,y=(ALT-218)/16,w=.25,h=52/16)]))         # de noche tampoco se entra por Prat
P.append(dict(id='',x=0,y=0,base=0,plano=False,cuando='siempre',colisiones=[dict(x=0,y=0,w=.2,h=21),dict(x=0,y=20.8,w=28,h=.2)]))
pz('aviso_puente',204,300,4,[(207,294,258,300)]); 
for x,b in((300,316),(150,322),(-4,322)): pz('palmera',x,b,8,[(x+25,b-5,x+31,b)])
f=lambda n,rol,x,y,cu='abierto':dict(id=n,rol=rol,x=round(x/16,3),y=round((ALT-y)/16,3),cuando=cu)
json.dump(dict(ancho=28,alto=21,piezas=P,personas=[f('banquera_nelda','boletera',226,66),f('garzon_joven','chofer_bus',282,206),f('recepcionista','pasajera',318,66),f('artesana','pasajera',392,162),f('mesero_barba','pasajero',412,164),f('guardia_banco','guardia',192,350,'siempre')],
 vehiculos=[dict(id='bus_costa',vista='frente',x=231/16,y=(ALT-194)/16),dict(id='bus_norte',vista='frente',x=277/16,y=(ALT-194)/16),dict(id='bus_costa',vista='frente',x=323/16,y=(ALT-194)/16)]+[dict(id='colectivo_rural',vista='frente',x=round((37.5+i*35)/16,3),y=(ALT-(236 if i!=2 else 262))/16) for i in range(5)]),open(C+'terminal.json','w',encoding='utf-8',newline='\n'),ensure_ascii=False,indent=1)
print('piezas',len(P))
