dest={}
def side(i,w):
 p=path(i)
 return p.with_name(p.stem.removesuffix('_front')+('_side_left.png' if w else '_side.png')) if i not in (7,15) else art/'Kitchen'/(ids[i]+'_side.png')
def save(p,a):
 dest[p]=a
 return a
def variant(id,s):
 return res/'Unidos'/id/(id+'_'+s+'.png')
sheet=I.new('RGB',(3*204,6*112+20),'#283442');d=D.Draw(sheet)
for i,id in enumerate(ids):
 x=i//6*204;y=i%6*112+18
 if i%2==0:d.rectangle((x,y,x+203,y+111),'#374758')
 d.text((x+4,y+1),id,'#ffe09a')
 if i%6==0:d.text((x+7,2),'Sur         E      O       Norte','#cfdfdf')
 n=2 if i in wide else 1
 east=save(side(i,False),draw(i,n))
 west=save(side(i,True),draw(i,n,True)) if i in asym else ImageOps.mirror(east)
 for pos,a in zip([33,83,119,170],[pic(i),east,west,pic(i,True)]):sheet.paste(a,(x+pos-a.width//2,y+108-a.height),a)
 if i not in (0,1,2,3,5,8,9,16):continue
 for w in (False,True):
  for k in ([2,1] if i==9 else [n]):
   name=id+('_compact' if k!=n else '')
   s='oeste_' if w else 'este_'
   if k!=n:save(variant(name,s+'solo'),draw(i,k,w,False))
   for suf,above,below in [('arriba',0,1),('medio',1,1),('abajo',1,0)]:
    im=draw(i,k+4,w,False)
    # tramo superior con accesorios, inferior con cuerpo y apoyos
    if not above: im=draw(i,k+2,w,True)
    end=im.height-(76 if below else 0)
    if above and below:end-=32
    part=im.crop((0,end-32*k if above and below else end-32*k-12 if above else 0,32,end))
    if below:part=ImageOps.expand(part,(0,0,0,12))
    save(variant(name,s+suf),part)
   if i not in (8,9,16):
    im=draw(i,k*2,w)
    cut=im.height-32*k-12
    save(variant(name,s+'par_arriba'),ImageOps.expand(im.crop((0,0,32,cut)),(0,0,0,12)))
    save(variant(name,s+'par_abajo'),im.crop((0,cut,32,im.height)))
final=I.new('RGB',(660,sheet.height),'#23303b');final.paste(sheet)
for j,suf in enumerate(('abajo','medio','arriba')):
 a=dest[variant('kitchen_worktop','este_'+suf)]
 final.paste(a,(620,450-j*64-a.height),a)
final.resize((2640,final.height*4),0).save(out/'lamina_lados.png')
for j in range(3):
 a=final.crop((204*j,0,204*j+204+(48 if j==2 else 0),final.height))
 a.resize((a.width*4,a.height*4),0).save('Temp/l'+str(j)+'.png')
