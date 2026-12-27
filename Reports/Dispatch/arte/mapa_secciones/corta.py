from PIL import Image,ImageDraw,ImageFont
import colorsys
m=Image.open('_Drop_Archive/ReferenciasLocales/MAPA_61_LUGARES.png').convert('RGB'); K=m.width/1600; print(m.size)
O='D:/escritorio/Mapa de Vicuna por secciones/'; F=lambda s,b=1: ImageFont.truetype('C:/Windows/Fonts/'+('georgiab.ttf' if b else 'segoeui.ttf'),int(s))
V=[((25,785),(25,87)),((285,785),(346,87)),((527,785),(575,87)),((760,785),(817,87)),((1090,785),(1090,87))]
H=[((25,87),(1090,87)),((25,325),(1090,434)),((25,448),(1090,558)),((25,571),(1090,674)),((25,785),(1090,785))]
def cr(a,b):
    (x1,y1),(x2,y2)=a; (x3,y3),(x4,y4)=b; d=(x1-x2)*(y3-y4)-(y1-y2)*(x3-x4); p=x1*y2-y1*x2; q=x3*y4-y3*x4
    return ((p*(x3-x4)-(x1-x2)*q)/d*K,(p*(y3-y4)-(y1-y2)*q)/d*K)
N={1:('Freire Norte','45 Carnicería Corralero Elquino'),2:('San Martín Norte','23 SuperBodega aCuenta · 43 Elki Magic · Hospital'),3:('Población Gabriela Mistral','34 Plaza de la población · 39 Hostal Donde Rita'),4:('Baquedano Norte','42 Colegio Domingo Santa María · 44 Escuela San Guillermo'),
5:('Barrio Freire','37 Antawara Hostel · 38 Antawara Bar de Pisco'),6:('Iglesia y Artesanos','3 Iglesia · 4 Museo de Arte Sacro · 5 Pueblito de los Artesanos · 10 Heladería La Bilbaína · 12 Café Zamora · 24 Terral Hotel · 36 Restaurante La Torre'),7:('Calle Gabriela Mistral','13 Club Social · 14 Hornos del Valle · 15 El Cobre · 16 Tupananchis · 17 Cafetería Antuan · 27 Hostal Michel'),8:('Museo Gabriela Mistral','8 Museo Gabriela Mistral · 26 Solar Madariaga · 28 Aloe Restorán · 40 Liceo Mondaca · 41 Colegio Antonio Varas · 56 Casa Museo Los Madariaga'),
9:('Infante','Casas y casonas del barrio'),10:('Plaza Gabriela Mistral','1 Torre Bauer · 2 Municipalidad · 7 Teatro · 30 Correos · 33 Registro Civil · 46 Plaza · 53 Feria · 54 Fiestas'),11:('Carrera','11 Restaurante Halley · 22 Bata · 18 Dr. Simi · 25 Hotel Halley · 35 Óptica · 47 Casonas'),12:('Oriente','29 Hostal Bayti'),
13:('Chacabuco Poniente','Casas y casonas del barrio'),14:('Chacabuco','Tu restaurante · 6 Casa de la Cultura · 9 Museo Entomológico · 19 Cruz Verde · 20 Unimarc · 21 Banco Patito · 31 Bomberos · 32 Terminal · tiendas P1 a P4'),15:('Chacabuco Oriente','Casas y casonas del barrio'),16:("O'Higgins Oriente",'Casas y casonas del barrio')}
C={i:tuple(int(c*255) for c in colorsys.hsv_to_rgb(((i*5)%16)/16,.62,.88)) for i in N}
def envuelve(d,t,f,w):
    out=['']
    for p in t.split(' · '):
        q=(out[-1]+' · '+p) if out[-1] else p
        if d.textlength(q,f)>w and out[-1]: out.append(p)
        else: out[-1]=q
    return out
