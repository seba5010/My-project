from django.urls import include, path

from . import errores_views, musica_views, rendimiento_views, views

app_name = 'panel'

urlpatterns = [
    path('', views.resumen, name='resumen'),
    path('entrar/', views.entrar, name='entrar'),
    path('salir/', views.salir, name='salir'),
    path('datos/', views.datos, name='datos'),
    path('jugador/<int:user_id>/', views.jugador, name='jugador'),
    path('descargas/', views.descargas, name='descargas'),
    path('errores/', errores_views.lista, name='errores'),
    path('errores/descargar/', errores_views.descargar, name='errores_descargar'),
    path('errores/<int:error_id>/', errores_views.detalle, name='error'),
    path('errores/<int:error_id>/cambiar/', errores_views.cambiar, name='error_cambiar'),
    path('musica/', musica_views.musica, name='musica'),
    path('musica/descargar/', musica_views.musica_descargar, name='musica_descargar'),
    path('rendimiento/', rendimiento_views.rendimiento, name='rendimiento'),
    path('rendimiento/datos/', rendimiento_views.rendimiento_datos, name='rendimiento_datos'),
    path('contenido/', include('contenido.panel_urls')),
]
