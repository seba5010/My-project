from django.urls import path

from . import views

app_name = 'panel'

urlpatterns = [
    path('', views.resumen, name='resumen'),
    path('entrar/', views.entrar, name='entrar'),
    path('salir/', views.salir, name='salir'),
    path('datos/', views.datos, name='datos'),
    path('jugador/<int:user_id>/', views.jugador, name='jugador'),
]
