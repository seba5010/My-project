from django.contrib import admin

from .models import DailyActivity, PlayerStats


@admin.register(PlayerStats)
class PlayerStatsAdmin(admin.ModelAdmin):
    list_display = ('user', 'level', 'day', 'play_seconds', 'money_earned', 'last_report_at')
    search_fields = ('user__username', 'character_id')


@admin.register(DailyActivity)
class DailyActivityAdmin(admin.ModelAdmin):
    list_display = ('user', 'date', 'play_seconds', 'money_earned', 'money_spent', 'sessions')
    list_filter = ('date',)
