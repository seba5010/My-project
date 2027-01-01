"""
URL configuration for villa_chef_api project.

The `urlpatterns` list routes URLs to views. For more information please see:
    https://docs.djangoproject.com/en/5.2/topics/http/urls/
Examples:
Function views
    1. Add an import:  from my_app import views
    2. Add a URL to urlpatterns:  path('', views.home, name='home')
Class-based views
    1. Add an import:  from other_app.views import Home
    2. Add a URL to urlpatterns:  path('', Home.as_view(), name='home')
Including another URLconf
    1. Import the include() function: from django.urls import include, path
    2. Add a URL to urlpatterns:  path('blog/', include('blog.urls'))
"""
from django.conf import settings
from django.conf.urls.static import static
from django.contrib import admin
from django.urls import include, path, re_path
from django.views.static import serve

urlpatterns = [
    path('admin/', admin.site.urls),
    path('api/v1/', include('accounts.urls')),
    path('api/v1/', include('remote_config.urls')),
    path('api/v1/', include('saves.urls')),
    path('api/v1/', include('telemetry.urls')),
    path('api/v1/', include('progress.urls')),
    path('api/v1/', include('matches.urls')),
    path('api/v1/', include('stats.urls')),
    path('api/v1/', include('contenido.urls')),
    path('api/v1/social/', include('social.urls')),
    path('panel/', include('panel.urls')),
    path('', include('web.urls')),
]

# Solo en desarrollo: static() no agrega nada con DEBUG=False.
urlpatterns += static(settings.MEDIA_URL, document_root=settings.MEDIA_ROOT)

if settings.SERVIR_ARCHIVOS and not settings.DEBUG:
    urlpatterns += [
        re_path(r'^static/(?P<path>.*)$', serve, {'document_root': settings.STATIC_ROOT}),
        re_path(r'^media/(?P<path>.*)$', serve, {'document_root': settings.MEDIA_ROOT}),
    ]
