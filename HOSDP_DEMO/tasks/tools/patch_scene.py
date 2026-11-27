#!/usr/bin/env python3
"""Rewire Lab.unity for the manual Pool / Waterpool / LabScale switching."""
import re

PATH = "Assets/Scenes/Lab.unity"
text = open(PATH, encoding="utf-8").read()

# ---- parse ---------------------------------------------------------------
docs = []  # (cls, fid, body)
for m in re.finditer(r"^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)", text, flags=re.M | re.S):
    docs.append([m.group(1), m.group(2), m.group(3)])
by_id = {fid: i for i, (cls, fid, body) in enumerate(docs)}


def body(fid):
    return docs[by_id[fid]][2]


def set_body(fid, new):
    docs[by_id[fid]][2] = new


def field(blob, key, default=""):
    m = re.search(r"^  " + re.escape(key) + r": (.*)$", blob, re.M)
    return m.group(1) if m else default


def replace_field(blob, key, value):
    return re.sub(r"^  " + re.escape(key) + r": .*$", f"  {key}: {value}", blob, count=1, flags=re.M)


# ---- ids -----------------------------------------------------------------
POOL_GO = "9200000000000000001"
POOL_RECT = "9200000000000000002"
POOL_CR = "9200000000000000003"
POOL_IMAGE = "9200000000000000004"
POOL_VIEW = "9200000000000000005"

POOL_BODY_GO = "9200000000000000006"
POOL_BODY_RECT = "9200000000000000007"
POOL_BODY_CR = "9200000000000000008"
POOL_BODY_IMAGE = "9200000000000000009"

POOL_SLOT_GO = "9200000000000000010"
POOL_SLOT_RECT = "9200000000000000011"
POOL_SLOT_CR = "9200000000000000012"
POOL_SLOT_IMAGE = "9200000000000000013"
POOL_SLOT_PAN = "9200000000000000014"

WATER_BODY_GO = "9200000000000000015"
WATER_BODY_RECT = "9200000000000000016"
WATER_BODY_CR = "9200000000000000017"
WATER_BODY_IMAGE = "9200000000000000018"

SCALE_MID_PAN = "9200000000000000019"
WATER_MID_PAN = "9200000000000000020"

# ---- script guid ---------------------------------------------------------
STAGE_VIEW_GUID = "a7c3f0d9b2e14c6f8d5a1b3c7e9f0a2d"
TMP_GUID = "f4688fdb7df04437aeb418b961361dc5"  # keep for reference (not used)
PANEL_SPRITE = "{fileID: 21300000, guid: 5414cad7f2792493e8fd6ab427e0087c, type: 3}"
WATERPOOL_BODY_SPRITE = "{fileID: 21300000, guid: 411fc6e7fc121d369e89450e88234ac1, type: 3}"
POOL_BODY_SPRITE = "{fileID: 21300000, guid: 925c8f7edfef28a29345c56caad74a23, type: 3}"


# ---- doc builders --------------------------------------------------------
def go_doc(fid, name, comps, active=1):
    cl = "\n".join(f"  - component: {{fileID: {c}}}" for c in comps)
    return f"""GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{cl}
  m_Layer: 0
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: {active}
"""


def rect_doc(fid, go, father, children, amin, amax, pos, size, pivot):
    cl = "\n".join(f"  - {{fileID: {c}}}" for c in children)
    children_block = f"  m_Children:\n{cl}" if cl else "  m_Children: []"
    return f"""RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
{children_block}
  m_Father: {{fileID: {father}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
  m_AnchorMin: {amin}
  m_AnchorMax: {amax}
  m_AnchoredPosition: {pos}
  m_SizeDelta: {size}
  m_Pivot: {pivot}
"""


def cr_doc(fid, go):
    return f"""CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_CullTransparentMesh: 1
"""


def image_doc(fid, go, sprite, color, raycast=0, type_=1, preserve=0):
    return f"""MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.Image
  m_Material: {{fileID: 0}}
  m_Color: {color}
  m_RaycastTarget: {raycast}
  m_RaycastPadding: {{x: 0, y: 0, z: 0, w: 0}}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_Sprite: {sprite}
  m_Type: {type_}
  m_PreserveAspect: {preserve}
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1
"""


