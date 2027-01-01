"""Vistas del panel privado de administración (/panel/)."""

from datetime import timedelta
from functools import wraps
import hashlib
import os
import re
from urllib.parse import quote
from zoneinfo import ZoneInfo

from django.conf import settings
from django.contrib.auth import authenticate, get_user_model, login, logout
from django.core.cache import cache
from django.core.paginator import Paginator
from django.db.models import Count, F, Prefetch, Q, Sum, Value
from django.db.models.functions import Coalesce
from django.http import JsonResponse
from django.shortcuts import get_object_or_404, redirect, render
from django.urls import reverse
from django.utils import timezone
from django.utils.http import url_has_allowed_host_and_scheme
from django.views.decorators.http import require_POST

from matches.models import Match, MatchPlayer
from progress.models import Progress
from stats.models import DailyActivity, PlayerStats
from web.models import Descarga

CHILE_TZ = ZoneInfo('America/Santiago')
MAX_INTENTOS_LOGIN = 5
MAX_INTENTOS_LOGIN_IP = 20
MAX_INTENTOS_LOGIN_USUARIO = 30
VENTANA_LOGIN_SEGUNDOS = 15 * 60
POR_PAGINA = 50

MODOS_PARTIDA = {
    'completo': 'Duelo completo',
    'conecta3': 'Solo conecta 3',
    'pelea': 'Pura pelea',
}

SORT_COLUMNS = {
    'alias': 'display_name_val',
    'level': 'level_val',
    'day': 'day_val',
    'play_seconds': 'play_seconds_val',
    'money_earned': 'money_earned_val',
    'money_spent': 'money_spent_val',
    'money_now': 'money_now_val',
    'vs_wins': 'vs_wins_val',
    'vs_losses': 'vs_losses_val',
    'vs_draws': 'vs_draws_val',
    'vs_cpu_wins': 'vs_cpu_wins_val',
    'vs_cpu_losses': 'vs_cpu_losses_val',
    'vs_cpu_draws': 'vs_cpu_draws_val',
    'last_report_at': 'last_report_at_val',
}


def es_administrador(user):
    """Solo usuarios activos que sean superusuario o staff en el grupo Administradores."""
    if not user or not user.is_authenticated or not user.is_active:
        return False
    if user.is_superuser:
        return True
    return user.is_staff and user.groups.filter(name='Administradores').exists()


def _aplicar_cabeceras_panel(response):
    response['Cache-Control'] = 'no-store'
    response['X-Robots-Tag'] = 'noindex'
    return response


def panel_admin_required(view_func):
    @wraps(view_func)
    def _wrapped(request, *args, **kwargs):
        if not request.user.is_authenticated:
            login_url = reverse('panel:entrar')
            resp = redirect(f'{login_url}?next={quote(request.get_full_path())}')
            return _aplicar_cabeceras_panel(resp)
        if not es_administrador(request.user):
            resp = render(
                request,
                'panel/prohibido.html',
                {'mensaje': 'No tienes permisos de administrador para ver este panel.'},
                status=403,
            )
            return _aplicar_cabeceras_panel(resp)
        resp = view_func(request, *args, **kwargs)
        return _aplicar_cabeceras_panel(resp)

    return _wrapped


def _ip_cliente(request):
    proxies = max(0, int(getattr(settings, 'PANEL_PROXIES_CONFIABLES', 0) or 0))
    remote_addr = (request.META.get('REMOTE_ADDR') or '0.0.0.0').strip() or '0.0.0.0'
    if proxies <= 0:
        return remote_addr
    xff = request.META.get('HTTP_X_FORWARDED_FOR', '')
    partes = [p.strip() for p in xff.split(',') if p.strip()]
    if len(partes) >= proxies:
        return partes[-proxies]
    return remote_addr


def _clave_intentos(ip, username):
    raw = f'{ip}|{(username or "").strip().lower()}'
    return 'panel_login_fail:' + hashlib.sha256(raw.encode('utf-8')).hexdigest()


