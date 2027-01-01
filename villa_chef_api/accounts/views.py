import hashlib
import os
import re

from django.conf import settings
from django.contrib.auth.models import User
from django.contrib.auth.password_validation import validate_password
from django.core.cache import cache
from django.core.exceptions import ValidationError
from django.db import IntegrityError
from google.auth.transport.requests import Request
from google.oauth2.id_token import verify_oauth2_token
from rest_framework import status
from rest_framework.permissions import AllowAny, IsAuthenticated
from rest_framework.response import Response
from rest_framework.throttling import AnonRateThrottle
from rest_framework.views import APIView
from rest_framework_simplejwt.tokens import RefreshToken

from .models import Device, Player

GOOGLE_ISSUERS = ('accounts.google.com', 'https://accounts.google.com')
MAX_DEVICE_ID_LENGTH = 128


def _validar_device_id(raw):
    if not isinstance(raw, str):
        return None
    limpio = raw.strip()
    min_len = getattr(settings, 'DEVICE_ID_MIN_LENGTH', 16)
    if not (min_len <= len(limpio) <= MAX_DEVICE_ID_LENGTH):
        return None
    if any(c.isspace() or ord(c) < 32 for c in limpio):
        return None
    return limpio


def _google_client_ids():
    """Client IDs de Google permitidos (variable de entorno, lista separada por comas)."""
    raw = os.environ.get('GOOGLE_CLIENT_IDS', '')
    return [cid.strip() for cid in raw.split(',') if cid.strip()]


def _tokens_for_user(user):
    refresh = RefreshToken.for_user(user)
    return {
        'access': str(refresh.access_token),
        'refresh': str(refresh),
    }


def _get_or_create_guest(device_id):
    """Crea o recupera el usuario invitado asociado a un device_id."""
    username = f'guest:{device_id}'
    user, created = User.objects.get_or_create(
        username=username,
        defaults={'is_active': True},
    )
    if created:
        user.set_unusable_password()
        user.save()
    Player.objects.get_or_create(user=user)
    Device.objects.get_or_create(player=user.player, device_id=device_id, defaults={})
    return user


class GuestAuthThrottle(AnonRateThrottle):
    """Límite estricto para creación de invitados (previene abuso de cuentas/anónimos)."""
    rate = '30/min'


class GoogleAuthThrottle(AnonRateThrottle):
    """Límite estricto para autenticación con Google (previene fuerza bruta de id_token)."""
    rate = '30/min'


class RefreshAuthThrottle(AnonRateThrottle):
    """Límite para refresh de tokens (previene abuso de tokens de actualización)."""
    rate = '100/min'