def pan_doc(fid, go, index, label, image, required_tag, required_item, required_slot, visual):
    visual_ref = f"{{fileID: {visual}}}" if visual else "{fileID: 0}"
    return f"""MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 3228451fa42b4f5e9d4cfe3ecec27f0f, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: Assembly-CSharp::LabPanSlotUI
  slotIndex: {index}
  slotLabel: {label}
  image: {{fileID: {image}}}
  requiredTag: {required_tag}
  requiredItemId: {required_item}
  requiresOccupiedSlotIndex: {required_slot}
  facilityVisual: {visual_ref}
"""


def stage_view_doc(fid, go, facility_id, slots, stage_name):
    slot_lines = "\n".join(f"  - {{fileID: {s}}}" for s in slots)
    return f"""MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {STAGE_VIEW_GUID}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: Assembly-CSharp::LabStageView
  facilityId: {facility_id}
  slots:
{slot_lines}
  stageName: {stage_name}
"""


def scale_view_doc(fid, go, slots):
    slot_lines = "\n".join(f"  - {{fileID: {s}}}" for s in slots)
    return f"""MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 10c371910c334088abbff29e3826c450, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: Assembly-CSharp::LabScaleView
  facilityId: labScale
  slots:
{slot_lines}
"""


# placeholder docs for the two new mid-slot components (filled in section 4)
for _fid in (SCALE_MID_PAN, WATER_MID_PAN):
    docs.append(["114", _fid, ""])
    by_id[_fid] = len(docs) - 1

# ---- 1. Facility Slot Center: drop zone removed, PoolUI inserted ---------
center_go = body("56165439")
center_go = center_go.replace("  - component: {fileID: 56165443}\n", "")
set_body("56165439", center_go)
del docs[by_id["56165443"]]
by_id = {fid: i for i, (cls, fid, body_) in enumerate(docs)}

center_rect = body("56165440")
center_rect = center_rect.replace(
    "  - {fileID: 2091720658}\n",
    "  - {fileID: 2091720658}\n  - {fileID: " + POOL_RECT + "}\n",
)
set_body("56165440", center_rect)

# ---- 2. LabScale UI ------------------------------------------------------
set_body("1833626094", replace_field(body("1833626094"), "m_IsActive", "0"))

# mid slot becomes an equipment slot
scale_mid = body("88039743")
scale_mid = replace_field(scale_mid, "m_SizeDelta", "{x: 64, y: 64}")
scale_mid = scale_mid.replace(
    "  - component: {fileID: 88039745}\n",
    "  - component: {fileID: 88039745}\n  - component: {fileID: " + SCALE_MID_PAN + "}\n",
)
set_body("88039743", scale_mid)

scale_mid_image = body("88039745")
scale_mid_image = replace_field(scale_mid_image, "m_Color", "{r: 1, g: 1, b: 1, a: 0.5}")
scale_mid_image = replace_field(scale_mid_image, "m_RaycastTarget", "1")
scale_mid_image = replace_field(scale_mid_image, "m_Sprite", PANEL_SPRITE)
set_body("88039745", scale_mid_image)

set_body("487494119", image_doc("487494119", "487494117", PANEL_SPRITE, "{r: 1, g: 1, b: 1, a: 0.5}", raycast=1))
set_body("1886364046", image_doc("1886364046", "1886364044", PANEL_SPRITE, "{r: 1, g: 1, b: 1, a: 0.5}", raycast=1))

set_body("418928147", scale_view_doc("418928147", "418928143",
                                    ["487494121", SCALE_MID_PAN, "1886364048"]))

# ---- 3. Waterpool UI -----------------------------------------------------
water_view_image = body("2091720660")
water_view_image = replace_field(water_view_image, "m_Color", "{r: 1, g: 1, b: 1, a: 0}")
set_body("2091720660", water_view_image)

water_rect = body("2091720658")
water_rect = water_rect.replace(
    "  m_Children:\n  - {fileID: 1632928210}",
    "  m_Children:\n  - {fileID: " + WATER_BODY_RECT + "}\n  - {fileID: 1632928210}",
)
set_body("2091720658", water_rect)

