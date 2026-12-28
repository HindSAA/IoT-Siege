"""Builds the ten Member 4 UI screens as Unity prefabs, without opening Unity.

Run from anywhere:  python scripts/build_member4_ui_prefabs.py
It rewrites unity/Assets/Prefabs/Member4_UI/*.prefab and keeps each prefab's GUID and root id,
so AR_Dev.unity stays linked. Element names are the contract with Assets/Network/Screens.
Running it overwrites changes made to those prefabs in the Unity Editor.
"""
import hashlib
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "unity", "Assets"))
OUT = os.path.join(ROOT, "Prefabs", "Member4_UI")

CANVAS_SCALER = "0cd44c1031e13a943bb63640046fad76"
RAYCASTER = "dc42784cf147c0c48a680349fa168899"
RAW_IMAGE = "1344c3c82d62a2a41a3576d8abb8e3ea"
BUTTON = "4e29b1a8efbd4b44bb3f3716e73f07ff"
TMP_TEXT = "f4688fdb7df04437aeb418b961361dc5"
TMP_INPUT = "2da0c512f12947e489f739169773d7ca"
RECT_MASK = "3312d7739989d2b4e91e6319e9a96d76"
TMP_FONT = "8f586378b4e144a9851e7b34d9b748ee"


def guid(key):
    return hashlib.md5(("iot-siege-member4-ui:" + key).encode()).hexdigest()


CUT_PANEL, PIP_METER, SCREEN_FONT = guid("CutPanel.cs"), guid("PipMeter.cs"), guid("ScreenFont.cs")
ATLAS, FONT = guid("card_atlas.png"), guid("BarlowCondensed-SemiBold.ttf")

ROOT_IDS = {
    "01_BuildScreen": 1810702060623323050, "02_HideScreen": 8029291283057211940,
    "03_DeviceInspectorScreen": 4999893107268213522, "04_ReconScreen": 4008626529163944506,
    "05_AttackCardsScreen": 4260468566069223706, "06_DefensesScreen": 5705733398262145660,
    "07_MatchReportScreen": 7219709761971522792, "08_VictoryScreen": 7869815863049728314,
    "09_DefeatScreen": 3570624065885042942, "10_LobbyScreen": 8525771843979083401,
}
ICONS = ["Router_Device", "IP_Camera", "Smart_Plug", "Smart_Speaker", "Hidden_Clock", "Hidden_Plant", "Hidden_Book",
         "Scout_Drone", "Drone_Swarm", "Sapper_Bot", "Port_House_Fortress", "Firewall_Wall", "Ghost_Reveal",
         "Shield_Dome", "Captured_Flag_VFX"]

INK, CARD, BLUE, RED = "0C0E12", "1B1F27", "2468FF", "F23A2F"
SUN, WHITE, SOFT = "FFD23F", "FFFFFF", "C5CCD8"
LEFT, CENTER, RIGHT = 1, 2, 4
HEAD = """  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
"""


