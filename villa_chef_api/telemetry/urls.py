"""Rutas relativas de telemetry (el proyecto las incluye bajo /api/v1/)."""

from django.urls import path

from .views import TelemetryErrorsView, TelemetryEventsView

urlpatterns = [
    path('telemetry/events', TelemetryEventsView.as_view(), name='telemetry-events'),
    path('telemetry/events/', TelemetryEventsView.as_view(), name='telemetry-events-slash'),
    path('telemetry/errors', TelemetryErrorsView.as_view(), name='telemetry-errors'),
    path('telemetry/errors/', TelemetryErrorsView.as_view(), name='telemetry-errors-slash'),
]