def _clave_intentos_ip(ip):
    return 'panel_login_fail_ip:' + hashlib.sha256(ip.encode('utf-8')).hexdigest()


def _clave_intentos_usuario(username):
    raw = (username or '').strip().lower()
    return 'panel_login_fail_user:' + hashlib.sha256(raw.encode('utf-8')).hexdigest()


def _incrementar_fallo(clave):
    if not cache.add(clave, 1, timeout=VENTANA_LOGIN_SEGUNDOS):
        try:
            return cache.incr(clave)
        except ValueError:
            if not cache.add(clave, 1, timeout=VENTANA_LOGIN_SEGUNDOS):
                return cache.incr(clave)
    return 1


def formato_pesos(valor):
    return '$ ' + f'{int(valor or 0):,}'.replace(',', '.')


def formato_pesos_corto(valor):
    n = int(valor or 0)
    if abs(n) >= 1_000_000:
        txt = f'{n / 1_000_000:.1f}'.rstrip('0').rstrip('.').replace('.', ',')
        return f'$ {txt} M'
    if abs(n) >= 1_000:
        txt = f'{n / 1_000:.1f}'.rstrip('0').rstrip('.').replace('.', ',')
        return f'$ {txt} mil'
    return f'$ {n}'


def formato_tiempo(segundos):
    total = max(0, int(segundos or 0))
    horas = total // 3600
    minutos = (total % 3600) // 60
    if horas > 0:
        return f'{horas} h {minutos} min'
    return f'{minutos} min'


def formato_fecha_chile(dt):
    if dt is None:
        return '—'
    return dt.astimezone(CHILE_TZ).strftime('%d/%m')


def formato_hora_chile(dt):
    if dt is None:
        return '—'
    return dt.astimezone(CHILE_TZ).strftime('%H:%M:%S')


def formato_fecha_hora_chile(dt):
    if dt is None:
        return 'Sin actividad registrada'
    return dt.astimezone(CHILE_TZ).strftime('%d/%m/%Y %H:%M:%S')


def formato_fecha_corta_hora_chile(dt):
    if dt is None:
        return '—'
    return dt.astimezone(CHILE_TZ).strftime('%d/%m %H:%M')


def codigo_chef(user_id):
    return f'Chef-{user_id:04d}'


def alias_jugador(user_id, display_name):
    nombre = (display_name or '').strip()
    return nombre if nombre else codigo_chef(user_id)


def formato_estado(last_report_at, ahora):
    if last_report_at is None:
        return 'Sin actividad', False
    diff = max(0, int((ahora - last_report_at).total_seconds()))
    if diff <= 300:
        return 'Jugando ahora', True
    if diff < 3600:
        return f'Hace {max(1, diff // 60)} min', False
    if diff < 86400:
        return f'Hace {diff // 3600} h', False
    return f'Hace {diff // 86400} d', False


def entrar(request):
    if es_administrador(request.user):
        return _aplicar_cabeceras_panel(redirect('panel:resumen'))

    next_url = request.POST.get('next') or request.GET.get('next') or ''
    if not url_has_allowed_host_and_scheme(next_url, allowed_hosts={request.get_host()}):
        next_url = ''

    error = ''
    status_code = 200
    username = ''

    if request.method == 'POST':
        username = (request.POST.get('username') or '').strip()
        password = request.POST.get('password') or ''
        ip = _ip_cliente(request)
        clave_par = _clave_intentos(ip, username)
        clave_ip = _clave_intentos_ip(ip)
        clave_user = _clave_intentos_usuario(username) if username else None

        bloqueado = (
            cache.get(clave_par, 0) >= MAX_INTENTOS_LOGIN
            or cache.get(clave_ip, 0) >= MAX_INTENTOS_LOGIN_IP
            or (clave_user is not None and cache.get(clave_user, 0) >= MAX_INTENTOS_LOGIN_USUARIO)
        )

        if bloqueado:
            error = 'Demasiados intentos fallidos. Espera 15 minutos antes de volver a intentar.'
            status_code = 429
        else:
            user = authenticate(request, username=username, password=password)
            if user is not None and es_administrador(user):
                cache.delete(clave_par)
                if clave_user is not None:
                    cache.delete(clave_user)
                login(request, user)
                destino = next_url or reverse('panel:resumen')
                return _aplicar_cabeceras_panel(redirect(destino))
            _incrementar_fallo(clave_par)
            _incrementar_fallo(clave_ip)
            if clave_user is not None:
                _incrementar_fallo(clave_user)
            error = 'Credenciales inválidas o usuario sin permisos de administrador.'
            status_code = 401

    resp = render(
        request,
        'panel/entrar.html',
        {'error': error, 'next': next_url, 'username': username},
        status=status_code,
    )
    return _aplicar_cabeceras_panel(resp)


