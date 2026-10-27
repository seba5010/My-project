#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""V8 integrity test. Run: python 05_QA/validar_v8.py"""
from pathlib import Path
import json, collections, csv, sys, hashlib, zipfile
ROOT=Path(__file__).resolve().parents[1]
cat=json.loads((ROOT/'01_CATALOGO_COMPLETO/V8_PERFILES_Y_7590_DIALOGOS.json').read_text(encoding='utf-8'))
obj=json.loads((ROOT/'02_CONVERSACIONES_NUEVAS/V8_ESCENAS_MULTITURNO.json').read_text(encoding='utf-8'))
profiles=cat['profiles']; lines=[d for p in profiles for d in p['dialogues']]
new=[d for d in lines if d['dialogue_id'].startswith('v8_')]
ids=[d['dialogue_id'] for d in lines]; who={p['character_id'] for p in profiles}; byid={d['dialogue_id']:d for d in lines}
assert len(profiles)==23 and len(who)==23
assert len(lines)==7590 and len(new)==690 and len(ids)==len(set(ids))
assert all(len(p['dialogues'])==330 for p in profiles)
assert all(sum(x['dialogue_id'].startswith('v8_') for x in p['dialogues'])==30 for p in profiles)
assert all(d.get('editorial_review_required') is True and d.get('narrative_effect')=='flavor_only' for d in new)
assert all(x.get('sample_only') for x in obj['scenes'])
assert len(obj['templates'])==16 and len(obj['scenes'])==186
for s in obj['scenes']:
 assert len(s['speaker_ids'])==s['party_size']
 assert s['party_size'] in [1,2,3,4]
 assert len(s['turns'])<=3
 assert all(t['speaker_id'] in s['speaker_ids'] and t['dialogue_id'] in byid for t in s['turns'])
 assert all(byid[t['dialogue_id']]['character_id']==t['speaker_id'] for t in s['turns'])
 assert not (s['mode']=='solo' and len(s['turns'])!=1)
 assert not (s['mode'] in ('party','ambient') and len(s['turns'])!=3)
 assert (s['mode']!='party' or s['requires_same_party'])
 assert s['effects']=='none'
assert not any('uwu' in d['text'].casefold() for d in new if d['character_id']=='camilo')
assert not any('señor' in d['text'].lower() for d in new if d['character_id']=='bastian' and d.get('scenario_key') not in ('solo_arrival','solo_order','solo_wait','solo_served','solo_farewell','solo_idle'))
assert all((ROOT/'04_UNITY/Assets/_Projet/Resources/NarrativeV8/Profiles'/f'{id}.json').exists() for id in who)
with zipfile.ZipFile(ROOT/'06_REFERENCIAS/V7_ORIGINAL_INALTERADA.zip') as z:
 base=json.loads(z.read(next(n for n in z.namelist() if n.endswith('/02_DIALOGOS/perfiles_y_dialogos_6900.json'))))
 bychar={p['character_id']:p for p in base['profiles']}
 for p in profiles:
  assert p['dialogues'][:300]==bychar[p['character_id']]['dialogues'],p['character_id']
# All characters in all examples are part of real V8 voice bank, no unprofiled fallback copied.
assert all(set(s['speaker_ids']).issubset(who) for s in obj['scenes'])
print('OK: 23 perfiles, 6900 líneas V7 intactas, +690 líneas V8, 7590 IDs únicos; 16 plantillas y 186 ejemplos coherentes.')
print('AVISO: valida datos, NO compilación Unity ni ejecución del juego. Revisión editorial y consentimiento pendientes.')
