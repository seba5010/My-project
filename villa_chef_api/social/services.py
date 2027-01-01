"""Lógica de negocio de la app social: perfiles, amistad, mensajes, bloqueos y reportes."""

from datetime import timedelta
import secrets
import unicodedata

from asgiref.sync import async_to_sync
from channels.layers import get_channel_layer
from django.contrib.auth import get_user_model
from django.core.exceptions import ObjectDoesNotExist
from django.db import IntegrityError, transaction
from django.db.models import Case, Count, F, IntegerField, Max, Q, Sum, When
from django.utils import timezone

from accounts.models import Player
from matches.models import MatchPlayer, record_for
from progress.models import Progress

from .models import Block, Encuentro, FriendRequest, Friendship, Message, Report, SocialProfile, Transferencia
from .serializers import serialize_message, serialize_profile, serialize_request, serialize_transferencia

CODE_ALPHABET = '23456789ABCDEFGHJKMNPQRSTUVWXYZ'
CODE_LENGTH = 8
NAME_MAX_LEN = 24
CHARACTER_ID_MAX_LEN = 64
MESSAGE_MAX_LEN = 500
CLIENT_ID_MAX_LEN = 64
MAX_FRIENDS = 200
MAX_OUTGOING_REQUESTS = 50
MESSAGES_PAGE_SIZE = 50
ENCOUNTER_DAYS = 30
RECENT_LIMIT = 20
VALID_REPORT_REASONS = frozenset(choice[0] for choice in Report.REASON_CHOICES)
# Transferencias de plata del juego entre amigos (nunca se compra con dinero real).
TRANSFER_MINIMO = 1000
TRANSFER_MAXIMO = 50000
TRANSFER_MAXIMO_DIA = 100000
TRANSFER_SALDO_MINIMO = 10000
TRANSFER_NIVEL_MINIMO = 5
TRANSFER_AMISTAD_DIAS = 1
TRANSFER_DEVOLUCION_DIAS = 7
TRANSFER_SALDO_MAXIMO = 10**15
TRANSFERS_PAGE_SIZE = 50


class SocialError(Exception):
    """Error de dominio traducido a respuesta HTTP en las vistas."""

    def __init__(self, code, detail, http_status=400):
        super().__init__(detail)
        self.code = code
        self.detail = detail
        self.http_status = http_status


def clean_text(raw, max_len, *, allow_empty=False):
    """Quita caracteres de control e invisibles de dirección, recorta y valida largo."""
    if not isinstance(raw, str):
        return None
    cleaned = ''.join(
        c for c in ' '.join(raw.split())  # un salto de línea separa palabras
        if unicodedata.category(c) not in ('Cc', 'Cs')
        and not (0x202A <= ord(c) <= 0x202E)
        and not (0x2066 <= ord(c) <= 0x2069)
    ).strip()
    if not cleaned:
        return '' if allow_empty else None
    if len(cleaned) > max_len:
        return None
    return cleaned


def _sorted_pair(user_a_id, user_b_id):
    return (user_a_id, user_b_id) if user_a_id < user_b_id else (user_b_id, user_a_id)


def _is_online(user_id):
    from .consumers import is_user_online

    return is_user_online(user_id)


def notify_user(user_id, payload):
    """Envía un evento al grupo WebSocket del usuario tras confirmar la transacción."""

    def _send():
        layer = get_channel_layer()
        if layer is None:
            return
        async_to_sync(layer.group_send)(
            f'social_{user_id}',
            {'type': 'social.event', 'payload': payload},
        )

    transaction.on_commit(_send)


def _cut_call_on_commit(user_a_id, user_b_id, reason='colgada'):
    """Corta cualquier llamada activa entre dos usuarios tras confirmar la transacción."""

    def _cut():
        layer = get_channel_layer()
        if layer is None:
            return
        send = async_to_sync(layer.group_send)
        send(f'social_{user_a_id}', {'type': 'social.cut_call', 'peer_id': user_b_id, 'reason': reason})
        send(f'social_{user_b_id}', {'type': 'social.cut_call', 'peer_id': user_a_id, 'reason': reason})

    transaction.on_commit(_cut)


def _cut_room_on_commit(blocker_id, blocked_id):
    """Avisa a la sala de juego del que bloquea; ``matches`` decide cuándo cortarla."""

    def _cut():
        layer = get_channel_layer()
        if layer is None:
            return
        async_to_sync(layer.group_send)(
            f'match_{blocker_id}',
            {'type': 'match.block', 'peer_id': blocked_id},
        )

    transaction.on_commit(_cut)


def _recent_limit():
    return timezone.now() - timedelta(days=ENCOUNTER_DAYS)


def registrar_encuentro(user_a_id, user_b_id, mode):
    """Anota que dos cuentas compartieron sala. Se actualiza la fila, no se acumula."""
    if user_a_id == user_b_id:
        return
    users = list(get_user_model().objects.filter(pk__in=(user_a_id, user_b_id)))
    if len(users) != 2:  # cuenta borrada con un pase que aún no vence
        return
    for user in users:
        get_or_create_profile(user)
    Encuentro.objects.filter(last_at__lt=_recent_limit()).delete()
    low, high = _sorted_pair(user_a_id, user_b_id)
    Encuentro.objects.update_or_create(
        user_low_id=low,
        user_high_id=high,
        defaults={'mode': mode[:16], 'last_at': timezone.now()},
    )


