from django.urls import path

from .consumers import RankingConsumer

websocket_urlpatterns = [
    path('ws/ranking/', RankingConsumer.as_asgi()),
]
