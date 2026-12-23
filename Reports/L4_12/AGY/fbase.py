from PIL import Image,ImageDraw
from pathlib import Path
a=Path('Assets/_Projet')
u=a/'Resources/Furniture/Unidos'
s=a/'Art/Furniture/Kitchen/Stations'
def get(p):return Image.open(p).convert('RGBA')
ids=['stove_01','station_freidora','station_fregadero','station_horno_industrial','grill_01','station_mesaamasado','kitchen_worktop','counter_delivery']
def path(n,t):return u/n/(n+'_'+t+'.png')