def hubo_encuentro(user_a_id, user_b_id):
    low, high = _sorted_pair(user_a_id, user_b_id)
    return Encuentro.objects.filter(user_low_id=low, user_high_id=high, last_at__gte=_recent_limit()).exists()


def get_recent(user):
    """Las últimas personas con quienes se compartió sala, sin las bloqueadas en ningún sentido."""
    Encuentro.objects.filter(last_at__lt=_recent_limit()).delete()
    blocked = set()
    for a, b in Block.objects.filter(Q(blocker=user) | Q(blocked=user)).values_list('blocker_id', 'blocked_id'):
        blocked.add(b if a == user.pk else a)
    rows = []
    for enc in Encuentro.objects.filter(Q(user_low=user) | Q(user_high=user)).order_by('-last_at', '-id'):
        other = enc.user_high_id if enc.user_low_id == user.pk else enc.user_low_id
        if other not in blocked:
            rows.append((other, enc))
        if len(rows) == RECENT_LIMIT:
            break

    ids = [other for other, _ in rows]
    profiles = {p.user_id: p for p in SocialProfile.objects.filter(user_id__in=ids)}
    levels = {
        row['user_id']: row['level']
        for row in Progress.latest_per_user().filter(user_id__in=ids).values('user_id', 'level')
    }
    friends = set(get_friend_ids(user.pk))
    sent = set(FriendRequest.objects.filter(from_user=user, to_user_id__in=ids).values_list('to_user_id', flat=True))
    received = set(FriendRequest.objects.filter(to_user=user, from_user_id__in=ids).values_list('from_user_id', flat=True))

    recent = []
    for other, enc in rows:
        profile = profiles.get(other)
        if profile is None:
            continue
        relacion = (
            'amigos' if other in friends
            else 'pendiente_enviada' if other in sent
            else 'pendiente_recibida' if other in received
            else 'ninguna'
        )
        recent.append({
            'user_id': other,
            'name': profile.name,
            'character_id': profile.character_id,
            'level': levels.get(other, 1),
            'mode': enc.mode,
            'played_at': enc.last_at.isoformat(),
            'relacion': relacion,
        })
    return {'recent': recent}


def _generate_code():
    return ''.join(secrets.choice(CODE_ALPHABET) for _ in range(CODE_LENGTH))


def get_or_create_profile(user):
    """Obtiene o crea el perfil social del usuario la primera vez que hace falta."""
    profile = SocialProfile.objects.filter(user=user).first()
    if profile is not None:
        return profile

    default_name = f'Chef-{user.pk:04d}'[:NAME_MAX_LEN]
    for _ in range(10):
        try:
            with transaction.atomic():
                return SocialProfile.objects.create(
                    user=user,
                    code=_generate_code(),
                    name=default_name,
                )
        except IntegrityError:
            existing = SocialProfile.objects.filter(user=user).first()
            if existing is not None:
                return existing
    raise IntegrityError('No se pudo generar un código único para el perfil social.')


def _user_level(user_id):
    prog = Progress.objects.filter(user_id=user_id).order_by('-reached_at', '-id').values('level').first()
    return prog['level'] if prog is not None else 1


def build_friend_profile(viewer_id, target_user):
    """Construye el perfil público de un amigo para un destinatario concreto."""
    profile = get_or_create_profile(target_user)
    rec = record_for(target_user.pk)
    unread = Message.objects.filter(
        from_user_id=target_user.pk,
        to_user_id=viewer_id,
        read_at__isnull=True,
    ).count()
    last_msg = (
        Message.objects.filter(
            Q(from_user_id=viewer_id, to_user_id=target_user.pk)
            | Q(from_user_id=target_user.pk, to_user_id=viewer_id)
        )
        .order_by('-id')
        .first()
    )
    return serialize_profile(
        profile,
        level=_user_level(target_user.pk),
        wins=rec['wins'] or 0,
        losses=rec['losses'] or 0,
        online=_is_online(target_user.pk),
        unread=unread,
        last_message=last_msg,
    )


def get_me(user):
    profile = get_or_create_profile(user)
    rec = record_for(user.pk)
    unread = Message.objects.filter(to_user=user, read_at__isnull=True).count()
    return serialize_profile(
        profile,
        level=_user_level(user.pk),
        wins=rec['wins'] or 0,
        losses=rec['losses'] or 0,
        online=_is_online(user.pk),
        unread=unread,
        last_message=None,
        include_private=True,
    )


