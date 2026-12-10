import json, struct, sys
d = open(sys.argv[1], 'rb').read()
jl = struct.unpack_from('<I', d, 12)[0]; J = json.loads(d[20:20 + jl]); bin0 = 20 + jl + 8
def acc(i):
    a = J['accessors'][i]; bv = J['bufferViews'][a['bufferView']]
    n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
    fmt = {5126: 'f', 5123: 'H', 5121: 'B'}[a['componentType']]
    off = bin0 + bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    stride = bv.get('byteStride', n * struct.calcsize(fmt))
    return [struct.unpack_from('<' + fmt * n, d, off + k * stride) for k in range(a['count'])], a
nodes = J['nodes']
meshes = sorted(n['name'] for n in nodes if 'mesh' in n)
bones = [nodes[j]['name'] for j in J['skins'][0]['joints']]
print('MESHES', len(meshes)); print(' ', ', '.join(m for m in meshes if not m.endswith('_Outline')))
print('OUTLINES', sum(m.endswith('_Outline') for m in meshes))
print('BONES', len(bones), ', '.join(bones))
print('MATERIALS', [(m['name'], m.get('doubleSided', False)) for m in J['materials']])
# couleurs de sommet : valeurs sRGB brutes ?
want = {'D98232', 'F2C18A', 'F5D6AE', 'A95324', '76A85A', 'D98B86', 'E98F91', '000000', 'FFFFFF', '4A1C17', 'F3EEE4'}
found = set()
for m in J['meshes']:
    for p in m['primitives']:
        if 'COLOR_0' in p['attributes']:
            vals, a = acc(p['attributes']['COLOR_0'])
            for v in vals[::3]:
                f = [x / 255 if a['componentType'] != 5126 else x for x in v[:3]]
                if a['componentType'] == 5123: f = [x / 65535 for x in v[:3]]
                found.add('%02X%02X%02X' % tuple(round(c * 255) for c in f))
print('COLORS found', sorted(found), 'all palette:', found <= want, 'missing', want - found)
root = [i for i, n in enumerate(nodes) if n['name'] == 'Root'][0]
for an in J['animations']:
    ch = [c for c in an['channels'] if c['target']['node'] == root and c['target']['path'] == 'translation']
    disp = 0.0
    for c in ch:
        vals, _ = acc(an['samplers'][c['sampler']]['output'])
        disp = max(disp, max(abs(v[0]) + abs(v[2]) for v in vals))
    t, _ = acc(an['samplers'][0]['input'])
    print('ANIM %-16s %.2fs  root XZ max = %.4f' % (an['name'], t[-1][0], disp))
print('TOTAL ANIMS', len(J['animations']))
