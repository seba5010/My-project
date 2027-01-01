import hashlib
import io
import shutil
import tempfile
from datetime import timedelta
from pathlib import Path

from django.conf import settings
from django.contrib.auth import get_user_model
from django.core.cache import cache
from django.core.files.uploadedfile import SimpleUploadedFile
from django.test import Client, TestCase, override_settings
from django.utils import timezone
from PIL import Image, PngImagePlugin

from remote_config.models import RemoteConfig

from .models import Escenario, Novedad, Publicacion, RevisionContenido

MANIFIESTO = '/api/v1/contenido/manifiesto'
BASE = '/panel/contenido/'


def imagen(ancho=1600, alto=760, formato='PNG', nombre='x.png', color=(200, 80, 40), **guardar):
    salida = io.BytesIO()
    Image.new('RGB', (ancho, alto), color).save(salida, formato, **guardar)
    return SimpleUploadedFile(nombre, salida.getvalue(), content_type='image/png')


class Base(TestCase):
    """Todos los archivos van a una carpeta temporal, nunca al MEDIA_ROOT real."""

    def setUp(self):
        cache.clear()
        self.media = tempfile.mkdtemp(prefix='vdc_media_')
        self.addCleanup(shutil.rmtree, self.media, ignore_errors=True)
        ajuste = override_settings(MEDIA_ROOT=self.media, MEDIA_URL='/media/')
        ajuste.enable()
        self.addCleanup(ajuste.disable)
        User = get_user_model()
        self.admin = User.objects.create_superuser(username='jefe', password='clave-segura-123')
        self.normal = User.objects.create_user(username='cualquiera', password='clave-segura-123')
        self.client.force_login(self.admin)

    def datos_escenario(self, codigo='feria-de-noche', **extra):
        datos = {'codigo': codigo, 'nombre': 'LA FERIA', 'orden': 1, 'publico': 'on', 'dia': imagen()}
        datos.update(extra)
        return datos

    def datos_novedad(self, codigo='navidad-2027', **extra):
        datos = {'codigo': codigo, 'titulo': 'Navidad', 'texto': 'Llegó', 'desde': '2020-01-01T00:00'}
        datos.update(extra)
        return datos

    def crear(self, tipo='escenarios', **extra):
        datos = self.datos_escenario(**extra) if tipo == 'escenarios' else self.datos_novedad(**extra)
        resp = self.client.post(f'{BASE}{tipo}/nuevo/', datos)
        errores = resp.context['form'].errors if resp.status_code == 200 else ''
        self.assertEqual(resp.status_code, 302, errores)
        modelo = Escenario if tipo == 'escenarios' else Novedad
        return modelo.objects.get(codigo=datos['codigo'])

    def publicar(self, objeto, tipo='escenarios'):
        return self.client.post(f'{BASE}{tipo}/{objeto.pk}/publicar/')

    def retirar(self, objeto, tipo='escenarios'):
        return self.client.post(f'{BASE}{tipo}/{objeto.pk}/retirar/')

    def manifiesto(self, consulta='?version=1.0.0&plataforma=android', **cabeceras):
        return Client().get(MANIFIESTO + consulta, headers=cabeceras)


