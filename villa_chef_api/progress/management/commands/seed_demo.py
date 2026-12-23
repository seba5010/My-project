"""Comando de gestión: seed_demo.

Crea datos de demostración para poblar el ranking público de Villa del Chef:

* 5 usuarios con alias Chef-XXXX y progreso distinto (nivel, reputación, día, personaje).
* Varias elecciones de personaje para poblar el ranking de personajes más elegidos.

Uso:

    python manage.py seed_demo

Todos los datos son solo de demostración y se marcan claramente como tales.
"""

from django.contrib.auth import get_user_model
from django.core.management.base import BaseCommand
from django.utils import timezone

from progress.models import Progress

DEMO_USERS = [
    ('chef_ana', 7, 450, 60, 14, 'alex'),
    ('chef_bruno', 5, 300, 40, 9, 'zack'),
    ('chef_clara', 9, 800, 90, 18, 'alex'),
    ('chef_diego', 3, 100, 15, 4, 'maria'),
    ('chef_elena', 6, 500, 55, 11, 'zack'),
]


class Command(BaseCommand):
    help = 'Crea usuarios y registros de progreso de demostración.'

    def handle(self, *args, **options):  # noqa: ARG002
        User = get_user_model()
        now = timezone.now()
        created = 0
        for username, level, xp, reputation, day, character_id in DEMO_USERS:
            user, was_created = User.objects.get_or_create(
                username=username,
                defaults={'password': 'demo1234'},
            )
            if was_created:
                user.set_password('demo1234')
                user.save()
                created += 1
            Progress.objects.create(
                user=user,
                level=level,
                xp=xp,
                reputation=reputation,
                day=day,
                character_id=character_id,
                reached_at=now,
            )
        self.stdout.write(
            self.style.SUCCESS(
                'Demo seed completo: {} usuario(s) nuevo(s), {} registro(s) de progreso.'.format(
                    created, len(DEMO_USERS)
                )
            )
        )