def col(value, alpha=1.0):
    r, g, b = (int(value[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return "{r: %.6g, g: %.6g, b: %.6g, a: %.6g}" % (r, g, b, alpha)


def vec(x, y):
    return "{x: %.6g, y: %.6g}" % (x, y)


class Node:
    def __init__(self, screen, parent, name, rect, amin=(0, 1), amax=(0, 1), pivot=(0, 1), active=True):
        self.screen, self.parent, self.name = screen, parent, name
        x, y, w, h = rect
        self.pos, self.size = (x, -y), (w, h)
        self.amin, self.amax, self.pivot, self.active = amin, amax, pivot, active
        self.children, self.components = [], []
        self.path = (parent.path + "/" if parent else "") + name
        if parent:
            assert self.path not in screen.paths, "duplicate " + self.path
            parent.children.append(self)
        screen.paths.add(self.path)

    def id(self, kind):
        if self.parent is None and kind == "go":
            return ROOT_IDS[self.screen.name]
        digest = hashlib.sha256((self.screen.name + self.path + kind).encode()).digest()
        return int.from_bytes(digest[:8], "big") >> 1 | 1

    def script(self, kind, script, body):
        self.components.append((114, kind, "MonoBehaviour", "  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {fileID: 11500000, guid: %s, type: 3}\n"
                                "  m_Name: \n  m_EditorClassIdentifier: \n%s" % (script, body)))

    def graphic(self, kind, script, color, touch, body):
        self.components.append((222, "cr", "CanvasRenderer", "  m_CullTransparentMesh: 1\n"))
        self.script(kind, script, """  m_Material: {fileID: 0}
  m_Color: %s
  m_RaycastTarget: %d
  m_RaycastPadding: {x: 0, y: 0, z: 0, w: 0}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
%s""" % (color, touch, body))
        return self

    # --- building blocks -------------------------------------------------
    def box(self, name, x, y, w, h, active=True):
        return Node(self.screen, self, name, (x, y, w, h), active=active)

    def fill(self, name, inset=0):
        """Child that stretches over its parent."""
        return Node(self.screen, self, name, (inset, inset, -2 * inset, -2 * inset), (0, 0), (1, 1))

    def paint(self, color, alpha=1.0, tr=0, br=0, slant=0, top=1, bottom=1, team=0, touch=0):
        return self.graphic("panel", CUT_PANEL, col(color, alpha), touch,
                            "  cutTopRight: %g\n  cutBottomRight: %g\n  slant: %g\n  topAlpha: %g\n  bottomAlpha: %g\n  teamColour: %d\n"
                            % (tr, br, slant, top, bottom, team))

    def panel(self, name, x, y, w, h, color, alpha=1.0, active=True, **shape):
        return self.box(name, x, y, w, h, active).paint(color, alpha, **shape)

    def icon(self, name, x, y, size, art):
        n = ICONS.index(art)
        uv = "  m_UVRect:\n    serializedVersion: 2\n    x: %g\n    y: %g\n    width: 0.25\n    height: 0.25\n" % (n % 4 * .25, .75 - n // 4 * .25)
        return self.box(name, x, y, size, size).graphic("raw", RAW_IMAGE, col(WHITE), 0,
                                                       "  m_Texture: {fileID: 2800000, guid: %s, type: 3}\n%s" % (ATLAS, uv))

    def text(self, name, value, x, y, w, h, size, color=WHITE, align=LEFT, wrap=0, valign=512, smallest=None, stretch=False):
        node = Node(self.screen, self, name, (x, y, -2 * x, -2 * y), (0, 0), (1, 1)) if stretch else self.box(name, x, y, w, h)
        value = '"%s"' % value.replace('"', '\\"').replace("\n", "\\n")
        return node.graphic("text", TMP_TEXT, col(WHITE), 0, TEXT % dict(
            text=value, font=TMP_FONT, color=col(color), size=size, align=align, valign=valign, wrap=wrap,
            smallest=smallest or max(11, size * .55)))

    def clickable(self, dim=.42):
        self.script("button", BUTTON, SELECTABLE.replace("0.42", "%g" % dim) % self.id("panel") + "  m_OnClick:\n    m_PersistentCalls:\n      m_Calls: []\n")
        return self

    def button(self, name, label, x, y, w, h, color=BLUE, ink=WHITE, size=26, team=1, cost=None, br=16, align=LEFT):
        node = self.panel(name, x, y, w, h, color, br=br, team=team, touch=1).clickable(.7 if color == WHITE else .42)
        pad = 18 if align == LEFT else 6
        if cost is None:
            node.text(name + "Label", label, pad, 0, 0, 0, size, ink, align, stretch=True)
        else:
            node.text(name + "Label", label, pad, 0, w - pad - 56, h, size, ink, align)
            chip = node.panel(name + "CostChip", w - 50, (h - 32) / 2, 34, 32, SUN)
            chip.text(name + "CostText", cost, 0, 0, 0, 0, 23, INK, CENTER, stretch=True)
        return node

    def card(self, name, title, title_name, sub, sub_name, art, x, y, w, h, cost=None, cost_name="CostText"):
        node = self.panel(name, x, y, w, h, CARD, .96, tr=16, touch=1).clickable()
        badge = node.fill(name + "SelectedBadge").paint(BLUE, tr=16, team=1)
        badge.active = False
        art_size = min(80, h - 46)
        node.icon(name + "Art", (w - art_size) / 2, 8, art_size, art)
        node.text(name + title_name, title, 9, h - 44, w - 14, 22, 19)
        node.text(name + sub_name, sub, 9, h - 23, w - 14, 17, 14, SOFT)
        shade = node.fill(name + "Shade").paint(INK, .62, tr=16)
        shade.active = False
        if cost is not None:
            node.panel(name + "CostChip", 0, 0, 28, 28, SUN).text(name + cost_name, cost, 0, 0, 0, 0, 21, INK, CENTER, stretch=True)
        return node

    def input(self, name, placeholder, x, y, w, h):
        node = self.panel(name, x, y, w, h, WHITE, touch=1)
        area = node.fill("Text Area")
        area.pos, area.size = (12, -4), (-24, -8)
        area.script("mask", RECT_MASK, "  m_Padding: {x: 0, y: 0, z: 0, w: 0}\n  m_Softness: {x: 0, y: 0}\n")
        hint = area.text("Placeholder", placeholder, 0, 0, 0, 0, 19, "5F6876", stretch=True, smallest=19)
        text = area.text("Text", "", 0, 0, 0, 0, 19, INK, stretch=True, smallest=19)
        node.script("input", TMP_INPUT, SELECTABLE % node.id("panel") + INPUT % (area.id("rt"), text.id("text"), hint.id("text")))
        return node

    # --- output ----------------------------------------------------------
    def dump(self, out):
        go, rt = self.id("go"), self.id("rt")
        ids = [rt] + [self.id(kind) for _, kind, _, _ in self.components]
        out.append("--- !u!1 &%d\nGameObject:\n%s  serializedVersion: 6\n  m_Component:\n%s  m_Layer: 5\n  m_Name: %s\n  m_TagString: Untagged\n"
                   "  m_Icon: {fileID: 0}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: %d\n"
                   % (go, HEAD, "".join("  - component: {fileID: %d}\n" % i for i in ids), self.name, self.active))
        kids = "".join("  - {fileID: %d}\n" % c.id("rt") for c in self.children)
        scale = 0 if self.parent is None else 1
        out.append("--- !u!224 &%d\nRectTransform:\n%s  m_GameObject: {fileID: %d}\n  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n"
                   "  m_LocalPosition: {x: 0, y: 0, z: 0}\n  m_LocalScale: {x: %d, y: %d, z: %d}\n  m_ConstrainProportionsScale: 0\n  m_Children:%s"
                   "  m_Father: {fileID: %d}\n  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}\n  m_AnchorMin: %s\n  m_AnchorMax: %s\n"
                   "  m_AnchoredPosition: %s\n  m_SizeDelta: %s\n  m_Pivot: %s\n"
                   % (rt, HEAD, go, scale, scale, scale, "\n" + kids if kids else " []\n", self.parent.id("rt") if self.parent else 0,
                      vec(*self.amin), vec(*self.amax), vec(*self.pos), vec(*self.size), vec(*self.pivot)))
        for kind, key, title, body in self.components:
            out.append("--- !u!%d &%d\n%s:\n%s  m_GameObject: {fileID: %d}\n%s" % (kind, self.id(key), title, HEAD, go, body))
        for child in self.children:
            child.dump(out)


class Screen:
    """Canvas > Body (430 wide, full height) > Top (header) and Dock (controls at the bottom)."""

    def __init__(self, name, dock, header=True, sheet=False):
        self.name, self.paths = name, set()
        self.root = root = Node(self, None, name, (0, 0, 0, 0), (0, 0), (0, 0), (0, 0))
        root.components.append((223, "canvas", "Canvas", CANVAS))
        root.script("scaler", CANVAS_SCALER, SCALER)
        root.script("raycaster", RAYCASTER, "  m_IgnoreReversedGraphics: 1\n  m_BlockingObjects: 0\n  m_BlockingMask:\n    serializedVersion: 2\n    m_Bits: 4294967295\n")
        root.script("font", SCREEN_FONT, "  font: {fileID: 12800000, guid: %s, type: 3}\n" % FONT)
        # x centred, y stretched
        self.body = Node(self, root, "Body", (0, 0, 430, 0), (.5, 0), (.5, 1), (.5, .5))
        self.top = Node(self, self.body, "Top", (0, 0, 0, 180), (0, 1), (1, 1), (0, 1))
        if header:
            self.header()
        self.dock = Node(self, self.body, "Dock", (0, 0, 0, dock), (0, 0), (1, 0), (0, 0))
        if sheet:
            self.dock.fill("Sheet").paint(INK, .95, tr=34, touch=1)
        else:
            self.dock.box("DockShade", 0, -50, 430, dock + 50).paint(INK, .92, top=0)

    def header(self):
        top = self.top
        top.panel("HeaderShade", 0, 0, 430, 140, INK, .85, bottom=0)
        top.panel("TeamBadge", 16, 44, 78, 34, BLUE, slant=12, team=1).text("ActiveTeamText", "Blue", 12, 0, 54, 34, 21)
        top.text("PhaseTimeRemainingText", "4:32", 140, 38, 150, 46, 42, align=CENTER)
        top.text("CreditsText", "10 credits", 270, 40, 144, 28, 23, align=RIGHT)
        top.box("ResourceMeter", 304, 72, 112, 12).graphic("pips", PIP_METER, col(SUN), 0,
                "  max: 10\n  value: 10\n  emptyColour: {r: 1, g: 1, b: 1, a: 0.3}\n")

    def message(self, name, value):
        self.top.text(name, value, 18, 94, 394, 36, 30)

    def save(self):
        out = []
        self.root.dump(out)
        with open(os.path.join(OUT, self.name + ".prefab"), "w", encoding="utf-8", newline="\n") as file:
            file.write("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" + "".join(out))


CANVAS = """  m_Enabled: 1
  serializedVersion: 3
  m_RenderMode: 0
  m_Camera: {fileID: 0}
  m_PlaneDistance: 100
  m_PixelPerfect: 0
  m_ReceivesEvents: 1
  m_OverrideSorting: 0
  m_OverridePixelPerfect: 0
  m_SortingBucketNormalizedSize: 0
  m_VertexColorAlwaysGammaSpace: 1
  m_AdditionalShaderChannelsFlag: 25
  m_UpdateRectTransformForStandalone: 0
  m_SortingLayerID: 0
  m_SortingOrder: 0
  m_TargetDisplay: 0
"""
SCALER = """  m_UiScaleMode: 1
  m_ReferencePixelsPerUnit: 100
  m_ScaleFactor: 1
  m_ReferenceResolution: {x: 430, y: 860}
  m_ScreenMatchMode: 1
  m_MatchWidthOrHeight: 0
  m_PhysicalUnit: 3
  m_FallbackScreenDPI: 96
  m_DefaultSpriteDPI: 96
  m_DynamicPixelsPerUnit: 1
  m_PresetInfoIsWorld: 0
"""
SELECTABLE = """  m_Navigation:
    m_Mode: 0
    m_WrapAround: 0
    m_SelectOnUp: {fileID: 0}
    m_SelectOnDown: {fileID: 0}
    m_SelectOnLeft: {fileID: 0}
    m_SelectOnRight: {fileID: 0}
  m_Transition: 1
  m_Colors:
    m_NormalColor: {r: 1, g: 1, b: 1, a: 1}
    m_HighlightedColor: {r: 1, g: 1, b: 1, a: 1}
    m_PressedColor: {r: 0.75, g: 0.75, b: 0.75, a: 1}
    m_SelectedColor: {r: 1, g: 1, b: 1, a: 1}
    m_DisabledColor: {r: 0.42, g: 0.42, b: 0.42, a: 0.85}
    m_ColorMultiplier: 1
    m_FadeDuration: 0.08
  m_SpriteState:
    m_HighlightedSprite: {fileID: 0}
    m_PressedSprite: {fileID: 0}
    m_SelectedSprite: {fileID: 0}
    m_DisabledSprite: {fileID: 0}
  m_AnimationTriggers:
    m_NormalTrigger: Normal
    m_HighlightedTrigger: Highlighted
    m_PressedTrigger: Pressed
    m_SelectedTrigger: Selected
    m_DisabledTrigger: Disabled
  m_Interactable: 1
  m_TargetGraphic: {fileID: %d}
"""
EVENTS = "".join("  m_%s:\n    m_PersistentCalls:\n      m_Calls: []\n" % e for e in (
    "OnEndEdit", "OnSubmit", "OnSelect", "OnDeselect", "OnTextSelection", "OnEndTextSelection", "OnValueChanged",
    "OnTouchScreenKeyboardStatusChanged"))
INPUT = """  m_TextViewport: {fileID: %d}
  m_TextComponent: {fileID: %d}
  m_Placeholder: {fileID: %d}
  m_VerticalScrollbar: {fileID: 0}
  m_VerticalScrollbarEventHandler: {fileID: 0}
  m_LayoutGroup: {fileID: 0}
  m_ScrollSensitivity: 1
  m_ContentType: 0
  m_InputType: 0
  m_AsteriskChar: 42
  m_KeyboardType: 0
  m_LineType: 0
  m_HideMobileInput: 0
  m_HideSoftKeyboard: 0
  m_CharacterValidation: 0
  m_RegexValue: 
  m_GlobalPointSize: 19
  m_CharacterLimit: 200
""" + EVENTS + """  m_CaretColor: {r: 0.05, g: 0.05, b: 0.07, a: 1}
  m_CustomCaretColor: 1
  m_SelectionColor: {r: 0.14, g: 0.41, b: 1, a: 0.35}
  m_Text: 
  m_CaretBlinkRate: 0.85
  m_CaretWidth: 2
  m_ReadOnly: 0
  m_RichText: 0
  m_GlobalFontAsset: {fileID: 0}
  m_OnFocusSelectAll: 1
  m_ResetOnDeActivation: 1
  m_KeepTextSelectionVisible: 0
  m_RestoreOriginalTextOnEscape: 1
  m_isRichTextEditingAllowed: 0
  m_LineLimit: 0
  isAlert: 0
  m_InputValidator: {fileID: 0}
  m_ShouldActivateOnSelect: 1
"""
TEXT = """  m_text: %(text)s
  m_isRightToLeft: 0
  m_fontAsset: {fileID: 11400000, guid: %(font)s, type: 2}
  m_sharedMaterial: {fileID: 2180264, guid: %(font)s, type: 2}
  m_fontSharedMaterials: []
  m_fontMaterial: {fileID: 0}
  m_fontMaterials: []
  m_fontColor32:
    serializedVersion: 2
    rgba: 4294967295
  m_fontColor: %(color)s
  m_enableVertexGradient: 0
  m_colorMode: 3
  m_fontColorGradient:
    topLeft: {r: 1, g: 1, b: 1, a: 1}
    topRight: {r: 1, g: 1, b: 1, a: 1}
    bottomLeft: {r: 1, g: 1, b: 1, a: 1}
    bottomRight: {r: 1, g: 1, b: 1, a: 1}
  m_fontColorGradientPreset: {fileID: 0}
  m_spriteAsset: {fileID: 0}
  m_tintAllSprites: 0
  m_StyleSheet: {fileID: 0}
  m_TextStyleHashCode: 0
  m_overrideHtmlColors: 0
  m_faceColor:
    serializedVersion: 2
    rgba: 4294967295
  m_fontSize: %(size)g
  m_fontSizeBase: %(size)g
  m_fontWeight: 400
  m_enableAutoSizing: 1
  m_fontSizeMin: %(smallest)g
  m_fontSizeMax: %(size)g
  m_fontStyle: 0
  m_HorizontalAlignment: %(align)d
  m_VerticalAlignment: %(valign)d
  m_textAlignment: 65535
  m_characterSpacing: 0
  m_characterHorizontalScale: 1
  m_wordSpacing: 0
  m_lineSpacing: 0
  m_lineSpacingMax: 0
  m_paragraphSpacing: 0
  m_charWidthMaxAdj: 0
  m_TextWrappingMode: %(wrap)d
  m_wordWrappingRatios: 0.4
  m_overflowMode: 3
  m_linkedTextComponent: {fileID: 0}
  parentLinkedComponent: {fileID: 0}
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
  m_margin: {x: 0, y: 0, z: 0, w: 0}
  m_isUsingLegacyAnimationComponent: 0
  m_isVolumetricText: 0
  m_hasFontAssetChanged: 0
  m_baseMaterial: {fileID: 0}
  m_maskOffset: {x: 0, y: 0, z: 0, w: 0}
"""


def cards(dock, y, specs, h=126, **options):
    gap = 6
    w = (402 - gap * (len(specs) - 1)) / len(specs)
    for i, (name, title, tname, sub, sname, art, cost) in enumerate(specs):
        dock.card(name, title, tname, sub, sname, art, 14 + i * (w + gap), y, w, h, cost, **options)


def build():
    s = Screen("01_BuildScreen", 306)
    s.message("BuildPromptText", "Place your router")
    d = s.dock
    d.text("BuildHintText", "Tap the floor or press Place", 16, 0, 262, 22, 16, SOFT)
    d.text("PlacedDeviceCountText", "1 of 4 placed", 284, 0, 130, 22, 16, WHITE, RIGHT)
    for i, (name, label, cost) in enumerate((("PasswordButton", "Password", "2"), ("TelnetOffButton", "No Telnet", "3"),
                                             ("FirmwareButton", "Firmware", "3"), ("StreamPasswordButton", "Stream", "2"))):
        n = d.panel(name, 14 + i * 102, 28, 96, 46, CARD, .96, br=12, touch=1).clickable()
        n.text(name + "Label", label, 9, 3, 82, 21, 17)
        n.text(name + "CostText", cost, 9, 23, 82, 18, 15, SUN)
    cards(d, 84, [("RouterCardButton", "Router", "TitleText", "Placed", "CostText", "Router_Device", None),
                  ("IPCameraCardButton", "Camera", "TitleText", "Not placed", "CostText", "IP_Camera", None),
                  ("SmartPlugCardButton", "Plug", "TitleText", "Not placed", "CostText", "Smart_Plug", None),
                  ("SmartSpeakerCardButton", "Speaker", "TitleText", "Not placed", "CostText", "Smart_Speaker", None)])
    d.button("PlaceDeviceButton", "Place router", 14, 220, 232, 58)
    d.button("EndBuildButton", "Finish", 252, 220, 164, 58, WHITE, INK, 22, team=0)
    s.save()


def hide():
    s = Screen("02_HideScreen", 282)
    s.message("HideInstructionText", "Hide your devices")
    d = s.dock
    p = d.panel("SelectedSpotPanel", 14, 0, 402, 50, CARD, .96, br=12, touch=1).clickable()
    p.text("SelectedSpotText", "Hiding Watchtower. Tap to change", 14, 0, 0, 0, 20, stretch=True)
    cards(d, 60, [("ClockSpotButton", "Clock", "TitleText", "Empty", "DescriptionText", "Hidden_Clock", None),
                  ("PlantSpotButton", "Plant", "TitleText", "Empty", "DescriptionText", "Hidden_Plant", None),
                  ("BookSpotButton", "Book", "TitleText", "Empty", "DescriptionText", "Hidden_Book", None)])
    d.button("ConfirmHidingSpotButton", "Start the match", 14, 196, 402, 58)
    s.save()


def inspector():
    s = Screen("03_DeviceInspectorScreen", 438, sheet=True)
    d = s.dock
    d.text("DeviceNameText", "Watchtower", 18, 16, 300, 42, 37)
    d.button("CloseInspectorButton", "x", 334, 14, 48, 48, CARD, size=28, team=0, br=0, align=CENTER)
    d.text("DeviceAddressText", "172.28.56.12, online", 18, 58, 300, 22, 17, SOFT)
    d.text("RiskStateText", "Exposed. Fix this now", 18, 84, 394, 28, 23, SUN)
    d.panel("RowLine", 18, 118, 394, 1, WHITE, .18)
    d.text("PortsListText", "23\n80\n554", 18, 126, 64, 84, 21, valign=256)
    d.text("ServicesListText", "TELNET\nHTTP\nRTSP", 88, 126, 104, 84, 21, valign=256)
    d.text("VersionsListText", "BusyBox telnetd\nUnknown\nlive555 2018.08.28", 200, 126, 212, 84, 21, SOFT, valign=256)
    d.text("CVEListText", "No known bugs found", 18, 212, 394, 21, 16, SOFT)
    d.text("DeviceWorldPositionText", "Position 0.60, 0.00, -1.20 m", 18, 234, 394, 21, 16, SOFT)
    d.text("RepairOptionsTitleText", "Protect it", 18, 264, 394, 26, 22)
    d.button("RequestRepairButton", "Password (2)", 18, 296, 394, 52, size=22, br=12)
    s.save()


def recon():
    s = Screen("04_ReconScreen", 210)
    s.message("ScanStateText", "Find Blue's devices")
    d = s.dock
    d.text("DroneStateText", "Send the scout drone first", 16, 0, 250, 22, 16, SOFT)
    d.text("RevealedTargetsText", "3 hidden", 270, 0, 144, 22, 16, WHITE, RIGHT)
    r = d.panel("ReconTargetRow", 14, 30, 402, 84, CARD, .96, tr=16, touch=1).clickable()
    r.icon("ReconTargetArt", 8, 6, 72, "Ghost_Reveal")
    r.text("RevealedTargetNameText", "Hidden device", 90, 10, 210, 30, 24)
    r.text("RevealedTargetCoordinatesText", "Scout to get its position", 90, 44, 210, 22, 16, SOFT)
    r.text("RevealedTargetRiskText", "Reveal (3)", 296, 10, 80, 30, 20, SUN, RIGHT)
    d.button("RequestReconButton", "Send scout drone", 14, 124, 402, 58, cost="2")
    s.save()


def attack():
    s = Screen("05_AttackCardsScreen", 316)
    s.message("AttackPromptText", "Choose a card")
    d = s.dock
    p = d.panel("SelectedTargetPanel", 14, 0, 402, 60, CARD, .96, br=12, touch=1).clickable()
    p.text("SelectedTargetText", "HQ, port 23 telnet", 14, 5, 270, 28, 22)
    p.text("SelectedTargetCoordinatesText", "Position 0.60, 0.00, -1.20 m", 14, 33, 270, 20, 15, SOFT)
    p.text("SelectedTargetLabel", "Change target", 276, 0, 106, 60, 17, SUN, RIGHT)
    d.text("AttackHintText", "The bright cards work on this target", 16, 66, 398, 20, 16, SOFT)
    cards(d, 94, [("SpyCardButton", "Spy", "TitleText", "Ready", "AvailabilityBadgeText", "Scout_Drone", "3"),
                  ("DroneSwarmCardButton", "Swarm", "TitleText", "Ready", "AvailabilityBadgeText", "Drone_Swarm", "4"),
                  ("SapperBotCardButton", "Sapper", "TitleText", "Not here", "AvailabilityBadgeText", "Sapper_Bot", "5"),
                  ("ArtilleryCardButton", "Artillery", "TitleText", "Ready", "AvailabilityBadgeText", "Port_House_Fortress", "6")])
    d.button("ConfirmAttackButton", "Choose a card", 14, 230, 402, 58, RED)
    s.save()


def defences():
    s = Screen("06_DefensesScreen", 278)
    s.message("DefencePromptText", "All quiet. Stay ready")
    a = s.top.panel("IncomingAttackPanel", 0, 92, 430, 78, RED, br=18)
    a.text("IncomingAttackText", "Drone swarm incoming\nHQ, port 23", 18, 8, 306, 62, 25)
    a.text("IncomingAttackTimerText", "15", 326, 4, 84, 70, 56, align=RIGHT)
    d = s.dock
    p = d.panel("DeviceHealthPanel", 14, 0, 402, 46, CARD, .96, br=12, touch=1).clickable()
    p.text("DeviceHealthText", "HQ health 100%", 14, 0, 170, 46, 20)
    p.text("FirewallStateText", "4 online, 0 captured", 190, 0, 194, 46, 17, SOFT, RIGHT)
    cards(d, 56, [("RepairFirewallButton", "New password", "TitleText", "No attack", "StatusText", "Router_Device", "2"),
                  ("RepairRouterButton", "Quarantine", "TitleText", "No attack", "StatusText", "Firewall_Wall", "1"),
                  ("RepairCameraButton", "Rebuild", "TitleText", "Nothing lost", "StatusText", "Port_House_Fortress", "3")],
          cost_name="CostChipText")
    d.button("LockGateButton", "Lock gate 23", 14, 192, 402, 58, cost="3")
    s.save()


def report():
    s = Screen("07_MatchReportScreen", 560, header=False, sheet=True)
    s.top.text("ReportTitleText", "Match report", 18, 60, 394, 72, 62)
    d = s.dock
    d.text("WinnerText", "Blue held the HQ", 18, 18, 340, 40, 35)
    d.text("ScoreText", "1 blocked, 0 landed", 18, 60, 200, 24, 19, SOFT)
    d.text("DeviceCountText", "4 of 4 devices safe", 212, 60, 200, 24, 19, SOFT, RIGHT)
    d.text("TimelineTitleText", "Last moments", 18, 100, 394, 28, 23)
    samples = (("BuildEvent", "0:10", "Blue network ready"), ("ReconEvent", "2:45", "Watchtower revealed"),
               ("FirewallEvent", "5:18", "Attack blocked on HQ port 23"), ("RescanEvent", "8:52", "Blue wins"))
    for i, (name, time, title) in enumerate(samples):
        c = d.panel(name + "TimelineCard", 18, 134 + i * 62, 394, 56, CARD)
        c.text(name + "TimeText", time, 12, 0, 60, 56, 22, SUN)
        c.text(name + "TitleText", title, 76, 4, 308, 48, 19, wrap=1)
    d.text("ScanAndRescanResultsText", "2 defences used, 1 checked by a real scan", 18, 390, 394, 44, 17, SOFT, wrap=1)
    d.button("ReturnToResultsButton", "Back to results", 14, 474, 402, 58)
    s.save()


def result(name, prefix, title, reason, color, art):
    s = Screen(name, 252, header=False)
    s.top.panel("HeaderShade", 0, 0, 430, 230, INK, .8, bottom=0)
    s.top.text(prefix + "TitleText", title, 18, 56, 394, 92, 84)
    s.top.text(prefix + "ReasonText", reason, 20, 148, 392, 52, 20, wrap=1, valign=256)
    d = s.dock
    for i, (key, value, label) in enumerate((("HqHealth", "100%", "HQ health"), ("Devices", "4 / 4", "Devices safe"), ("Credits", "4", "Credits left"))):
        d.text(prefix + key + "Value", value, 18 + i * 134, 0, 126, 48, 42)
        d.text(prefix + key + "Label", label, 18 + i * 134, 46, 126, 22, 16, SOFT)
    d.button("OpenMatchReportButton", "Match report", 14, 86, 402, 58, color)
    d.button("ReturnToRoomButton", "Play again", 14, 152, 402, 58, WHITE, INK, team=0)
    s.save()


def lobby():
    s = Screen("10_LobbyScreen", 470, header=False, sheet=True)
    s.top.panel("HeaderShade", 0, 0, 430, 230, INK, .8, bottom=0)
    s.top.text("GameTitleText", "IoT Siege", 18, 56, 394, 92, 84)
    d = s.dock
    d.text("LobbyConnectionTitleText", "Join a match", 18, 18, 340, 42, 37)
    d.text("ConnectStatusText", "Ask the game host for your team code", 18, 60, 394, 26, 18, SUN)
    f = d.box("ConnectForm", 0, 96, 430, 200)
    f.text("ServerAddressLabelText", "Server address", 18, 0, 394, 22, 17, SOFT)
    f.input("ServerAddressInput", "ws://192.168.x.x:18080/ws", 18, 24, 394, 52)
    f.text("MatchCodeLabelText", "Team code", 18, 90, 394, 22, 17, SOFT)
    f.input("MatchCodeInput", "XXXXX-XXXXX", 18, 114, 394, 52)
    r = d.box("ReadyForm", 0, 96, 430, 200, active=False)
    r.text("LobbyStatusText", "Press Ready when you are set", 18, 4, 394, 32, 24)
    r.text("OpponentStatusText", "Red team is connected, not ready", 18, 40, 394, 26, 19, SOFT)
    r.button("ReadyButton", "Ready", 14, 110, 402, 58)
    f.button("ConnectButton", "Connect", 14, 286, 402, 58)
    r.button("LeaveButton", "Leave the match", 14, 286, 402, 58, CARD, team=0)
    s.save()


META = {
    "UI/Scripts/CutPanel.cs": CUT_PANEL, "UI/Scripts/PipMeter.cs": PIP_METER, "UI/Scripts/ScreenFont.cs": SCREEN_FONT,
    "UI/Member4/card_atlas.png": ATLAS, "UI/Member4/Fonts/BarlowCondensed-SemiBold.ttf": FONT,
    "UI/Member4/Fonts/OFL.txt": guid("OFL.txt"), "UI/Scripts": guid("Scripts"), "UI/Member4": guid("Member4"),
    "UI/Member4/Fonts": guid("Fonts"),
}


def metas():
    """Writes missing .meta files so every clone of the project uses the same ids."""
    for path, value in META.items():
        target = os.path.join(ROOT, path + ".meta")
        if os.path.exists(target) or not os.path.exists(os.path.join(ROOT, path)):
            continue
        text = "fileFormatVersion: 2\nguid: %s\n" % value
        if path.endswith(".png"):
            text += ("TextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 0\n    sRGBTexture: 1\n  isReadable: 0\n"
                     "  maxTextureSize: 1024\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 1\n    aniso: 1\n    wrapU: 1\n    wrapV: 1\n    wrapW: 1\n"
                     "  nPOTScale: 0\n  alphaUsage: 1\n  alphaIsTransparency: 1\n  textureType: 2\n  textureShape: 1\n")
        elif path.endswith(".ttf"):
            text += ("TrueTypeFontImporter:\n  serializedVersion: 4\n  fontSize: 16\n  forceTextureCase: -2\n  characterSpacing: 0\n"
                     "  characterPadding: 1\n  includeFontData: 1\n  fontNames:\n  - Barlow Condensed SemiBold\n  fallbackFontReferences: []\n")
        elif os.path.isdir(os.path.join(ROOT, path)):
            text += "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n"
        with open(target, "w", newline="\n") as file:
            file.write(text)


if __name__ == "__main__":
    metas()
    build()
    hide()
    inspector()
    recon()
    attack()
    defences()
    report()
    result("08_VictoryScreen", "Victory", "You win!", "The HQ held until time ran out.", BLUE, "Shield_Dome")
    result("09_DefeatScreen", "Defeat", "You lost", "Red captured the HQ before time ran out.", BLUE, "Captured_Flag_VFX")
    lobby()
    print("Wrote", len(ROOT_IDS), "screens to", OUT)
