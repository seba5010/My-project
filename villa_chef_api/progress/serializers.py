"""Serializadores de salida para los endpoints públicos del progreso.

Solo se exponen campos seguros: alias ``Chef-XXXX``, niveles, puntuaciones,
días y personajes. Nunca se devuelven correos electrónicos.
"""

from rest_framework import serializers


class LeaderboardEntrySerializer(serializers.Serializer):
    position = serializers.IntegerField()
    alias = serializers.CharField()
    user_id = serializers.IntegerField()
    level = serializers.IntegerField()
    xp = serializers.IntegerField()
    reputation = serializers.IntegerField()
    day = serializers.IntegerField()
    character_id = serializers.CharField()
    reached_at = serializers.DateTimeField()


class CharacterRankingSerializer(serializers.Serializer):
    character_id = serializers.CharField()
    count = serializers.IntegerField()
    percentage = serializers.FloatField()


class SummarySerializer(serializers.Serializer):
    total_players = serializers.IntegerField()
    max_level = serializers.IntegerField()
    max_day = serializers.IntegerField()
    top_character_id = serializers.CharField()
    top_character_count = serializers.IntegerField()
