#!/usr/bin/env python3
import re

PATH = "Assets/Prefabs/Lab/FacilitySlot.prefab"
text = open(PATH, encoding="utf-8").read()

ROOT_RECT = "7095071093777163740"
ROOT_GO = "6648520550388510605"
FS_UI = "6630384154920106429"
ITEM_NAME_RECT = "1257106288475498907"

TAGS_ROOT_GO = "9100000000000000001"
TAGS_ROOT_RECT = "9100000000000000002"
TAGS_ROOT_CR = "9100000000000000003"
TAGS_ROOT_HLG = "9100000000000000004"
TAGS_ROOT_CSF = "9100000000000000005"
BADGE_GO = "9100000000000000006"
BADGE_RECT = "9100000000000000007"
BADGE_CR = "9100000000000000008"
BADGE_IMAGE = "9100000000000000009"
BADGE_HLG = "9100000000000000010"
BADGE_CSF = "9100000000000000011"
TAG_TEXT_GO = "9100000000000000012"
TAG_TEXT_RECT = "9100000000000000013"
TAG_TEXT_CR = "9100000000000000014"
TAG_TEXT_TMP = "9100000000000000015"

PANEL_SPRITE = "{fileID: 21300000, guid: 5414cad7f2792493e8fd6ab427e0087c, type: 3}"
TMP_GUID = "f4688fdb7df04437aeb418b961361dc5"

docs = []


def go(fid, name, comps, active=1):
    comp_list = "\n".join(f"  - component: {{fileID: {c}}}" for c in comps)
    return f"""--- !u!1 &{fid}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
{comp_list}
  m_Layer: 0
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: {active}
"""


def rect(fid, go_id, father, children, amin, amax, pos, size, pivot):
    child_lines = "\n".join(f"  - {{fileID: {c}}}" for c in children)
    if not children:
        child_lines = ""
    return f"""--- !u!224 &{fid}
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go_id}}}
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children:
{child_lines}
  m_Father: {{fileID: {father}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
  m_AnchorMin: {amin}
  m_AnchorMax: {amax}
  m_AnchoredPosition: {pos}
  m_SizeDelta: {size}
  m_Pivot: {pivot}
"""


def canvas_renderer(fid, go_id):
    return f"""--- !u!222 &{fid}
CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go_id}}}
  m_CullTransparentMesh: 1
"""


def image(fid, go_id, color, raycast=0):
    return f"""--- !u!114 &{fid}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go_id}}}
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
  m_Sprite: {PANEL_SPRITE}
  m_Type: 1
  m_PreserveAspect: 0
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1
"""


def hlg(fid, go_id, padding, alignment, spacing, force_w, force_h, control_w, control_h):
    return f"""--- !u!114 &{fid}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go_id}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 30649d3a9faa99c48a7b1166b86bf2a0, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.HorizontalLayoutGroup
  m_Padding:
    m_Left: {padding[0]}
    m_Right: {padding[1]}
    m_Top: {padding[2]}
    m_Bottom: {padding[3]}
  m_ChildAlignment: {alignment}
  m_Spacing: {spacing}
  m_ChildForceExpandWidth: {force_w}
  m_ChildForceExpandHeight: {force_h}
  m_ChildControlWidth: {control_w}
  m_ChildControlHeight: {control_h}
  m_ChildScaleWidth: 0
  m_ChildScaleHeight: 0
  m_ReverseArrangement: 0
"""


def csf(fid, go_id, horizontal, vertical):
    return f"""--- !u!114 &{fid}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go_id}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 3245ec927659c4140ac4f8d17403cc18, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.ContentSizeFitter
  m_HorizontalFit: {horizontal}
  m_VerticalFit: {vertical}
"""


