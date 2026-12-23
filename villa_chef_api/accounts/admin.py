from django.contrib import admin

from .models import Device, Player

admin.site.register(Player)
admin.site.register(Device)
