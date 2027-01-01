"""Vistas HTTP de la app social. Toda la lógica vive en ``services.py``."""

from django.db import DataError
from rest_framework import status
from rest_framework.permissions import IsAuthenticated
from rest_framework.response import Response
from rest_framework.throttling import UserRateThrottle
from rest_framework.views import APIView

from . import services
from .services import SocialError


class FriendRequestThrottle(UserRateThrottle):
    scope = 'social_requests'
    rate = '20/hour'


class MessageThrottle(UserRateThrottle):
    scope = 'social_messages'
    rate = '30/min'


class ReportThrottle(UserRateThrottle):
    scope = 'social_reports'
    rate = '10/hour'


class TransferThrottle(UserRateThrottle):
    scope = 'social_transfers'
    rate = '120/hour'


def _handle(fn, *args, ok_status=status.HTTP_200_OK, **kwargs):
    try:
        data = fn(*args, **kwargs)
    except SocialError as exc:
        return Response({'error': exc.code, 'detail': exc.detail}, status=exc.http_status)
    except (OverflowError, DataError):  # un id que no cabe en la base de datos
        return Response({'error': 'numero_invalido', 'detail': 'Ese número no es válido.'}, status=status.HTTP_400_BAD_REQUEST)
    if ok_status == status.HTTP_204_NO_CONTENT:
        return Response(status=status.HTTP_204_NO_CONTENT)
    return Response(data, status=ok_status)


class MeView(APIView):
    permission_classes = [IsAuthenticated]

    def get(self, request):
        return _handle(services.get_me, request.user)

    def patch(self, request):
        return _handle(services.update_me, request.user, request.data)


class FriendsView(APIView):
    permission_classes = [IsAuthenticated]

    def get(self, request):
        return _handle(services.get_friends_overview, request.user)


class FriendDetailView(APIView):
    permission_classes = [IsAuthenticated]

    def delete(self, request, user_id):
        return _handle(services.remove_friend, request.user, user_id, ok_status=status.HTTP_204_NO_CONTENT)


class RequestsView(APIView):
    permission_classes = [IsAuthenticated]
    throttle_classes = [FriendRequestThrottle]

    def post(self, request):
        data = request.data if hasattr(request.data, 'get') else {}
        return _handle(
            services.send_friend_request,
            request.user,
            data.get('code'),
            user_id=data.get('user_id'),
            ok_status=status.HTTP_201_CREATED,
        )


class RequestAcceptView(APIView):
    permission_classes = [IsAuthenticated]

    def post(self, request, req_id):
        return _handle(services.accept_friend_request, request.user, req_id)


class RequestDeleteView(APIView):
    permission_classes = [IsAuthenticated]

    def delete(self, request, req_id):
        return _handle(services.delete_friend_request, request.user, req_id, ok_status=status.HTTP_204_NO_CONTENT)


class RecentView(APIView):
    permission_classes = [IsAuthenticated]

    def get(self, request):
        return _handle(services.get_recent, request.user)


class BlocksView(APIView):
    permission_classes = [IsAuthenticated]

    def get(self, request):
        return _handle(services.list_blocks, request.user)

    def post(self, request):
        target_id = request.data.get('user_id') if isinstance(request.data, dict) else None
        return _handle(services.block_user, request.user, target_id, ok_status=status.HTTP_204_NO_CONTENT)


class BlockDeleteView(APIView):
    permission_classes = [IsAuthenticated]

    def delete(self, request, user_id):
        return _handle(services.unblock_user, request.user, user_id, ok_status=status.HTTP_204_NO_CONTENT)


class MessagesView(APIView):
    permission_classes = [IsAuthenticated]

    def get_throttles(self):
        if self.request.method == 'POST':
            return [MessageThrottle()]
        return []

    def get(self, request, user_id):
        return _handle(
            services.get_messages,
            request.user,
            user_id,
            before_raw=request.query_params.get('before'),
        )

    def post(self, request, user_id):
        return _handle(
            services.send_message,
            request.user,
            user_id,
            request.data,
            ok_status=status.HTTP_201_CREATED,
        )


class MessagesReadView(APIView):
    permission_classes = [IsAuthenticated]

    def post(self, request, user_id):
        return _handle(
            services.mark_read,
            request.user,
            user_id,
            request.data,
            ok_status=status.HTTP_204_NO_CONTENT,
        )


class TransfersView(APIView):
    permission_classes = [IsAuthenticated]
    throttle_classes = [TransferThrottle]

    def get(self, request):
        return _handle(services.list_transfers, request.user)

    def post(self, request):
        data = request.data if hasattr(request.data, 'get') else {}
        return _handle(
            services.send_transfer,
            request.user,
            data,
            ok_status=status.HTTP_201_CREATED,
        )


class TransferReceiveView(APIView):
    permission_classes = [IsAuthenticated]
    throttle_classes = [TransferThrottle]

    def post(self, request, transfer_id):
        data = request.data if isinstance(request.data, dict) else {}
        return _handle(services.receive_transfer, request.user, transfer_id, data)


class ReportsView(APIView):
    permission_classes = [IsAuthenticated]
    throttle_classes = [ReportThrottle]

    def post(self, request):
        return _handle(
            services.create_report,
            request.user,
            request.data,
            ok_status=status.HTTP_201_CREATED,
        )