@require_POST
def salir(request):
    logout(request)
    return _aplicar_cabeceras_panel(redirect('panel:entrar'))


def _construir_tarjetas(ahora, hoy_chile):
    User = get_user_model()
    hace_5_min = ahora - timedelta(minutes=5)
    hace_7_dias = hoy_chile - timedelta(days=6)

    totales_stats = PlayerStats.objects.aggregate(
        tiempo=Sum('play_seconds'),
        ganada=Sum('money_earned'),
        gastada=Sum('money_spent'),
    )
    vs_total = Match.objects.count()
    peleas = Match.objects.filter(fight=True).count()
    vs_ganadas = MatchPlayer.objects.filter(won=True).count()
    vs_perdidas = MatchPlayer.objects.filter(won=False, draw=False).count()
    vs_empatadas = Match.objects.filter(players__draw=True).distinct().count()

    return {
        'chefs_registrados': User.objects.count(),
        'jugando_ahora': PlayerStats.objects.filter(last_report_at__gte=hace_5_min).count(),
        'activos_hoy': DailyActivity.objects.filter(date=hoy_chile).values('user_id').distinct().count(),
        'activos_7d': DailyActivity.objects.filter(date__gte=hace_7_dias).values('user_id').distinct().count(),
        'tiempo_total_seg': totales_stats['tiempo'] or 0,
        'tiempo_total_fmt': formato_tiempo(totales_stats['tiempo'] or 0),
        'plata_ganada': totales_stats['ganada'] or 0,
        'plata_ganada_fmt': formato_pesos(totales_stats['ganada'] or 0),
        'plata_gastada': totales_stats['gastada'] or 0,
        'plata_gastada_fmt': formato_pesos(totales_stats['gastada'] or 0),
        'peleas': peleas,
        'vs_total': vs_total,
        'vs_ganadas': vs_ganadas,
        'vs_perdidas': vs_perdidas,
        'vs_empatadas': vs_empatadas,
    }


def _construir_metricas_personajes():
    """Métricas de personajes para panel/página de personajes."""
    top_jugador = (
        PlayerStats.objects.exclude(character_id='')
        .values('character_id')
        .annotate(total=Count('id'))
        .order_by('-total', 'character_id')
        .first()
    )
    top_ayudante = (
        PlayerStats.objects.exclude(helper_character_id='')
        .values('helper_character_id')
        .annotate(total=Count('id'))
        .order_by('-total', 'helper_character_id')
        .first()
    )
    outfit_rows = PlayerStats.objects.exclude(chef_outfit='').values('chef_outfit').annotate(total=Count('id'))
    outfit_map = {row['chef_outfit']: row['total'] for row in outfit_rows}

    def _top_con_uniforme(uniforme):
        fila = (
            PlayerStats.objects.filter(chef_outfit=uniforme)
            .exclude(character_id='')
            .values('character_id')
            .annotate(total=Count('id'))
            .order_by('-total', 'character_id')
            .first()
        )
        return (fila['character_id'], fila['total']) if fila else ('', 0)

    top_negro_id, top_negro_total = _top_con_uniforme('ChefBlack')
    top_blanco_id, top_blanco_total = _top_con_uniforme('ChefWhite')
    return {
        'top_jugador_id': top_jugador['character_id'] if top_jugador else '',
        'top_jugador_total': top_jugador['total'] if top_jugador else 0,
        'top_ayudante_id': top_ayudante['helper_character_id'] if top_ayudante else '',
        'top_ayudante_total': top_ayudante['total'] if top_ayudante else 0,
        'uniforme_negro': outfit_map.get('ChefBlack', 0),
        'uniforme_blanco': outfit_map.get('ChefWhite', 0),
        'top_negro_id': top_negro_id,
        'top_negro_total': top_negro_total,
        'top_blanco_id': top_blanco_id,
        'top_blanco_total': top_blanco_total,
    }