def update_me(user, data):
    if not isinstance(data, dict):
        raise SocialError('datos_invalidos', 'Cuerpo JSON inválido.', 400)

    with transaction.atomic():
        profile = get_or_create_profile(user)
        fields = ['updated_at']
        if 'name' in data:
            cleaned = clean_text(data['name'], NAME_MAX_LEN)
            if cleaned is None:
                raise SocialError('nombre_invalido', 'El nombre debe tener entre 1 y 24 caracteres.', 400)
            profile.name = cleaned
            fields.append('name')
        if 'character_id' in data:
            cleaned = clean_text(data['character_id'], CHARACTER_ID_MAX_LEN, allow_empty=True)
            if cleaned is None:
                raise SocialError('personaje_invalido', 'character_id inválido.', 400)
            profile.character_id = cleaned
            fields.append('character_id')
        if 'accept_requests' in data:
            val = data['accept_requests']
            if not isinstance(val, bool):
                raise SocialError('valor_invalido', 'accept_requests debe ser booleano.', 400)
            profile.accept_requests = val
            fields.append('accept_requests')
        if len(fields) > 1:
            profile.save(update_fields=fields)

    return get_me(user)


def are_friends(user_a_id, user_b_id):
    low, high = _sorted_pair(user_a_id, user_b_id)
    return Friendship.objects.filter(user_low_id=low, user_high_id=high).exists()


def is_blocked(user_a_id, user_b_id):
    return Block.objects.filter(
        Q(blocker_id=user_a_id, blocked_id=user_b_id)
        | Q(blocker_id=user_b_id, blocked_id=user_a_id)
    ).exists()


def _se_conocen(user_a_id, user_b_id):
    """Amigos, con una solicitud, con mensajes o que jugaron hace poco. Evita averiguar nombres probando números de usuario."""
    entre_los_dos = Q(from_user_id=user_a_id, to_user_id=user_b_id) | Q(from_user_id=user_b_id, to_user_id=user_a_id)
    return (
        are_friends(user_a_id, user_b_id)
        or FriendRequest.objects.filter(entre_los_dos).exists()
        or Message.objects.filter(entre_los_dos).exists()
        or Block.objects.filter(blocker_id=user_a_id, blocked_id=user_b_id).exists()
        or hubo_encuentro(user_a_id, user_b_id)
    )


def get_friend_ids(user_id):
    pairs = Friendship.objects.filter(
        Q(user_low_id=user_id) | Q(user_high_id=user_id)
    ).values_list('user_low_id', 'user_high_id')
    return [high if low == user_id else low for low, high in pairs]


def _friend_count(user_id):
    return Friendship.objects.filter(Q(user_low_id=user_id) | Q(user_high_id=user_id)).count()


def get_friends_overview(user):
    """Devuelve amigos, entrantes y salientes con número constante de consultas."""
    get_or_create_profile(user)
    friend_ids = get_friend_ids(user.pk)

    friends_data = []
    if friend_ids:
        profiles = {
            p.user_id: p
            for p in SocialProfile.objects.filter(user_id__in=friend_ids)
        }
        levels = {
            row['user_id']: row['level']
            for row in Progress.latest_per_user()
            .filter(user_id__in=friend_ids)
            .values('user_id', 'level')
        }
        records = {
            row['user_id']: (row['wins'], row['losses'])
            for row in MatchPlayer.objects.filter(user_id__in=friend_ids)
            .values('user_id')
            .annotate(
                wins=Count('id', filter=Q(won=True)),
                losses=Count('id', filter=Q(won=False)),
            )
        }
        unreads = {
            row['from_user_id']: row['total']
            for row in Message.objects.filter(
                to_user=user,
                from_user_id__in=friend_ids,
                read_at__isnull=True,
            )
            .values('from_user_id')
            .annotate(total=Count('id'))
        }
        last_ids = list(
            Message.objects.filter(
                Q(from_user=user, to_user_id__in=friend_ids)
                | Q(to_user=user, from_user_id__in=friend_ids)
            )
            .annotate(
                other_id=Case(
                    When(from_user=user, then=F('to_user_id')),
                    default=F('from_user_id'),
                    output_field=IntegerField(),
                )
            )
            .values('other_id')
            .annotate(last_id=Max('id'))
            .values_list('last_id', flat=True)
        )
        last_msgs = {}
        if last_ids:
            for msg in Message.objects.filter(id__in=last_ids):
                other = msg.to_user_id if msg.from_user_id == user.pk else msg.from_user_id
                last_msgs[other] = msg

        for fid in friend_ids:
            prof = profiles.get(fid)
            if prof is None:
                continue
            wins, losses = records.get(fid, (0, 0))
            friends_data.append(
                serialize_profile(
                    prof,
                    level=levels.get(fid, 1),
                    wins=wins,
                    losses=losses,
                    online=_is_online(fid),
                    unread=unreads.get(fid, 0),
                    last_message=last_msgs.get(fid),
                )
            )

    incoming_qs = (
        FriendRequest.objects.filter(to_user=user)
        .select_related('from_user__social_profile')
        .order_by('-created_at', '-id')
    )
    outgoing_qs = (
        FriendRequest.objects.filter(from_user=user)
        .select_related('to_user__social_profile')
        .order_by('-created_at', '-id')
    )

    incoming = [_serialize_req_safe(fr, fr.from_user_id, 'from_user') for fr in incoming_qs]
    outgoing = [_serialize_req_safe(fr, fr.to_user_id, 'to_user') for fr in outgoing_qs]
    return {'friends': friends_data, 'incoming': incoming, 'outgoing': outgoing}


