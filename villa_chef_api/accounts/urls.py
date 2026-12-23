from django.urls import path
from rest_framework_simplejwt.views import TokenRefreshView

from .views import GoogleAuthView, GuestAuthView, RefreshAuthThrottle

urlpatterns = [
    path('auth/guest', GuestAuthView.as_view(), name='auth-guest'),
    path('auth/google', GoogleAuthView.as_view(), name='auth-google'),
    path(
        'auth/refresh',
        TokenRefreshView.as_view(throttle_classes=[RefreshAuthThrottle]),
        name='token-refresh',
    ),
]
