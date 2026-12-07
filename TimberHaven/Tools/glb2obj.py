"""Convert a glTF binary (.glb) to a Wavefront OBJ (positions, UVs, normals), baking node transforms."""
import json, struct, sys
import numpy as np

COMP = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NCOMP = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}

def load(path):
    d = open(path, 'rb').read()
    assert d[:4] == b'glTF'
    off, js, bin_ = 12, None, None
    while off < len(d):
        n, t = struct.unpack('<II', d[off:off + 8]); chunk = d[off + 8:off + 8 + n]; off += 8 + n
        if t == 0x4E4F534A: js = json.loads(chunk)
        elif t == 0x004E4942: bin_ = chunk
    return js, bin_

def accessor(js, bin_, i):
    a = js['accessors'][i]; bv = js['bufferViews'][a['bufferView']]
    dt = np.dtype(COMP[a['componentType']]); nc = NCOMP[a['type']]
    start = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    stride = bv.get('byteStride', 0) or dt.itemsize * nc
    out = np.empty((a['count'], nc), dtype=np.float64)
    for k in range(a['count']):
        out[k] = np.frombuffer(bin_, dtype=dt, count=nc, offset=start + k * stride)
    return out

def quat(q):
    x, y, z, w = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])

def local(node):
    if 'matrix' in node: return np.array(node['matrix']).reshape(4, 4).T
    m = np.eye(4)
    r = quat(node.get('rotation', [0, 0, 0, 1])); s = np.diag(node.get('scale', [1, 1, 1]))
    m[:3, :3] = r @ s; m[:3, 3] = node.get('translation', [0, 0, 0])
    return m

PALETTE = None  # list of colours when baking material colours into a palette texture

def cell_uv(color):
    c = tuple(round(x, 4) for x in color[:3])
    if c not in PALETTE: PALETTE.append(c)
    i = PALETTE.index(c); n = 8
    return ((i % n) + 0.5) / n, ((i // n) + 0.5) / n  # glTF-style uv (v down)

def main(src, dst):
    js, bin_ = load(src)
    lines = ['# converted from ' + src.split('/')[-1]]
    base = [1]
    def walk(ni, parent):
        node = js['nodes'][ni]; m = parent @ local(node)
        if 'mesh' in node:
            nm = np.linalg.inv(m[:3, :3]).T
            for p in js['meshes'][node['mesh']]['primitives']:
                at = p['attributes']
                P = accessor(js, bin_, at['POSITION']); P = (m[:3, :3] @ P.T).T + m[:3, 3]
                N = accessor(js, bin_, at['NORMAL']) if 'NORMAL' in at else np.tile([0, 1, 0], (len(P), 1))
                N = (nm @ N.T).T; N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
                mat = js.get('materials', [{}])[p['material']] if 'material' in p else {}
                pbr = mat.get('pbrMetallicRoughness', {})
                if PALETTE is not None and 'baseColorTexture' not in pbr:
                    U = np.tile(cell_uv(pbr.get('baseColorFactor', [1, 1, 1, 1])), (len(P), 1))
                else:
                    U = accessor(js, bin_, at['TEXCOORD_0']) if 'TEXCOORD_0' in at else np.zeros((len(P), 2))
                I = accessor(js, bin_, p['indices']).astype(int).ravel() if 'indices' in p else np.arange(len(P))
                flip = np.linalg.det(m[:3, :3]) < 0
                for v in P: lines.append('v %.5f %.5f %.5f' % tuple(v))
                for u in U: lines.append('vt %.5f %.5f' % (u[0], 1 - u[1]))
                for n in N: lines.append('vn %.4f %.4f %.4f' % tuple(n))
                b = base[0]
                for k in range(0, len(I), 3):
                    a_, c_, d_ = I[k] + b, I[k + 1] + b, I[k + 2] + b
                    if flip: c_, d_ = d_, c_
                    lines.append('f %d/%d/%d %d/%d/%d %d/%d/%d' % (a_, a_, a_, c_, c_, c_, d_, d_, d_))
                base[0] += len(P)
        for c in node.get('children', []): walk(c, m)
    scene = js['scenes'][js.get('scene', 0)]
    for r in scene['nodes']: walk(r, np.eye(4))
    open(dst, 'w').write('\n'.join(lines) + '\n')

def write_palette(path, size=64):
    from PIL import Image
    n = 8; cell = size // n
    img = Image.new('RGB', (size, size), (255, 0, 255))
    for i, c in enumerate(PALETTE):
        # baseColorFactor is linear; the texture is sRGB.
        srgb = tuple(int(round(255 * x)) for x in c)  # Kenney stores these colours as sRGB values
        x0, y0 = (i % n) * cell, (i // n) * cell
        for y in range(y0, y0 + cell):
            for x in range(x0, x0 + cell): img.putpixel((x, y), srgb)
    img.save(path)

if __name__ == '__main__':
    # glb2obj.py out_dir [--palette palette.png] file.glb ...
    args = sys.argv[1:]; out = args.pop(0); pal = None
    if args and args[0] == '--palette': args.pop(0); pal = args.pop(0); PALETTE = []
    import os
    for f in args: main(f, os.path.join(out, os.path.basename(f)[:-4] + '.obj'))
    if pal: write_palette(pal); print('palette colours', len(PALETTE))