def _serialize_req_safe(fr, other_id, attr):
    other_user = getattr(fr, attr)
    try:
        prof = other_user.social_profile
    except ObjectDoesNotExist:
        prof = None
    return serialize_request(fr, prof, other_id)


def _perfil_por_codigo(user, raw_code):
    code = raw_code.strip().upper() if isinstance(raw_code, str) else ''
    if not code:
        raise SocialError('codigo_requerido', 'Ingresa un código de amigo.', 400)

    profile = SocialProfile.objects.select_related('user').filter(code=code).first()
    if profile is None or (profile.user_id != user.pk and is_blocked(user.pk, profile.user_id)):
        raise SocialError('codigo_no_existe', 'No existe ningún chef con ese código.', 404)
    return profile


def _perfil_de_encuentro(user, target_id):
    """Sin código solo se puede agregar a alguien con quien se compartió sala."""
    if not isinstance(target_id, int) or isinstance(target_id, bool):
        raise SocialError('usuario_invalido', 'Falta user_id válido.', 400)
    if target_id != user.pk and (not hubo_encuentro(user.pk, target_id) or is_blocked(user.pk, target_id)):
        raise SocialError('usuario_no_encontrado', 'Usuario no encontrado.', 404)
    target = get_user_model().objects.filter(pk=target_id).first()
    if target is None:
        raise SocialError('usuario_no_encontrado', 'Usuario no encontrado.', 404)
    return get_or_create_profile(target)


def send_friend_request(user, raw_code, user_id=None):
    if raw_code is None and user_id is not None:
        target_profile = _perfil_de_encuentro(user, user_id)
    else:
        target_profile = _perfil_por_codigo(user, raw_code)

    target = target_profile.user
    if target.pk == user.pk:
        raise SocialError('auto_solicitud', 'No puedes agregarte a ti mismo.', 400)

    with transaction.atomic():
        my_profile = get_or_create_profile(user)
        if are_friends(user.pk, target.pk):
            raise SocialError('ya_son_amigos', 'Ya son amigos.', 409)

        reverse = (
            FriendRequest.objects.select_for_update()
            .filter(from_user=target, to_user=user)
            .first()
        )
        if reverse is not None:
            if _friend_count(user.pk) >= MAX_FRIENDS or _friend_count(target.pk) >= MAX_FRIENDS:
                raise SocialError('limite_amigos', 'Se alcanzó el límite de 200 amigos.', 409)
            reverse.delete()
            FriendRequest.objects.filter(from_user=user, to_user=target).delete()
            low, high = _sorted_pair(user.pk, target.pk)
            try:
                with transaction.atomic():
                    Friendship.objects.create(user_low_id=low, user_high_id=high)
            except IntegrityError:
                pass
            notify_user(target.pk, {'t': 'accepted', 'friend': build_friend_profile(target.pk, user)})
            return {'friend': build_friend_profile(user.pk, target)}

        if not target_profile.accept_requests:
            raise SocialError('no_acepta_solicitudes', 'Esta persona no acepta solicitudes ahora.', 403)
        if _friend_count(user.pk) >= MAX_FRIENDS:
            raise SocialError('limite_amigos', 'Alcanzaste el límite de 200 amigos.', 409)
        if FriendRequest.objects.filter(from_user=user).count() >= MAX_OUTGOING_REQUESTS:
            raise SocialError('limite_solicitudes', 'Tienes demasiadas solicitudes pendientes.', 409)

        try:
            with transaction.atomic():
                fr = FriendRequest.objects.create(from_user=user, to_user=target)
        except IntegrityError:
            raise SocialError('solicitud_ya_enviada', 'Ya enviaste una solicitud a esta persona.', 409)

        notify_user(target.pk, {'t': 'request', 'request': serialize_request(fr, my_profile, user.pk)})
        return serialize_request(fr, target_profile, target.pk)


def accept_friend_request(user, req_id):
    with transaction.atomic():
        fr = (
            FriendRequest.objects.select_for_update()
            .select_related('from_user')
            .filter(pk=req_id, to_user=user)
            .first()
        )
        if fr is None:
            raise SocialError('solicitud_no_encontrada', 'La solicitud no existe.', 404)

        sender = fr.from_user
        if is_blocked(user.pk, sender.pk):
            fr.delete()
            raise SocialError('codigo_no_existe', 'No existe ningún chef con ese código.', 404)

        if not are_friends(user.pk, sender.pk):
            if _friend_count(user.pk) >= MAX_FRIENDS or _friend_count(sender.pk) >= MAX_FRIENDS:
                raise SocialError('limite_amigos', 'Se alcanzó el límite de 200 amigos.', 409)

        fr.delete()
        FriendRequest.objects.filter(from_user=user, to_user=sender).delete()
        low, high = _sorted_pair(user.pk, sender.pk)
        try:
            with transaction.atomic():
                Friendship.objects.create(user_low_id=low, user_high_id=high)
        except IntegrityError:
            pass

        get_or_create_profile(user)
        get_or_create_profile(sender)
        notify_user(sender.pk, {'t': 'accepted', 'friend': build_friend_profile(sender.pk, user)})
        return {'friend': build_friend_profile(user.pk, sender)}


