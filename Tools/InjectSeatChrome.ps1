# Injects editable Seat Back/Light/Arrow/Think into MatchCanvas.prefab and wires MatchUiRefs.
$ErrorActionPreference = "Stop"
$path = "Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab"
$c = Get-Content $path -Raw

function ImgBlock($go, $rt, $cr, $img, $name, $father, $spriteGuid, $enabled, $anchors, $pos, $size, $pivot) {
@"
--- !u!1 &$go
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - {fileID: $rt}
  - {fileID: $cr}
  - {fileID: $img}
  m_Layer: 0
  m_Name: $name
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!224 &$rt
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $go}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: $father}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
  m_AnchorMin: $anchors
  m_AnchorMax: $anchors
  m_AnchoredPosition: $pos
  m_SizeDelta: $size
  m_Pivot: $pivot
--- !u!222 &$cr
CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $go}
  m_CullTransparentMesh: 1
--- !u!114 &$img
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $go}
  m_Enabled: $enabled
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}
  m_Name: 
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.Image
  m_Material: {fileID: 0}
  m_Color: {r: 1, g: 1, b: 1, a: 1}
  m_RaycastTarget: 0
  m_RaycastPadding: {x: 0, y: 0, z: 0, w: 0}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_Sprite: {fileID: 21300000, guid: $spriteGuid, type: 3}
  m_Type: 0
  m_PreserveAspect: 0
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1

"@
}

# IDs
$PBackGo=7101001001001001001; $PBackRt=7101001001001001002; $PBackCr=7101001001001001003; $PBackImg=7101001001001001004
$PLightGo=7101001001001001011; $PLightRt=7101001001001001012; $PLightCr=7101001001001001013; $PLightImg=7101001001001001014
$PArrowGo=7101001001001001021; $PArrowRt=7101001001001001022; $PArrowCr=7101001001001001023; $PArrowImg=7101001001001001024
$PThinkGo=7101001001001001031; $PThinkRt=7101001001001001032; $PThinkCr=7101001001001001033; $PThinkImg=7101001001001001034

$ABackGo=7101001001001002001; $ABackRt=7101001001001002002; $ABackCr=7101001001001002003; $ABackImg=7101001001001002004
$ALightGo=7101001001001002011; $ALightRt=7101001001001002012; $ALightCr=7101001001001002013; $ALightImg=7101001001001002014
$AArrowGo=7101001001001002021; $AArrowRt=7101001001001002022; $AArrowCr=7101001001001002023; $AArrowImg=7101001001001002024
$AThinkGo=7101001001001002031; $AThinkRt=7101001001001002032; $AThinkCr=7101001001001002033; $AThinkImg=7101001001001002034

$BBackGo=7101001001001003001; $BBackRt=7101001001001003002; $BBackCr=7101001001001003003; $BBackImg=7101001001001003004
$BLightGo=7101001001001003011; $BLightRt=7101001001001003012; $BLightCr=7101001001001003013; $BLightImg=7101001001001003014
$BArrowGo=7101001001001003021; $BArrowRt=7101001001001003022; $BArrowCr=7101001001001003023; $BArrowImg=7101001001001003024
$BThinkGo=7101001001001003031; $BThinkRt=7101001001001003032; $BThinkCr=7101001001001003033; $BThinkImg=7101001001001003034

$seatP=1858472748778714352; $seatA=727564891710379409; $seatB=6498211787466456199; $root=2136772422395103818
$fill='{x: 0, y: 0}'
$fillMax='{x: 1, y: 1}' # unused - for stretch use min 0,0 max 1,1
$tl='{x: 0, y: 1}'
$tr='{x: 1, y: 1}'

# Skip if already injected
if ($c -match "Seat Partner Back") { Write-Output "Already injected"; exit 0 }

