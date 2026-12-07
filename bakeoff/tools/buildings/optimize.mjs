import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { dedup, prune, getBounds } from '@gltf-transform/functions';
import sharp from 'sharp';
import path from 'path';
const [,, inp, out, maxArg] = process.argv;
const MAX = parseInt(maxArg || '2048');
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(inp);
await doc.transform(dedup(), prune());
const root = doc.getRoot();
// textures used as baseColor on non-opaque materials keep alpha
const alphaTex = new Set();
for (const m of root.listMaterials()) {
  if (m.getAlphaMode() !== 'OPAQUE' && m.getBaseColorTexture()) alphaTex.add(m.getBaseColorTexture());
}
let i = 0;
for (const t of root.listTextures()) {
  const img = t.getImage(); if (!img) continue;
  let s = sharp(Buffer.from(img)).resize({ width: MAX, height: MAX, fit: 'inside', withoutEnlargement: true });
  let buf, mime;
  if (alphaTex.has(t)) { buf = await s.png({ compressionLevel: 9 }).toBuffer(); mime = 'image/png'; }
  else { buf = await s.flatten({background:'#000'}).jpeg({ quality: 85, mozjpeg: true }).toBuffer(); mime = 'image/jpeg'; }
  t.setImage(new Uint8Array(buf)).setMimeType(mime);
  if (t.getURI()) t.setURI(t.getURI().replace(/\.(png|jpe?g)$/i, mime === 'image/png' ? '.png' : '.jpg'));
  i++;
}
await doc.transform(dedup(), prune());
const scene = root.getDefaultScene() || root.listScenes()[0];
const b = getBounds(scene);
let tris = 0;
for (const mesh of root.listMeshes()) for (const p of mesh.listPrimitives()) { const idx = p.getIndices(); tris += (idx ? idx.getCount() : p.getAttribute('POSITION').getCount()) / 3; }
await io.write(out, doc);
console.log(JSON.stringify({ file: path.basename(out), textures: i, tris, min: b.min.map(v=>+v.toFixed(2)), max: b.max.map(v=>+v.toFixed(2)) }));