def delete_friend_request(user, req_id):
    with transaction.atomic():
        fr = FriendRequest.objects.filter(pk=req_id).first()
        if fr is None or (fr.from_user_id != user.pk and fr.to_user_id != user.pk):
            raise SocialError('solicitud_no_encontrada', 'La solicitud no existe.', 404)
        fr.delete()


def remove_friend(user, target_id):
    if target_id == user.pk:
        raise SocialError('no_son_amigos', 'No son amigos.', 404)
    low, high = _sorted_pair(user.pk, target_id)
    with transaction.atomic():
        deleted, _ = Friendship.objects.filter(user_low_id=low, user_high_id=high).delete()
        if deleted == 0:
            raise SocialError('no_son_amigos', 'No son amigos.', 404)
        _cut_call_on_commit(user.pk, target_id, reason='colgada')
        notify_user(target_id, {'t': 'removed', 'user_id': user.pk})


def list_blocks(user):
    qs = Block.objects.filter(blocker=user).select_related('blocked__social_profile').order_by('-created_at', '-id')
    blocks = []
    for b in qs:
        try:
            name = b.blocked.social_profile.name
        except ObjectDoesNotExist:
            name = f'Chef-{b.blocked_id:04d}'
        blocks.append({'user_id': b.blocked_id, 'name': name})
    return {'blocks': blocks}


def block_user(user, target_id, *, encuentro_ciudad=False):
    if not isinstance(target_id, int) or isinstance(target_id, bool):
        raise SocialError('usuario_invalido', 'Falta user_id válido.', 400)
    if target_id == user.pk:
        raise SocialError('auto_bloqueo', 'No puedes bloquearte a ti mismo.', 400)
    if not encuentro_ciudad and not _se_conocen(user.pk, target_id):
        raise SocialError('usuario_no_encontrado', 'Usuario no encontrado.', 404)

    low, high = _sorted_pair(user.pk, target_id)
    with transaction.atomic():
        try:
            with transaction.atomic():
                Block.objects.get_or_create(blocker=user, blocked_id=target_id)
        except IntegrityError:
            pass
        eran_amigos, _ = Friendship.objects.filter(user_low_id=low, user_high_id=high).delete()
        FriendRequest.objects.filter(
            Q(from_user=user, to_user_id=target_id)
            | Q(from_user_id=target_id, to_user=user)
        ).delete()
        _cut_call_on_commit(user.pk, target_id, reason='colgada')
        _cut_room_on_commit(user.pk, target_id)
        if eran_amigos:
            notify_user(target_id, {'t': 'removed', 'user_id': user.pk})


def unblock_user(user, target_id):
    with transaction.atomic():
        Block.objects.filter(blocker=user, blocked_id=target_id).delete()


def get_messages(user, target_id, before_raw=None):
    if not are_friends(user.pk, target_id):
        raise SocialError('no_son_amigos', 'Solo puedes ver mensajes de tus amigos.', 403)

    qs = Message.objects.filter(
        Q(from_user=user, to_user_id=target_id)
        | Q(from_user_id=target_id, to_user=user)
    ).order_by('-id')

    if before_raw is not None and before_raw != '':
        try:
            before_id = int(before_raw)
        except (TypeError, ValueError):
            raise SocialError('parametro_invalido', 'before debe ser un entero.', 400)
        qs = qs.filter(id__lt=before_id)

    rows = list(qs[: MESSAGES_PAGE_SIZE + 1])
    more = len(rows) > MESSAGES_PAGE_SIZE
    return {
        'messages': [serialize_message(m) for m in rows[:MESSAGES_PAGE_SIZE]],
        'more': more,
    }


def send_message(user, target_id, data):
    if not isinstance(data, dict):
        raise SocialError('datos_invalidos', 'Cuerpo JSON inválido.', 400)
    if target_id == user.pk or not are_friends(user.pk, target_id):
        raise SocialError('no_son_amigos', 'Solo puedes escribir a tus amigos.', 403)

    client_id = clean_text(data.get('client_id'), CLIENT_ID_MAX_LEN)
    if client_id is None:
        raise SocialError('client_id_invalido', 'Falta client_id válido.', 400)

    text = clean_text(data.get('text'), MESSAGE_MAX_LEN)
    if text is None:
        raise SocialError('texto_invalido', 'El mensaje debe tener entre 1 y 500 caracteres.', 400)

    with transaction.atomic():
        existing = Message.objects.filter(from_user=user, client_id=client_id).first()
        if existing is not None:
            if existing.to_user_id != target_id:
                raise SocialError('client_id_duplicado', 'Ese client_id ya pertenece a otra conversación.', 409)
            return serialize_message(existing)

        try:
            with transaction.atomic():
                msg = Message.objects.create(
                    from_user=user,
                    to_user_id=target_id,
                    text=text,
                    client_id=client_id,
                )
        except IntegrityError:
            existing = Message.objects.filter(from_user=user, client_id=client_id).first()
            if existing is not None and existing.to_user_id == target_id:
                return serialize_message(existing)
            raise SocialError('client_id_duplicado', 'Ese client_id ya fue utilizado.', 409)

        profile = get_or_create_profile(user)
        msg_data = serialize_message(msg)
        notify_user(target_id, {'t': 'message', 'message': msg_data, 'name': profile.name})
        return msg_data


