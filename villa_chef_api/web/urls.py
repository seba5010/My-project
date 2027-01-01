from django.urls import path
from django.views.generic import RedirectView

from . import views

app_name = 'web'

urlpatterns = [
    path('', views.index, name='index'),
    path('personajes/', views.personajes, name='personajes'),
    path('descargar/<str:plataforma>/', views.descargar, name='descargar'),
    path('favicon.ico', RedirectView.as_view(url='/static/panel/favicon.svg', permanent=False), name='favicon'),
]
