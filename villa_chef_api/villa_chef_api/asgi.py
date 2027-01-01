"""ASGI: HTTP (Django) + WebSocket (Channels) para el ranking y las partidas."""

import os

from django.core.asgi import get_asgi_application

os.environ.setdefault('DJANGO_SETTINGS_MODULE', 'villa_chef_api.settings')

django_asgi_app = get_asgi_application()

from channels.routing import ProtocolTypeRouter, URLRouter  # noqa: E402

from matches.routing import websocket_urlpatterns as partidas  # noqa: E402
from progress.routing import websocket_urlpatterns as ranking  # noqa: E402
from social.routing import websocket_urlpatterns as social  # noqa: E402

from django.urls import path
from ciudad.consumers import CiudadConsumer

ciudad = [path('ws/ciudad/', CiudadConsumer.as_asgi())]

application = ProtocolTypeRouter({
    'http': django_asgi_app,
    'websocket': URLRouter(ranking + partidas + social + ciudad),
})
