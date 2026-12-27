from django.contrib import admin

from .models import Match, MatchPlayer


class MatchPlayerInline(admin.TabularInline):
    model = MatchPlayer
    extra = 0
    raw_id_fields = ('user',)


@admin.register(Match)
class MatchAdmin(admin.ModelAdmin):
    list_display = ('id', 'mode', 'ended_at', 'fight')
    list_filter = ('mode', 'fight')
    inlines = [MatchPlayerInline]