lam=[]
ov=Image.new('RGBA',m.size,(0,0,0,0)); od=ImageDraw.Draw(ov); polys={}
for i in N:
    r,c=(i-1)//4,(i-1)%4; polys[i]=[cr(V[c],H[r]),cr(V[c+1],H[r]),cr(V[c+1],H[r+1]),cr(V[c],H[r+1])]
    od.polygon(polys[i],fill=C[i]+(62,)); od.line(polys[i]+[polys[i][0]],fill=(90,40,20,255),width=int(4*K))
g=m.convert('RGBA'); g.alpha_composite(ov); d=ImageDraw.Draw(g)
for i,p in polys.items():
    x,y=p[0][0]+16*K,p[0][1]+(10 if i>4 else 32)*K+4; rr=15*K; 
    if i in(5,9,13,6,7,8,10,11,12,14,15,16): y+=8*K
    d.rounded_rectangle((x,y,x+2.3*rr,y+1.7*rr),6*K,fill=C[i]+(255,),outline=(60,30,15,255),width=max(2,int(2*K))); s=f'S{i}'; f=F(17*K); d.text((x+1.15*rr,y+.82*rr),s,font=f,fill=(255,255,255),anchor='mm',stroke_width=int(2*K),stroke_fill=(60,30,15))
mapa=g.crop([int(v*K) for v in(18,80,1097,793)]).convert('RGB')
W=mapa.width; f=F(19*K); ft=F(13*K,0); alto=int(25*K)*8+int(60*K); L=Image.new('RGB',(W,mapa.height+alto+int(60*K)),(253,244,224)); d=ImageDraw.Draw(L)
d.text((14*K,8*K),'Vicuña centro en 16 secciones',font=F(28*K),fill=(66,40,22)); L.paste(mapa,(0,int(52*K))); y0=mapa.height+int(66*K)
for i in N:
    x=(14+((i-1)//8)*530)*K; y=y0+((i-1)%8)*25*K; d.rounded_rectangle((x,y,x+36*K,y+20*K),5*K,fill=C[i],outline=(60,30,15)); d.text((x+18*K,y+10*K),f'S{i}',font=F(13*K),fill='white',anchor='mm',stroke_width=2,stroke_fill=(60,30,15)); d.text((x+46*K,y+10*K),N[i][0],font=F(15*K),fill=(66,40,22),anchor='lm')
L.save(O+'00 Mapa completo.png')
for i,(n,t) in N.items():
    p=polys[i]; M=7*K; x0,x1=min(q[0] for q in p)-M,max(q[0] for q in p)+M; y0,y1=min(q[1] for q in p)-M,max(q[1] for q in p)+M
    x0,y0,x1,y1=max(22*K,x0),max(86*K,y0),min(1092*K,x1),min(787*K,y1)
    mk=Image.new('L',m.size,120); ImageDraw.Draw(mk).polygon(p,fill=0); q=Image.composite(Image.new('RGB',m.size,(253,244,224)),m,mk); dd=ImageDraw.Draw(q); dd.line(p+[p[0]],fill=C[i],width=int(4*K))
    q=q.crop((int(x0),int(y0),int(x1),int(y1))); z=1500/q.width; q=q.resize((1500,int(q.height*z)),1)
    T=Image.new('RGB',(1560,10)); d=ImageDraw.Draw(T); ls=envuelve(d,t,F(25,0),1480)
    A=Image.new('RGB',(1560,q.height+130+34*len(ls)+24),(253,244,224)); d=ImageDraw.Draw(A); d.rectangle((0,0,1560,92),fill=C[i]); d.text((30,44),f'S{i}   {n}',font=F(46),fill='white',anchor='lm',stroke_width=3,stroke_fill=(60,30,15)); A.paste(q,(30,110))
    for k,l in enumerate(ls): d.text((30,q.height+126+34*k),l,font=F(25,0),fill=(66,40,22))
    A.save(O+f'S{i:02d} {n}.png')