def _construir_serie_14_dias(hoy_chile):
    inicio = hoy_chile - timedelta(days=13)
    filas = (
        DailyActivity.objects.filter(date__gte=inicio, date__lte=hoy_chile)
        .values('date')
        .annotate(
            activos=Count('user_id', distinct=True),
            ganada=Sum('money_earned'),
            gastada=Sum('money_spent'),
        )
    )
    por_fecha = {f['date']: f for f in filas}

    dias = []
    for i in range(14):
        fecha = inicio + timedelta(days=i)
        dato = por_fecha.get(fecha) or {}
        ganada = int(dato.get('ganada') or 0)
        gastada = int(dato.get('gastada') or 0)
        activos = int(dato.get('activos') or 0)
        dias.append({
            'fecha': fecha.strftime('%d/%m'),
            'fecha_iso': fecha.isoformat(),
            'activos': activos,
            'ganada': ganada,
            'gastada': gastada,
            'ganada_fmt': formato_pesos(ganada),
            'gastada_fmt': formato_pesos(gastada),
        })

    # Coordenadas SVG (viewBox 560 x 200)
    max_activos = max([d['activos'] for d in dias] + [0])
    max_plata = max([max(d['ganada'], d['gastada']) for d in dias] + [0])
    escala_activos = max(max_activos, 2)
    escala_plata = max_plata if max_plata > 0 else 1000

    ancho = 560
    alto = 200
    pad_left = 100
    pad_right = 28
    pad_top = 18
    baseline_y = 164
    axis_y = 186
    label_x = 80
    bar_w = 22
    x_inicio = 85
    x_fin = ancho - pad_right + bar_w // 2 + 4
    util_w = ancho - pad_left - pad_right
    util_h = baseline_y - pad_top
    step_x = util_w / 13 if len(dias) > 1 else util_w

    fracs_activos = (1.0, 0.67, 0.33) if escala_activos >= 3 else (1.0, 0.5)
    guias_activos = [
        {
            'y': round(baseline_y - frac * util_h, 1),
            'y_text': round(baseline_y - frac * util_h + 4, 1),
            'label': str(round(escala_activos * frac)),
        }
        for frac in fracs_activos
    ]
    guias_plata = [
        {
            'y': round(baseline_y - frac * util_h, 1),
            'y_text': round(baseline_y - frac * util_h + 4, 1),
            'label': formato_pesos_corto(round(escala_plata * frac)),
        }
        for frac in (1.0, 0.67, 0.33)
    ]

    puntos_ganada = []
    puntos_gastada = []
    total_dias = len(dias)
    for idx, d in enumerate(dias):
        cx = pad_left + idx * step_x
        bar_h = round((d['activos'] / escala_activos) * util_h, 1)
        d['svg_cx'] = round(cx, 1)
        d['svg_bar_x'] = round(cx - bar_w / 2, 1)
        d['svg_bar_y'] = round(baseline_y - bar_h, 1)
        d['svg_bar_h'] = max(2.0 if d['activos'] > 0 else 0.0, bar_h)
        d['mostrar_fecha'] = (
            idx == 0
            or idx == total_dias - 1
            or (idx % 4 == 0 and idx <= total_dias - 3)
        )

        gy = round(baseline_y - (d['ganada'] / escala_plata) * util_h, 1)
        sy = round(baseline_y - (d['gastada'] / escala_plata) * util_h, 1)
        d['svg_gy'] = gy
        d['svg_sy'] = sy
        puntos_ganada.append(f'{round(cx, 1)},{gy}')
        puntos_gastada.append(f'{round(cx, 1)},{sy}')

    return {
        'dias': dias,
        'linea_ganada': ' '.join(puntos_ganada),
        'linea_gastada': ' '.join(puntos_gastada),
        'guias_activos': guias_activos,
        'guias_plata': guias_plata,
        'x_inicio': x_inicio,
        'x_fin': x_fin,
        'baseline_y': baseline_y,
        'zero_y_text': baseline_y + 4,
        'label_x': label_x,
        'axis_y': axis_y,
        'viewbox_h': alto,
    }


