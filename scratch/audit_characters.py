import os, struct

def get_png_dimensions(filepath):
    try:
        with open(filepath, 'rb') as f:
            data = f.read(24)
            if len(data) >= 24 and data[:8] == b'\x89PNG\r\n\x1a\n':
                w, h = struct.unpack('>LL', data[16:24])
                return w, h
    except:
        pass
    return None

base_dir = r"Assets\_Projet\Art\Characters\Friends"
subdirs = sorted([d for d in os.listdir(base_dir) if os.path.isdir(os.path.join(base_dir, d))])

print(f"Total Friends Directories: {len(subdirs)}")
report = []

for d in subdirs:
    dir_path = os.path.join(base_dir, d)
    files = sorted(os.listdir(dir_path))
    entry = {
        'folder': d,
        'files': files,
        'rnormal': None,
        'rnchef': None,
        'rbchef': None,
        'mov_rnormal': None,
        'mov_rnchef': None,
        'mov_rbchef': None,
        'ambiguous': []
    }
    for f in files:
        if not f.endswith('.png'):
            continue
        p = os.path.join(dir_path, f)
        dims = get_png_dimensions(p)
        f_lower = f.lower()
        
        # Check movements
        if f_lower.startswith('movimientos'):
            if 'rnchef' in f_lower:
                entry['mov_rnchef'] = (f, dims)
            elif 'rbchef' in f_lower:
                entry['mov_rbchef'] = (f, dims)
            elif 'rnormal' in f_lower:
                entry['mov_rnormal'] = (f, dims)
            elif f_lower == 'movimientos.png':
                entry['ambiguous'].append((f, dims, 'movimientos sin outfit especificado'))
            else:
                entry['ambiguous'].append((f, dims, 'movimientos no reconocido'))
        # Check previews
        elif 'rnchef' in f_lower:
            entry['rnchef'] = (f, dims)
        elif 'rbchef' in f_lower:
            entry['rbchef'] = (f, dims)
        elif 'rnormal' in f_lower:
            entry['rnormal'] = (f, dims)
        elif 'rbnormal' in f_lower:
            entry['ambiguous'].append((f, dims, 'rbnormal no es clave estandar'))
        else:
            entry['ambiguous'].append((f, dims, 'archivo estatico no clasificado'))
            
    report.append(entry)

for e in report:
    print("=" * 60)
    print(f"Character Folder: [{e['folder']}]")
    print(f"  Preview Normal (rnormal): {e['rnormal']}")
    print(f"  Preview Chef Black (rnchef): {e['rnchef']}")
    print(f"  Preview Chef White (rbchef): {e['rbchef']}")
    print(f"  Mov Normal (movimientos_rnormal): {e['mov_rnormal']}")
    print(f"  Mov Chef Black (movimientos_rnchef): {e['mov_rnchef']}")
    print(f"  Mov Chef White (movimientos_rbchef): {e['mov_rbchef']}")
    if e['ambiguous']:
        print(f"  AMBIGUOS / ESPECIALES:")
        for a in e['ambiguous']:
            print(f"    - {a[0]} ({a[1]}): {a[2]}")
