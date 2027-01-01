from django.core.management.base import BaseCommand

from telemetry.limpieza import DIAS_APARICIONES, limpiar_apariciones


class Command(BaseCommand):
    help = 'Borra las apariciones de errores con más de {} días.'.format(DIAS_APARICIONES)

    def handle(self, *args, **options):
        self.stdout.write('Apariciones borradas: {}'.format(limpiar_apariciones()))
