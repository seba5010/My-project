from django.db import migrations, models


class Migration(migrations.Migration):
    dependencies = [('remote_config', '0002_remoteconfig_ciudad_activa_and_more')]
    operations = [migrations.AddField(model_name='remoteconfig', name='ciudad_en_linea',
                                      field=models.BooleanField(default=True))]
