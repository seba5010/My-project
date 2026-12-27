from django.urls import path

from .views import StatsReportView

urlpatterns = [
    path('stats', StatsReportView.as_view(), name='stats-report'),
    path('stats/', StatsReportView.as_view(), name='stats-report-slash'),
]
