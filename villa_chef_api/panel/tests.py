from datetime import timedelta

from django.contrib.auth import get_user_model
from django.contrib.auth.models import Group
from django.core.cache import cache
from django.core.management import call_command
from django.db import connection
from django.test import RequestFactory, TestCase, override_settings
from django.test.utils import CaptureQueriesContext
from django.utils import timezone

from accounts.models import Player
from matches.models import Match, MatchPlayer
from progress.models import Progress
from stats.models import DailyActivity, PlayerStats

from .views import _ip_cliente


class PanelAdminTests(TestCase):
    def setUp(self):
        cache.clear()
        User = get_user_model()
        self.admin = User.objects.create_superuser(
            username='super_admin',
            email='admin_privado@ejemplo.cl',
            password='clave-segura-panel-123',
        )
        self.normal = User.objects.create_user(
            username='chef_normal',
            email='chef_correo_secreto@ejemplo.cl',
            password='clave-segura-chef-123',
        )
        Player.objects.create(user=self.normal, display_name='ChefNormal')
        self.staff_sin_grupo = User.objects.create_user(
            username='staff_solo',
            email='staff_solo@ejemplo.cl',
            password='clave-segura-staff-123',
            is_staff=True,
        )

    def test_sin_entrar_redirige_a_login_con_cabeceras(self):
        for ruta in ('/panel/', '/panel/datos/', f'/panel/jugador/{self.normal.pk}/'):
            resp = self.client.get(ruta)
            self.assertEqual(resp.status_code, 302)
            self.assertIn('/panel/entrar/', resp['Location'])
            self.assertEqual(resp['Cache-Control'], 'no-store')
            self.assertEqual(resp['X-Robots-Tag'], 'noindex')

    def test_sin_rol_devuelve_403(self):
        self.client.force_login(self.normal)
        resp = self.client.get('/panel/')
        self.assertEqual(resp.status_code, 403)
        self.assertContains(resp, 'No tienes permisos de administrador', status_code=403)
        self.assertEqual(resp['Cache-Control'], 'no-store')

        self.client.force_login(self.staff_sin_grupo)
        self.assertEqual(self.client.get('/panel/datos/').status_code, 403)

    def test_comando_hacer_administrador_habilita_acceso(self):
        call_command('hacer_administrador', 'chef_normal')
        self.normal.refresh_from_db()
        self.assertTrue(self.normal.is_staff)
        self.assertTrue(self.normal.groups.filter(name='Administradores').exists())

        self.client.force_login(self.normal)
        resp = self.client.get('/panel/')
        self.assertEqual(resp.status_code, 200)
        self.assertEqual(resp['Cache-Control'], 'no-store')
        self.assertEqual(resp['X-Robots-Tag'], 'noindex')

    def test_limite_intentos_login_5_en_15_minutos(self):
        for _ in range(5):
            resp = self.client.post(
                '/panel/entrar/',
                {'username': 'super_admin', 'password': 'incorrecta'},
            )
            self.assertEqual(resp.status_code, 401)

        resp_6 = self.client.post(
            '/panel/entrar/',
            {'username': 'super_admin', 'password': 'clave-segura-panel-123'},
        )
        self.assertEqual(resp_6.status_code, 429)
        self.assertContains(resp_6, '15 minutos', status_code=429)

    def test_xff_falso_cambiando_no_evita_bloqueo(self):
        for i in range(5):
            resp = self.client.post(
                '/panel/entrar/',
                {'username': 'super_admin', 'password': 'incorrecta'},
                REMOTE_ADDR='198.51.100.10',
                HTTP_X_FORWARDED_FOR=f'203.0.113.{i + 1}',
            )
            self.assertEqual(resp.status_code, 401)

        resp_6 = self.client.post(
            '/panel/entrar/',
            {'username': 'super_admin', 'password': 'clave-segura-panel-123'},
            REMOTE_ADDR='198.51.100.10',
            HTTP_X_FORWARDED_FOR='203.0.113.99',
        )
        self.assertEqual(resp_6.status_code, 429)

    @override_settings(PANEL_PROXIES_CONFIABLES=1)
    def test_limite_por_usuario_desde_ips_distintas(self):
        for i in range(30):
            resp = self.client.post(
                '/panel/entrar/',
                {'username': 'super_admin', 'password': 'incorrecta'},
                REMOTE_ADDR='127.0.0.1',
                HTTP_X_FORWARDED_FOR=f'10.0.0.{i + 1}',
            )
            self.assertEqual(resp.status_code, 401)

        resp_31 = self.client.post(
            '/panel/entrar/',
            {'username': 'super_admin', 'password': 'clave-segura-panel-123'},
            REMOTE_ADDR='127.0.0.1',
            HTTP_X_FORWARDED_FOR='10.0.0.99',
        )
        self.assertEqual(resp_31.status_code, 429)

    def test_limite_por_ip_sola_y_limpieza_al_entrar(self):
        for i in range(19):
            resp = self.client.post(
                '/panel/entrar/',
                {'username': f'usuario_falso_{i}', 'password': 'incorrecta'},
                REMOTE_ADDR='192.0.2.50',
            )
            self.assertEqual(resp.status_code, 401)

        # Un ingreso correcto no borra el contador de IP sola.
        ok = self.client.post(
            '/panel/entrar/',
            {'username': 'super_admin', 'password': 'clave-segura-panel-123'},
            REMOTE_ADDR='192.0.2.50',
        )
        self.assertEqual(ok.status_code, 302)
        self.client.post('/panel/salir/')

        resp_20 = self.client.post(
            '/panel/entrar/',
            {'username': 'usuario_falso_19', 'password': 'incorrecta'},
            REMOTE_ADDR='192.0.2.50',
        )
        self.assertEqual(resp_20.status_code, 401)

        resp_21 = self.client.post(
            '/panel/entrar/',
            {'username': 'super_admin', 'password': 'clave-segura-panel-123'},
            REMOTE_ADDR='192.0.2.50',
        )
        self.assertEqual(resp_21.status_code, 429)

    def test_no_administrador_recibe_401_en_formulario(self):
        resp_mala = self.client.post(
            '/panel/entrar/',
            {'username': 'super_admin', 'password': 'incorrecta'},
        )
        self.assertEqual(resp_mala.status_code, 401)

        resp_normal = self.client.post(
            '/panel/entrar/',
            {'username': 'chef_normal', 'password': 'clave-segura-chef-123'},
        )
        self.assertEqual(resp_normal.status_code, 401)
        self.assertContains(
            resp_normal,
            'Credenciales inválidas o usuario sin permisos de administrador.',
            status_code=401,
        )

        resp_staff = self.client.post(
            '/panel/entrar/',
            {'username': 'staff_solo', 'password': 'clave-segura-staff-123'},
        )
        self.assertEqual(resp_staff.status_code, 401)

    @override_settings(PANEL_PROXIES_CONFIABLES=1)
    def test_panel_proxies_confiables_1_toma_ultimo_valor(self):
        rf = RequestFactory()
        req = rf.get(
            '/panel/entrar/',
            REMOTE_ADDR='127.0.0.1',
            HTTP_X_FORWARDED_FOR='203.0.113.1, 198.51.100.2, 192.0.2.3',
        )
        self.assertEqual(_ip_cliente(req), '192.0.2.3')

        with override_settings(PANEL_PROXIES_CONFIABLES=2):
            self.assertEqual(_ip_cliente(req), '198.51.100.2')

        with override_settings(PANEL_PROXIES_CONFIABLES=5):
            self.assertEqual(_ip_cliente(req), '127.0.0.1')

    def test_panel_datos_busqueda_orden_invalido_y_sin_correos(self):
        ahora = timezone.now()
        PlayerStats.objects.create(
            user=self.normal,
            play_seconds=12_000,  # 3 h 20 min
            money_earned=12_345,
            money_spent=2_000,
            money_now=10_345,
            level=5,
            day=8,
            last_report_at=ahora,
        )
        hoy = ahora.date()
        DailyActivity.objects.create(
            user=self.normal, date=hoy, play_seconds=12_000, money_earned=12_345, money_spent=2_000, sessions=2
        )
        Progress.objects.create(user=self.normal, level=5, xp=400, reputation=30, day=8, reached_at=ahora)
        partido = Match.objects.create(mode='completo', fight=True)
        MatchPlayer.objects.create(match=partido, user=self.normal, sales=5000, won=True, draw=False)
        MatchPlayer.objects.create(match=partido, user=self.admin, sales=4500, won=False, draw=False)

        self.client.force_login(self.admin)

        # Resumen HTML y detalle de jugador no exponen correos y formatean bien.
        res = self.client.get('/panel/')
        self.assertEqual(res.status_code, 200)
        self.assertContains(res, '$ 12.345')
        self.assertContains(res, '3 h 20 min')
        self.assertContains(res, 'Contra personas')
        self.assertContains(res, 'Contra la máquina')
        self.assertContains(res, f'Chef-{self.normal.pk:04d}')
        self.assertContains(res, 'Con ganador:')
        self.assertContains(res, 'favicon.svg')
        self.assertNotContains(res, 'chef_correo_secreto@ejemplo.cl')
        self.assertNotContains(res, 'admin_privado@ejemplo.cl')

        ficha = self.client.get(f'/panel/jugador/{self.normal.pk}/')
        self.assertEqual(ficha.status_code, 200)
        self.assertContains(ficha, 'ChefNormal')
        self.assertContains(ficha, f'Chef-{self.normal.pk:04d}')
        self.assertContains(ficha, 'Duelo completo')
        self.assertNotContains(ficha, 'chef_correo_secreto@ejemplo.cl')

        # JSON /panel/datos/ + búsqueda + orden inválido.
        datos = self.client.get('/panel/datos/?q=ChefNormal&sort=columna_inventada&dir=evil')
        self.assertEqual(datos.status_code, 200)
        body = datos.content.decode('utf-8')
        self.assertNotIn('chef_correo_secreto@ejemplo.cl', body)
        payload = datos.json()
        self.assertEqual(len(payload['serie']['dias']), 14)
        self.assertEqual(payload['tabla']['total_count'], 1)
        self.assertEqual(payload['tabla']['jugadores'][0]['alias'], 'ChefNormal')

    def test_numero_acotado_de_consultas_con_60_jugadores(self):
        User = get_user_model()
        ahora = timezone.now()
        usuarios = [User(username=f'bulk_chef_{i}', email=f'bulk{i}@ejemplo.cl') for i in range(60)]
        User.objects.bulk_create(usuarios)
        creados = list(User.objects.filter(username__startswith='bulk_chef_'))
        Player.objects.bulk_create([Player(user=u, display_name=f'Bulk{i}') for i, u in enumerate(creados)])
        PlayerStats.objects.bulk_create([
            PlayerStats(user=u, level=i + 1, play_seconds=600, money_earned=1000, last_report_at=ahora - timedelta(minutes=1))
            for i, u in enumerate(creados)
        ])

        self.client.force_login(self.admin)
        with CaptureQueriesContext(connection) as ctx:
            resp = self.client.get('/panel/datos/')
        self.assertEqual(resp.status_code, 200)
        self.assertEqual(len(resp.json()['tabla']['jugadores']), 50)
        # Con 60 jugadores el número de consultas permanece acotado (O(1), sin N+1).
        self.assertLessEqual(len(ctx), 22)

    def test_serie_svg_margenes_barras_y_fechas_sin_pegarse(self):
        self.client.force_login(self.admin)
        datos = self.client.get('/panel/datos/').json()
        serie = datos['serie']
        dias = serie['dias']

        self.assertEqual(len(dias), 14)
        self.assertGreater(dias[0]['svg_bar_x'], serie['label_x'])
        self.assertGreaterEqual(dias[0]['svg_bar_x'], serie['x_inicio'])
        self.assertLessEqual(dias[-1]['svg_bar_x'] + 22, serie['x_fin'])
        self.assertLessEqual(serie['x_fin'], 560)

        visibles = [i for i, d in enumerate(dias) if d['mostrar_fecha']]
        self.assertEqual(visibles, [0, 4, 8, 13])
        self.assertFalse(dias[-2]['mostrar_fecha'] and dias[-1]['mostrar_fecha'])

    def test_alias_vacio_no_repite_codigo_chef(self):
        User = get_user_model()
        sin_alias = User.objects.create_user(username='chef_sin_alias', password='clave-segura-sin-alias')
        codigo = f'Chef-{sin_alias.pk:04d}'

        self.client.force_login(self.admin)
        res = self.client.get(f'/panel/?q={codigo}')
        self.assertEqual(res.status_code, 200)
        jugadores = res.context['tabla']['jugadores']
        self.assertEqual(len(jugadores), 1)
        self.assertEqual(jugadores[0]['alias'], codigo)
        self.assertEqual(jugadores[0]['chef_code'], codigo)

        html = res.content.decode('utf-8')
        # Aparece una vez en la tabla desktop y una vez en la ficha móvil, nunca como subtítulo repetido.
        self.assertEqual(html.count(f'>{codigo}<'), 2)
        self.assertNotIn(f'<span class="chef-id-sub">{codigo}</span>', html)

        ficha = self.client.get(f'/panel/jugador/{sin_alias.pk}/')
        self.assertEqual(ficha.status_code, 200)
        self.assertNotContains(ficha, f'<span class="chef-id-sub">{codigo}</span>')
