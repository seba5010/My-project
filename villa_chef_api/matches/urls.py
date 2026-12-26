from django.urls import path

from .views import MyMatchesView, VsLeaderboardView

urlpatterns = [
    path('public/vs-leaderboard', VsLeaderboardView.as_view(), name='vs-leaderboard'),
    path('matches/me', MyMatchesView.as_view(), name='my-matches'),
]
