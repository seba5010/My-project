import os,sys,re,io,tempfile
sys.path.insert(0,os.getcwd()); os.environ.setdefault('DJANGO_SETTINGS_MODULE','villa_chef_api.settings'); os.environ['DEBUG']='True'
O='D:/escritorio/juego creado/My project/Reports/QA_Capturas/panel_contenido'; os.environ['MEDIA_ROOT']=O+'/media'
import django; django.setup()
from django.test.utils import setup_test_environment,get_runner
from django.conf import settings
setup_test_environment(); R=get_runner(settings)(verbosity=0,interactive=False); old=R.setup_databases()
from django.db import connection; print('base',connection.settings_dict['NAME'])
from django.contrib.auth import get_user_model; from django.test import Client
from django.core.files.uploadedfile import SimpleUploadedFile
from django.contrib.staticfiles import finders
from PIL import Image
U=get_user_model(); u=U.objects.create_superuser('dueno','','x'); c=Client(); c.force_login(u)
P='../Assets/_Projet/Resources'; import glob
f=[g for g in glob.glob('../Assets/_Projet/Resources/**/fondo_plaza.png',recursive=True)]; print(f)
im=Image.open(f[0]).convert('RGB').resize((1600,760)); b=io.BytesIO(); im.save(b,'PNG')
from contenido.imagenes import limpiar_imagen,guardar_imagen,MEDIDAS_ESCENARIO,PESO_ESCENARIO
from contenido.models import *
l=limpiar_imagen(SimpleUploadedFile('a.png',b.getvalue()),peso_maximo=PESO_ESCENARIO,medidas=MEDIDAS_ESCENARIO); n=guardar_imagen(l,'escenarios','feria-de-noche')
e=Escenario.objects.create(codigo='feria-de-noche',nombre='LA FERIA',dia=n,dia_sha256=l.sha256,dia_bytes=len(l.datos),estado='publicado')
Escenario.objects.create(codigo='rio-elqui',nombre='EL MIRADOR',orden=2,dia=n,dia_sha256=l.sha256,dia_bytes=len(l.datos))
Novedad.objects.create(codigo='fin-de-ano',titulo='Fiesta de fin de año',texto='Nuevo escenario de pelea.',estado='publicado')
from django.urls import get_resolver
import contenido.panel_urls as pu
for i,p in enumerate(pu.urlpatterns):
    r='/panel/contenido/'+str(p.pattern); r=re.sub(r'<str:tipo>|<tipo>|<slug:tipo>','escenarios',r); r=re.sub(r'<[^>]*(pk|id)>',str(e.pk),r); r=re.sub(r'<[^>]*codigo>',e.codigo,r)
    x=c.get(r); print(i,r,x.status_code,p.name)
    if x.status_code!=200: continue
    h=x.content.decode()
    def st(m):
        a=finders.find(m.group(2)); return m.group(1)+'file:///'+a.replace('\\','/') if a else m.group(0)
    h=re.sub(r'((?:href|src)=")/?static/([^"?]+)',st,h); h=h.replace('"/media/','"file:///'+O+'/media/')
    open(f'{O}/p{i}.html','w',encoding='utf-8').write(h)
R.teardown_databases(old)
