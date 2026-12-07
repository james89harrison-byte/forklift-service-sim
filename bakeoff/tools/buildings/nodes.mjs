import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { getBounds } from '@gltf-transform/functions';
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(process.argv[2]);
for (const n of doc.getRoot().listNodes()) {
  if (!n.getMesh()) continue;
  const b = getBounds(n);
  const prims = n.getMesh().listPrimitives().map(p=>p.getMaterial()?.getName());
  console.log(n.getName(), b.min.map(v=>+v.toFixed(2)), b.max.map(v=>+v.toFixed(2)), prims.join(','));
}