$blocks = ""
# Partner back (sibling)
$blocks += ImgBlock $PBackGo $PBackRt $PBackCr $PBackImg "Seat Partner Back" $root "5aad303c7f094d66a075f7c091c357e0" 1 $tl "{x: -111.5, y: -330.5}" "{x: 402.5, y: 601}" $tl
# Partner light/arrow/think (children) — Light stretch
$blocks += @"
--- !u!1 &$PLightGo
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - {fileID: $PLightRt}
  - {fileID: $PLightCr}
  - {fileID: $PLightImg}
  m_Layer: 0
  m_Name: Light
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!224 &$PLightRt
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $PLightGo}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: $seatP}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
  m_AnchorMin: {x: 0, y: 0}
  m_AnchorMax: {x: 1, y: 1}
  m_AnchoredPosition: {x: 0, y: 0}
  m_SizeDelta: {x: 0, y: 0}
  m_Pivot: {x: 0.5, y: 0.5}
--- !u!222 &$PLightCr
CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $PLightGo}
  m_CullTransparentMesh: 1
--- !u!114 &$PLightImg
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $PLightGo}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}
  m_Name: 
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.Image
  m_Material: {fileID: 0}
  m_Color: {r: 1, g: 1, b: 1, a: 1}
  m_RaycastTarget: 0
  m_RaycastPadding: {x: 0, y: 0, z: 0, w: 0}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_Sprite: {fileID: 21300000, guid: 2cead674e21047b9a5b7aeeeb6fcf121, type: 3}
  m_Type: 0
  m_PreserveAspect: 0
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1

"@
# Partner arrow: local (402.5-12.5, (601-61)/2) = (390, 270)
$blocks += ImgBlock $PArrowGo $PArrowRt $PArrowCr $PArrowImg "Arrow" $seatP "3a4d44aaa87f440d9dccddfa024efa03" 0 $tl "{x: 390, y: -270}" "{x: 49, y: 61}" $tl
# Partner think: tx = 4+11+round(151.2*0.26)=15+39=54, ty=15; size 151.2x126
$blocks += ImgBlock $PThinkGo $PThinkRt $PThinkCr $PThinkImg "Think" $seatP "1a7082c0e053471f890d680e3f54bd15" 0 $tl "{x: 54, y: -15}" "{x: 151.2, y: 126}" $tl

# RivalA back
$blocks += ImgBlock $ABackGo $ABackRt $ABackCr $ABackImg "Seat RivalA Back" $root "370d49dc849b439b82d73457c3ad233c" 1 $tl "{x: 1640, y: -330.5}" "{x: 346.5, y: 300}" $tl
# RivalA light stretch
$blocks += ($blocks.Substring(0,0)) # noop keep structure
$blocks += @"
--- !u!1 &$ALightGo
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - {fileID: $ALightRt}
  - {fileID: $ALightCr}
  - {fileID: $ALightImg}
  m_Layer: 0
  m_Name: Light
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!224 &$ALightRt
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $ALightGo}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: $seatA}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
  m_AnchorMin: {x: 0, y: 0}
  m_AnchorMax: {x: 1, y: 1}
  m_AnchoredPosition: {x: 0, y: 0}
  m_SizeDelta: {x: 0, y: 0}
  m_Pivot: {x: 0.5, y: 0.5}
--- !u!222 &$ALightCr
CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $ALightGo}
  m_CullTransparentMesh: 1
--- !u!114 &$ALightImg
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $ALightGo}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}
  m_Name: 
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.Image
  m_Material: {fileID: 0}
  m_Color: {r: 1, g: 1, b: 1, a: 1}
  m_RaycastTarget: 0
  m_RaycastPadding: {x: 0, y: 0, z: 0, w: 0}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_Sprite: {fileID: 21300000, guid: b9391b33618045309a8bbd487afcaecb, type: 3}
  m_Type: 0
  m_PreserveAspect: 0
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1

"@
# Rival arrow: lx=-49+12.5=-36.5, ly=(300-61)/2=119.5
$blocks += ImgBlock $AArrowGo $AArrowRt $AArrowCr $AArrowImg "Arrow" $seatA "043006ba13fc429d9bab1733c5134bb2" 0 $tl "{x: -36.5, y: -119.5}" "{x: 49, y: 61}" $tl
# Rival think mirror: pivot top-right, fromRight=15, scale -1
$blocks += @"
--- !u!1 &$AThinkGo
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - {fileID: $AThinkRt}
  - {fileID: $AThinkCr}
  - {fileID: $AThinkImg}
  m_Layer: 0
  m_Name: Think
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!224 &$AThinkRt
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $AThinkGo}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: -1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: $seatA}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
  m_AnchorMin: {x: 1, y: 1}
  m_AnchorMax: {x: 1, y: 1}
  m_AnchoredPosition: {x: -15, y: -15}
  m_SizeDelta: {x: 151.2, y: 126}
  m_Pivot: {x: 1, y: 1}
