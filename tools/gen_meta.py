#!/usr/bin/env python3
"""Write Unity .meta files for hand-authored files and folders under <project>/Assets.

Why: nobody can run Unity in the cloud, but Unity needs a .meta (with a stable GUID) beside every asset.
GUID = md5 of the project-relative path, so reruns give the same GUIDs. Existing .meta files are never overwritten.
Skips Assets/Resources/Baked (generated, git-ignored). Handles: folders, .cs, .asmdef, .asmref, .json, .txt, .md, .unity (scene), .shader, .hlsl, .cginc.
Everything else (glb, png, prefab, mat, asset...) is imported by Unity on the box and its .meta is committed from there.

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
            if ext in IMPORTERS:
                p = os.path.join(root, fn)
                made += write(p, os.path.relpath(p, proj).replace(os.sep, "/"), IMPORTERS[ext])
    print("gen_meta: wrote %d new .meta files" % made)


if __name__ == "__main__":
    main()
