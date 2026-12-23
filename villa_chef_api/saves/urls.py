from django.urls import path

from . import views

urlpatterns = [
    path('save', views.SaveDetailView.as_view(), name='saves.detail'),
    path('save/meta', views.SaveMetaView.as_view(), name='saves.meta'),
    path('save/history', views.SaveHistoryView.as_view(), name='saves.history'),
]