water_mid = body("1632928209")
water_mid = replace_field(water_mid, "m_SizeDelta", "{x: 64, y: 64}")
water_mid = water_mid.replace(
    "  - component: {fileID: 1632928211}\n",
    "  - component: {fileID: 1632928211}\n  - component: {fileID: " + WATER_MID_PAN + "}\n",
)
set_body("1632928209", water_mid)

water_mid_image = body("1632928211")
water_mid_image = replace_field(water_mid_image, "m_Color", "{r: 1, g: 1, b: 1, a: 0.5}")
water_mid_image = replace_field(water_mid_image, "m_RaycastTarget", "1")
water_mid_image = replace_field(water_mid_image, "m_Sprite", PANEL_SPRITE)
set_body("1632928211", water_mid_image)

set_body("1736714213", image_doc("1736714213", "1736714210", PANEL_SPRITE, "{r: 1, g: 1, b: 1, a: 0.5}", raycast=1))
set_body("181418989", image_doc("181418989", "181418986", PANEL_SPRITE, "{r: 1, g: 1, b: 1, a: 0.5}", raycast=1))

set_body("2091720659", stage_view_doc("2091720659", "2091720657", "waterpool",
                                      ["1736714212", WATER_MID_PAN, "181418988"],
                                      '"\u6C34\u69FD"'))

# ---- 4. pan slot components (left / mid / right) -------------------------
set_body("487494121", pan_doc("487494121", "487494117", 0, '"\u5DE6\u76D8"', "487494119",
                              "prop", "", 1, None))
set_body("1886364048", pan_doc("1886364048", "1886364044", 2, '"\u53F3\u76D8"', "1886364046",
                               "prop", "", 1, None))
set_body("1736714212", pan_doc("1736714212", "1736714210", 0, '"\u5DE6\u76D8"', "1736714213",
                               "prop", "", 1, None))
set_body("181418988", pan_doc("181418988", "181418986", 2, '"\u53F3\u76D8"', "181418989",
                              "prop", "", 1, None))
set_body(SCALE_MID_PAN, pan_doc(SCALE_MID_PAN, "88039743", 1, '"\u4E2D\u592E"', "88039745",
                                "equipment", "labScale", -1, "1833626094"))
set_body(WATER_MID_PAN, pan_doc(WATER_MID_PAN, "1632928209", 1, '"\u4E2D\u592E"', "1632928211",
                                "equipment", "waterpool", -1, WATER_BODY_GO))

# ---- 5. new objects ------------------------------------------------------
new_docs = []

new_docs.append(("1", WATER_BODY_GO, go_doc(WATER_BODY_GO, "Waterpool Body",
                                            [WATER_BODY_RECT, WATER_BODY_CR, WATER_BODY_IMAGE], active=0)))
new_docs.append(("224", WATER_BODY_RECT, rect_doc(WATER_BODY_RECT, WATER_BODY_GO, "2091720658", [],
                                                  "{x: 0.5, y: 0.5}", "{x: 0.5, y: 0.5}",
                                                  "{x: 0, y: -32}", "{x: 318, y: 106}", "{x: 0.5, y: 0.5}")))
new_docs.append(("222", WATER_BODY_CR, cr_doc(WATER_BODY_CR, WATER_BODY_GO)))
new_docs.append(("114", WATER_BODY_IMAGE, image_doc(WATER_BODY_IMAGE, WATER_BODY_GO, WATERPOOL_BODY_SPRITE,
                                                    "{r: 1, g: 1, b: 1, a: 1}", raycast=0, type_=0, preserve=1)))

new_docs.append(("1", POOL_GO, go_doc(POOL_GO, "PoolUI",
                                      [POOL_RECT, POOL_CR, POOL_IMAGE, POOL_VIEW], active=1)))
new_docs.append(("224", POOL_RECT, rect_doc(POOL_RECT, POOL_GO, "56165440",
                                            [POOL_BODY_RECT, POOL_SLOT_RECT],
                                            "{x: 0.5, y: 0.5}", "{x: 0.5, y: 0.5}",
                                            "{x: -2.2568054, y: -2.785698}", "{x: 329.4288, y: 199.95}",
                                            "{x: 0.5, y: 0.5}")))
