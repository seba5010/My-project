import django.utils.timezone
from django.db import migrations, models


class Migration(migrations.Migration):

    dependencies = [
        ('telemetry', '0002_errorreport_equipos_errorreport_estado_and_more'),
    ]

    operations = [
        migrations.CreateModel(
            name='MusicaEscuchada',
            fields=[
                ('id', models.BigAutoField(auto_created=True, primary_key=True, serialize=False, verbose_name='ID')),
                ('title', models.CharField(max_length=200)),
                ('artist', models.CharField(blank=True, default='', max_length=200)),
                ('genre', models.CharField(blank=True, default='', max_length=80)),
                ('title_norm', models.CharField(db_index=True, max_length=200)),
                ('artist_norm', models.CharField(blank=True, db_index=True, default='', max_length=200)),
                ('genre_norm', models.CharField(blank=True, db_index=True, default='', max_length=80)),
                ('escuchas', models.PositiveIntegerField(default=1)),
                ('first_seen', models.DateTimeField(default=django.utils.timezone.now)),
                ('last_seen', models.DateTimeField(db_index=True, default=django.utils.timezone.now)),
            ],
            options={
                'ordering': ('-escuchas', '-last_seen'),
                'constraints': [models.UniqueConstraint(fields=('title_norm', 'artist_norm', 'genre_norm'), name='musica_escuchada_unica')],
            },
        ),
    ]
