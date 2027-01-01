from rest_framework.permissions import AllowAny
from rest_framework.response import Response
from rest_framework.views import APIView

from .models import RemoteConfig


class ConfigView(APIView):
    """GET config: flags remotos sin autenticación."""
    permission_classes = [AllowAny]

    def get(self, request):
        config = RemoteConfig.load()
        return Response({
            'vs_mode_enabled': config.vs_mode_enabled,
            'ciudad_activa': config.ciudad_activa,
            'maintenance_message': config.maintenance_message,
            'min_client_version': config.min_client_version,
        })
