# Casas y edificios de relleno de hoy (sin letrero): reemplazan a las coloniales viejas, mismas medidas (32, 48, 64 y 80 x 80 px).
import sys; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from mistral import *
ALU=['ffffff','dfe6ea','b4c0c8','84919b','55626d']; GRF=['8b95a1','5c6672','434c57','2f3741','1d232b']
SAL=['e6f0dc','c9dcb9','a6c096','7f9b72','5c7552']; CEL=['e2f3fa','bfdfee','93c0d8','6897b2','46708a']; OCR2=['fff0c4','f9dc94','eac069','c79a49','9a7233']
CRE=['fffaf0','f6ecd8','e6d7bb','c9b594','a08c6c']; TER=['f8c8a8','eaa27c','d27d57','ab5c3c','7e3f28']; GRC=['f2f4f6','dde1e5','c2c8ce','9ca4ac','757e87']
HO=['9adf6a','5fb548','3b8a3a','24612e','163f20']; LADR=['e8936a','cf6f49','b25636','8a3f28','5f2a1c']
def cubierta(f,W,y,tipo,ks=ALU):                     # remate de arriba
    if tipo=='zinc': f.zinc(0,2,W-1,y-4,0,2); f.sombra(2,W-3,y,7,.6)
    elif tipo=='teja': f.tejas(0,2,W-1,y-4,2); f.viga(1,y-2,W-2,y-1,MAD); f.sombra(2,W-3,y,7,.6)
    else: f.viga(0,2,W-1,6,ks); f.sombra(2,W-3,7,4,.75)          # antetecho liso
