from django.db import migrations, models


class Migration(migrations.Migration):

    dependencies = [
        ('matches', '0001_initial'),
    ]

    operations = [
        migrations.AddField(
            model_name='match',
            name='mode',
            field=models.CharField(
                choices=[('completo', 'Completo'), ('conecta3', 'Conecta 3'), ('pelea', 'Pelea')],
                default='completo',
                max_length=16,
            ),
        ),
        migrations.AddField(
            model_name='matchplayer',
            name='draw',
            field=models.BooleanField(default=False),
        ),
    ]
