from django.db import migrations, models


class Migration(migrations.Migration):

    dependencies = [
        ('stats', '0001_initial'),
    ]

    operations = [
        migrations.AddField(
            model_name='playerstats',
            name='helper_character_id',
            field=models.CharField(blank=True, default='', max_length=64),
        ),
        migrations.AddField(
            model_name='playerstats',
            name='chef_outfit',
            field=models.CharField(blank=True, default='', max_length=16),
        ),
    ]
