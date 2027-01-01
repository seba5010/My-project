from django.urls import path

from .views import ManifiestoView

urlpatterns = [
    path('contenido/manifiesto', ManifiestoView.as_view(), name='contenido-manifiesto'),
]