def mark_read(user, target_id, data):
    if not isinstance(data, dict):
        raise SocialError('datos_invalidos', 'Cuerpo JSON inválido.', 400)
    if not are_friends(user.pk, target_id):
        raise SocialError('no_son_amigos', 'Solo puedes marcar mensajes de tus amigos.', 403)

    up_to = data.get('up_to')
    if not isinstance(up_to, int) or isinstance(up_to, bool) or up_to <= 0:
        raise SocialError('up_to_invalido', 'up_to debe ser un entero positivo.', 400)

    with transaction.atomic():
        Message.objects.filter(
            from_user_id=target_id,
            to_user=user,
            id__lte=up_to,
            read_at__isnull=True,
        ).update(read_at=timezone.now())
        notify_user(target_id, {'t': 'read', 'user_id': user.pk, 'up_to': up_to})


def create_report(user, data):
    if not isinstance(data, dict):
        raise SocialError('datos_invalidos', 'Cuerpo JSON inválido.', 400)

    target_id = data.get('user_id')
    if not isinstance(target_id, int) or isinstance(target_id, bool):
        raise SocialError('usuario_invalido', 'Falta user_id válido.', 400)
    if target_id == user.pk:
        raise SocialError('auto_reporte', 'No puedes reportarte a ti mismo.', 400)
    if not _se_conocen(user.pk, target_id):
        raise SocialError('usuario_no_encontrado', 'Usuario no encontrado.', 404)

    reason = data.get('reason')
    if reason not in VALID_REPORT_REASONS:
        raise SocialError('motivo_invalido', 'Motivo de reporte inválido.', 400)

    raw_text = data.get('text', '')
    if raw_text is None:
        raw_text = ''
    text = clean_text(raw_text, MESSAGE_MAX_LEN, allow_empty=True)
    if text is None:
        raise SocialError('texto_invalido', 'El texto supera el límite de 500 caracteres.', 400)

    message_obj = None
    message_text = ''
    message_id = data.get('message_id')
    if message_id is not None:
        if not isinstance(message_id, int) or isinstance(message_id, bool):
            raise SocialError('mensaje_no_valido', 'message_id inválido.', 400)
        message_obj = Message.objects.filter(
            pk=message_id,
        ).filter(
            Q(from_user=user, to_user_id=target_id)
            | Q(from_user_id=target_id, to_user=user)
        ).first()
        if message_obj is None:
            raise SocialError('mensaje_no_valido', 'El mensaje no pertenece a esta conversación.', 400)
        message_text = message_obj.text

    with transaction.atomic():
        report = Report.objects.create(
            reporter=user,
            reported_id=target_id,
            reason=reason,
            message=message_obj,
            message_text=message_text,
            text=text,
        )
    return {'id': report.pk}


def can_call(caller_id, callee_id):
    """Comprueba en BD que ambos son amigos y devuelve perfil del que llama."""
    if caller_id == callee_id:
        return False, None
    if not are_friends(caller_id, callee_id) or is_blocked(caller_id, callee_id):
        return False, None
    prof = SocialProfile.objects.filter(user_id=caller_id).first()
    name = prof.name if prof is not None else f'Chef-{caller_id:04d}'
    char_id = prof.character_id if prof is not None else ''
    return True, {'name': name, 'character_id': char_id}


# ---------------------------------------------------------------------------
# Transferencias de plata del juego entre amigos.
#
# El teléfono genera el ``client_id`` al confirmar y lo reusa si pierde la
# conexión: el servidor guarda una sola fila por (emisor, client_id), descuenta
# el saldo del emisor una sola vez y devuelve esa misma fila al repetir. El
# cobro cambia ``pendiente`` a ``recibida`` con una actualización condicional,
# así dos cobros a la vez acreditan una sola vez. Si nadie cobra en 7 días, la
# fila pasa a ``devuelta`` y el monto vuelve al emisor (acreditado una vez).
# ---------------------------------------------------------------------------


def _nombres_transferencias(transferencias):
    ids = set()
    for tr in transferencias:
        ids.add(tr.from_user_id)
        ids.add(tr.to_user_id)
    nombres = {
        p.user_id: p.name
        for p in SocialProfile.objects.filter(user_id__in=ids)
    }
    return nombres


def _serialize_transferencia(tr, nombres=None):
    if nombres is None:
        nombres = _nombres_transferencias([tr])
    return serialize_transferencia(
        tr,
        from_name=nombres.get(tr.from_user_id, ''),
        to_name=nombres.get(tr.to_user_id, ''),
    )


def _player_bloqueado(user):
    """Fila de ``accounts.Player`` bloqueada para mover su saldo en esta transacción."""
    player, _ = Player.objects.get_or_create(user=user)
    return Player.objects.select_for_update().get(pk=player.pk)


