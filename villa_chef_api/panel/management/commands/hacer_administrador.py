from django.contrib.auth import get_user_model
from django.contrib.auth.models import Group
from django.core.management.base import BaseCommand, CommandError


class Command(BaseCommand):
    help = 'Marca a un usuario existente como staff y lo agrega al grupo Administradores.'

    def add_arguments(self, parser):
        parser.add_argument('nombre', type=str, help='Nombre de usuario (username) existente.')

    def handle(self, *args, **options):
        nombre = options['nombre']
        User = get_user_model()
        user = User.objects.filter(username=nombre).first()
        if user is None:
            raise CommandError(f'No existe ningún usuario con el nombre "{nombre}".')

        if not user.is_staff:
            user.is_staff = True
            user.save(update_fields=['is_staff'])

        grupo, _ = Group.objects.get_or_create(name='Administradores')
        user.groups.add(grupo)
        self.stdout.write(
            self.style.SUCCESS(f'Usuario "{nombre}" habilitado como administrador.')
        )