def _construir_tabla_jugadores(request, ahora):
    q = (request.GET.get('q') or '').strip()
    sort_param = request.GET.get('sort') or 'last_report_at'
    dir_param = request.GET.get('dir') or 'desc'
    page_param = request.GET.get('page') or '1'

    sort_field = SORT_COLUMNS.get(sort_param, 'last_report_at_val')
    if sort_param not in SORT_COLUMNS:
        sort_param = 'last_report_at'
    if dir_param not in ('asc', 'desc'):
        dir_param = 'desc'

    User = get_user_model()
    qs = User.objects.annotate(
        display_name_val=Coalesce('player__display_name', Value('')),
        level_val=Coalesce('stats__level', Value(0)),
        day_val=Coalesce('stats__day', Value(0)),
        play_seconds_val=Coalesce('stats__play_seconds', Value(0)),
        money_earned_val=Coalesce('stats__money_earned', Value(0)),
        money_spent_val=Coalesce('stats__money_spent', Value(0)),
        money_now_val=Coalesce('stats__money_now', Value(0)),
        vs_cpu_wins_val=Coalesce('stats__vs_cpu_wins', Value(0)),
        vs_cpu_losses_val=Coalesce('stats__vs_cpu_losses', Value(0)),
        vs_cpu_draws_val=Coalesce('stats__vs_cpu_draws', Value(0)),
        last_report_at_val=F('stats__last_report_at'),
        vs_wins_val=Count('match_results', filter=Q(match_results__won=True)),
        vs_losses_val=Count('match_results', filter=Q(match_results__won=False, match_results__draw=False)),
        vs_draws_val=Count('match_results', filter=Q(match_results__draw=True)),
    )

    if q:
        filtro = Q(player__display_name__icontains=q)
        m = re.fullmatch(r'(?:chef-)?0*(\d+)', q, flags=re.IGNORECASE)
        if m:
            filtro = filtro | Q(id=int(m.group(1)))
        qs = qs.filter(filtro)

    order_expr = f'-{sort_field}' if dir_param == 'desc' else sort_field
    qs = qs.order_by(order_expr, '-id').values(
        'id',
        'display_name_val',
        'level_val',
        'day_val',
        'play_seconds_val',
        'money_earned_val',
        'money_spent_val',
        'money_now_val',
        'vs_wins_val',
        'vs_losses_val',
        'vs_draws_val',
        'vs_cpu_wins_val',
        'vs_cpu_losses_val',
        'vs_cpu_draws_val',
        'last_report_at_val',
    )

    paginator = Paginator(qs, POR_PAGINA)
    page_obj = paginator.get_page(page_param)

    jugadores = []
    for row in page_obj.object_list:
        estado_txt, jugando = formato_estado(row['last_report_at_val'], ahora)
        jugadores.append({
            'id': row['id'],
            'chef_code': codigo_chef(row['id']),
            'alias': alias_jugador(row['id'], row['display_name_val']),
            'level': row['level_val'],
            'day': row['day_val'],
            'play_seconds': row['play_seconds_val'],
            'play_time_fmt': formato_tiempo(row['play_seconds_val']),
            'money_earned': row['money_earned_val'],
            'money_earned_fmt': formato_pesos(row['money_earned_val']),
            'money_spent': row['money_spent_val'],
            'money_spent_fmt': formato_pesos(row['money_spent_val']),
            'money_now': row['money_now_val'],
            'money_now_fmt': formato_pesos(row['money_now_val']),
            'vs_wins': row['vs_wins_val'],
            'vs_losses': row['vs_losses_val'],
            'vs_draws': row['vs_draws_val'],
            'vs_cpu_wins': row['vs_cpu_wins_val'],
            'vs_cpu_losses': row['vs_cpu_losses_val'],
            'vs_cpu_draws': row['vs_cpu_draws_val'],
            'last_activity_fmt': formato_fecha_chile(row['last_report_at_val']),
            'last_activity_full': formato_fecha_hora_chile(row['last_report_at_val']),
            'estado': estado_txt,
            'jugando': jugando,
            'url': reverse('panel:jugador', args=[row['id']]),
        })

    return {
        'jugadores': jugadores,
        'page': page_obj.number,
        'num_pages': paginator.num_pages,
        'total_count': paginator.count,
        'has_previous': page_obj.has_previous(),
        'has_next': page_obj.has_next(),
        'previous_page': page_obj.previous_page_number() if page_obj.has_previous() else 1,
        'next_page': page_obj.next_page_number() if page_obj.has_next() else paginator.num_pages,
        'q': q,
        'sort': sort_param,
        'dir': dir_param,
    }


