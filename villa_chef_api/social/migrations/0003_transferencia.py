# Generated for transferencias de plata del juego entre amigos.

import django.db.models.deletion
from django.conf import settings
from django.db import migrations, models


class Migration(migrations.Migration):

    dependencies = [
        ('social', '0002_encuentro'),
        migrations.swappable_dependency(settings.AUTH_USER_MODEL),
    ]

    operations = [
        migrations.CreateModel(
            name='Transferencia',
            fields=[
                ('id', models.BigAutoField(auto_created=True, primary_key=True, serialize=False, verbose_name='ID')),
                ('amount', models.PositiveIntegerField()),
                ('client_id', models.CharField(max_length=64)),
                ('estado', models.CharField(choices=[('pendiente', 'Pendiente'), ('recibida', 'Recibida'), ('devuelta', 'Devuelta')], default='pendiente', max_length=16)),
                ('created_at', models.DateTimeField(auto_now_add=True)),
                ('resolved_at', models.DateTimeField(blank=True, null=True)),
                ('from_user', models.ForeignKey(on_delete=django.db.models.deletion.CASCADE, related_name='transfers_sent', to=settings.AUTH_USER_MODEL)),
                ('to_user', models.ForeignKey(on_delete=django.db.models.deletion.CASCADE, related_name='transfers_received', to=settings.AUTH_USER_MODEL)),
            ],
            options={
                'verbose_name': 'transferencia',
                'verbose_name_plural': 'transferencias',
                'ordering': ['-created_at', '-id'],
                'indexes': [
                    models.Index(fields=['from_user', '-created_at'], name='social_transfer_sent_idx'),
                    models.Index(fields=['to_user', 'estado', '-id'], name='social_transfer_inbox_idx'),
                ],
                'constraints': [models.UniqueConstraint(fields=('from_user', 'client_id'), name='social_unique_transfer_client_id')],
            },
        ),
    ]