--- !u!222 &$AThinkCr
CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $AThinkGo}
  m_CullTransparentMesh: 1
--- !u!114 &$AThinkImg
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $AThinkGo}
  m_Enabled: 0
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}
  m_Name: 
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.Image
  m_Material: {fileID: 0}
  m_Color: {r: 1, g: 1, b: 1, a: 1}
  m_RaycastTarget: 0
  m_RaycastPadding: {x: 0, y: 0, z: 0, w: 0}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_Sprite: {fileID: 21300000, guid: 1a7082c0e053471f890d680e3f54bd15, type: 3}
  m_Type: 0
  m_PreserveAspect: 1
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1

"@

# RivalB back + light + arrow + think (same as A, different father/pos)
$blocks += ImgBlock $BBackGo $BBackRt $BBackCr $BBackImg "Seat RivalB Back" $root "370d49dc849b439b82d73457c3ad233c" 1 $tl "{x: 1640, y: -595.5}" "{x: 346.5, y: 300}" $tl
$blocks += @"
--- !u!1 &$BLightGo
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - {fileID: $BLightRt}
  - {fileID: $BLightCr}
  - {fileID: $BLightImg}
  m_Layer: 0
  m_Name: Light
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!224 &$BLightRt
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $BLightGo}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: $seatB}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
  m_AnchorMin: {x: 0, y: 0}
  m_AnchorMax: {x: 1, y: 1}
  m_AnchoredPosition: {x: 0, y: 0}
  m_SizeDelta: {x: 0, y: 0}
  m_Pivot: {x: 0.5, y: 0.5}
--- !u!222 &$BLightCr
CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $BLightGo}
  m_CullTransparentMesh: 1
--- !u!114 &$BLightImg
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $BLightGo}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}
  m_Name: 
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.Image
  m_Material: {fileID: 0}
  m_Color: {r: 1, g: 1, b: 1, a: 1}
  m_RaycastTarget: 0
  m_RaycastPadding: {x: 0, y: 0, z: 0, w: 0}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_Sprite: {fileID: 21300000, guid: b9391b33618045309a8bbd487afcaecb, type: 3}
  m_Type: 0
  m_PreserveAspect: 0
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1

"@
$blocks += ImgBlock $BArrowGo $BArrowRt $BArrowCr $BArrowImg "Arrow" $seatB "043006ba13fc429d9bab1733c5134bb2" 0 $tl "{x: -36.5, y: -119.5}" "{x: 49, y: 61}" $tl
$blocks += @"
--- !u!1 &$BThinkGo
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - {fileID: $BThinkRt}
  - {fileID: $BThinkCr}
  - {fileID: $BThinkImg}
  m_Layer: 0
  m_Name: Think
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!224 &$BThinkRt
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $BThinkGo}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: -1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: $seatB}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
  m_AnchorMin: {x: 1, y: 1}
  m_AnchorMax: {x: 1, y: 1}
  m_AnchoredPosition: {x: -15, y: -15}
  m_SizeDelta: {x: 151.2, y: 126}
  m_Pivot: {x: 1, y: 1}
--- !u!222 &$BThinkCr
CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $BThinkGo}
  m_CullTransparentMesh: 1
--- !u!114 &$BThinkImg
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $BThinkGo}
  m_Enabled: 0
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}
  m_Name: 
  m_EditorClassIdentifier: UnityEngine.UI::UnityEngine.UI.Image
  m_Material: {fileID: 0}
  m_Color: {r: 1, g: 1, b: 1, a: 1}
  m_RaycastTarget: 0
  m_RaycastPadding: {x: 0, y: 0, z: 0, w: 0}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_Sprite: {fileID: 21300000, guid: 1a7082c0e053471f890d680e3f54bd15, type: 3}
  m_Type: 0
  m_PreserveAspect: 1
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1

"@

