from django.contrib import admin

from .models import SaveRevision


@admin.register(SaveRevision)
class SaveRevisionAdmin(admin.ModelAdmin):
    list_display = (
        'user',
        'revision',
        'save_version',
        'level',
        'day',
        'size_bytes',
        'created_at',
    )
    list_filter = ('save_version', 'created_at')
    search_fields = ('user__username',)
    ordering = ('-created_at',)
    readonly_fields = ('created_at',)

    @admin.display(description='size')
    def size_bytes(self, obj) -> int:
        return obj.size_bytes
