"""Admin de Django para los modelos del progreso."""

from django.contrib import admin

from .models import Progress


@admin.register(Progress)
class ProgressAdmin(admin.ModelAdmin):
    list_display = ('user', 'level', 'xp', 'reputation', 'day', 'character_id', 'reached_at')
    list_filter = ('level', 'day', 'character_id')
    search_fields = ('user__username', 'character_id')
    ordering = ('-reached_at', '-id')
    raw_id_fields = ('user',)