# Insert backs before seats in canvas children
$c = $c -replace "(- \{fileID: 1590042611000356471\}\r?\n  - \{fileID: 2859213283565293434\}\r?\n  - \{fileID: 1858472748778714352\})", @"
- {fileID: 1590042611000356471}
  - {fileID: 2859213283565293434}
  - {fileID: $PBackRt}
  - {fileID: 1858472748778714352}
  - {fileID: $ABackRt}
"@
# The rival seats follow - need A back before RivalA and B back before RivalB
$c = $c -replace "(- \{fileID: 1858472748778714352\}\r?\n  - \{fileID: 727564891710379409\}\r?\n  - \{fileID: 6498211787466456199\})", @"
- {fileID: 1858472748778714352}
  - {fileID: $ABackRt}
  - {fileID: 727564891710379409}
  - {fileID: $BBackRt}
  - {fileID: 6498211787466456199}
"@

# Fix double ABack if first replace already added it wrongly - check
# Update seat Partner children to include Light, Arrow, Think (keep Throw Origin)
$c = $c -replace "(m_GameObject: \{fileID: 6582108488148501017\}\r?\n  m_LocalRotation: \{x: 0, y: 0, z: 0, w: 1\}\r?\n  m_LocalPosition: \{x: 0, y: 0, z: 0\}\r?\n  m_LocalScale: \{x: 1, y: 1, z: 1\}\r?\n  m_ConstrainProportionsScale: 0\r?\n  m_Children:\r?\n  - \{fileID: 2719359590576335182\})", @"
m_GameObject: {fileID: 6582108488148501017}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children:
  - {fileID: $PLightRt}
  - {fileID: $PArrowRt}
  - {fileID: $PThinkRt}
  - {fileID: 2719359590576335182}
"@

$c = $c -replace "(m_GameObject: \{fileID: 4426689354770655273\}\r?\n  m_LocalRotation: \{x: 0, y: 0, z: 0, w: 1\}\r?\n  m_LocalPosition: \{x: 0, y: 0, z: 0\}\r?\n  m_LocalScale: \{x: 1, y: 1, z: 1\}\r?\n  m_ConstrainProportionsScale: 0\r?\n  m_Children:\r?\n  - \{fileID: 7767034001234069103\})", @"
m_GameObject: {fileID: 4426689354770655273}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children:
  - {fileID: $ALightRt}
  - {fileID: $AArrowRt}
  - {fileID: $AThinkRt}
  - {fileID: 7767034001234069103}
"@

$c = $c -replace "(m_GameObject: \{fileID: 3420147618372086612\}\r?\n  m_LocalRotation: \{x: 0, y: 0, z: 0, w: 1\}\r?\n  m_LocalPosition: \{x: 0, y: 0, z: 0\}\r?\n  m_LocalScale: \{x: 1, y: 1, z: 1\}\r?\n  m_ConstrainProportionsScale: 0\r?\n  m_Children:\r?\n  - \{fileID: 7777528002171450533\})", @"
m_GameObject: {fileID: 3420147618372086612}
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children:
  - {fileID: $BLightRt}
  - {fileID: $BArrowRt}
  - {fileID: $BThinkRt}
  - {fileID: 7777528002171450533}
"@

# Wire MatchUiRefs fields
$c = $c -replace "(RivalBPortrait: \{fileID: 8725218528038054436\}\r?\n  ThrowOriginPlayer:)", @"
RivalBPortrait: {fileID: 8725218528038054436}
  PartnerFrame: {fileID: $PBackImg}
  RivalAFrame: {fileID: $ABackImg}
  RivalBFrame: {fileID: $BBackImg}
  PartnerArrow: {fileID: $PArrowImg}
  RivalAArrow: {fileID: $AArrowImg}
  RivalBArrow: {fileID: $BArrowImg}
  PartnerThinkBubble: {fileID: $PThinkImg}
  RivalAThinkBubble: {fileID: $AThinkImg}
  RivalBThinkBubble: {fileID: $BThinkImg}
  PartnerLight: {fileID: $PLightImg}
  RivalALight: {fileID: $ALightImg}
  RivalBLight: {fileID: $BLightImg}
  ThrowOriginPlayer:
"@

# Append blocks before end / after last content - append to file
$c = $c.TrimEnd() + "`n" + $blocks
Set-Content $path $c -NoNewline -Encoding UTF8
Write-Output "Injected seat chrome into MatchCanvas.prefab"