def tmp_text(fid, go_id):
    return f"""--- !u!114 &{fid}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go_id}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {TMP_GUID}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: Unity.TextMeshPro::TMPro.TextMeshProUGUI
  m_Material: {{fileID: 0}}
  m_Color: {{r: 1, g: 1, b: 1, a: 1}}
  m_RaycastTarget: 0
  m_RaycastPadding: {{x: 0, y: 0, z: 0, w: 0}}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_text: 
  m_isRightToLeft: 0
  m_fontAsset: {{fileID: 11400000, guid: c29d5f3c353c542d3982e86552c0aa21, type: 2}}
  m_sharedMaterial: {{fileID: -8916205005724321761, guid: c29d5f3c353c542d3982e86552c0aa21, type: 2}}
  m_fontSharedMaterials: []
  m_fontMaterial: {{fileID: 0}}
  m_fontMaterials: []
  m_fontColor32:
    serializedVersion: 2
    rgba: 4294967295
  m_fontColor: {{r: 1, g: 1, b: 1, a: 1}}
  m_enableVertexGradient: 0
  m_colorMode: 3
  m_fontColorGradient:
    topLeft: {{r: 1, g: 1, b: 1, a: 1}}
    topRight: {{r: 1, g: 1, b: 1, a: 1}}
    bottomLeft: {{r: 1, g: 1, b: 1, a: 1}}
    bottomRight: {{r: 1, g: 1, b: 1, a: 1}}
  m_fontColorGradientPreset: {{fileID: 0}}
  m_spriteAsset: {{fileID: 0}}
  m_tintAllSprites: 0
  m_StyleSheet: {{fileID: 0}}
  m_TextStyleHashCode: -1183493901
  m_overrideHtmlColors: 0
  m_faceColor:
    serializedVersion: 2
    rgba: 4294967295
  m_fontSize: 12
  m_fontSizeBase: 12
  m_fontWeight: 400
  m_enableAutoSizing: 0
  m_fontSizeMin: 10
  m_fontSizeMax: 12
  m_fontStyle: 0
  m_HorizontalAlignment: 2
  m_VerticalAlignment: 512
  m_textAlignment: 65535
  m_characterSpacing: 0
  m_characterHorizontalScale: 1
  m_wordSpacing: 0
  m_lineSpacing: 0
  m_lineSpacingMax: 0
  m_paragraphSpacing: 0
  m_charWidthMaxAdj: 0
  m_TextWrappingMode: 0
  m_wordWrappingRatios: 0.4
  m_overflowMode: 0
  m_linkedTextComponent: {{fileID: 0}}
  parentLinkedComponent: {{fileID: 0}}
  m_enableKerning: 0
  m_ActiveFontFeatures: 6e72656b
  m_enableExtraPadding: 0
  checkPaddingRequired: 0
  m_isRichText: 1
  m_EmojiFallbackSupport: 1
  m_parseCtrlCharacters: 1
  m_isOrthographic: 1
  m_isCullingEnabled: 0
  m_horizontalMapping: 0
  m_verticalMapping: 0
  m_uvLineOffset: 0
  m_geometrySortingOrder: 0
  m_IsTextObjectScaleStatic: 0
  m_VertexBufferAutoSizeReduction: 0
  m_useMaxVisibleDescender: 1
  m_pageToDisplay: 1
  m_margin: {{x: 0, y: 0, z: 0, w: 0}}
  m_isUsingLegacyAnimationComponent: 0
  m_isVolumetricText: 0
  m_hasFontAssetChanged: 0
  m_baseMaterial: {{fileID: 0}}
  m_maskOffset: {{x: 0, y: 0, z: 0, w: 0}}
"""


docs.append(go(TAGS_ROOT_GO, "Tags Root", [TAGS_ROOT_RECT, TAGS_ROOT_CR, TAGS_ROOT_HLG, TAGS_ROOT_CSF]))
docs.append(rect(TAGS_ROOT_RECT, TAGS_ROOT_GO, ROOT_RECT, [BADGE_RECT],
                 "{x: 1, y: 1}", "{x: 1, y: 1}", "{x: -12, y: -8}", "{x: 74, y: 24}", "{x: 1, y: 1}"))
