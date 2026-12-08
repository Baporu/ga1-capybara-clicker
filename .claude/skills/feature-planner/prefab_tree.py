# Unity 프리팹/씬 YAML에서 GameObject 계층을 들여쓰기로 출력한다.
# 사용: python -I prefab_tree.py <파일.prefab 또는 파일.unity>
# 출력: 이름, [INACTIVE](꺼짐), 붙은 MonoBehaviour 스크립트 GUID 앞 8자리(MB:xxxxxxxx)
import os
import re
import sys

text = open(sys.argv[1], encoding='utf8').read()


def build_guid_map(path):
    # 파일이 있는 Assets 폴더 아래 .meta를 읽어 GUID → 에셋 경로 표를 만든다 (Library는 보지 않는다)
    root = os.path.abspath(path)
    while root and os.path.basename(root) != 'Assets':
        parent = os.path.dirname(root)
        if parent == root:
            return {}
        root = parent
    result = {}
    for folder, _, files in os.walk(root):
        for name in files:
            if name.endswith('.prefab.meta'):
                meta = os.path.join(folder, name)
                with open(meta, encoding='utf8') as f:
                    m = re.search(r'guid: (\w+)', f.read())
                if m:
                    result[m.group(1)] = os.path.relpath(meta[:-5], os.path.dirname(root)).replace('\\', '/')
    return result


guid_map = build_guid_map(sys.argv[1])
docs = re.split(r'^--- !u!(\d+) &(-?\d+)(.*)$', text, flags=re.M)
objs = {}
for i in range(1, len(docs), 4):
    objs[docs[i + 1]] = (docs[i], docs[i + 3], 'stripped' in docs[i + 2])

game_objects, transforms = {}, {}
# 중첩 프리팹 인스턴스 fileID → 소스 프리팹 경로, stripped Transform fileID → 인스턴스 fileID
instances, stripped_transforms = {}, {}


def find(pattern, body):
    m = re.search(pattern, body)
    return m.group(1) if m else None


for fid, (cls, body, stripped) in objs.items():
    if stripped:
        if cls in ('4', '224'):
            stripped_transforms[fid] = find(r'm_PrefabInstance: \{fileID: (-?\d+)\}', body)
        continue
    if cls == '1':
        game_objects[fid] = (find(r'm_Name: (.*)', body) or '?',
                             find(r'm_IsActive: (\d)', body),
                             re.findall(r'component: \{fileID: (-?\d+)\}', body))
    elif cls in ('4', '224'):
        part = body.split('m_Children:')[1].split('m_Father')[0] if 'm_Children:' in body else ''
        transforms[fid] = (find(r'm_GameObject: \{fileID: (-?\d+)\}', body),
                           find(r'm_Father: \{fileID: (-?\d+)\}', body),
                           re.findall(r'\{fileID: (-?\d+)\}', part))
    elif cls == '1001':
        guid = find(r'm_SourcePrefab: \{fileID: \d+, guid: (\w+)', body)
        added = len(re.findall(r'addedObject:', body))
        label = guid_map.get(guid, 'guid ' + str(guid))
        instances[fid] = label + (f' (씬에서 더한 컴포넌트 {added}개)' if added else '')


def component_label(cid):
    if cid not in objs:
        return ''
    cls, body, _ = objs[cid]
    if cls == '114':
        return 'MB:' + (find(r'm_Script: \{fileID: -?\d+, guid: (\w+)', body) or '?')[:8]
    return {'223': 'Canvas', '225': 'CanvasGroup', '95': 'Animator'}.get(cls, '')


def show(tid, depth):
    if tid not in transforms:
        instance = stripped_transforms.get(tid)
        print('  ' * depth + '[프리팹] ' + instances.get(instance, '알 수 없음 ' + tid))
        return
    go, _, children = transforms[tid]
    if go not in game_objects:
        return
    name, active, comps = game_objects[go]
    labels = ','.join(x for x in map(component_label, comps) if x)
    print('  ' * depth + name + ('' if active == '1' else ' [INACTIVE]') + '  ' + labels)
    for child in children:
        show(child, depth + 1)


for root in [k for k, v in transforms.items() if v[1] == '0']:
    show(root, 0)
