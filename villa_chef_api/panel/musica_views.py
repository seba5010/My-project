"""Panel de música escuchada por jugadores (referencia agregada, opt-in)."""

import csv

from django.db.models import Count, Sum
from django.http import HttpResponse
from django.shortcuts import render
from django.utils import timezone

from telemetry.models import MusicaEscuchada
from telemetry.musica_referencia import limpiar_musica_escuchada

from .views import formato_fecha_corta_hora_chile, panel_admin_required

LIMITE_TABLA = 100


def celda_segura(texto):
    """Los textos vienen de los jugadores: que Excel no los tome como fórmulas."""
    texto = str(texto or '')
    return "'" + texto if texto[:1] in ('=', '+', '-', '@', '\t', '\r') else texto


def _fila(item):
    return {
        'title': item.title,
        'artist': item.artist or 'Artista desconocido',
        'genre': item.genre or 'Sin género',
        'escuchas': item.escuchas,
        'ultima': formato_fecha_corta_hora_chile(item.last_seen),
    }


@panel_admin_required
def musica(request):
    # Limpieza suave al entrar (también se hace al recibir datos).
    limpiar_musica_escuchada(timezone.now())

    canciones = list(MusicaEscuchada.objects.order_by('-escuchas', '-last_seen')[:LIMITE_TABLA])
    artistas = list(
        MusicaEscuchada.objects.exclude(artist_norm='')
        .values('artist')
        .annotate(escuchas=Sum('escuchas'), canciones=Count('id'))
        .order_by('-escuchas', '-canciones')[:LIMITE_TABLA]
    )
    generos = list(
        MusicaEscuchada.objects.exclude(genre_norm='')
        .values('genre')
        .annotate(escuchas=Sum('escuchas'), canciones=Count('id'))
        .order_by('-escuchas', '-canciones')[:LIMITE_TABLA]
    )
    total_registros = MusicaEscuchada.objects.count()
    total_escuchas = MusicaEscuchada.objects.aggregate(total=Sum('escuchas'))['total'] or 0

    return render(request, 'panel/musica.html', {
        'canciones': [_fila(c) for c in canciones],
        'artistas': artistas,
        'generos': generos,
        'total_registros': total_registros,
        'total_escuchas': total_escuchas,
    })


@panel_admin_required
def musica_descargar(request):
    limpiar_musica_escuchada(timezone.now())
    respuesta = HttpResponse(content_type='text/csv; charset=utf-8')
    respuesta['Content-Disposition'] = 'attachment; filename="musica_escuchada.csv"'
    respuesta['X-Content-Type-Options'] = 'nosniff'
    # BOM para que Excel abra bien los acentos.
    respuesta.write('\ufeff')
    writer = csv.writer(respuesta)
    writer.writerow(['Título', 'Artista', 'Género', 'Escuchas', 'Primera vez', 'Última vez'])
    for item in MusicaEscuchada.objects.order_by('-escuchas', '-last_seen'):
        writer.writerow([
            celda_segura(item.title),
            celda_segura(item.artist),
            celda_segura(item.genre),
            item.escuchas,
            formato_fecha_corta_hora_chile(item.first_seen),
            formato_fecha_corta_hora_chile(item.last_seen),
        ])
    return respuesta