docs.append(canvas_renderer(TAGS_ROOT_CR, TAGS_ROOT_GO))
docs.append(hlg(TAGS_ROOT_HLG, TAGS_ROOT_GO, (0, 0, 0, 0), 5, 6, 0, 0, 1, 1))
docs.append(csf(TAGS_ROOT_CSF, TAGS_ROOT_GO, 2, 2))

docs.append(go(BADGE_GO, "Tag Badge", [BADGE_RECT, BADGE_CR, BADGE_IMAGE, BADGE_HLG, BADGE_CSF], active=0))
docs.append(rect(BADGE_RECT, BADGE_GO, TAGS_ROOT_RECT, [TAG_TEXT_RECT],
                 "{x: 0, y: 1}", "{x: 0, y: 1}", "{x: 0, y: 0}", "{x: 64, y: 22}", "{x: 0, y: 1}"))
docs.append(canvas_renderer(BADGE_CR, BADGE_GO))
docs.append(image(BADGE_IMAGE, BADGE_GO, "{r: 0.235, g: 0.557, b: 0.545, a: 1}"))
docs.append(hlg(BADGE_HLG, BADGE_GO, (8, 8, 2, 2), 4, 0, 0, 0, 1, 1))
docs.append(csf(BADGE_CSF, BADGE_GO, 2, 2))

docs.append(go(TAG_TEXT_GO, "Tag Text", [TAG_TEXT_RECT, TAG_TEXT_CR, TAG_TEXT_TMP]))
docs.append(rect(TAG_TEXT_RECT, TAG_TEXT_GO, BADGE_RECT, [],
                 "{x: 0, y: 0}", "{x: 1, y: 1}", "{x: 0, y: 0}", "{x: 0, y: 0}", "{x: 0.5, y: 0.5}"))
docs.append(canvas_renderer(TAG_TEXT_CR, TAG_TEXT_GO))
docs.append(tmp_text(TAG_TEXT_TMP, TAG_TEXT_GO))

text = text.rstrip() + "\n" + "\n".join(docs)

# attach Tags Root under the root rect, after Item Description
text = text.replace(
    "  - {fileID: 6361170394844679009}\n  m_Father: {fileID: 0}",
    f"  - {{fileID: 6361170394844679009}}\n  - {{fileID: {TAGS_ROOT_RECT}}}\n  m_Father: {{fileID: 0}}",
)

# narrow Item Name so the tags do not collide with the name
text = re.sub(
    rf"(--- !u!224 &{ITEM_NAME_RECT}\n(?:.*\n)*?  m_SizeDelta: {{x: )219\.398(, y: 37\.068}})",
    r"\g<1>190\g<2>",
    text,
    count=1,
)

# wire the new references into FacilitySlotUI
text = text.replace(
    f"  m_GameObject: {{fileID: {ROOT_GO}}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: f958eac49d8a3446396bc3c5a538557d, type: 3}}",
    f"  m_GameObject: {{fileID: {ROOT_GO}}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: f958eac49d8a3446396bc3c5a538557d, type: 3}}",
)
text = text.replace(
    "  occupiedColor: {r: 0.16078432, g: 0.21960784, b: 0.3019608, a: 1}\n  emptyColor: {r: 0.89411765, g: 0.91764706, b: 0.9490196, a: 1}",
    f"  occupiedColor: {{r: 0.16078432, g: 0.21960784, b: 0.3019608, a: 1}}\n"
    f"  emptyColor: {{r: 0.89411765, g: 0.91764706, b: 0.9490196, a: 1}}\n"
    f"  tagsRoot: {{fileID: {TAGS_ROOT_GO}}}\n"
    f"  tagBadgeTemplate: {{fileID: {BADGE_GO}}}",
)

open(PATH, "w", encoding="utf-8").write(text)
print("patched prefab; docs:", len(docs))
