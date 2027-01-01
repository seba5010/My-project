from django.urls import path

from .views import (
    BlockDeleteView,
    BlocksView,
    FriendDetailView,
    FriendsView,
    MeView,
    MessagesReadView,
    MessagesView,
    RecentView,
    ReportsView,
    RequestAcceptView,
    RequestDeleteView,
    RequestsView,
    TransferReceiveView,
    TransfersView,
)

urlpatterns = [
    path('me', MeView.as_view(), name='social-me'),
    path('friends', FriendsView.as_view(), name='social-friends'),
    path('friends/<int:user_id>', FriendDetailView.as_view(), name='social-friend-detail'),
    path('requests', RequestsView.as_view(), name='social-requests'),
    path('requests/<int:req_id>/accept', RequestAcceptView.as_view(), name='social-request-accept'),
    path('requests/<int:req_id>', RequestDeleteView.as_view(), name='social-request-delete'),
    path('recent', RecentView.as_view(), name='social-recent'),
    path('blocks', BlocksView.as_view(), name='social-blocks'),
    path('blocks/<int:user_id>', BlockDeleteView.as_view(), name='social-block-delete'),
    path('messages/<int:user_id>', MessagesView.as_view(), name='social-messages'),
    path('messages/<int:user_id>/read', MessagesReadView.as_view(), name='social-messages-read'),
    path('reports', ReportsView.as_view(), name='social-reports'),
    path('transfers', TransfersView.as_view(), name='social-transfers'),
    path('transfers/<int:transfer_id>/receive', TransferReceiveView.as_view(), name='social-transfer-receive'),
]
