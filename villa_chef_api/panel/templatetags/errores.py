from django import template

from telemetry.models import ErrorReport

register = template.Library()


@register.simple_tag
def errores_nuevos():
    return ErrorReport.objects.filter(estado=ErrorReport.NUEVO).count()
