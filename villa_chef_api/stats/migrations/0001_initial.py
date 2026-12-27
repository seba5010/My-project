import django.db.models.deletion
from django.conf import settings
from django.db import migrations, models


class Migration(migrations.Migration):

    initial = True

    dependencies = [
        migrations.swappable_dependency(settings.AUTH_USER_MODEL),
    ]

    operations = [
        migrations.CreateModel(
            name='PlayerStats',
            fields=[
                ('id', models.BigAutoField(auto_created=True, primary_key=True, serialize=False, verbose_name='ID')),
                ('play_seconds', models.PositiveBigIntegerField(default=0)),
                ('money_earned', models.PositiveBigIntegerField(default=0)),
                ('money_spent', models.PositiveBigIntegerField(default=0)),
                ('money_now', models.PositiveBigIntegerField(default=0)),
                ('level', models.PositiveIntegerField(default=1)),
                ('xp', models.PositiveBigIntegerField(default=0)),
                ('day', models.PositiveIntegerField(default=1)),
                ('customers_served', models.PositiveIntegerField(default=0)),
                ('dishes_cooked', models.PositiveIntegerField(default=0)),
                ('vs_cpu_wins', models.PositiveIntegerField(default=0)),
                ('vs_cpu_losses', models.PositiveIntegerField(default=0)),
                ('vs_cpu_draws', models.PositiveIntegerField(default=0)),
                ('character_id', models.CharField(blank=True, default='', max_length=64)),
                ('client_version', models.CharField(blank=True, default='', max_length=32)),
                ('platform', models.CharField(blank=True, default='', max_length=32)),
                ('last_session_id', models.CharField(blank=True, default='', max_length=128)),
                ('last_report_at', models.DateTimeField(blank=True, db_index=True, null=True)),
                ('created_at', models.DateTimeField(auto_now_add=True)),
                ('user', models.OneToOneField(on_delete=django.db.models.deletion.CASCADE, related_name='stats', to=settings.AUTH_USER_MODEL)),
            ],
            options={
                'verbose_name': 'estadística de jugador',
                'verbose_name_plural': 'estadísticas de jugadores',
            },
        ),
        migrations.CreateModel(
            name='DailyActivity',
            fields=[
                ('id', models.BigAutoField(auto_created=True, primary_key=True, serialize=False, verbose_name='ID')),
                ('date', models.DateField(db_index=True)),
                ('play_seconds', models.PositiveBigIntegerField(default=0)),
                ('money_earned', models.PositiveBigIntegerField(default=0)),
                ('money_spent', models.PositiveBigIntegerField(default=0)),
                ('sessions', models.PositiveIntegerField(default=0)),
                ('user', models.ForeignKey(on_delete=django.db.models.deletion.CASCADE, related_name='daily_activities', to=settings.AUTH_USER_MODEL)),
            ],
            options={
                'verbose_name': 'actividad diaria',
                'verbose_name_plural': 'actividades diarias',
                'ordering': ['-date', '-id'],
                'constraints': [
                    models.UniqueConstraint(fields=('user', 'date'), name='stats_actividad_unica_por_dia'),
                ],
            },
        ),
    ]
