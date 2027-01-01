from django.urls import path

from . import panel_views as views

app_name = 'contenido'

urlpatterns = [
    path('', views.inicio, name='inicio'),
    path('interruptores/', views.interruptores, name='interruptores'),
    path('historial/', views.historial, name='historial'),
    path('<str:tipo>/nuevo/', views.editar, name='nuevo'),
    path('<str:tipo>/<int:pk>/', views.ver, name='ver'),
    path('<str:tipo>/<int:pk>/editar/', views.editar, name='editar'),
    path('<str:tipo>/<int:pk>/publicar/', views.cambiar_estado, {'accion': 'publicar'}, name='publicar'),
    path('<str:tipo>/<int:pk>/retirar/', views.cambiar_estado, {'accion': 'retirar'}, name='retirar'),
]
