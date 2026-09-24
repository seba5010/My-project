import os, struct

base = r'Assets\_Projet\Art\Characters\Friends'
for root, dirs, files in os.walk(base):
    for file in sorted(files):
        if file.endswith('.png') and ('_rnormal' in file or '_rbchef' in file or '_rnchef' in file):
            p = os.path.join(root, file)
            with open(p, 'rb') as f:
                data = f.read(24)
                if len(data) >= 24 and data[:8] == b'\x89PNG\r\n\x1a\n':
                    w, h = struct.unpack('>LL', data[16:24])
                    div4 = (w % 4 == 0)
                    div16 = (h % 16 == 0)
                    rel = os.path.relpath(p, base)
                    print(f"{rel}: {w}x{h} (div4={div4}, div16={div16}) cell: {w//4}x{h//16 if div16 else 'ERR'}")