class GuestAuthView(APIView):
    """POST auth/guest: {device_id} -> crea o recupera el invitado y devuelve access + refresh."""
    permission_classes = [AllowAny]
    throttle_classes = [GuestAuthThrottle]

    def post(self, request):
        raw = request.data.get('device_id')
        if not raw:
            return Response(
                {'error': {'code': 'device_id_requerido', 'detail': 'Falta device_id'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        device_id = _validar_device_id(raw)
        if device_id is None:
            return Response(
                {'error': {'code': 'device_id_invalido', 'detail': 'device_id demasiado corto o inválido'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        user = _get_or_create_guest(device_id)
        return Response(_tokens_for_user(user), status=status.HTTP_200_OK)


class GoogleAuthView(APIView):
    """POST auth/google: {id_token, device_id} -> verifica el id_token de Google,
    vincula al invitado del mismo device_id y devuelve access + refresh."""
    permission_classes = [AllowAny]
    throttle_classes = [GoogleAuthThrottle]

    def post(self, request):
        id_token = request.data.get('id_token')
        raw_device_id = request.data.get('device_id')
        if not id_token or not raw_device_id:
            return Response(
                {'error': {'code': 'campos_requeridos', 'detail': 'Faltan id_token o device_id'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        client_ids = _google_client_ids()
        if not client_ids and not settings.DEBUG:
            return Response(
                {'error': {'code': 'id_token_invalido', 'detail': 'GOOGLE_CLIENT_IDS no configurado'}},
                status=status.HTTP_401_UNAUTHORIZED,
            )
        try:
            token_info = verify_oauth2_token(
                id_token, Request(), audience=client_ids or None
            )
        except Exception:
            return Response(
                {'error': {'code': 'id_token_invalido', 'detail': 'No se pudo verificar el id_token'}},
                status=status.HTTP_401_UNAUTHORIZED,
            )
        if token_info.get('iss') not in GOOGLE_ISSUERS:
            return Response(
                {'error': {'code': 'id_token_invalido', 'detail': 'Emisor del id_token inválido'}},
                status=status.HTTP_401_UNAUTHORIZED,
            )
        sub = token_info.get('sub')
        if not sub:
            return Response(
                {'error': {'code': 'id_token_invalido', 'detail': 'id_token sin sub'}},
                status=status.HTTP_401_UNAUTHORIZED,
            )
        device_id = _validar_device_id(raw_device_id)
        if device_id is None:
            return Response(
                {'error': {'code': 'device_id_invalido', 'detail': 'device_id demasiado corto o inválido'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        existing = Player.objects.select_related('user').filter(google_sub=sub).first()
        if existing is not None:
            if not Device.objects.filter(device_id=device_id).exclude(player=existing).exists():
                Device.objects.get_or_create(player=existing, device_id=device_id, defaults={})
            return Response(_tokens_for_user(existing.user), status=status.HTTP_200_OK)

        user = _get_or_create_guest(device_id)
        player = user.player
        if player.google_sub and player.google_sub != sub:
            return Response(
                {'error': {'code': 'cuenta_ya_vinculada', 'detail': 'Este dispositivo ya está vinculado a otra cuenta de Google'}},
                status=status.HTTP_409_CONFLICT,
            )
        player.google_sub = sub
        try:
            player.save(update_fields=['google_sub', 'last_seen_at'])
        except IntegrityError:
            return Response(
                {'error': {'code': 'cuenta_ya_vinculada', 'detail': 'No se pudo vincular la cuenta de Google'}},
                status=status.HTTP_409_CONFLICT,
            )
        Device.objects.get_or_create(player=player, device_id=device_id, defaults={})
        return Response(_tokens_for_user(user), status=status.HTTP_200_OK)


class EmailAuthThrottle(AnonRateThrottle):
    """Límite estricto para ingreso con correo (previene probar contraseñas)."""
    rate = '10/min'


class EmailAuthView(APIView):
    """POST auth/email: {email, password, device_id, crear} -> entra o crea cuenta de correo."""

    permission_classes = [AllowAny]
    authentication_classes = []  # con token de invitado también cuenta el límite por IP
    throttle_classes = [EmailAuthThrottle]

    def post(self, request):
        raw_email = request.data.get('email')
        raw_password = request.data.get('password')
        if not isinstance(raw_email, str) or not isinstance(raw_password, str):
            return Response(
                {'error': {'code': 'datos_invalidos', 'detail': 'Correo y clave deben ser texto'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        email = raw_email.strip().lower()
        password = raw_password
        if len(email) > 254 or not re.fullmatch(r'[^@\s]+@[^@\s]+\.[^@\s]+', email):
            return Response(
                {'error': {'code': 'correo_invalido', 'detail': 'Escribe un correo válido'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        if len(password) < 8:
            return Response(
                {'error': {'code': 'clave_corta', 'detail': 'La contraseña debe tener 8 o más caracteres'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        if len(password) > 128:
            return Response(
                {'error': {'code': 'clave_invalida', 'detail': 'La contraseña es demasiado larga'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        device_id = _validar_device_id(request.data.get('device_id'))
        if device_id is None:
            return Response(
                {'error': {'code': 'device_id_invalido', 'detail': 'device_id demasiado corto o inválido'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        crear = request.data.get('crear') is True

        username = 'correo:' + hashlib.sha256(email.encode('utf-8')).hexdigest()[:32]
        fail_key = 'emailauth:fail:' + hashlib.sha256(email.encode('utf-8')).hexdigest()
        fails = cache.get(fail_key, 0)
        if isinstance(fails, int) and fails >= 10:
            return Response(
                {'error': {'code': 'demasiados_intentos', 'detail': 'Demasiados intentos. Espera un rato e inténtalo de nuevo.'}},
                status=status.HTTP_429_TOO_MANY_REQUESTS,
            )

        user = User.objects.filter(username=username).first()
        if user is not None:
            if crear:
                return Response(
                    {'error': {'code': 'cuenta_ya_existe', 'detail': 'Esta cuenta ya existe. Usa Entrar.'}},
                    status=status.HTTP_409_CONFLICT,
                )
            bloqueado = (not user.is_active) or user.is_staff or user.is_superuser
            if bloqueado or not user.check_password(password):
                cache.set(fail_key, (fails if isinstance(fails, int) else 0) + 1, 15 * 60)
                return Response(
                    {'error': {'code': 'credenciales_invalidas', 'detail': 'Correo o contraseña incorrectos'}},
                    status=status.HTTP_401_UNAUTHORIZED,
                )
        else:
            if not crear:
                return Response(
                    {'error': {'code': 'cuenta_no_existe', 'detail': 'No existe una cuenta con este correo. Usa Crear cuenta.'}},
                    status=status.HTTP_404_NOT_FOUND,
                )
            try:
                validate_password(password)
            except ValidationError:
                return Response(
                    {'error': {'code': 'clave_debil', 'detail': 'Esa clave no es segura. Prueba con una más larga.'}},
                    status=status.HTTP_400_BAD_REQUEST,
                )
            try:
                user = User.objects.create_user(username=username, email=email, password=password)
            except IntegrityError:
                return Response(
                    {'error': {'code': 'cuenta_ya_existe', 'detail': 'Esta cuenta ya existe. Usa Entrar.'}},
                    status=status.HTTP_409_CONFLICT,
                )

        Player.objects.get_or_create(user=user)
        Device.objects.get_or_create(player=user.player, device_id=device_id, defaults={})
        return Response(_tokens_for_user(user), status=status.HTTP_200_OK)


class AccountView(APIView):
    """DELETE account: borra la cuenta con sus partidas guardadas, progreso y resultados.

    Lo exigen Google Play y App Store. Los eventos y errores de telemetría quedan, sin dueño.
    """
    permission_classes = [IsAuthenticated]

    def delete(self, request):
        request.user.delete()
        return Response(status=status.HTTP_204_NO_CONTENT)