@panel_admin_required
def resumen(request):
    ahora = timezone.now()
    hoy_chile = ahora.astimezone(CHILE_TZ).date()
    tarjetas = _construir_tarjetas(ahora, hoy_chile)
    serie = _construir_serie_14_dias(hoy_chile)
    tabla = _construir_tabla_jugadores(request, ahora)
    personajes = _construir_metricas_personajes()
    columnas_principales = [
        ('alias', 'Alias'),
        ('level', 'Nivel'),
        ('day', 'Día'),
        ('play_seconds', 'Tiempo'),
        ('money_earned', 'Ganada'),
        ('money_spent', 'Gastada'),
        ('money_now', 'Actual'),
    ]
    columnas_vs = [
        ('vs_wins', 'Ganadas'),
        ('vs_losses', 'Perdidas'),
        ('vs_draws', 'Empates'),
    ]
    columnas_cpu = [
        ('vs_cpu_wins', 'Ganadas'),
        ('vs_cpu_losses', 'Perdidas'),
        ('vs_cpu_draws', 'Empates'),
    ]
    sort_options = [
        ('last_report_at', 'Estado (actividad)'),
        ('alias', 'Alias'),
        ('level', 'Nivel'),
        ('day', 'Día'),
        ('play_seconds', 'Tiempo jugado'),
        ('money_earned', 'Plata ganada'),
        ('money_spent', 'Plata gastada'),
        ('money_now', 'Plata actual'),
        ('vs_wins', 'Contra personas · Ganadas'),
        ('vs_losses', 'Contra personas · Perdidas'),
        ('vs_draws', 'Contra personas · Empates'),
        ('vs_cpu_wins', 'Contra la máquina · Ganadas'),
        ('vs_cpu_losses', 'Contra la máquina · Perdidas'),
        ('vs_cpu_draws', 'Contra la máquina · Empates'),
    ]
    return render(
        request,
        'panel/resumen.html',
        {
            'tarjetas': tarjetas,
            'serie': serie,
            'tabla': tabla,
            'personajes': personajes,
            'columnas_principales': columnas_principales,
            'columnas_vs': columnas_vs,
            'columnas_cpu': columnas_cpu,
            'sort_options': sort_options,
            'actualizado_fmt': formato_hora_chile(ahora),
        },
    )


