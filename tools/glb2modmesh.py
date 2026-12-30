import sys, json, struct, math, gzip, os
from PIL import Image
import io

def load_glb(path):
    d = open(path, 'rb').read()
    magic, ver, length = struct.unpack_from('<4sII', d, 0)
    off = 12
    js = None
    binc = None
    while off < length:
        clen, ctype = struct.unpack_from('<II', d, off)
        off += 8
        chunk = d[off:off + clen]
        off += clen
        if ctype == 0x4E4F534A:
            js = json.loads(chunk.decode('utf-8'))
        elif ctype == 0x004E4942:
            binc = chunk
    return js, binc

COMP = {5120: ('b', 1), 5121: ('B', 1), 5122: ('h', 2), 5123: ('H', 2), 5125: ('I', 4), 5126: ('f', 4)}
NCOMP = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}

def read_accessor(js, binc, idx):
    acc = js['accessors'][idx]
    bv = js['bufferViews'][acc['bufferView']]
    fmt, size = COMP[acc['componentType']]
    n = NCOMP[acc['type']]
    count = acc['count']
    base = bv.get('byteOffset', 0) + acc.get('byteOffset', 0)
    stride = bv.get('byteStride', 0) or (size * n)
    out = []
    if stride == size * n:
        data = struct.unpack_from('<' + fmt * (count * n), binc, base)
        return [data[i * n:(i + 1) * n] for i in range(count)]
    for i in range(count):
        o = base + i * stride
        out.append(struct.unpack_from('<' + fmt * n, binc, o))
    return out

