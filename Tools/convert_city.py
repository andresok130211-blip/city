#!/usr/bin/env python3
"""Конвертер города: ViceCity_Detailed_Static.obj -> компактный бинарный файл city.bytes.

Весь город в OBJ состоит из осевых боксов (по 6 граней подряд) плюс немного «неровных» граней
(стволы пальм, корпуса лодок). Бокс хранится как 2 точки (min/max) и номер материала — это в ~30 раз
меньше исходного OBJ и позволяет строить меши прямо в игре с потоковой подгрузкой по кускам.

Использование:  python3 convert_city.py ViceCity_Detailed_Static.obj ViceCity_Detailed_Static.mtl city.bytes
"""
import struct, sys
import numpy as np

obj_path, mtl_path, out_path = sys.argv[1:4]

# --- материалы (цвета Kd) ---
kd = {}
cur = None
for line in open(mtl_path, encoding='utf-8'):
    p = line.split()
    if not p: continue
    if p[0] == 'newmtl': cur = p[1]
    elif p[0] == 'Kd' and cur: kd[cur] = tuple(float(v) for v in p[1:4])

verts, faces, mats, cur = [], [], [], -1
with open(obj_path, 'r') as f:
    for line in f:
        if line.startswith('v '):
            _, x, y, z = line.split(); verts.append((float(x), float(y), float(z)))
        elif line.startswith('f '):
            faces.append((cur, [int(t.split('/')[0]) - 1 for t in line.split()[1:]]))
        elif line.startswith('usemtl'):
            n = line.split()[1]
            if n not in mats: mats.append(n)
            cur = mats.index(n)
V = np.array(verts, dtype=np.float32)

boxes_m, boxes_lo, boxes_hi = [], [], []
tri_m, tri_v = [], []
i, nf = 0, len(faces)
while i < nf:
    m, idx = faces[i]
    if i + 6 <= nf and all(len(faces[i + k][1]) == 4 and faces[i + k][0] == m for k in range(6)):
        first = faces[i][1][0]; last = faces[i + 5][1][-1]
        v = V[first:last + 1]
        if len(v) == 24 and all(len(np.unique(np.round(v[:, a], 3))) <= 2 for a in range(3)):
            boxes_m.append(m); boxes_lo.append(v.min(0)); boxes_hi.append(v.max(0)); i += 6; continue
    for k in range(1, len(idx) - 1):          # веер из треугольников
        tri_m.append(m); tri_v.append(np.concatenate([V[idx[0]], V[idx[k]], V[idx[k + 1]]]))
    i += 1

bm = np.array(boxes_m, dtype=np.uint8)
blo = np.array(boxes_lo, dtype='<f4'); bhi = np.array(boxes_hi, dtype='<f4')
tm = np.array(tri_m, dtype=np.uint8); tv = np.array(tri_v, dtype='<f4') if tri_v else np.zeros((0, 9), dtype='<f4')

with open(out_path, 'wb') as o:
    o.write(b'CTY1')
    o.write(struct.pack('<i', len(mats)))
    for n in mats:
        nb = n.encode('utf-8'); r, g, b = kd.get(n, (0.5, 0.5, 0.5))
        o.write(struct.pack('<B', len(nb))); o.write(nb); o.write(struct.pack('<fff', r, g, b))
    o.write(struct.pack('<ii', len(bm), len(tm)))
    o.write(bm.tobytes()); o.write(blo.tobytes()); o.write(bhi.tobytes())
    o.write(tm.tobytes()); o.write(tv.tobytes())
print('materials', len(mats), 'boxes', len(bm), 'free triangles', len(tm))
