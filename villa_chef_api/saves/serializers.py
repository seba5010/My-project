from rest_framework import serializers

from .models import SaveRevision


class RawJsonValueField(serializers.Field):
    """Acepta cualquier valor JSON (texto, número, booleano, lista u objeto)
    y lo devuelve exactamente con el mismo tipo, sin convertirlo a texto."""

    default_error_messages = {
        'invalid': 'Debe ser un valor JSON válido (texto, número, booleano, lista u objeto).',
    }

    def to_internal_value(self, data):
        if data is None or isinstance(data, (str, int, float, bool, dict, list)):
            return data
        self.fail('invalid')

    def to_representation(self, value):
        return value


class SaveUploadSerializer(serializers.Serializer):
    """Payload de subida de una nueva revisión (PUT y POST de `save`)."""

    base_revision = serializers.IntegerField(min_value=0)
    save_version = serializers.IntegerField()
    level = serializers.IntegerField()
    day = serializers.IntegerField()
    client_updated_at = RawJsonValueField(required=False, allow_null=True)
    data_gzip_b64 = serializers.CharField(allow_blank=False, max_length=3_000_000)


def build_meta(revision: SaveRevision | None) -> dict:
    """Metadatos de una revisión según el contrato.

    Si `revision` es None (aún no hay guardado) devuelve la forma de
    "revisión 0" para que el cliente pueda comparar sin manejar un 404.
    """
    if revision is None:
        return {
            'revision': 0,
            'save_version': None,
            'level': None,
            'day': None,
            'client_updated_at': None,
            'size': 0,
        }
    return {
        'revision': revision.revision,
        'save_version': revision.save_version,
        'level': revision.level,
        'day': revision.day,
        'client_updated_at': revision.client_updated_at,
        'size': revision.size_bytes,
    }