@panel_admin_required
def datos(request):
    ahora = timezone.now()
    hoy_chile = ahora.astimezone(CHILE_TZ).date()
    return JsonResponse({
        'actualizado': formato_hora_chile(ahora),
        'tarjetas': _construir_tarjetas(ahora, hoy_chile),
        'serie': _construir_serie_14_dias(hoy_chile),
        'tabla': _construir_tabla_jugadores(request, ahora),
        'personajes': _construir_metricas_personajes(),
    })


DESCARGA_EXTS = {
    Descarga.PLATAFORMA_PC: {'.zip', '.exe', '.msi'},
    Descarga.PLATAFORMA_ANDROID: {'.apk', '.aab'},
    Descarga.PLATAFORMA_IPHONE: set(),
}
DESCARGA_MAX_BYTES = 700 * 1024 * 1024


@panel_admin_required
def descargas(request):
    """Panel para subir versión y archivo de descarga por plataforma."""
    # Asegura filas por plataforma.
    existentes = {d.plataforma: d for d in Descarga.objects.all()}
    items = []
    for clave, nombre in Descarga.PLATAFORMAS:
        d = existentes.get(clave)
        if d is None:
            d = existentes[clave] = Descarga.objects.create(plataforma=clave)
        items.append(d)

    error = ''
    ok = ''
    if request.method == 'POST':
        plataforma = (request.POST.get('plataforma') or '').strip()
        version = (request.POST.get('version') or '').strip()[:40]
        archivo = request.FILES.get('archivo')
        target = existentes.get(plataforma)
        if target is None:
            error = 'Plataforma no válida.'
        elif plataforma == Descarga.PLATAFORMA_IPHONE:
            error = 'iPhone todavía no acepta archivo. Se publicará más adelante.'
        elif not archivo:
            error = 'Selecciona un archivo para subir.'
        else:
            ext = os.path.splitext(archivo.name)[1].lower()
            permitidas = DESCARGA_EXTS.get(plataforma, set())
            if ext not in permitidas:
                error = f'Extensión no permitida para {target.get_plataforma_display()}. Usa: {", ".join(sorted(permitidas))}.'
            elif archivo.size > DESCARGA_MAX_BYTES:
                error = 'El archivo es muy grande (máximo 700 MB).'
            elif not version:
                error = 'Ingresa la versión.'
            else:
                anterior = target.archivo.name if target.archivo else ''
                target.version = version
                target.archivo = archivo
                target.tamano_bytes = archivo.size
                target.actualizado_en = timezone.now()
                target.save()
                if anterior and anterior != target.archivo.name:
                    target.archivo.storage.delete(anterior)
                ok = f'Archivo de {target.get_plataforma_display()} actualizado.'

    # Refresca
    items = list(Descarga.objects.order_by('id'))
    # orden estable por plataforma conocida
    orden = {k: i for i, (k, _) in enumerate(Descarga.PLATAFORMAS)}
    items.sort(key=lambda d: orden.get(d.plataforma, 99))
    return render(request, 'panel/descargas.html', {
        'items': items,
        'error': error,
        'ok': ok,
        'max_mb': 700,
    })


