from django.db import migrations, models


class Migration(migrations.Migration):

    initial = True

    dependencies = []

    operations = [
        migrations.CreateModel(
            name='Descarga',
            fields=[
                ('id', models.BigAutoField(auto_created=True, primary_key=True, serialize=False, verbose_name='ID')),
                ('plataforma', models.CharField(choices=[('pc', 'PC'), ('android', 'Android'), ('iphone', 'iPhone')], max_length=20, unique=True)),
                ('version', models.CharField(blank=True, default='', max_length=40)),
                ('archivo', models.FileField(blank=True, null=True, upload_to='descargas/')),
                ('tamano_bytes', models.PositiveBigIntegerField(default=0)),
                ('actualizado_en', models.DateTimeField(blank=True, null=True)),
            ],
            options={
                'verbose_name': 'descarga',
                'verbose_name_plural': 'descargas',
            },
        ),
    ]
