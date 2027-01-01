"""Admin de Django: errores ordenados por repeticiones, con filtros y búsqueda."""

from django.contrib import admin

from .models import ErrorReport, MusicaEscuchada, TelemetryEvent


@admin.register(ErrorReport)
class ErrorReportAdmin(admin.ModelAdmin):
    list_display = (
        'short_fingerprint',
        'short_message',
        'scene',
        'platform',
        'client_version',
        'device_model',
        'count',
        'equipos',
        'estado',
        'first_seen',
        'last_seen',
    )
    list_filter = ('estado', 'platform', 'client_version', 'scene', 'device_model')
    search_fields = (
        'message', 'stack', 'fingerprint', 'scene', 'device_model', 'client_version',
    )
    ordering = ('-count', '-last_seen')
    date_hierarchy = 'last_seen'
    readonly_fields = ('fingerprint', 'count', 'equipos', 'first_seen', 'last_seen')
    list_per_page = 50

    @admin.display(description='Huella')
    def short_fingerprint(self, obj):
        return obj.fingerprint[:12]

    @admin.display(description='Mensaje')
    def short_message(self, obj):
        return obj.message[:120]


@admin.register(TelemetryEvent)
class TelemetryEventAdmin(admin.ModelAdmin):
    list_display = (
        'name', 'session_id', 'platform', 'client_version', 'ts', 'received_at',
    )
    list_filter = ('name', 'platform', 'client_version')
    search_fields = ('name', 'session_id')
    date_hierarchy = 'ts'
    ordering = ('-ts',)
    readonly_fields = ('received_at',)


@admin.register(MusicaEscuchada)
class MusicaEscuchadaAdmin(admin.ModelAdmin):
    list_display = ('title', 'artist', 'genre', 'escuchas', 'first_seen', 'last_seen')
    list_filter = ('genre',)
    search_fields = ('title', 'artist', 'genre')
    ordering = ('-escuchas', '-last_seen')
    readonly_fields = ('title_norm', 'artist_norm', 'genre_norm', 'first_seen', 'last_seen')
