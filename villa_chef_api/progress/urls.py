"""Rutas públicas del app progress (el proyecto las incluye bajo /api/v1/).

Quedan expuestas bajo ``/api/v1/public/``:

* ``public/leaderboard``
* ``public/characters``
* ``public/summary``
"""

from django.urls import path

from .views import CharactersView, LeaderboardView, ProgressLevelView, SummaryView

urlpatterns = [
    path('progress/level', ProgressLevelView.as_view(), name='progress-level'),
    path('public/leaderboard', LeaderboardView.as_view(), name='public-leaderboard'),
    path('public/leaderboard/', LeaderboardView.as_view(), name='public-leaderboard-slash'),
    path('public/characters', CharactersView.as_view(), name='public-characters'),
    path('public/characters/', CharactersView.as_view(), name='public-characters-slash'),
    path('public/summary', SummaryView.as_view(), name='public-summary'),
    path('public/summary/', SummaryView.as_view(), name='public-summary-slash'),
]