def quat_to_mat(q):
    x, y, z, w = q
    return [
        [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
        [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
        [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)],
    ]

def node_matrix(n):
    if 'matrix' in n:
        m = n['matrix']
        # column-major
        return [[m[0], m[4], m[8], m[12]],
                [m[1], m[5], m[9], m[13]],
                [m[2], m[6], m[10], m[14]],
                [0, 0, 0, 1]]
    t = n.get('translation', [0, 0, 0])
    r = n.get('rotation', [0, 0, 0, 1])
    s = n.get('scale', [1, 1, 1])
    R = quat_to_mat(r)
    M = [[R[i][j] * s[j] for j in range(3)] + [t[i]] for i in range(3)]
    M.append([0, 0, 0, 1])
    return M

def mat_mul(A, B):
    return [[sum(A[i][k] * B[k][j] for k in range(4)) for j in range(4)] for i in range(4)]

def xf_point(M, p):
    return (M[0][0] * p[0] + M[0][1] * p[1] + M[0][2] * p[2] + M[0][3],
            M[1][0] * p[0] + M[1][1] * p[1] + M[1][2] * p[2] + M[1][3],
            M[2][0] * p[0] + M[2][1] * p[1] + M[2][2] * p[2] + M[2][3])

def xf_dir(M, p):
    x, y, z = (M[0][0] * p[0] + M[0][1] * p[1] + M[0][2] * p[2],
               M[1][0] * p[0] + M[1][1] * p[1] + M[1][2] * p[2],
               M[2][0] * p[0] + M[2][1] * p[1] + M[2][2] * p[2])
    l = math.sqrt(x * x + y * y + z * z) or 1.0
    return (x / l, y / l, z / l)

def extract(js, binc):
    """returns list of primitives: dict(pos, nrm, uv, idx, mat, name) in world space"""
    prims = []
    nodes = js.get('nodes', [])
    scene = js['scenes'][js.get('scene', 0)]
    def walk(ni, parent):
        n = nodes[ni]
        M = mat_mul(parent, node_matrix(n))
        if 'mesh' in n:
            mesh = js['meshes'][n['mesh']]
            for p in mesh['primitives']:
                attr = p['attributes']
                pos = read_accessor(js, binc, attr['POSITION'])
                nrm = read_accessor(js, binc, attr['NORMAL']) if 'NORMAL' in attr else None
                uv = read_accessor(js, binc, attr['TEXCOORD_0']) if 'TEXCOORD_0' in attr else None
                idx = read_accessor(js, binc, p['indices']) if 'indices' in p else None
                idx = [i[0] for i in idx] if idx is not None else list(range(len(pos)))
                W = [(xf_point(M, q)) for q in pos]
                N = [(xf_dir(M, q)) for q in nrm] if nrm else [(0.0, 1.0, 0.0)] * len(pos)
                U = [(q[0], 1.0 - q[1]) for q in uv] if uv else [(0.0, 0.0)] * len(pos)
                prims.append({'pos': W, 'nrm': N, 'uv': U, 'idx': idx,
                              'mat': p.get('material', -1), 'mesh': mesh.get('name', ''), 'node': n.get('name', '')})
        for c in n.get('children', []):
            walk(c, M)
    I = [[1 if i == j else 0 for j in range(4)] for i in range(4)]
    for ni in scene.get('nodes', []):
        walk(ni, I)
    return prims

def rot_matrix_axis(axis, ang):
    x, y, z = axis
    c = math.cos(ang); s = math.sin(ang); t = 1 - c
    return [[t * x * x + c, t * x * y - s * z, t * x * z + s * y],
            [t * x * y + s * z, t * y * y + c, t * y * z - s * x],
            [t * x * z - s * y, t * y * z + s * x, t * z * z + c]]

def rot_vec(R, v):
    return (R[0][0] * v[0] + R[0][1] * v[1] + R[0][2] * v[2],
            R[1][0] * v[0] + R[1][1] * v[1] + R[1][2] * v[2],
            R[2][0] * v[0] + R[2][1] * v[1] + R[2][2] * v[2])

def align_rot(a, b):
    ax = (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
    dot = max(-1.0, min(1.0, a[0] * b[0] + a[1] * b[1] + a[2] * b[2]))
    l = math.sqrt(ax[0] ** 2 + ax[1] ** 2 + ax[2] ** 2)
    if l < 1e-6:
        if dot > 0:
            return [[1, 0, 0], [0, 1, 0], [0, 0, 1]]
        return rot_matrix_axis((1, 0, 0), math.pi)
    return rot_matrix_axis((ax[0] / l, ax[1] / l, ax[2] / l), math.acos(dot))

def bbox(prims):
    mn = [1e9] * 3; mx = [-1e9] * 3
    for p in prims:
        for v in p['pos']:
            for k in range(3):
                if v[k] < mn[k]: mn[k] = v[k]
                if v[k] > mx[k]: mx[k] = v[k]
    return mn, mx

def write_mesh(path, submeshes):
    """submeshes: list of dict(pos, nrm, uv, idx, color)"""
    vc = sum(len(s['pos']) for s in submeshes)
    ic = sum(len(s['idx']) for s in submeshes)
    buf = bytearray()
    buf += b'SMOD'
    buf += struct.pack('<IIII', 1, vc, ic, len(submeshes))
    for s in submeshes:
        r, g, b, a = s['color']
        buf += struct.pack('<IIffff', s['istart'], len(s['idx']), r, g, b, a)
    for s in submeshes:
        for v in s['pos']:
            buf += struct.pack('<fff', *v)
    for s in submeshes:
        for v in s['nrm']:
            buf += struct.pack('<fff', *v)
    for s in submeshes:
        for v in s['uv']:
            buf += struct.pack('<ff', *v)
    for s in submeshes:
        for i in s['idx']:
            buf += struct.pack('<I', i)
    raw = bytes(buf)
    with gzip.open(path, 'wb', compresslevel=9) as f:
        f.write(raw)
    print(path, 'verts', vc, 'tris', ic // 3, 'raw', len(raw), 'gz', os.path.getsize(path))

def process_whale(src, outdir):
    js, binc = load_glb(src)
    prims = extract(js, binc)
    # merge all prims
    pos = []; nrm = []; uv = []; idx = []
    for p in prims:
        base = len(pos)
        pos += p['pos']; nrm += p['nrm']; uv += p['uv']
        idx += [i + base for i in p['idx']]
    mn, mx = bbox([{'pos': pos}])
    cx = (mn[0] + mx[0]) / 2; cy = (mn[1] + mx[1]) / 2; cz = (mn[2] + mx[2]) / 2
    # head detection: compare vertical (y) spread near z ends
    zmin, zmax = mn[2], mx[2]
    def spread(sign):
        pts = [p for p in pos if (p[2] - cz) * sign > 0.6 * (zmax - zmin) / 2]
        if not pts: return 0
        ys = [p[1] for p in pts]
        return max(ys) - min(ys)
    head_pos_z = spread(1) >= spread(-1)
    print('whale bbox', mn, mx, 'spread +z', spread(1), 'spread -z', spread(-1), 'head at +Z:', head_pos_z)
    R = [[1, 0, 0], [0, 1, 0], [0, 0, 1]] if head_pos_z else rot_matrix_axis((0, 1, 0), math.pi)
    L = zmax - zmin
    sc = 2.0 / L
    def tf(p):
        q = (p[0] - cx, p[1] - cy, p[2] - cz)
        q = rot_vec(R, q)
        return (q[0] * sc, q[1] * sc, q[2] * sc)
    pos = [tf(p) for p in pos]
    nrm = [rot_vec(R, n) for n in nrm]
    write_mesh(os.path.join(outdir, 'whale.mesh.gz'),
               [{'pos': pos, 'nrm': nrm, 'uv': uv, 'idx': idx, 'istart': 0, 'color': (1, 1, 1, 1)}])
    # texture: baseColor of material 0
    mat = js['materials'][0]
    tex = mat['pbrMetallicRoughness']['baseColorTexture']['index']
    img_idx = js['textures'][tex]['source']
    img = js['images'][img_idx]
    bv = js['bufferViews'][img['bufferView']]
    data = binc[bv.get('byteOffset', 0):bv.get('byteOffset', 0) + bv['byteLength']]
    im = Image.open(io.BytesIO(data)).convert('RGB')
    im = im.resize((512, 512), Image.LANCZOS)
    outp = os.path.join(outdir, 'whale_tex.jpg')
    im.save(outp, quality=88)
    print('whale tex', outp, os.path.getsize(outp))

def process_deathstar(src, outdir):
    js, binc = load_glb(src)
    prims = extract(js, binc)
    # find dish direction from node 'Central superlaser aperture'
    aperture = None
    for n in js['nodes']:
        if 'aperture' in n.get('name', '').lower():
            M = node_matrix(n)
            aperture = xf_point(M, (0, 0, 0))
    mn, mx = bbox(prims)
    cx = (mn[0] + mx[0]) / 2; cy = (mn[1] + mx[1]) / 2; cz = (mn[2] + mx[2]) / 2
    R = [[1, 0, 0], [0, 1, 0], [0, 0, 1]]
    if aperture:
        a = (aperture[0] - cx, aperture[1] - cy, aperture[2] - cz)
        l = math.sqrt(sum(x * x for x in a)) or 1
        a = (a[0] / l, a[1] / l, a[2] / l)
        R = align_rot(a, (0, 0, 1))
        print('dish dir', a)
    rad = max(mx[0] - mn[0], mx[1] - mn[1], mx[2] - mn[2]) / 2
    sc = 1.0 / rad
    def tf(p):
        q = (p[0] - cx, p[1] - cy, p[2] - cz)
        q = rot_vec(R, q)
        return (q[0] * sc, q[1] * sc, q[2] * sc)
    # group by material color (quantized)
    mats = js.get('materials', [])
    groups = {}
    order = []
    for p in prims:
        mi = p['mat'] if p['mat'] is not None else -1
        col = (0.5, 0.5, 0.55, 1.0)
        if 0 <= mi < len(mats):
            pbr = mats[mi].get('pbrMetallicRoughness', {})
            bc = pbr.get('baseColorFactor', [0.5, 0.5, 0.55, 1.0])
            em = mats[mi].get('emissiveFactor')
            if em and max(em) > 0.3:
                bc = [min(1.0, bc[0] * 0.5 + em[0] * 0.8), min(1.0, bc[1] * 0.5 + em[1] * 0.8), min(1.0, bc[2] * 0.5 + em[2] * 0.8), 1.0]
            col = (bc[0], bc[1], bc[2], 1.0)
        key = (round(col[0], 2), round(col[1], 2), round(col[2], 2))
        if key not in groups:
            groups[key] = {'pos': [], 'nrm': [], 'uv': [], 'idx': [], 'istart': 0, 'color': col}
            order.append(key)
        g = groups[key]
        base = len(g['pos'])
        g['pos'] += [tf(q) for q in p['pos']]
        g['nrm'] += [rot_vec(R, n) for n in p['nrm']]
        g['uv'] += p['uv']
        g['idx'] += [i + base for i in p['idx']]
    subs = [groups[k] for k in order]
    istart = 0
    for s in subs:
        s['istart'] = istart
        istart += len(s['idx'])
    print('deathstar groups', len(subs), [len(s['idx']) // 3 for s in subs])
    write_mesh(os.path.join(outdir, 'deathstar.mesh.gz'), subs)

if __name__ == '__main__':
    if len(sys.argv) < 3:
        print('usage: glb2modmesh.py <outdir> <whale.glb> [deathstar.glb]')
        sys.exit(1)
    outdir = sys.argv[1]
    os.makedirs(outdir, exist_ok=True)
    if os.path.exists(sys.argv[2]):
        process_whale(sys.argv[2], outdir)
    if len(sys.argv) > 3 and os.path.exists(sys.argv[3]):
        process_deathstar(sys.argv[3], outdir)
