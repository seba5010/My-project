from fbase import *
o=Image.new('RGBA',(192,320),'#503c42')
for k,n in enumerate(ids[1:5]+['station_molino','station_procesador']):
 for j,t in enumerate(['solo','par_izq','par_der'] if k<4 else ['']):
  p=path(n,t) if t else s/(n+'.png')
  i=get(p);print(n,i.size,i.getbbox(),[x for x in Path(str(p)+'.meta').read_text().splitlines() if 'Pivot' in x or 'PerUnit' in x])
  o.alpha_composite(i,(64*j+(70 if k==5 else 0),k*70 if k<5 else 160))
o.resize((768,1280),0).save('Temp/ac.png')

