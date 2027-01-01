"""Serializadores de salida para la API social (contratos exactos de SOCIAL.md)."""


def serialize_message(msg):
    return {
        'id': msg.pk,
        'from': msg.from_user_id,
        'to': msg.to_user_id,
        'text': msg.text,
        'created_at': msg.created_at.isoformat(),
        'read': msg.read_at is not None,
        'client_id': msg.client_id,
    }


def serialize_profile(
    profile,
    *,
    level=1,
    wins=0,
    losses=0,
    online=False,
    unread=0,
    last_message=None,
    include_private=False,
):
    data = {
        'user_id': profile.user_id,
        'name': profile.name,
        'character_id': profile.character_id,
        'level': level,
        'wins': wins,
        'losses': losses,
        'online': online,
        'unread': unread,
        'last_message': serialize_message(last_message) if last_message is not None else None,
    }
    if include_private:
        data['code'] = profile.code
        data['accept_requests'] = profile.accept_requests
    return data


def serialize_transferencia(transferencia, from_name='', to_name=''):
    return {
        'id': transferencia.pk,
        'from_user_id': transferencia.from_user_id,
        'to_user_id': transferencia.to_user_id,
        'from_name': from_name or f'Chef-{transferencia.from_user_id:04d}',
        'to_name': to_name or f'Chef-{transferencia.to_user_id:04d}',
        'amount': transferencia.amount,
        'estado': transferencia.estado,
        'client_id': transferencia.client_id,
        'created_at': transferencia.created_at.isoformat(),
        'resolved_at': transferencia.resolved_at.isoformat() if transferencia.resolved_at is not None else None,
    }


def serialize_request(friend_request, other_profile, other_user_id):
    return {
        'id': friend_request.pk,
        'user_id': other_user_id,
        'name': other_profile.name if other_profile is not None else f'Chef-{other_user_id:04d}',
        'character_id': other_profile.character_id if other_profile is not None else '',
        'created_at': friend_request.created_at.isoformat(),
    }