def _saldo_player(user_id):
    player = Player.objects.filter(user_id=user_id).first()
    return player.game_balance if player is not None else 0


def _acreditar_saldo(user_id, amount):
    """Suma ``amount`` al saldo del servidor de un usuario ya bloqueado por el llamador."""
    player, _ = Player.objects.get_or_create(user_id=user_id)
    Player.objects.filter(pk=player.pk).update(game_balance=F('game_balance') + amount)


def _vencida(tr, ahora=None):
    ahora = ahora or timezone.now()
    return tr.created_at <= ahora - timedelta(days=TRANSFER_DEVOLUCION_DIAS)


def _devolver_una(tr, ahora):
    """Marca una transferencia vencida como devuelta y devuelve el monto al emisor.

    La actualización condicional por estado garantiza que el reembolso ocurre
    una sola vez aunque dos pedidos la procesen a la vez. Devuelve True si
    esta llamada hizo la devolución.
    """
    cambiadas = (
        Transferencia.objects.filter(pk=tr.pk, estado='pendiente')
        .update(estado='devuelta', resolved_at=ahora)
    )
    if cambiadas != 1:
        return False
    _acreditar_saldo(tr.from_user_id, tr.amount)
    tr.refresh_from_db()
    notify_user(tr.from_user_id, {'t': 'transfer', 'transfer': _serialize_transferencia(tr)})
    return True


def devolver_vencidas(user_id):
    """Devuelve las transferencias sin cobrar de más de 7 días que tocan a este usuario."""
    ahora = timezone.now()
    limite = ahora - timedelta(days=TRANSFER_DEVOLUCION_DIAS)
    ids = list(
        Transferencia.objects.filter(
            estado='pendiente',
            created_at__lte=limite,
        ).filter(Q(from_user_id=user_id) | Q(to_user_id=user_id))
        .values_list('pk', flat=True)
    )
    devueltas = 0
    for pk in ids:
        with transaction.atomic():
            tr = (
                Transferencia.objects.select_for_update()
                .filter(pk=pk, estado='pendiente', created_at__lte=limite)
                .first()
            )
            if tr is not None and _devolver_una(tr, ahora):
                devueltas += 1
    return devueltas


def _entero_transferencia(valor):
    return isinstance(valor, int) and not isinstance(valor, bool)


def send_transfer(user, data):
    """Envía plata del juego a un amigo aceptado hace al menos 24 horas.

    ``data``: ``{to_user_id, amount, client_id, balance}``. ``balance`` es la
    plata en la caja del teléfono al enviar (el servidor la sincroniza a su
    saldo, descuenta el monto y exige quedar con al menos 10.000). Repetir el
    mismo ``client_id`` devuelve la transferencia ya creada, sin nuevo descuento.
    """
    if not isinstance(data, dict):
        raise SocialError('datos_invalidos', 'Cuerpo JSON inválido.', 400)

    target_id = data.get('to_user_id')
    if not _entero_transferencia(target_id) or target_id <= 0:
        raise SocialError('destino_invalido', 'Elige un amigo para transferir.', 400)
    if target_id == user.pk:
        raise SocialError('destino_invalido', 'No puedes transferirte a ti mismo.', 400)

    amount = data.get('amount')
    if not _entero_transferencia(amount):
        raise SocialError('monto_invalido', 'El monto debe ser un número entero.', 400)
    if amount < TRANSFER_MINIMO or amount > TRANSFER_MAXIMO:
        raise SocialError('monto_invalido', 'El monto debe estar entre $1.000 y $50.000.', 400)

    client_id = clean_text(data.get('client_id'), CLIENT_ID_MAX_LEN)
    if client_id is None:
        raise SocialError('client_id_invalido', 'Falta el identificador del envío.', 400)

    balance = data.get('balance')
    if not _entero_transferencia(balance) or balance < 0 or balance > TRANSFER_SALDO_MAXIMO:
        raise SocialError('saldo_invalido', 'Falta tu saldo actual para transferir.', 400)

    devolver_vencidas(user.pk)

    with transaction.atomic():
        player = _player_bloqueado(user)

        # Reintento del mismo envío (p. ej. se cortó la conexión): la misma
        # fila, sin volver a descontar ni a contar el tope diario.
        existing = Transferencia.objects.filter(from_user=user, client_id=client_id).first()
        if existing is not None:
            if existing.to_user_id != target_id or existing.amount != amount:
                raise SocialError('client_id_duplicado', 'Ese identificador ya fue usado en otro envío.', 409)
            return _serialize_transferencia(existing)

        if is_blocked(user.pk, target_id):
            raise SocialError('bloqueado', 'No pueden transferirse plata ahora.', 403)

        low, high = _sorted_pair(user.pk, target_id)
        friendship = Friendship.objects.filter(user_low_id=low, user_high_id=high).first()
        if friendship is None:
            raise SocialError('no_son_amigos', 'Solo puedes transferir a tus amigos.', 403)
        if friendship.created_at > timezone.now() - timedelta(days=TRANSFER_AMISTAD_DIAS):
            raise SocialError('amistad_reciente', 'Deben ser amigos hace al menos 24 horas para transferir.', 403)

        if _user_level(user.pk) < TRANSFER_NIVEL_MINIMO:
            raise SocialError('nivel_insuficiente', 'Necesitas nivel 5 para transferir.', 403)

        # El teléfono manda su saldo actual; desde ahí descuenta el servidor.
        player.game_balance = balance

        inicio_dia = timezone.now().replace(hour=0, minute=0, second=0, microsecond=0)
        enviado_hoy = (
            Transferencia.objects.filter(from_user=user, created_at__gte=inicio_dia)
            .aggregate(total=Sum('amount'))['total']
            or 0
        )
        if enviado_hoy + amount > TRANSFER_MAXIMO_DIA:
            raise SocialError('limite_diario', 'Hoy ya alcanzaste el máximo de $100.000 para enviar.', 409)

        if player.game_balance - amount < TRANSFER_SALDO_MINIMO:
            raise SocialError('saldo_minimo', 'Debes quedarte con al menos $10.000.', 400)

        player.game_balance -= amount
        player.save(update_fields=['game_balance'])

        try:
            with transaction.atomic():
                tr = Transferencia.objects.create(
                    from_user=user,
                    to_user_id=target_id,
                    amount=amount,
                    client_id=client_id,
                )
        except IntegrityError:
            # Otro envío con el mismo client_id ganó a la vez: se deshace el
            # descuento de esta llamada y se devuelve la fila que quedó.
            Player.objects.filter(pk=player.pk).update(game_balance=F('game_balance') + amount)
            existing = Transferencia.objects.filter(from_user=user, client_id=client_id).first()
            if existing is not None and existing.to_user_id == target_id and existing.amount == amount:
                return _serialize_transferencia(existing)
            raise SocialError('client_id_duplicado', 'Ese identificador ya fue usado en otro envío.', 409)

        get_or_create_profile(user)
        notify_user(target_id, {'t': 'transfer', 'transfer': _serialize_transferencia(tr)})
        return _serialize_transferencia(tr)