class PermisosTests(Base):
    def rutas(self):
        e = self.crear()
        return [
            BASE, BASE + 'interruptores/', BASE + 'historial/', BASE + 'escenarios/nuevo/',
            f'{BASE}escenarios/{e.pk}/', f'{BASE}escenarios/{e.pk}/editar/',
            f'{BASE}escenarios/{e.pk}/publicar/', f'{BASE}escenarios/{e.pk}/retirar/',
        ], e

    def test_sin_sesion_o_sin_rol_no_entra_ni_cambia_nada(self):
        rutas, e = self.rutas()
        anonimo = Client()
        normal = Client()
        normal.force_login(self.normal)
        for ruta in rutas:
            for metodo in ('get', 'post'):
                resp = getattr(anonimo, metodo)(ruta)
                if resp.status_code != 405:
                    self.assertEqual(resp.status_code, 302, ruta)
                    self.assertIn('/panel/entrar/', resp['Location'])
                self.assertIn(getattr(normal, metodo)(ruta).status_code, (403, 405), ruta)
        e.refresh_from_db()
        self.assertEqual(e.estado, 'borrador')
        self.assertEqual(RevisionContenido.actual(), 0)

    def test_csrf_obligatorio_en_todos_los_post(self):
        rutas, e = self.rutas()
        estricto = Client(enforce_csrf_checks=True)
        estricto.force_login(self.admin)
        for ruta in (BASE + 'interruptores/', BASE + 'escenarios/nuevo/',
                     f'{BASE}escenarios/{e.pk}/editar/', f'{BASE}escenarios/{e.pk}/publicar/'):
            self.assertEqual(estricto.post(ruta).status_code, 403, ruta)
        e.refresh_from_db()
        self.assertEqual(e.estado, 'borrador')

    def test_get_solo_pide_confirmacion(self):
        e = self.crear()
        resp = self.client.get(f'{BASE}escenarios/{e.pk}/publicar/')
        self.assertContains(resp, 'Sí, publicar')
        e.refresh_from_db()
        self.assertEqual(e.estado, 'borrador')
        self.assertEqual(RevisionContenido.actual(), 0)

    def test_paginas_cargan_y_muestran_la_ayuda(self):
        e = self.crear()
        n = self.crear('novedades')
        self.assertContains(self.client.get(BASE), 'Necesita una versión nueva del juego')
        for ruta in (f'{BASE}escenarios/{e.pk}/', f'{BASE}escenarios/{e.pk}/editar/',
                     f'{BASE}novedades/{n.pk}/', f'{BASE}novedades/{n.pk}/editar/',
                     f'{BASE}novedades/nuevo/', BASE + 'interruptores/', BASE + 'historial/'):
            self.assertEqual(self.client.get(ruta).status_code, 200, ruta)
        self.assertEqual(self.client.get(BASE + 'otra/nuevo/').status_code, 404)


