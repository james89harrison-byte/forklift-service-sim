#!/usr/bin/env python3
"""Write Unity .meta files for hand-authored files and folders under <project>/Assets.

Why: nobody can run Unity in the cloud, but Unity needs a .meta (with a stable GUID) beside every asset.
GUID = md5 of the project-relative path, so reruns give the same GUIDs. Existing .meta files are never overwritten.
Skips Assets/Resources/Baked (generated, git-ignored). Handles: folders, .cs, .asmdef, .asmref, .json, .txt, .md, .unity (scene), .shader, .hlsl, .cginc, .jpg, .ogg.
Other imported art (glb, png, prefab, mat, asset...) is imported by Unity on the box and its .meta is committed from there.
JPG metas are deterministic: 1024 max, mips, repeat. `*_nor.jpg` is a normal map (OpenGL, green up). `*_rough.jpg` is linear and readable so the bay can build a smoothness map.

Usage: python3 tools/gen_meta.py unity
"""
import hashlib, os, sys

IMPORTERS = {
    ".cs": "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".asmdef": "AssemblyDefinitionImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".asmref": "AssemblyDefinitionReferenceImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".json": "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".txt": "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".md": "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".unity": "DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".shader": "ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n  preprocessorOverride: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".hlsl": "ShaderIncludeImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".cginc": "ShaderIncludeImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
}
FOLDER = "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
# Unity 6000 AudioImporter. Vorbis, decompress on load, preload so length is ready in PlayMode.
OGG = """AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 1
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def jpg_body(filename):
    lower = filename.lower()
    normal = lower.endswith("_nor.jpg")
    rough = lower.endswith("_rough.jpg")
    srgb = 0 if (normal or rough) else 1
    kind = 1 if normal else 0
    readable = 1 if rough else 0
    return """TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: %d
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: %d
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 1024
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 0
  spriteTessellationDetail: -1
  textureType: %d
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 1024
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: Standalone
    maxTextureSize: 1024
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
""" % (srgb, readable, kind)


def guid(rel):
    return hashlib.md5(rel.encode("utf-8")).hexdigest()


def write(path, rel, body):
    meta = path + ".meta"
    if os.path.exists(meta):
        return 0
    with open(meta, "w", newline="\n") as f:
        f.write("fileFormatVersion: 2\nguid: %s\n%s" % (guid(rel), body))
    return 1


def keep_dir(proj, root, name):
    if name.startswith(".") or name.endswith("~"):
        return False
    rel = os.path.relpath(os.path.join(root, name), proj).replace(os.sep, "/")
    # Baked prefabs are generated on the box and git-ignored. Resources itself already
    # has a meta. Resources/Data is authored (the job catalog) and needs metas from here.
    if rel == "Assets/Resources/Baked" or rel.startswith("Assets/Resources/Baked/"):
        return False
    return True


def main():
    proj = sys.argv[1] if len(sys.argv) > 1 else "unity"
    assets = os.path.join(proj, "Assets")
    made = 0
    for root, dirs, files in os.walk(assets):
        dirs[:] = [d for d in dirs if keep_dir(proj, root, d)]
        for d in dirs:
            p = os.path.join(root, d)
            made += write(p, os.path.relpath(p, proj).replace(os.sep, "/"), FOLDER)
        for fn in files:
            if fn.endswith(".meta") or fn.startswith("."):
                continue
            ext = os.path.splitext(fn)[1].lower()
            p = os.path.join(root, fn)
            rel = os.path.relpath(p, proj).replace(os.sep, "/")
            if ext in IMPORTERS:
                made += write(p, rel, IMPORTERS[ext])
            elif ext == ".jpg":
                made += write(p, rel, jpg_body(fn))
            elif ext == ".ogg":
                made += write(p, rel, OGG)
    print("gen_meta: wrote %d new .meta files" % made)


if __name__ == "__main__":
    main()