new_docs.append(("222", POOL_CR, cr_doc(POOL_CR, POOL_GO)))
new_docs.append(("114", POOL_IMAGE, image_doc(POOL_IMAGE, POOL_GO, PANEL_SPRITE, "{r: 1, g: 1, b: 1, a: 0}",
                                              raycast=0, type_=1, preserve=0)))
new_docs.append(("114", POOL_VIEW, stage_view_doc(POOL_VIEW, POOL_GO, "pool", [POOL_SLOT_PAN], '"\u6C34\u6C60"')))

new_docs.append(("1", POOL_BODY_GO, go_doc(POOL_BODY_GO, "Pool Body",
                                            [POOL_BODY_RECT, POOL_BODY_CR, POOL_BODY_IMAGE], active=1)))
new_docs.append(("224", POOL_BODY_RECT, rect_doc(POOL_BODY_RECT, POOL_BODY_GO, POOL_RECT, [],
                                                 "{x: 0.5, y: 0.5}", "{x: 0.5, y: 0.5}",
                                                 "{x: 0, y: -30}", "{x: 300, y: 120}", "{x: 0.5, y: 0.5}")))
new_docs.append(("222", POOL_BODY_CR, cr_doc(POOL_BODY_CR, POOL_BODY_GO)))
new_docs.append(("114", POOL_BODY_IMAGE, image_doc(POOL_BODY_IMAGE, POOL_BODY_GO, POOL_BODY_SPRITE,
                                                   "{r: 1, g: 1, b: 1, a: 1}", raycast=0, type_=0, preserve=1)))

new_docs.append(("1", POOL_SLOT_GO, go_doc(POOL_SLOT_GO, "Pool Slot",
                                           [POOL_SLOT_RECT, POOL_SLOT_CR, POOL_SLOT_IMAGE, POOL_SLOT_PAN], active=1)))
new_docs.append(("224", POOL_SLOT_RECT, rect_doc(POOL_SLOT_RECT, POOL_SLOT_GO, POOL_RECT, [],
                                                 "{x: 0.5, y: 0.5}", "{x: 0.5, y: 0.5}",
                                                 "{x: 0, y: 55}", "{x: 64, y: 64}", "{x: 0.5, y: 0.5}")))
new_docs.append(("222", POOL_SLOT_CR, cr_doc(POOL_SLOT_CR, POOL_SLOT_GO)))
new_docs.append(("114", POOL_SLOT_IMAGE, image_doc(POOL_SLOT_IMAGE, POOL_SLOT_GO, PANEL_SPRITE,
                                                   "{r: 1, g: 1, b: 1, a: 0.5}", raycast=1, type_=1, preserve=0)))
new_docs.append(("114", POOL_SLOT_PAN, pan_doc(POOL_SLOT_PAN, POOL_SLOT_GO, 0, '"\u6C60\u4E2D"',
                                               POOL_SLOT_IMAGE, "", "", -1, None)))

docs.extend(new_docs)

# ---- 6. LabUI wiring -----------------------------------------------------
lab_ui = body("1394571990")
lab_ui = re.sub(
    r"  facilityDropZone: .*\n  completeButton: .*\n  facilityViews:\n  - .*\n",
    "  completeButton: {fileID: 668204915}\n"
    "  leftArrowButton: {fileID: 2042795600}\n"
    "  rightArrowButton: {fileID: 861818811}\n"
    f"  facilityViews:\n  - {{fileID: {POOL_VIEW}}}\n  - {{fileID: 2091720659}}\n  - {{fileID: 418928147}}\n"
    "  defaultViewIndex: 0\n",
    lab_ui,
)
set_body("1394571990", lab_ui)

# ---- write ---------------------------------------------------------------
out = []
for cls, fid, blob in docs:
    out.append(f"--- !u!{cls} &{fid}\n{blob}")
open(PATH, "w", encoding="utf-8").write("".join(out))
print("patched scene docs:", len(docs))