class ImagenTests(Base):
    def rechazar(self, archivo, texto, tipo='escenarios', campo='dia'):
        datos = self.datos_escenario() if tipo == 'escenarios' else self.datos_novedad()
        datos[campo] = archivo
        resp = self.client.post(f'{BASE}{tipo}/nuevo/', datos)
        self.assertEqual(resp.status_code, 200)
        self.assertIn(texto, ' '.join(resp.context['form'].errors[campo]))
        self.assertEqual(Escenario.objects.count() + Novedad.objects.count(), 0)
        self.assertEqual([p for p in Path(self.media).rglob('*') if p.is_file()], [])

    def test_no_es_imagen(self):
        self.rechazar(SimpleUploadedFile('a.png', b'hola, no soy imagen'), 'no es una imagen')

    def test_svg_rechazado(self):
        svg = b'<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="760"></svg>'
        self.rechazar(SimpleUploadedFile('a.png', svg), 'no es una imagen')

    def test_formato_se_lee_del_contenido(self):
        self.rechazar(imagen(formato='GIF', nombre='a.png'), 'no es una imagen')

    def test_imagen_cortada(self):
        entera = imagen().read()
        self.rechazar(SimpleUploadedFile('a.png', entera[: len(entera) // 2]), 'no es una imagen')

    def test_medidas_malas(self):
        self.rechazar(imagen(1600, 761), 'exactamente 1600x760')

    def test_noche_con_medidas_malas(self):
        self.rechazar(imagen(800, 380), 'exactamente', campo='noche')

    def test_peso_maximo(self):
        self.rechazar(SimpleUploadedFile('a.png', b'0' * (4 * 1024 * 1024 + 1)), 'pesa demasiado')

    def test_imagen_gigante(self):
        salida = io.BytesIO()
        Image.new('1', (20000, 20000)).save(salida, 'PNG')
        self.rechazar(SimpleUploadedFile('a.png', salida.getvalue()), 'demasiado grande')

    def test_novedad_lado_y_peso(self):
        self.rechazar(imagen(1025, 10), 'hasta 1024x1024', tipo='novedades', campo='imagen')
        self.rechazar(
            SimpleUploadedFile('a.png', b'0' * (2 * 1024 * 1024 + 1)), '2 MB',
            tipo='novedades', campo='imagen',
        )

    def test_se_guarda_limpia_con_su_hash(self):
        info = PngImagePlugin.PngInfo()
        info.add_text('Autor', 'dato-privado')
        e = self.crear(dia=imagen(pnginfo=info))
        datos = Path(e.dia.path).read_bytes()
        self.assertNotIn(b'dato-privado', datos)
        self.assertEqual(e.dia_sha256, hashlib.sha256(datos).hexdigest())
        self.assertEqual(e.dia_bytes, len(datos))
        self.assertEqual(e.dia.name, f'contenido/escenarios/feria-de-noche-{e.dia_sha256}.png')
        self.assertTrue(Path(e.dia.path).is_relative_to(self.media))

    def test_jpg_con_nombre_png_se_guarda_como_jpg_sin_exif(self):
        exif = Image.Exif()
        exif[0x010E] = 'dato-privado'
        e = self.crear(dia=imagen(formato='JPEG', exif=exif))
        self.assertTrue(e.dia.name.endswith('.jpg'))
        self.assertNotIn(b'dato-privado', Path(e.dia.path).read_bytes())

    def test_codigo_invalido_o_repetido(self):
        for malo in ('ab', 'Con-Mayuscula', 'con espacio', '../x', 'a' * 41):
            resp = self.client.post(BASE + 'escenarios/nuevo/', self.datos_escenario(codigo=malo))
            self.assertIn('codigo', resp.context['form'].errors, malo)
        self.crear()
        resp = self.client.post(BASE + 'escenarios/nuevo/', self.datos_escenario())
        self.assertIn('codigo', resp.context['form'].errors)

    def test_dibujo_nuevo_no_pisa_al_anterior_y_codigo_fijo(self):
        e = self.crear()
        anterior = Path(e.dia.path)
        resp = self.client.post(
            f'{BASE}escenarios/{e.pk}/editar/',
            self.datos_escenario(codigo='otro-codigo', dia=imagen(color=(1, 2, 3))),
        )
        self.assertEqual(resp.status_code, 302)
        e.refresh_from_db()
        self.assertEqual(e.codigo, 'feria-de-noche')
        self.assertNotEqual(Path(e.dia.path), anterior)
        self.assertTrue(anterior.exists())


class ManifiestoTests(Base):
    def test_borrador_no_sale_publicado_si_retirado_no(self):
        e = self.crear(noche=imagen(color=(0, 0, 90)))
        n = self.crear('novedades')
        data = self.manifiesto().json()
        self.assertEqual((data['revision'], data['escenarios'], data['novedades']), (0, [], []))

        self.publicar(e)
        self.publicar(n, 'novedades')
        data = self.manifiesto().json()
        esc = data['escenarios'][0]
        self.assertEqual(
            set(esc), {'codigo', 'nombre', 'orden', 'dia', 'noche', 'publico'}
        )
        e.refresh_from_db()
        self.assertEqual(esc['dia'], {'url': f'/media/{e.dia.name}', 'sha256': e.dia_sha256, 'bytes': e.dia_bytes})
        self.assertEqual(esc['noche']['sha256'], e.noche_sha256)
        nov = data['novedades'][0]
        self.assertEqual(
            set(nov), {'codigo', 'titulo', 'texto', 'fijada', 'desde', 'hasta', 'imagen'}
        )
        # 00:00 de Chile en enero = 03:00 UTC
        self.assertEqual((nov['desde'], nov['hasta'], nov['imagen']), ('2020-01-01T03:00:00Z', None, None))

        self.retirar(e)
        self.assertEqual(self.manifiesto().json()['escenarios'], [])

    def test_revision_sube_al_publicar_retirar_y_editar_publicado(self):
        e = self.crear()
        self.assertEqual(RevisionContenido.actual(), 0)
        self.publicar(e)
        self.publicar(e)  # repetido: no hace nada
        self.assertEqual(RevisionContenido.actual(), 1)
        self.retirar(e)
        self.publicar(e)
        self.assertEqual(RevisionContenido.actual(), 3)

        datos = self.datos_escenario(nombre='OTRA')
        del datos['dia']
        resp = self.client.post(f'{BASE}escenarios/{e.pk}/editar/', datos)
        self.assertIn('confirmar', resp.context['form'].errors)
        self.assertEqual(self.manifiesto().json()['escenarios'][0]['nombre'], 'LA FERIA')
        self.client.post(f'{BASE}escenarios/{e.pk}/editar/', {**datos, 'confirmar': 'on'})
        self.assertEqual(self.manifiesto().json()['revision'], 4)

        acciones = list(Publicacion.objects.order_by('id').values_list('accion', 'revision'))
        self.assertEqual(acciones, [
            ('creado', 0), ('publicado', 1), ('retirado', 2), ('vuelto a publicar', 3), ('editado', 4),
        ])
        self.assertEqual(Publicacion.objects.first().usuario, self.admin)

    def test_fechas(self):
        ahora = timezone.now()
        for codigo, desde, hasta in (
            ('vigente', ahora - timedelta(days=1), ahora + timedelta(days=1)),
            ('futura', ahora + timedelta(days=1), None),
            ('vencida', ahora - timedelta(days=9), ahora - timedelta(days=1)),
        ):
            Novedad.objects.create(
                codigo=codigo, titulo=codigo, texto='t', desde=desde, hasta=hasta, estado='publicado'
            )
        self.assertEqual([n['codigo'] for n in self.manifiesto().json()['novedades']], ['vigente'])

    def test_hasta_anterior_a_desde_se_rechaza(self):
        resp = self.client.post(BASE + 'novedades/nuevo/', self.datos_novedad(hasta='2019-01-01T00:00'))
        self.assertIn('hasta', resp.context['form'].errors)

    def test_versiones(self):
        for codigo, minima, maxima in (('libre', '', ''), ('nueva', '1.2', ''), ('vieja', '', '1.1.9')):
            self.publicar(self.crear(codigo=codigo, version_min=minima, version_max=maxima))

        def codigos(consulta):
            return sorted(e['codigo'] for e in self.manifiesto(consulta).json()['escenarios'])

        self.assertEqual(codigos('?version=1.0.0'), ['libre', 'vieja'])
        self.assertEqual(codigos('?version=1.2.0'), ['libre', 'nueva'])
        self.assertEqual(codigos('?version=1.10'), ['libre', 'nueva'])
        self.assertEqual(codigos(''), ['libre'])
        self.assertEqual(codigos('?version=abc'), ['libre'])

    def test_versiones_al_reves_se_rechazan(self):
        resp = self.client.post(
            BASE + 'escenarios/nuevo/', self.datos_escenario(version_min='2.0', version_max='1.0')
        )
        self.assertIn('version_max', resp.context['form'].errors)

    def test_etag_304_y_cache(self):
        e = self.crear()
        primera = self.manifiesto()
        etag = primera['ETag']
        self.assertEqual(primera['Cache-Control'], 'public, max-age=60')
        for valor in (etag, 'W/' + etag, f'"otro", {etag}'):
            resp = self.manifiesto(if_none_match=valor)
            self.assertEqual((resp.status_code, resp.content, resp['ETag']), (304, b'', etag))
        self.publicar(e)
        resp = self.manifiesto(if_none_match=etag)
        self.assertEqual(resp.status_code, 200)
        self.assertNotEqual(resp['ETag'], etag)

    def test_pocas_consultas(self):
        for i in range(3):
            self.publicar(self.crear(codigo=f'escenario-{i}'))
            self.publicar(self.crear('novedades', codigo=f'novedad-{i}'), 'novedades')
        RemoteConfig.load()
        cliente = Client()
        with self.assertNumQueries(4):
            self.assertEqual(cliente.get(MANIFIESTO + '?version=1.0').status_code, 200)

    def test_publico_sin_sesion_y_con_pase_malo(self):
        self.assertEqual(self.manifiesto(authorization='Bearer vencido').status_code, 200)
        self.assertEqual(Client().post(MANIFIESTO).status_code, 405)

    def test_limite_de_peticiones(self):
        cliente = Client()
        for _ in range(60):
            self.assertEqual(cliente.get(MANIFIESTO).status_code, 200)
        self.assertEqual(cliente.get(MANIFIESTO).status_code, 429)


class InterruptoresTests(Base):
    def test_cambian_el_manifiesto_la_config_y_el_historial(self):
        data = self.manifiesto().json()
        self.assertEqual(
            (data['vs_activo'], data['ciudad_activa'], data['mantenimiento'], data['version_minima']),
            (True, True, '', '0.1.0'),
        )
        resp = self.client.post(BASE + 'interruptores/', {'maintenance_message': 'Volvemos', 'confirmar': 'on'})
        self.assertEqual(resp.status_code, 302)
        data = self.manifiesto().json()
        self.assertEqual(
            (data['vs_activo'], data['ciudad_activa'], data['mantenimiento'], data['revision']),
            (False, False, 'Volvemos', 1),
        )
        self.assertFalse(Client().get('/api/v1/config').json()['ciudad_activa'])
        self.assertIn('Ciudad abierta: apagado', Publicacion.objects.get().detalle)

    def test_sin_confirmar_no_cambia(self):
        resp = self.client.post(BASE + 'interruptores/', {'maintenance_message': 'x'})
        self.assertIn('confirmar', resp.context['form'].errors)
        self.assertEqual(RemoteConfig.load().maintenance_message, '')
        self.assertTrue(RemoteConfig.load().ciudad_activa)

    def test_media_real_no_se_toca(self):
        self.assertEqual(str(settings.MEDIA_ROOT), self.media)
