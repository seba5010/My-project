import os, struct

def get_image_info(filepath):
    with open(filepath, 'rb') as f:
        data = f.read(24)
        if len(data) >= 24 and data[:8] == b'\x89PNG\r\n\x1a\n':
            w, h = struct.unpack('>LL', data[16:24])
            return w, h
    return None

base = r'Assets\_Projet\Art\Characters\Friends'
for root, dirs, files in os.walk(base):
    for file in files:
        if file.endswith('.png'):
            p = os.path.join(root, file)
            dims = get_image_info(p)
            rel = os.path.relpath(p, base)
            print(f'{rel}: {dims}')