@panel_admin_required
def jugador(request, user_id):
    User = get_user_model()
    usuario = get_object_or_404(User.objects.select_related('player', 'stats'), pk=user_id)
    ahora = timezone.now()
    hoy_chile = ahora.astimezone(CHILE_TZ).date()

    player = getattr(usuario, 'player', None)
    stats = getattr(usuario, 'stats', None)
    alias = alias_jugador(usuario.id, player.display_name if player else '')

    vs_record = MatchPlayer.objects.filter(user_id=usuario.id).aggregate(
        wins=Count('id', filter=Q(won=True)),
        losses=Count('id', filter=Q(won=False, draw=False)),
        draws=Count('id', filter=Q(draw=True)),
    )
    estado_txt, jugando = formato_estado(stats.last_report_at if stats else None, ahora)

    actividades_qs = DailyActivity.objects.filter(
        user_id=usuario.id,
        date__gte=hoy_chile - timedelta(days=29),
    ).order_by('-date')
    actividades = [
        {
            'fecha': a.date.strftime('%d/%m'),
            'tiempo_fmt': formato_tiempo(a.play_seconds),
            'ganada_fmt': formato_pesos(a.money_earned),
            'gastada_fmt': formato_pesos(a.money_spent),
            'sesiones': a.sessions,
        }
        for a in actividades_qs
    ]

    niveles_qs = Progress.objects.filter(user_id=usuario.id).order_by('-reached_at', '-id')[:30]
    niveles = [
        {
            'fecha': formato_fecha_chile(p.reached_at),
            'level': p.level,
            'xp': p.xp,
            'reputation': p.reputation,
            'day': p.day,
            'character_id': p.character_id or '—',
        }
        for p in niveles_qs
    ]

    partidas_qs = (
        MatchPlayer.objects.filter(user_id=usuario.id)
        .select_related('match')
        .prefetch_related(
            Prefetch(
                'match__players',
                queryset=MatchPlayer.objects.select_related('user__player'),
            )
        )
        .order_by('-match__ended_at', '-match_id')[:20]
    )
    partidas = []
    for mp in partidas_qs:
        rival_alias = '—'
        for otro in mp.match.players.all():
            if otro.user_id != usuario.id:
                otro_player = getattr(otro.user, 'player', None)
                rival_alias = alias_jugador(otro.user_id, otro_player.display_name if otro_player else '')
                break
        if mp.draw:
            resultado = 'Empate'
        elif mp.won:
            resultado = 'Ganó'
        else:
            resultado = 'Perdió'
        partidas.append({
            'fecha': formato_fecha_corta_hora_chile(mp.match.ended_at),
            'modo': MODOS_PARTIDA.get(mp.match.mode, mp.match.mode),
            'rival': rival_alias,
            'resultado': resultado,
            'desempate': 'Sí' if mp.match.fight else 'No',
            'ventas': formato_pesos(mp.sales),
        })

    resumen_jugador = {
        'id': usuario.id,
        'chef_code': codigo_chef(usuario.id),
        'alias': alias,
        'level': stats.level if stats else 1,
        'day': stats.day if stats else 1,
        'xp': stats.xp if stats else 0,
        'tiempo_fmt': formato_tiempo(stats.play_seconds if stats else 0),
        'ganada_fmt': formato_pesos(stats.money_earned if stats else 0),
        'gastada_fmt': formato_pesos(stats.money_spent if stats else 0),
        'actual_fmt': formato_pesos(stats.money_now if stats else 0),
        'customers_served': stats.customers_served if stats else 0,
        'dishes_cooked': stats.dishes_cooked if stats else 0,
        'vs_wins': vs_record['wins'] or 0,
        'vs_losses': vs_record['losses'] or 0,
        'vs_draws': vs_record['draws'] or 0,
        'vs_cpu_wins': stats.vs_cpu_wins if stats else 0,
        'vs_cpu_losses': stats.vs_cpu_losses if stats else 0,
        'vs_cpu_draws': stats.vs_cpu_draws if stats else 0,
        'character_id': (stats.character_id if stats and stats.character_id else '—'),
        'helper_character_id': (stats.helper_character_id if stats and stats.helper_character_id else '—'),
        'chef_outfit': (stats.chef_outfit if stats and stats.chef_outfit else '—'),
        'client_version': (stats.client_version if stats and stats.client_version else '—'),
        'platform': (stats.platform if stats and stats.platform else '—'),
        'estado': estado_txt,
        'jugando': jugando,
    }

    return render(
        request,
        'panel/jugador.html',
        {
            'j': resumen_jugador,
            'actividades': actividades,
            'niveles': niveles,
            'partidas': partidas,
        },
    )
