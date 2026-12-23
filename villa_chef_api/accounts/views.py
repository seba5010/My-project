import os

from django.contrib.auth.models import User
from google.auth.transport.requests import Request
from google.oauth2.id_token import verify_oauth2_token
from rest_framework import status
from rest_framework.permissions import AllowAny
from rest_framework.response import Response
from rest_framework.throttling import AnonRateThrottle
from rest_framework.views import APIView
from rest_framework_simplejwt.tokens import RefreshToken

from .models import Device, Player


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
        device_id = request.data.get('device_id')
        if not device_id:
            return Response(
                {'error': {'code': 'device_id_requerido', 'detail': 'Falta device_id'}},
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
        device_id = request.data.get('device_id')
        if not id_token or not device_id:
            return Response(
                {'error': {'code': 'campos_requeridos', 'detail': 'Faltan id_token o device_id'}},
                status=status.HTTP_400_BAD_REQUEST,
            )
        try:
            token_info = verify_oauth2_token(
                id_token, Request(), audience=_google_client_ids() or None
            )
        except Exception:
            return Response(
                {'error': {'code': 'id_token_invalido', 'detail': 'No se pudo verificar el id_token'}},
                status=status.HTTP_401_UNAUTHORIZED,
            )
        sub = token_info.get('sub')
        if not sub:
            return Response(
                {'error': {'code': 'id_token_invalido', 'detail': 'id_token sin sub'}},
                status=status.HTTP_401_UNAUTHORIZED,
            )
        user = _get_or_create_guest(device_id)
        player = user.player
        player.google_sub = sub
        player.save(update_fields=['google_sub', 'last_seen_at'])
        Device.objects.get_or_create(player=player, device_id=device_id, defaults={})
        return Response(_tokens_for_user(user), status=status.HTTP_200_OK)
