#!/usr/bin/env python3
"""Instalador conservador del modulo VillaPhone para Unity.
Por defecto NO modifica nada (--check). Para aplicar: --apply.
No hace git add, git commit ni git push.
"""
import argparse
import datetime as dt
import shutil
from pathlib import Path

SOURCE = Path(__file__).resolve().parent
SAVE_DATA = Path('Assets/_Projet/Scripts/Save/SaveData.cs')
SAVE_MANAGER = Path('Assets/_Projet/Scripts/Save/SaveManager.cs')
SOURCE_FILES = sorted((SOURCE / 'Assets/_Projet/Scripts').rglob('*.cs'))

SHOP_FIELD = '        public List<VillaDelChef.Phone.PhoneShopOrder> phoneShopOrders = new List<VillaDelChef.Phone.PhoneShopOrder>();'
CHAT_FIELD = '        public List<VillaDelChef.Phone.PhoneChatMessage> phoneChatMessages = new List<VillaDelChef.Phone.PhoneChatMessage>();'
SHOP_NORMAL = '            if (data.phoneShopOrders == null) data.phoneShopOrders = new List<VillaDelChef.Phone.PhoneShopOrder>();'
CHAT_NORMAL = '            if (data.phoneChatMessages == null) data.phoneChatMessages = new List<VillaDelChef.Phone.PhoneChatMessage>();'


def insert_once(text: str, needle: str, addition: str, file: str) -> str:
    if addition in text:
        return text
    if text.count(needle) != 1:
        raise RuntimeError(f'Ancla no univoca en {file}: {needle}')
    return text.replace(needle, addition + '\n' + needle, 1)


def prepare_patches(repo: Path):
    save = (repo / SAVE_DATA).read_text(encoding='utf-8-sig')
    manager = (repo / SAVE_MANAGER).read_text(encoding='utf-8-sig')
    save = insert_once(save, '        // Inventory\n', SHOP_FIELD + '\n' + CHAT_FIELD + '\n', str(SAVE_DATA))
    manager = insert_once(manager, '            // Garantizar que si el reloj no fue inicializado',
                          SHOP_NORMAL + '\n' + CHAT_NORMAL + '\n', str(SAVE_MANAGER))
    return save, manager


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--repo', required=True, type=Path, help='Carpeta raiz del proyecto Unity')
    mutually = ap.add_mutually_exclusive_group()
    mutually.add_argument('--check', action='store_true', help='Solo comprobar, sin escribir (predeterminado)')
    mutually.add_argument('--apply', action='store_true', help='Crear archivos y aplicar los cambios acotados')
    args = ap.parse_args()
    repo = args.repo.expanduser().resolve()
    if not (repo / 'Assets/_Projet/Scenes/02_Restaurant.unity').exists():
        raise RuntimeError('No se encontro la escena 02_Restaurant en el repo indicado.')
    save, manager = prepare_patches(repo)
    for src in SOURCE_FILES:
        target = repo / src.relative_to(SOURCE)
        if target.exists() and target.read_bytes() != src.read_bytes():
            raise RuntimeError('Hay un archivo existente distinto, se preserva: ' + str(target))
    print('Validacion completada. Archivos nuevos/identicos:', len(SOURCE_FILES))
    print('Parches a revisar:', SAVE_DATA, 'y', SAVE_MANAGER)
    if not args.apply:
        print('MODO CHECK: no se ha escrito ningun archivo.')
        return
    stamp = dt.datetime.now().strftime('%Y%m%d_%H%M%S')
    backup = repo / 'Temp' / ('VillaPhone_Backup_' + stamp)
    backup.mkdir(parents=True, exist_ok=False)
    for path in [SAVE_DATA, SAVE_MANAGER]:
        original = repo / path
        stored = backup / path
        stored.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(original, stored)
    for src in SOURCE_FILES:
        dst = repo / src.relative_to(SOURCE)
        dst.parent.mkdir(parents=True, exist_ok=True)
        if not dst.exists():
            shutil.copy2(src, dst)
    (repo / SAVE_DATA).write_text(save, encoding='utf-8')
    (repo / SAVE_MANAGER).write_text(manager, encoding='utf-8')
    print('APLICADO: scripts + SaveData + SaveManager. Backup local:', backup)
    print('SIN COMMIT/PUSH. Abre Unity, compila, prueba e inspecciona el telefono antes de autorizar Git.')


if __name__ == '__main__':
    main()
