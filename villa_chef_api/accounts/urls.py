from django.urls import path
from rest_framework_simplejwt.views import TokenRefreshView

from .views import AccountView, GoogleAuthView, GuestAuthView, RefreshAuthThrottle

urlpatterns = [
    path('account', AccountView.as_view(), name='account'),
    path('auth/guest', GuestAuthView.as_view(), name='auth-guest'),
    path('auth/google', GoogleAuthView.as_view(), name='auth-google'),
    path(
        'auth/refresh',
        TokenRefreshView.as_view(throttle_classes=[RefreshAuthThrottle]),
        name='token-refresh',
    ),
]
