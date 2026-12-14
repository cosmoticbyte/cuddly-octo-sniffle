#!/usr/bin/env python3
"""Assign stable GUIDs to newly authored assets; never rewrite existing metadata."""
from pathlib import Path
import uuid

ROOT = Path(__file__).resolve().parents[1]
NAMESPACE = uuid.UUID('387c74e4-d661-4ab1-b8a6-cbc9e23d78d9')

def guid(path):
    return uuid.uuid5(NAMESPACE, path).hex

def main():
    for path in sorted((ROOT / 'Assets').rglob('*')):
        if path.name.startswith('.') or path.suffix == '.meta':
            continue
        relative = path.relative_to(ROOT).as_posix()
        meta = Path(str(path) + '.meta')
        if meta.exists():
            continue
        text = 'fileFormatVersion: 2\nguid: ' + guid(relative) + '\n'
        if path.is_dir():
            text += 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n'
        elif path.suffix == '.cs':
            text += 'MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n'
        elif path.suffix == '.prefab':
            text += 'PrefabImporter:\n  externalObjects: {}\n'
        elif path.suffix == '.asmdef':
            text += 'AssemblyDefinitionImporter:\n  externalObjects: {}\n'
        elif path.suffix == '.shader':
            text += 'ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n'
        elif path.suffix == '.terrainlayer':
            text += 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 1953259897\n'
        elif path.suffix in ('.asset', '.mat'):
            text += 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: ' + ('2100000' if path.suffix == '.mat' else '11400000') + '\n'
        else:
            text += 'DefaultImporter:\n  externalObjects: {}\n'
        text += '  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
        meta.write_text(text)

if __name__ == '__main__':
    main()
