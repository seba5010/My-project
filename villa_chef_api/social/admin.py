from django.contrib import admin

from .models import Report


@admin.register(Report)
class ReportAdmin(admin.ModelAdmin):
    """Panel de moderación; los mensajes privados no se registran aparte."""

    list_display = ('id', 'reason', 'reporter_id', 'reported_id', 'message_id', 'created_at')
    list_filter = ('reason', 'created_at')
    search_fields = ('text', 'message_text')
    readonly_fields = (
        'reporter',
        'reported',
        'reason',
        'message',
        'message_text',
        'text',
        'created_at',
    )
    ordering = ('-created_at', '-id')
