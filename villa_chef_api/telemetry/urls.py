"""Rutas relativas de telemetry (el proyecto las incluye bajo /api/v1/)."""

from django.urls import path

from .musica_referencia import MusicaEscuchadaView
from .views import TelemetryErrorsView, TelemetryEventsView

urlpatterns = [
    path('telemetry/events', TelemetryEventsView.as_view(), name='telemetry-events'),
    path('telemetry/events/', TelemetryEventsView.as_view(), name='telemetry-events-slash'),
    path('telemetry/errors', TelemetryErrorsView.as_view(), name='telemetry-errors'),
    path('telemetry/errors/', TelemetryErrorsView.as_view(), name='telemetry-errors-slash'),
    path('telemetry/music', MusicaEscuchadaView.as_view(), name='telemetry-music'),
    path('telemetry/music/', MusicaEscuchadaView.as_view(), name='telemetry-music-slash'),
]