def receive_transfer(user, transfer_id, data=None):
    """Cobra una transferencia pendiente: la marca recibida y acredita una sola vez.

    Devuelve ``{transfer, acreditado}``: ``acreditado`` es True solo en la
    llamada que hizo el cobro. Un segundo cobro (a la vez o después) devuelve
    la misma fila con ``acreditado`` False y no vuelve a acreditar. Si ya
    venció, la devuelve al emisor y no acredita al receptor.
    """
    if data is not None and not isinstance(data, dict):
        raise SocialError('datos_invalidos', 'Cuerpo JSON inválido.', 400)
    balance = None
    if isinstance(data, dict) and 'balance' in data:
        balance = data.get('balance')
        if not _entero_transferencia(balance) or balance < 0 or balance > TRANSFER_SALDO_MAXIMO:
            raise SocialError('saldo_invalido', 'Tu saldo actual no es válido.', 400)

    devolver_vencidas(user.pk)

    with transaction.atomic():
        tr = (
            Transferencia.objects.select_for_update()
            .filter(pk=transfer_id, to_user=user)
            .first()
        )
        if tr is None:
            raise SocialError('transferencia_no_encontrada', 'La transferencia no existe.', 404)

        if tr.estado == 'recibida':
            return {'transfer': _serialize_transferencia(tr), 'acreditado': False}
        if tr.estado == 'devuelta':
            return {'transfer': _serialize_transferencia(tr), 'acreditado': False}

        ahora = timezone.now()
        if _vencida(tr, ahora):
            _devolver_una(tr, ahora)
            return {'transfer': _serialize_transferencia(tr), 'acreditado': False}

        # Cobro atómico por estado: solo una llamada puede pasarla a recibida.
        cambiadas = (
            Transferencia.objects.filter(pk=tr.pk, estado='pendiente')
            .update(estado='recibida', resolved_at=ahora)
        )
        if cambiadas != 1:
            tr.refresh_from_db()
            return {'transfer': _serialize_transferencia(tr), 'acreditado': False}

        receiver = _player_bloqueado(user)
        if balance is not None:
            receiver.game_balance = balance
        receiver.game_balance += tr.amount
        receiver.save(update_fields=['game_balance'])

        tr.refresh_from_db()
        notify_user(tr.from_user_id, {'t': 'transfer', 'transfer': _serialize_transferencia(tr)})
        return {'transfer': _serialize_transferencia(tr), 'acreditado': True}


def list_transfers(user):
    """Historial propio (enviadas y recibidas), con devoluciones ya aplicadas."""
    devolver_vencidas(user.pk)
    rows = list(
        Transferencia.objects.filter(Q(from_user=user) | Q(to_user=user))
        .order_by('-created_at', '-id')[:TRANSFERS_PAGE_SIZE]
    )
    nombres = _nombres_transferencias(rows)
    return {
        'transfers': [_serialize_transferencia(tr, nombres) for tr in rows],
        'saldo': _saldo_player(user.pk),
    }
