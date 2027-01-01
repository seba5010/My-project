"""Registro agregado de música escuchada (solo referencia, sin datos personales).

El cliente envía únicamente título, artista y género de la pista que suena,
y solo cuando el jugador activó la opción "Compartir lo que escucho".
No se aceptan archivos, rutas, cuentas ni identificadores.
"""

from datetime import timedelta

from django.core.cache import cache
from django.db import transaction
from django.db.models import F
from django.utils import timezone
from rest_framework import serializers, status
from rest_framework.permissions import AllowAny
from rest_framework.response import Response
from rest_framework.throttling import AnonRateThrottle, UserRateThrottle
from rest_framework.views import APIView

from .models import MusicaEscuchada, _normalizar_texto_musica

MAX_ITEMS = 10
DIAS_RETENCION = 90
MAX_CANCIONES = 20_000


class MusicaEscuchadaThrottle(AnonRateThrottle):
    rate = '20/min'


class MusicaEscuchadaUserThrottle(UserRateThrottle):
    scope = 'telemetry_music'
    rate = '20/min'


class MusicaEscuchadaInputSerializer(serializers.Serializer):
    title = serializers.CharField(max_length=200, trim_whitespace=True)
    artist = serializers.CharField(max_length=200, required=False, allow_blank=True, default='', trim_whitespace=True)
    genre = serializers.CharField(max_length=80, required=False, allow_blank=True, default='', trim_whitespace=True)

    def validate_title(self, value):
        limpio = ' '.join((value or '').split()).strip()
        if not limpio:
            raise serializers.ValidationError('El título no puede estar vacío.')
        return limpio

    def validate_artist(self, value):
        return ' '.join((value or '').split()).strip()

    def validate_genre(self, value):
        return ' '.join((value or '').split()).strip()


def limpiar_musica_escuchada(ahora=None):
    limite = (ahora or timezone.now()) - timedelta(days=DIAS_RETENCION)
    borradas, _ = MusicaEscuchada.objects.filter(last_seen__lt=limite).delete()
    return borradas


def _extraer_items(data):
    if isinstance(data, dict) and 'items' in data:
        items = data['items']
    elif isinstance(data, list):
        items = data
    elif isinstance(data, dict):
        items = [data]
    else:
        return None, Response(
            {'error': 'invalid_payload', 'detail': 'El cuerpo debe ser un objeto o una lista.'},
            status=status.HTTP_400_BAD_REQUEST,
        )
    if not isinstance(items, list):
        return None, Response(
            {'error': 'invalid_payload', 'detail': '"items" debe ser una lista.'},
            status=status.HTTP_400_BAD_REQUEST,
        )
    if len(items) > MAX_ITEMS:
        return None, Response(
            {'error': 'batch_too_large', 'detail': f'Máximo {MAX_ITEMS} elementos por envío.'},
            status=status.HTTP_400_BAD_REQUEST,
        )
    return items, None


class MusicaEscuchadaView(APIView):
    """POST /api/v1/telemetry/music - registro anónimo de música escuchada (opt-in)."""

    permission_classes = [AllowAny]
    throttle_classes = [MusicaEscuchadaThrottle, MusicaEscuchadaUserThrottle]

    def post(self, request, *args, **kwargs):
        items, error = _extraer_items(request.data)
        if error is not None:
            return error

        serializer = MusicaEscuchadaInputSerializer(data=items, many=True)
        if not serializer.is_valid():
            return Response(
                {'error': 'validation_error', 'detail': serializer.errors},
                status=status.HTTP_400_BAD_REQUEST,
            )

        ahora = timezone.now()
        aceptados = 0
        lleno = MusicaEscuchada.objects.count() >= MAX_CANCIONES
        with transaction.atomic():
            for item in serializer.validated_data:
                title = item['title']
                artist = item.get('artist', '')
                genre = item.get('genre', '')
                title_norm = _normalizar_texto_musica(title, 200)
                artist_norm = _normalizar_texto_musica(artist, 200)
                genre_norm = _normalizar_texto_musica(genre, 80)
                if not title_norm:
                    continue
                if lleno and not MusicaEscuchada.objects.filter(
                    title_norm=title_norm, artist_norm=artist_norm, genre_norm=genre_norm,
                ).exists():
                    continue
                obj, created = MusicaEscuchada.objects.select_for_update().get_or_create(
                    title_norm=title_norm,
                    artist_norm=artist_norm,
                    genre_norm=genre_norm,
                    defaults={
                        'title': title,
                        'artist': artist,
                        'genre': genre,
                        'escuchas': 1,
                        'first_seen': ahora,
                        'last_seen': ahora,
                    },
                )
                if not created:
                    MusicaEscuchada.objects.filter(pk=obj.pk).update(
                        escuchas=F('escuchas') + 1,
                        last_seen=ahora,
                        title=title,
                        artist=artist,
                        genre=genre,
                    )
                aceptados += 1
            if cache.add('telemetry_musica_limpieza', 1, timeout=24 * 60 * 60):
                limpiar_musica_escuchada(ahora)

        return Response({'accepted': aceptados}, status=status.HTTP_201_CREATED)
