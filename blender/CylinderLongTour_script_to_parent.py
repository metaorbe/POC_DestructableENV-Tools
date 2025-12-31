import bpy
import re

COLLECTION_NAME = "Collection 16"
PREFIX = "Cylinder"
MAJOR_MIN = 2
MAJOR_MAX = 33
EMPTY_SUFFIX = "-p"

INCLUDE_BLENDER_DUPLICATES = False
SET_CURSOR_TO_OBJECT = True
MATCH_ROTATION_AND_SCALE = True
LINK_EMPTY_IN_SAME_COLLECTION = True


def get_collection_or_raise(name: str) -> bpy.types.Collection:
    coll = bpy.data.collections.get(name)
    if coll is None:
        raise ValueError(f"Collection introuvable: '{name}'. Vérifie le nom EXACT dans l’Outliner.")
    return coll


def parse_major_index(obj_name: str) -> int | None:

    if INCLUDE_BLENDER_DUPLICATES:

        pattern = re.compile(rf"^{re.escape(PREFIX)}\.(\d{{3}})(?:\.\d{{3}})?$")
    else:

        pattern = re.compile(rf"^{re.escape(PREFIX)}\.(\d{{3}})$")

    m = pattern.match(obj_name)
    if not m:
        return None
    return int(m.group(1))


def ensure_empty(name: str, coll: bpy.types.Collection) -> bpy.types.Object:
    empty = bpy.data.objects.get(name)
    if empty is None:
        empty = bpy.data.objects.new(name, None)
        empty.empty_display_type = 'PLAIN_AXES'

    if LINK_EMPTY_IN_SAME_COLLECTION:
        if empty.name not in coll.objects:
            coll.objects.link(empty)

    return empty


def set_empty_transform_from_obj(empty: bpy.types.Object, obj: bpy.types.Object):
    if MATCH_ROTATION_AND_SCALE:
        empty.matrix_world = obj.matrix_world.copy()
    else:
        empty.location = obj.matrix_world.translation


def parent_keep_world(child: bpy.types.Object, parent: bpy.types.Object):
    world_before = child.matrix_world.copy()
    child.parent = parent
    child.matrix_parent_inverse = parent.matrix_world.inverted()
    child.matrix_world = world_before


def main():
    coll = get_collection_or_raise(COLLECTION_NAME)

    candidates = []
    for obj in coll.all_objects:
        idx = parse_major_index(obj.name)
        if idx is None:
            continue
        if MAJOR_MIN <= idx <= MAJOR_MAX:
            candidates.append((idx, obj))

    candidates.sort(key=lambda t: (t[0], t[1].name))

    if not candidates:
        print(f"[WARN] Aucun objet trouvé: {PREFIX}.{MAJOR_MIN:03d} -> {PREFIX}.{MAJOR_MAX:03d} dans '{COLLECTION_NAME}'")
        return

    scene = bpy.context.scene
    created = 0
    reused = 0

    for idx, obj in candidates:

        if obj.type == 'EMPTY':
            continue

        empty_name = f"{obj.name}{EMPTY_SUFFIX}"
        already_exists = bpy.data.objects.get(empty_name) is not None
        empty = ensure_empty(empty_name, coll)

        reused += int(already_exists)
        created += int(not already_exists)

        if SET_CURSOR_TO_OBJECT:
            scene.cursor.location = obj.matrix_world.translation

        set_empty_transform_from_obj(empty, obj)
        parent_keep_world(obj, empty)

    print("[OK] done OUSELEM !!!.")
    print(f"  - Objets traités : {len(candidates)}")
    print(f"  - Empties créés  : {created}")
    print(f"  - Empties réutilisés : {reused}")


main()
