from fbase import *
for n in [0,5,6,7,4,1,2,3]:
 i=get(path(ids[n],'med'))
 print(n)
 for y in range(i.height):
  if n==0 and y>29 or n>=5 and y%2 or n in [1,2,3,4] and y%5: continue
  print('%02d'%y,''.join({0:' ',48:'#',255:'w',207:'+',163:'.',120:'-',83:'=',55:'X'}.get(i.getpixel((x,y))[0],'o') for x in range(i.width)))