def corredera(f,x0,y0,x1,y1,cort=1,marco=ALU):        # ventana corredera de aluminio con cortina
    f.ventana(x0,y0,x1,y1,marco,0,2,'f4f7f9')
    m=(x0+x1)//2
    if cort:
        for y in range(y0+1,y1+1):
            for x in list(range(x0,x0+(x1-x0)//5+1))+list(range(x1-(x1-x0)//5,x1+1)):
                f.px(x,y,ramp(['fffaf0','e9dcc6','c9b99f'],.2+.5*((x-x0)%3)/2+.2*(y-y0)/(y1-y0))); f.VID.add((x,y))
    f.R(x0,y0,x1,y0,marco[3])
def puerta_hoy(f,x0,y0,x1,y1,ks=MAD,vid=1):           # puerta de madera lisa con vidrio lateral y manilla larga
    f.R(x0-2,y0-2,x1+2,y1,GRF[2]); f.R(x0-2,y0-2,x1+2,y0-2,GRF[0]); f.R(x0-2,y0-2,x0-2,y1,GRF[1]); f.G(x0,y0,x1,y1,ks,.12,.3,.2,.05)
    for y in range(y0+3,y1,5):
        for x in range(x0,x1+1): f.mul(x,y,.84); f.mul(x,y+1,1.05)
    if vid:
        f.vidrio(x0+1,y0+2,x0+3,y1-3,.25,0); f.R(x0+4,y0+2,x0+4,y1-3,ks[4])
    f.R(x1-2,(y0+y1)//2-3,x1-2,(y0+y1)//2+4,'f4f7f9'); f.R(x1-1,(y0+y1)//2-3,x1-1,(y0+y1)//2+4,'84919b'); f.R(x0-2,y1,x1+2,y1,'cfd4d8')
def porton(f,x0,y0,x1,y1,ks=GRF):                     # porton corredero de lamas
    f.R(x0-1,y0-1,x1+1,y1,ks[4]); f.R(x0-1,y0-1,x1+1,y0-1,ks[0])
    for y in range(y0,y1+1):
        j=(y-y0)%4
        for x in range(x0,x1+1): f.px(x,y,ramp(ks,(.08,.30,.42,.95)[j]+.14*(x-x0)/(x1-x0)+r(.02)))
    for x in(x0,(x0+x1)//2,x1): f.R(x,y0,x,y1,ks[1]); f.R(x+1 if x<x1 else x,y0,x+1 if x<x1 else x,y1,ks[4])
    f.R(x1-6,(y0+y1)//2,x1-5,(y0+y1)//2+3,'dfe6ea')
def planta(f,x,y,w=9,flor=None):                      # jardinera moderna de cemento con plantas
    f.G(x,y,x+w-1,y+5,GRC,.1,.5,.3,.03); f.R(x,y,x+w-1,y,'ffffff'); random.seed(x*7+w)
    for _ in range(w*7):
        a,b=x+random.randint(-1,w),y-1-abs(int(random.gauss(0,3.2))); f.px(a,b,ramp(HO,random.uniform(.05,.8)))
        if flor and random.random()<.16: f.px(a,b,flor)
def detalle(f,x,y,num): f.R(x,y,x+f.ancho(num,L3)+3,y+8,'2f3741'); f.txt(num,x+2,y+2,'ffffff',None,L3)
def medidor(f,x,y): f.R(x,y,x+6,y+8,'dfe6ea'); f.R(x,y,x+6,y,'ffffff'); f.R(x+6,y,x+6,y+8,'84919b'); f.R(x+2,y+2,x+4,y+4,'3a5a78'); f.R(x+3,y+9,x+3,y+13,'9aa5ae')
def buzon(f,x,y): f.R(x,y,x+6,y+4,'2f3741'); f.R(x,y,x+6,y,'5c6672'); f.R(x+1,y+2,x+5,y+2,'dfe6ea')
def cierre(f,W,y0=7): fin(f,W,y0,75)
def verde():
    f=Fa(48,80,601); f.muro(2,14,45,75,SAL); f.G(2,66,45,75,GRC,.15,.4,.25); f.R(2,65,45,65,'ffffff'); cubierta(f,48,16,'zinc')
    corredera(f,8,34,23,50); puerta_hoy(f,31,38,40,75,MAD); detalle(f,30,24,'312'); f.aplique(26,42); planta(f,9,69,13,'ff8ab8'); cierre(f,48,18); return f
def graf():
    f=Fa(64,80,602); f.muro(2,7,61,75,P0); f.G(2,7,20,75,GRF,.15,.4,.2,.03)
    for x in range(4,20,4): f.R(x,8,x,75,GRF[3])
    cubierta(f,64,7,'liso',GRF); f.sombra(2,61,7,5,.72); puerta_hoy(f,7,38,16,75,MAD,0); f.aplique(9,26); porton(f,25,40,57,75); f.R(23,37,59,38,'c2c8ce'); f.R(23,39,59,39,'757e87')
    corredera(f,29,19,53,28,1,GRF); f.camara(22,40); detalle(f,21,14,'47') if False else None; cierre(f,64); f.tarjetas(0,0) if False else None; return f
def balcon():
    f=Fa(64,80,603); f.muro(2,7,61,75,CRE); cubierta(f,64,7,'liso',MAD)
    f.G(2,44,61,75,LADR,.2,.35,.15,.04)                          # ladrillo a la vista, abajo
    for y in range(44,76):
        for x in range(2,62):
            if (y-44)%4==3: f.mul(x,y,(1.12,1.15,1.2))
            elif (x+((y-44)//4%2)*4)%8==0: f.mul(x,y,(1.1,1.12,1.16))
    corredera(f,14,15,49,33,1,GRF); f.R(6,34,57,43,'0000'+'00') if False else None
    for y in range(32,42):                                        # baranda de vidrio
        for x in range(6,58):
            q=f.P[x,y]; f.P[x,y]=tuple(round(a*.62+b*.38) for a,b in zip(q[:3],(190,228,240)))+(255,)
    f.R(5,31,58,31,'ffffff'); f.R(5,32,58,32,'84919b')
    for x in(5,22,40,57): f.R(x,31,x+1,42,'b4c0c8'); 
    f.G(4,42,59,45,GRC,.05,.3,.6); f.R(4,42,59,42,'ffffff'); f.sombra(4,59,46,5,.6)
    puerta_hoy(f,9,52,19,75,MAD); corredera(f,30,55,53,66,1,GRF); f.aplique(23,52); planta(f,34,70,16,None); cierre(f,64); return f
def ocre():
    f=Fa(48,80,604); f.muro(2,14,45,75,OCR2); f.G(2,67,45,75,TER,.3,.4,.25); f.R(2,66,45,66,OCR2[0]); cubierta(f,48,17,'teja')
    puerta_hoy(f,7,38,16,75,['8ad0c0','3f9a8e','2c7a70','1d5850','113a35'],0); f.R(9,41,14,48,'1a3654'); f.vidrio(9,41,14,48,.2)
    corredera(f,26,36,40,53)
    for x in range(25,42,3): f.R(x,34,x,54,'f4f7f9'); f.R(x+1,34,x+1,54,'9ca4ac') if x<40 else None
    f.R(24,38,41,38,'ffffff'); f.R(24,50,41,50,'ffffff'); f.aire(28,21); detalle(f,6,23,'528'); medidor(f,20,57); cierre(f,48,18); return f
def esquina():
    f=Fa(80,80,605); f.muro(2,7,77,75,GRC); cubierta(f,80,7,'liso',ALU); f.G(2,38,77,42,GRF,.1,.3,.3); f.R(2,38,77,38,GRF[0]); f.sombra(2,77,43,5,.6)
    for a in(8,33,58): corredera(f,a,16,a+14,29,1)
    f.aire(26,27) if False else None
    for a,b in((7,40),(46,60)):                                  # locales sin letrero, cortina metalica y vidrio
        f.R(a-2,47,b+2,75,GRF[3]); f.R(a-2,47,b+2,47,GRF[0])
        for y in range(48,53):
            for x in range(a,b+1): f.px(x,y,ALU[(1,2,3,1,2)[y-48]])
        f.vidrio(a,53,b,74,.28)
        for x in range(a+11,b,11): f.R(x,53,x,74,ALU[2]); f.R(x+1,53,x+1,74,ALU[4])
        f.R(a,63,b,63,ALU[1]) if b-a>20 else f.R(b-2,61,b-2,67,'ffffff')
    puerta_hoy(f,67,51,74,75,GRF,0); f.aplique(61,50); f.camara(40,44); f.R(12,66,22,70,'e6b86a'); f.R(26,64,33,70,'6fa8c8'); f.R(12,71,38,72,'8a5a34'); cierre(f,80); return f
def celeste():
    f=Fa(64,80,606); f.muro(2,14,61,75,CEL); f.G(2,67,61,75,GRC,.2,.4,.25); f.R(2,66,61,66,'ffffff'); cubierta(f,64,16,'zinc',ALU)
    f.G(40,18,58,75,['e0b080','c98a56','a86c3e','7f4c2a','57321c'],.12,.35,.12,.05)   # revestimiento de madera
    for y in range(18,76,4):
        for x in range(40,59): f.mul(x,y,.76); f.mul(x,y+1,1.07)
    f.sombra(40,58,18,5,.62); puerta_hoy(f,45,38,54,75,GRF); f.aplique(48,24); corredera(f,9,33,32,51); planta(f,10,69,22,'ffd95a'); detalle(f,32,22,'80') if False else None; medidor(f,33,54) if False else None; cierre(f,64,18); return f
def flaca_v():
    f=Fa(32,80,607); f.muro(2,14,29,75,TER); f.G(2,67,29,75,GRF,.2,.4,.25); f.R(2,66,29,66,TER[0]); cubierta(f,32,16,'zinc'); corredera(f,9,33,22,51); f.aire(10,20); planta(f,9,69,14,'ffffff'); cierre(f,32,18); return f
def flaca_p():
    f=Fa(32,80,608); f.muro(2,7,29,75,P0); f.G(2,67,29,75,GRC,.3,.4,.25); f.R(2,66,29,66,'ffffff'); cubierta(f,32,7,'liso',BUR); puerta_hoy(f,8,37,18,75,['e07a6a','b83a3a','92282c','6d1c22','4a1218'],1); f.vidrio(9,21,17,29,.3); 
    for z in((8,20,18,20),(8,30,18,30),(8,20,8,30),(18,20,18,30)): f.R(*z,ALU[1])
    detalle(f,20,38,'9'); f.aplique(22,49); buzon(f,22,60); cierre(f,32); return f
C={'casa_hoy_verde':verde,'casa_hoy_porton':graf,'casa_hoy_balcon':balcon,'casa_hoy_ocre':ocre,'edificio_hoy_locales':esquina,'casa_hoy_celeste':celeste,'casa_hoy_terracota':flaca_v,'casa_hoy_blanca':flaca_p}
if __name__=='__main__':
    V=[g().variantes(D+n) for n,g in C.items()]; Z=4; h=Image.new('RGB',(1830,700),(131,133,138)); x=8
    for i in V: h.paste(i[0].resize((i[0].width*Z,320),0),(x,8),i[0].resize((i[0].width*Z,320),0)); h.paste(i[4].resize((i[4].width*Z,320),0),(x,350),i[4].resize((i[4].width*Z,320),0)); x+=i[0].width*Z+(8 if 0 else 0)
    print(x); h.crop((0,0,x+8,690)).save('Reports/QA_Capturas/casas_hoy_cerca.png')
