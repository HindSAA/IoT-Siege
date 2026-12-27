using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the mobile Canvas prefabs for Member 4's UI handoff.
/// The lobby can join the game server; the remaining controls are named handoff points for Member 5.
/// </summary>
public static class Member4UiScreenPrefabBuilder
{
    private const string OutputFolder = "Assets/Prefabs/Member4_UI";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    private static readonly Color Navy = Hex("091422");
    private static readonly Color PanelFill = WithAlpha(Hex("122238"), 0.62f);
    private static readonly Color PanelRaised = WithAlpha(Hex("172A40"), 0.75f);
    private static readonly Color Border = Hex("30465F");
    private static readonly Color White = Hex("EAF2FB");
    private static readonly Color Muted = Hex("91A5BC");
    private static readonly Color Blue = Hex("39A7FF");
    private static readonly Color Red = Hex("FF6576");
    private static readonly Color Cyan = Hex("73E2FF");
    private static readonly Color Amber = Hex("FFB84D");
    private static readonly Color Green = Hex("4ED597");

    private static TMP_FontAsset font;
    private static Sprite uiSprite;

    [MenuItem("IoT Siege/Build Member 4 UI Screen Prefabs")]
    public static void BuildAll()
    {
        BuildRequestedPrefabs();
        EditorUtility.DisplayDialog("Member 4 UI prefabs ready",
            "Ten mobile Canvas prefabs were saved to Assets/Prefabs/Member4_UI.\n\nThe lobby can join the game server; named game controls are ready for Member 5 to bind.", "OK");
    }

    /// <summary>Batch-mode entry point for building prefabs without opening the Editor UI.</summary>
    public static void BuildForBatchMode()
    {
        BuildRequestedPrefabs();
        Debug.Log("Built ten visual-only Member 4 UI Canvas prefabs at " + OutputFolder + ".");
    }

    private static void BuildRequestedPrefabs()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(OutputFolder);
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) font = TMP_Settings.defaultFontAsset;
        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        Save("01_BuildScreen", BuildScreen("Build", "BLUE  /  DEFENDER", 0, BuildScreenContent));
        Save("02_HideScreen", BuildScreen("Hide", "BLUE  /  DEFENDER", 1, HideScreenContent));
        Save("03_DeviceInspectorScreen", BuildScreen("Device inspector", "BLUE  /  DEFENDER", 1, InspectorScreenContent));
        Save("04_ReconScreen", BuildScreen("Recon", "BLUE  /  DEFENDER", 2, ReconScreenContent));
        Save("05_AttackCardsScreen", BuildScreen("Battle / attack cards", "RED  /  ATTACKER", 3, AttackScreenContent));
        Save("06_DefensesScreen", BuildScreen("Battle / defenses", "BLUE  /  DEFENDER", 3, DefensesScreenContent));
        Save("07_MatchReportScreen", BuildScreen("Match report", "MATCH REPORT", 4, ReportScreenContent));
        Save("08_VictoryScreen", BuildScreen("Victory", "BLUE  /  DEFENDER", 4, VictoryScreenContent));
        Save("09_DefeatScreen", BuildScreen("Defeat", "RED  /  ATTACKER", 4, DefeatScreenContent));
        Save("10_LobbyScreen", BuildScreen("Lobby", "LOBBY  /  CONNECT", -1, LobbyScreenContent));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static GameObject BuildScreen(string title, string team, int activePhase, Action<RectTransform> content)
    {
        var root = new GameObject(title + " | Member 4 visual screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        canvas.sortingOrder = 0;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(430f, 932f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(430f, 932f);
        root.AddComponent<GameServerCoordinateView>();
        if (title.Equals("Lobby", StringComparison.OrdinalIgnoreCase))
            root.AddComponent<GameServerLobbyBinder>();

        // Leave the AR/game view visible through the screen canvas. Cards stay legible while the
        // full-page layer no longer paints an opaque slab over the camera feed.
        var body = Panel(root.transform, "ScreenBackdrop", 0, 0, 430, 932, WithAlpha(Hex("07111D"), 0.06f), false);
        AddAtmosphere(body, team.IndexOf("RED", StringComparison.OrdinalIgnoreCase) >= 0 ? Red : Blue);
        AddHeader(body, title.ToUpperInvariant(), team, activePhase);
        content(body);
        AddBottomNavigation(body, activePhase);
        return root;
    }

    private static void AddHeader(RectTransform parent, string title, string team, int activePhase)
    {
        var accent = team.IndexOf("RED", StringComparison.OrdinalIgnoreCase) >= 0 ? Red : Blue;
        Panel(parent, "HeaderGlow", 0, 0, 430, 150, WithAlpha(Hex("0B1929"), 0.76f), false);
        Dot(parent, "TeamStatusDot", 24, 25, 9, accent);
        Text(parent, "ProjectNameText", "IoT SIEGE", 42, 17, 128, 28, 15, White, true, TextAlignmentOptions.Left);
        Panel(parent, "TeamBadge", 256, 17, 150, 28, PanelRaised, true, accent);
        Text(parent, "ActiveTeamText", team, 263, 21, 137, 20, 10, accent, true, TextAlignmentOptions.Center);
        Panel(parent, "HeaderDivider", 22, 59, 386, 1, Border, false);

        var phases = new[] { "BUILD", "HIDE", "RECON", "BATTLE", "REPORT" };
        for (var i = 0; i < phases.Length; i++)
        {
            var x = 22 + i * 78;
            var phaseColor = i <= activePhase ? accent : Hex("26384C");
            Panel(parent, "PhaseProgress_" + phases[i], x, 72, 70, 5, phaseColor, true);
            Text(parent, "PhaseLabel_" + phases[i], phases[i], x - 1, 82, 72, 15, 8,
                i == activePhase ? White : Muted, i == activePhase, TextAlignmentOptions.Center);
        }

        Text(parent, "ScreenTitleText", title, 24, 107, 277, 31, 19, White, true, TextAlignmentOptions.Left);
        Panel(parent, "PhaseTimerChip", 320, 105, 88, 31, PanelRaised, true, Border);
        Text(parent, "PhaseTimeRemainingText", "10:00", 325, 109, 78, 22, 13, White, true, TextAlignmentOptions.Center);
        // Keep the established binding name; Red's resource is energy.
        var resourceName = team.IndexOf("RED", StringComparison.OrdinalIgnoreCase) >= 0 ? "ENERGY" : "CREDITS";
        Text(parent, "CreditsText", resourceName + "   450", 250, 140, 158, 22, 10, Amber, true, TextAlignmentOptions.Right);
    }

    private static void AddAtmosphere(RectTransform parent, Color accent)
    {
        Panel(parent, "BackgroundGridTint", 0, 150, 430, 710, WithAlpha(Hex("0B1726"), 0.05f), false);
        for (var i = 0; i < 10; i++)
            Panel(parent, "GridLine_H_" + i, 0, 186 + i * 62, 430, 1, WithAlpha(Hex("7188A1"), 0.08f), false);
        for (var i = 0; i < 6; i++)
            Panel(parent, "GridLine_V_" + i, 20 + i * 78, 150, 1, 710, WithAlpha(Hex("7188A1"), 0.06f), false);
        Panel(parent, "AccentEdge", 0, 149, 430, 2, WithAlpha(accent, 0.55f), false);
    }

    private static void BuildScreenContent(RectTransform parent)
    {
        RoomPanel(parent, "BuildRoomPreview", 20, 157, 390, 246, "SHARED ROOM  /  LIVE ANCHOR");
        Text(parent, "BuildPromptText", "DEPLOY YOUR DEFENSE", 24, 414, 250, 22, 12, White, true, TextAlignmentOptions.Left);
        Text(parent, "BuildHintText", "Select a device, then place it on the shared room anchor.", 24, 438, 382, 20, 9, Muted, false, TextAlignmentOptions.Left);
        Text(parent, "SharedAnchorStatusText", "ANCHOR ONLINE  /  READY", 24, 462, 205, 17, 9, Green, true, TextAlignmentOptions.Left);
        Text(parent, "PlacedDeviceCountText", "DEVICES PLACED   0 / 4", 235, 462, 171, 17, 9, Muted, false, TextAlignmentOptions.Right);

        DeviceCard(parent, "RouterCardButton", "ROUTER", "NETWORK GATEWAY", "120 CR", 22, 486, Blue, true);
        DeviceCard(parent, "IPCameraCardButton", "IP CAMERA", "RECON SENSOR", "90 CR", 222, 486, Cyan, false);
        DeviceCard(parent, "SmartPlugCardButton", "SMART PLUG", "SMART DEVICE", "60 CR", 22, 568, Blue, false);
        DeviceCard(parent, "SmartSpeakerCardButton", "SMART SPEAKER", "SMART DEVICE", "80 CR", 222, 568, Blue, false);

        Text(parent, "ProtectionOptionsTitleText", "PROTECT SELECTED DEVICE", 24, 655, 382, 18, 10, White, true, TextAlignmentOptions.Left);
        ProtectionButton(parent, "PasswordButton", "SET PASSWORD", "40 CR", 22, 677, Blue);
        ProtectionButton(parent, "TelnetOffButton", "DISABLE TELNET", "30 CR", 222, 677, Cyan);
        ProtectionButton(parent, "FirmwareButton", "PATCH FIRMWARE", "60 CR", 22, 725, Blue);
        ProtectionButton(parent, "StreamPasswordButton", "SECURE STREAM", "45 CR", 222, 725, Cyan);

        Button(parent, "PlaceDeviceButton", "PLACE DEVICE", 22, 793, 186, 46, Blue, Navy, 10);
        Button(parent, "EndBuildButton", "END BUILD", 222, 793, 186, 46, PanelRaised, White, 10, Border);
    }

    private static void HideScreenContent(RectTransform parent)
    {
        RoomPanel(parent, "HideRoomPreview", 20, 157, 390, 292, "CHOOSE A HIDING SPOT");
        Text(parent, "HideInstructionText", "Pick an object for the defender devices to hide in.", 24, 464, 382, 22, 10, White, true, TextAlignmentOptions.Left);
        SpotCard(parent, "ClockSpotButton", "HIDDEN CLOCK", "LOW PROFILE  /  INTERIOR", "AI MATCH  92%", 22, 497, Amber);
        SpotCard(parent, "PlantSpotButton", "HIDDEN PLANT", "FOLIAGE  /  NEAR WINDOW", "AI MATCH  87%", 22, 562, Green);
        SpotCard(parent, "BookSpotButton", "HIDDEN BOOK", "PAPERBACK  /  SHELF", "AI MATCH  84%", 22, 627, Cyan);
        Panel(parent, "SelectedSpotPanel", 22, 697, 386, 43, PanelFill, true, Border);
        Text(parent, "SelectedSpotText", "SELECT A SPOT TO CONTINUE", 36, 709, 355, 18, 10, Muted, true, TextAlignmentOptions.Left);
        Button(parent, "ConfirmHidingSpotButton", "CONFIRM HIDING SPOT", 22, 763, 386, 52, Blue, Navy, 13);
    }

    private static void LobbyScreenContent(RectTransform parent)
    {
        Panel(parent, "LobbyConnectionPanel", 20, 157, 390, 334, PanelFill, true, Border);
        Text(parent, "LobbyConnectionTitleText", "CONNECT TO MATCH", 38, 174, 350, 22, 12, White, true, TextAlignmentOptions.Left);
        Text(parent, "ServerAddressLabelText", "SERVER ADDRESS", 38, 207, 350, 16, 8, Muted, true, TextAlignmentOptions.Left);
        InputField(parent, "ServerAddressInput", "ws://192.168.x.x:18080/ws", 36, 228, 358, 46);
        Text(parent, "MatchCodeLabelText", "MATCH CODE", 38, 291, 350, 16, 8, Muted, true, TextAlignmentOptions.Left);
        InputField(parent, "MatchCodeInput", "XXXXX-XXXXX", 36, 312, 358, 46);
        Button(parent, "ConnectButton", "CONNECT", 36, 372, 358, 48, Blue, Navy, 11);
        Text(parent, "ConnectStatusText", "NOT CONNECTED", 38, 435, 354, 18, 9, Muted, true, TextAlignmentOptions.Left);

        Panel(parent, "LobbyStatusPanel", 20, 511, 390, 99, PanelRaised, true, Border);
        Dot(parent, "LobbyStatusDot", 39, 531, 10, Blue);
        Text(parent, "LobbyStatusText", "WAITING FOR BOTH TEAMS", 58, 522, 326, 20, 10, White, true, TextAlignmentOptions.Left);
        Text(parent, "OpponentStatusText", "RED TEAM  /  CONNECTED, NOT READY", 58, 551, 326, 20, 8, Muted, false, TextAlignmentOptions.Left);
        Button(parent, "ReadyButton", "READY", 22, 639, 386, 54, Green, Navy, 13);
        Text(parent, "LobbyHelpText", "Share the same match code with your opponent.", 28, 709, 374, 18, 8, Muted, false, TextAlignmentOptions.Center);
    }

    private static void InspectorScreenContent(RectTransform parent)
    {
        Panel(parent, "DeviceInspectorPanel", 16, 158, 398, 670, PanelFill, true, Border);
        Text(parent, "InspectorSectionLabel", "DEVICE INSPECTOR  /  GATE-04", 34, 180, 360, 22, 10, Cyan, true, TextAlignmentOptions.Left);
        Text(parent, "DeviceNameText", "PORT HOUSE GATE", 34, 211, 332, 31, 19, White, true, TextAlignmentOptions.Left);
        Button(parent, "CloseInspectorButton", "×", 370, 203, 30, 30, PanelRaised, White, 18);
        Text(parent, "DeviceAddressText", "192.168.04.01  ·  DEFENDER NETWORK", 34, 245, 354, 18, 9, Muted, false, TextAlignmentOptions.Left);
        Text(parent, "DeviceWorldPositionText", "POSITION  X --   Y --   Z --", 34, 266, 354, 16, 8, Cyan, true, TextAlignmentOptions.Left);
        Panel(parent, "RiskStatePanel", 34, 290, 362, 46, WithAlpha(Hex("3A1A27"), 0.76f), true, Red);
        Dot(parent, "RiskStateIndicator", 51, 308, 10, Red);
        Text(parent, "RiskStateText", "EXPOSED  /  REVIEW REQUIRED", 69, 301, 305, 25, 11, Red, true, TextAlignmentOptions.Left);

        FieldRow(parent, "Ports", "PortsListText", "22  ·  80  ·  443", 34, 354, Cyan);
        FieldRow(parent, "Services", "ServicesListText", "SSH  ·  HTTP  ·  HTTPS", 34, 424, Blue);
        FieldRow(parent, "Versions", "VersionsListText", "OpenSSH 8.2  ·  nginx 1.18", 34, 494, Muted);
        FieldRow(parent, "CVE IDs", "CVEListText", "CVE-2021-41773  ·  REVIEW", 34, 564, Amber);
        Text(parent, "InspectorResultNoteText", "Sample values for layout only. Bind live scan findings before presenting results.", 34, 637, 352, 43, 9, Muted, false, TextAlignmentOptions.Left);
        Panel(parent, "RepairOptionsPanel", 34, 698, 362, 102, PanelRaised, true, Border);
        Text(parent, "RepairOptionsTitleText", "AVAILABLE REPAIR", 50, 712, 330, 19, 10, White, true, TextAlignmentOptions.Left);
        Text(parent, "RepairOptionsText", "Patch gate service  ·  Cost 80 credits", 50, 738, 330, 22, 10, Muted, false, TextAlignmentOptions.Left);
        Button(parent, "RequestRepairButton", "REQUEST REPAIR  ·  80 CR", 50, 765, 330, 34, Blue, Navy, 10);
    }

    private static void ReconScreenContent(RectTransform parent)
    {
        Panel(parent, "ReconStatusPanel", 20, 158, 390, 68, PanelFill, true, Border);
        Dot(parent, "ReconStatusDot", 39, 182, 11, Cyan);
        Text(parent, "ScanStateText", "SCAN READY  /  GHOST MARKER IDLE", 58, 173, 332, 21, 11, White, true, TextAlignmentOptions.Left);
        Text(parent, "DroneStateText", "SCOUT DRONE  ·  STANDBY", 58, 197, 326, 18, 9, Muted, false, TextAlignmentOptions.Left);

        Panel(parent, "RadarPanel", 20, 244, 390, 408, WithAlpha(Hex("0C1B2B"), 0.72f), true, Border);
        Text(parent, "RadarTitleText", "GHOST REVEAL  /  AREA SCAN", 40, 262, 350, 21, 10, Cyan, true, TextAlignmentOptions.Left);
        RadarRing(parent, "RadarOuterRing", 215, 448, 258, WithAlpha(Cyan, 0.28f));
        RadarRing(parent, "RadarMidRing", 215, 448, 188, WithAlpha(Cyan, 0.42f));
        RadarRing(parent, "RadarInnerRing", 215, 448, 112, WithAlpha(Cyan, 0.60f));
        Panel(parent, "RadarSweepV", 214, 333, 1, 230, WithAlpha(Cyan, 0.25f), false);
        Panel(parent, "RadarSweepH", 100, 447, 230, 1, WithAlpha(Cyan, 0.25f), false);
        Dot(parent, "RadarTargetMarker", 276, 402, 13, Red);
        Dot(parent, "RadarFriendlyMarker", 151, 479, 11, Blue);
        Text(parent, "RadarTargetLabel", "GATE 04", 288, 400, 82, 18, 9, Red, true, TextAlignmentOptions.Left);
        Text(parent, "RadarLegendText", "CYAN  GHOST REVEAL      RED  TARGET", 40, 611, 352, 18, 9, Muted, false, TextAlignmentOptions.Center);

        Text(parent, "RevealedTargetsText", "REVEALED TARGETS   1", 24, 671, 382, 20, 11, White, true, TextAlignmentOptions.Left);
        Panel(parent, "ReconTargetRow", 22, 701, 386, 68, PanelFill, true, Border);
        Text(parent, "RevealedTargetNameText", "PORT HOUSE  /  GATE-04", 38, 710, 250, 18, 10, White, true, TextAlignmentOptions.Left);
        Text(parent, "RevealedTargetRiskText", "REVIEW", 302, 714, 82, 19, 9, Amber, true, TextAlignmentOptions.Right);
        Text(parent, "RevealedTargetCoordinatesText", "X --.--   Y --.--   Z --.--", 38, 739, 214, 16, 8, Cyan, true, TextAlignmentOptions.Left);
        Text(parent, "ResultTimeRemainingText", "EXPIRES 00:30", 262, 739, 122, 16, 8, Muted, false, TextAlignmentOptions.Right);
        Button(parent, "RequestReconButton", "REQUEST RECON SCAN", 22, 789, 386, 48, Cyan, Navy, 12);
    }

    private static void AttackScreenContent(RectTransform parent)
    {
        Panel(parent, "SelectedTargetPanel", 20, 157, 390, 82, PanelFill, true, Border);
        Text(parent, "SelectedTargetLabel", "SELECTED TARGET", 36, 165, 160, 15, 8, Muted, true, TextAlignmentOptions.Left);
        Text(parent, "SelectedTargetText", "PORT HOUSE  /  GATE-04", 36, 183, 355, 20, 10, White, true, TextAlignmentOptions.Left);
        Text(parent, "SelectedTargetCoordinatesText", "WORLD POSITION  X --.--   Y --.--   Z --.--", 36, 208, 355, 17, 8, Cyan, true, TextAlignmentOptions.Left);
        AttackCard(parent, "SpyCardButton", "SPY", "RECON / INTELLIGENCE", "60 EN", "Requires an available target", 249, Red, false);
        AttackCard(parent, "ArtilleryCardButton", "ARTILLERY", "AREA ATTACK", "120 EN", "Requires a revealed target", 357, Red, false);
        AttackCard(parent, "DroneSwarmCardButton", "DRONE SWARM", "DISTRACTION", "60 EN", "Requires a visible unlocked target", 465, Red, false);
        AttackCard(parent, "SapperBotCardButton", "SAPPER BOT", "BREACH UNIT", "120 EN", "Requires Recon level 2", 573, Muted, true);
        Panel(parent, "AttackCreditSummary", 22, 680, 386, 43, PanelRaised, true, Border);
        Text(parent, "AttackCreditSummaryText", "AVAILABLE ENERGY   450", 38, 690, 354, 21, 10, Amber, true, TextAlignmentOptions.Left);
        Button(parent, "ConfirmAttackButton", "CONFIRM ATTACK CARD", 22, 773, 386, 48, Red, Navy, 12);
    }

    private static void DefensesScreenContent(RectTransform parent)
    {
        Panel(parent, "IncomingAttackPanel", 20, 157, 390, 68, WithAlpha(Hex("241B25"), 0.76f), true, Red);
        Dot(parent, "IncomingAttackIndicator", 39, 180, 11, Red);
        Text(parent, "IncomingAttackText", "INCOMING ATTACK  /  SPY", 59, 169, 322, 20, 10, White, true, TextAlignmentOptions.Left);
        Text(parent, "IncomingAttackTimerText", "IMPACT IN  00:18", 59, 192, 322, 18, 9, Amber, true, TextAlignmentOptions.Left);

        Panel(parent, "DeviceHealthPanel", 20, 238, 390, 63, PanelFill, true, Border);
        Text(parent, "DeviceHealthTitleText", "PORT HOUSE  /  DEVICE HEALTH", 36, 246, 350, 16, 9, White, true, TextAlignmentOptions.Left);
        Text(parent, "DeviceHealthText", "HQ INTEGRITY   72%", 36, 267, 190, 17, 9, Green, true, TextAlignmentOptions.Left);
        Panel(parent, "DeviceHealthBarTrack", 245, 273, 145, 7, Hex("27384B"), true);
        Panel(parent, "DeviceHealthBar", 245, 273, 104, 7, Green, true);

        Panel(parent, "FirewallStatePanel", 20, 314, 390, 70, PanelFill, true, Border);
        Dot(parent, "FirewallStateDot", 39, 335, 10, Blue);
        Text(parent, "FirewallTitleText", "FIREWALL  /  DEFENDER", 58, 324, 318, 18, 10, White, true, TextAlignmentOptions.Left);
        Text(parent, "FirewallStateText", "ACTIVE  ·  ATTACK PATH BLOCKED", 58, 347, 318, 17, 8, Green, true, TextAlignmentOptions.Left);
        Text(parent, "FirewallRepairCostText", "REBUILD  120 CR", 58, 366, 318, 14, 7, Muted, false, TextAlignmentOptions.Left);

        Button(parent, "LockGateButton", "", 20, 396, 390, 68, Blue, Navy, 11, Cyan);
        Text(parent, "LockGateButtonLabel", "LOCK GATE  /  DEFEND HQ", 38, 408, 248, 24, 12, White, true, TextAlignmentOptions.Left);
        Panel(parent, "LockGateButtonCostChip", 300, 409, 90, 28, Navy, true, Cyan);
        Text(parent, "LockGateButtonCostText", "80 CR", 306, 414, 78, 18, 10, Cyan, true, TextAlignmentOptions.Center);

        Text(parent, "DefenseOptionsTitleText", "REPAIR OPTIONS", 24, 480, 350, 20, 10, White, true, TextAlignmentOptions.Left);
        DefenseCard(parent, "RepairFirewallButton", "REBUILD FIREWALL", "Restore the barrier panel", "120 CR", 22, 506, Blue);
        DefenseCard(parent, "RepairRouterButton", "REPAIR ROUTER", "Restore device service", "80 CR", 22, 588, Cyan);
        DefenseCard(parent, "RepairCameraButton", "REPAIR IP CAMERA", "Restore scan sensor", "90 CR", 22, 670, Cyan);
        Panel(parent, "DefenseTurnPanel", 22, 760, 386, 44, PanelRaised, true, Border);
        Text(parent, "TurnTimeRemainingText", "DEFENDER TURN  ·  00:42", 38, 771, 345, 21, 10, Amber, true, TextAlignmentOptions.Left);
    }

    private static void ReportScreenContent(RectTransform parent)
    {
        Panel(parent, "MatchSummaryPanel", 20, 158, 390, 108, PanelFill, true, Border);
        Text(parent, "WinnerText", "MATCH REPORT  /  BLUE HELD HQ", 36, 174, 352, 23, 12, White, true, TextAlignmentOptions.Left);
        Text(parent, "ScoreText", "FINAL SCORE   3 : 1", 36, 207, 208, 21, 11, Blue, true, TextAlignmentOptions.Left);
        Text(parent, "DeviceCountText", "DEVICES  4 / 4", 256, 207, 132, 21, 10, Green, true, TextAlignmentOptions.Right);

        Text(parent, "TimelineTitleText", "EVENT TIMELINE", 24, 289, 346, 23, 12, White, true, TextAlignmentOptions.Left);
        TimelineRow(parent, "BuildEvent", "00:10", "Router and camera placed", "DEFENDER  /  BUILD", 326, Blue, "OpenBuildEventButton");
        TimelineRow(parent, "ReconEvent", "02:45", "Gate 04 revealed by recon", "SCAN  /  REVIEW", 422, Cyan, "OpenReconEventButton");
        TimelineRow(parent, "FirewallEvent", "05:18", "Attack path blocked by firewall", "DEFENSE  /  BLOCKED", 518, Green, "OpenDefenseEventButton");
        TimelineRow(parent, "RescanEvent", "08:52", "Re-scan confirmed gate locked", "RE-SCAN  /  SAFE", 614, Amber, "OpenRescanEventButton");

        Panel(parent, "RescanResultPanel", 22, 723, 386, 66, PanelRaised, true, Border);
        Text(parent, "ScanAndRescanResultsText", "SCAN: REVIEW FOUND  ·  RE-SCAN: SAFE", 38, 737, 354, 20, 10, White, true, TextAlignmentOptions.Left);
        Text(parent, "ReportDataDisclaimerText", "Layout sample only. Bind to the authoritative match and security results.", 38, 761, 354, 20, 8, Muted, false, TextAlignmentOptions.Left);
        Button(parent, "ReturnToResultsButton", "BACK TO RESULTS", 22, 808, 386, 48, Blue, Navy, 11);
    }

    private static void VictoryScreenContent(RectTransform parent)
    {
        ResultHero(parent, "VictoryHero", Blue, "✓");
        Text(parent, "VictoryTitleText", "BLUE WINS", 35, 398, 360, 48, 32, Blue, true, TextAlignmentOptions.Center);
        Text(parent, "VictoryReasonText", "HQ held until the timer ended", 35, 448, 360, 24, 13, White, true, TextAlignmentOptions.Center);
        Text(parent, "VictorySummaryText", "The firewall blocked the attack path.\nThe re-scan confirmed the gate was locked.", 38, 482, 354, 48, 10, Muted, false, TextAlignmentOptions.Center);
        ResultStats(parent, "Victory", Green);
        Text(parent, "VictoryReportStatusText", "MATCH REPORT  /  AVAILABLE", 38, 699, 354, 21, 10, Muted, true, TextAlignmentOptions.Center);
        Button(parent, "OpenMatchReportButton", "OPEN MATCH REPORT", 22, 751, 386, 49, Blue, Navy, 12);
        Button(parent, "ReturnToRoomButton", "RETURN TO ROOM", 22, 811, 386, 45, PanelRaised, White, 11, Border);
    }

    private static void DefeatScreenContent(RectTransform parent)
    {
        ResultHero(parent, "DefeatHero", Red, "×");
        Text(parent, "DefeatTitleText", "RED CAPTURED HQ", 30, 398, 370, 48, 28, Red, true, TextAlignmentOptions.Center);
        Text(parent, "DefeatReasonText", "The gate was breached before time", 35, 448, 360, 24, 13, White, true, TextAlignmentOptions.Center);
        Text(parent, "DefeatSummaryText", "Review the event timeline and device losses.\nUse the report to trace the breach.", 38, 482, 354, 48, 10, Muted, false, TextAlignmentOptions.Center);
        ResultStats(parent, "Defeat", Red);
        Text(parent, "DefeatReportStatusText", "MATCH REPORT  /  AVAILABLE", 38, 699, 354, 21, 10, Muted, true, TextAlignmentOptions.Center);
        Button(parent, "OpenMatchReportButton", "OPEN MATCH REPORT", 22, 751, 386, 49, Red, Navy, 12);
        Button(parent, "ReturnToRoomButton", "RETURN TO ROOM", 22, 811, 386, 45, PanelRaised, White, 11, Border);
    }

    private static void RoomPanel(RectTransform parent, string name, float x, float y, float width, float height, string caption)
    {
        Panel(parent, name, x, y, width, height, Hex("CFC4B0"), true, Border);
        Panel(parent, name + "Floor", x, y + height * 0.63f, width, height * 0.37f, Hex("A99A82"), false);
        Panel(parent, name + "BackWall", x + 12, y + 18, width - 24, height * 0.56f, Hex("DDD4C4"), false);
        Panel(parent, name + "WindowFrame", x + width - 86, y + 30, 60, height * 0.43f, Hex("F2EBDD"), true, Hex("B0A48F"));
        Panel(parent, name + "WindowGlass", x + width - 80, y + 36, 48, height * 0.38f, Hex("A8C1D0"), false);
        Panel(parent, name + "Console", x + 46, y + height * 0.39f, 138, 56, Hex("697787"), true, Hex("D6DDDF"));
        Panel(parent, name + "ConsoleFront", x + 54, y + height * 0.39f + 39, 122, 24, Hex("394A5B"), true);
        for (var i = 0; i < 4; i++) Panel(parent, name + "ConsoleLED_" + i, x + 68 + i * 17, y + height * 0.39f + 48, 7, 4, i == 0 ? Green : Blue, true);
        Panel(parent, name + "Shelf", x + 224, y + height * 0.57f, 100, 14, Hex("81745F"), true);
        Panel(parent, name + "ShelfSupportA", x + 235, y + height * 0.60f, 8, 42, Hex("81745F"), false);
        Panel(parent, name + "ShelfSupportB", x + 305, y + height * 0.60f, 8, 42, Hex("81745F"), false);
        Dot(parent, name + "AnchorRing", x + width * 0.50f - 18, y + height * 0.66f - 18, 36, WithAlpha(Blue, 0.7f));
        Dot(parent, name + "AnchorPoint", x + width * 0.50f - 6, y + height * 0.66f - 6, 12, Blue);
        Panel(parent, name + "Caption", x + 12, y + height - 39, width - 24, 27, WithAlpha(Navy, 0.92f), true);
        Text(parent, name + "CaptionText", caption, x + 22, y + height - 34, width - 44, 17, 9, White, true, TextAlignmentOptions.Left);
    }

    private static void DeviceCard(RectTransform parent, string buttonName, string title, string subtitle, string cost, float x, float y, Color accent, bool selected)
    {
        var fill = selected ? Hex("162B42") : PanelFill;
        Button(parent, buttonName, "", x, y, 186, 76, fill, White, 10, selected ? accent : Border);
        Dot(parent, buttonName + "Icon", x + 12, y + 12, 22, accent);
        Text(parent, buttonName + "InitialsText", title == "IP CAMERA" ? "IP" : title == "SMART SPEAKER" ? "AU" : title.Substring(0, 2), x + 13, y + 15, 20, 15, 7, Navy, true, TextAlignmentOptions.Center);
        Text(parent, buttonName + "TitleText", title, x + 41, y + 8, 134, 18, 9, White, true, TextAlignmentOptions.Left);
        Text(parent, buttonName + "SubtitleText", subtitle, x + 41, y + 28, 134, 16, 7, Muted, false, TextAlignmentOptions.Left);
        Text(parent, buttonName + "CostText", cost, x + 12, y + 53, 84, 15, 8, Amber, true, TextAlignmentOptions.Left);
        if (selected) Pill(parent, buttonName + "SelectedBadge", "SELECTED", x + 104, y + 51, 70, 18, accent, Navy);
    }

    private static void SpotCard(RectTransform parent, string buttonName, string title, string description, string recognition, float x, float y, Color accent)
    {
        Button(parent, buttonName, "", x, y, 386, 58, PanelFill, White, 10, Border);
        Dot(parent, buttonName + "ObjectIcon", x + 12, y + 17, 24, accent);
        var icon = title.Contains("CLOCK") ? "C" : title.Contains("PLANT") ? "P" : "B";
        Text(parent, buttonName + "IconText", icon, x + 13, y + 20, 22, 16, 9, Navy, true, TextAlignmentOptions.Center);
        Text(parent, buttonName + "TitleText", title, x + 46, y + 8, 210, 18, 9, White, true, TextAlignmentOptions.Left);
        Text(parent, buttonName + "DescriptionText", description, x + 46, y + 30, 210, 17, 7, Muted, false, TextAlignmentOptions.Left);
        var recognitionName = title.Contains("CLOCK") ? "ClockRecognitionConfidenceText" : title.Contains("PLANT") ? "PlantRecognitionConfidenceText" : "BookRecognitionConfidenceText";
        Text(parent, recognitionName, recognition, x + 272, y + 20, 100, 18, 7, accent, true, TextAlignmentOptions.Right);
    }

    private static void FieldRow(RectTransform parent, string title, string valueName, string value, float x, float y, Color accent)
    {
        Panel(parent, title + "Field", x, y, 362, 58, PanelRaised, true, Border);
        Text(parent, title + "Label", title.ToUpperInvariant(), x + 14, y + 7, 334, 16, 8, accent, true, TextAlignmentOptions.Left);
        Text(parent, valueName, value, x + 14, y + 27, 334, 20, 10, White, true, TextAlignmentOptions.Left);
    }

    private static void AttackCard(RectTransform parent, string buttonName, string title, string type, string cost, string requirement, float y, Color accent, bool locked)
    {
        var fill = locked ? Hex("141E2A") : PanelFill;
        Button(parent, buttonName, "", 22, y, 386, 98, fill, White, 10, locked ? Hex("5A3F47") : Border);
        Panel(parent, buttonName + "Accent", 22, y, 5, 98, locked ? Muted : accent, false);
        Text(parent, buttonName + "TitleText", title, 42, y + 7, 225, 20, 11, locked ? Muted : White, true, TextAlignmentOptions.Left);
        Text(parent, buttonName + "TypeText", type, 42, y + 28, 225, 15, 8, Muted, true, TextAlignmentOptions.Left);
        Text(parent, buttonName + "RequirementText", requirement, 42, y + 48, 315, 18, 8, locked ? Muted : White, false, TextAlignmentOptions.Left);
        Panel(parent, buttonName + "CostChip", 278, y + 7, 106, 24, locked ? PanelRaised : Hex("35282A"), true, locked ? Border : accent);
        Text(parent, buttonName + "CostText", cost, 284, y + 10, 94, 18, 9, locked ? Muted : accent, true, TextAlignmentOptions.Center);
        if (locked)
        {
            Pill(parent, "SapperLockBadge", "LOCKED", 42, y + 72, 76, 19, Hex("3A3440"), Muted);
            Text(parent, "SapperUnlockRequirementText", "Recon level 2 required", 130, y + 73, 244, 17, 7, Muted, false, TextAlignmentOptions.Left);
        }
        else Pill(parent, buttonName + "AvailabilityBadge", "AVAILABLE", 42, y + 72, 84, 19, WithAlpha(accent, 0.20f), accent);
    }

    private static void DefenseCard(RectTransform parent, string buttonName, string title, string detail, string cost, float x, float y, Color accent)
    {
        Button(parent, buttonName, "", x, y, 386, 72, PanelFill, White, 10, Border);
        Text(parent, buttonName + "TitleText", title, x + 16, y + 7, 244, 18, 10, White, true, TextAlignmentOptions.Left);
        Text(parent, buttonName + "DetailText", detail, x + 16, y + 28, 244, 16, 8, Muted, false, TextAlignmentOptions.Left);
        Pill(parent, buttonName + "CostChip", cost, x + 278, y + 10, 92, 25, accent, Navy);
        Text(parent, buttonName + "StatusText", "READY TO REQUEST", x + 16, y + 51, 240, 14, 7, accent, true, TextAlignmentOptions.Left);
    }

    private static void ProtectionButton(RectTransform parent, string buttonName, string label, string cost, float x, float y, Color accent)
    {
        Button(parent, buttonName, "", x, y, 186, 42, PanelFill, White, 9, Border);
        Text(parent, buttonName + "Label", label, x + 10, y + 7, 124, 24, 8, White, true, TextAlignmentOptions.Left);
        Text(parent, buttonName + "CostText", cost, x + 132, y + 8, 44, 22, 8, accent, true, TextAlignmentOptions.Right);
    }

    private static void TimelineRow(RectTransform parent, string name, string time, string title, string status, float y, Color accent, string buttonName)
    {
        Panel(parent, name + "TimelineCard", 22, y, 386, 84, PanelFill, true, Border);
        Dot(parent, name + "TimelineDot", 37, y + 17, 12, accent);
        Panel(parent, name + "TimelineRail", 42, y + 28, 2, 55, WithAlpha(accent, 0.35f), false);
        Text(parent, name + "TimeText", time, 60, y + 10, 78, 18, 9, accent, true, TextAlignmentOptions.Left);
        Text(parent, name + "TitleText", title, 60, y + 31, 309, 22, 10, White, true, TextAlignmentOptions.Left);
        Text(parent, name + "StatusText", status, 60, y + 57, 292, 17, 8, Muted, false, TextAlignmentOptions.Left);
        Button(parent, buttonName, "DETAILS", 321, y + 55, 70, 22, PanelRaised, White, 7, Border);
    }

    private static void ResultHero(RectTransform parent, string name, Color accent, string symbol)
    {
        Dot(parent, name + "Glow", 134, 171, 162, WithAlpha(accent, 0.16f));
        Dot(parent, name + "Circle", 160, 197, 110, Hex("112A42"));
        Panel(parent, name + "Ring", 160, 197, 110, 110, Hex("112A42"), true, accent);
        Text(parent, name + "SymbolText", symbol, 171, 203, 88, 92, 58, accent, true, TextAlignmentOptions.Center);
    }

    private static void ResultStats(RectTransform parent, string prefix, Color valueColor)
    {
        Panel(parent, prefix + "ResultStatsPanel", 40, 566, 350, 100, PanelFill, true, Border);
        ResultStat(parent, prefix + "HqHealth", "HQ HEALTH", "100%", 54, valueColor);
        ResultStat(parent, prefix + "Devices", prefix == "Victory" ? "DEVICES SAFE" : "DEVICES LOST", prefix == "Victory" ? "4 / 4" : "1 / 4", 163, prefix == "Victory" ? Blue : Red);
        ResultStat(parent, prefix + "Credits", prefix == "Defeat" ? "ENERGY" : "CREDITS", "450", 273, Amber);
    }

    private static void ResultStat(RectTransform parent, string name, string label, string value, float x, Color color)
    {
        Text(parent, name + "Label", label, x, 584, 100, 18, 8, Muted, true, TextAlignmentOptions.Center);
        Text(parent, name + "Value", value, x, 609, 100, 33, 19, color, true, TextAlignmentOptions.Center);
    }

    private static void AddBottomNavigation(RectTransform parent, int activePhase)
    {
        Panel(parent, "BottomNavPanel", 0, 872, 430, 60, Hex("08111E"), false);
        Panel(parent, "BottomNavDivider", 0, 872, 430, 1, Border, false);
        var names = new[] { "BUILD", "HIDE", "RECON", "BATTLE", "REPORT" };
        for (var i = 0; i < names.Length; i++)
        {
            var x = 14 + i * 82;
            var c = i == activePhase ? Blue : Muted;
            // Keep the bottom bar font-only: the bundled TMP font lacks these icon glyphs.
            Text(parent, "BottomNavLabel_" + names[i], names[i], x, 894, 80, 18, 8, c, i == activePhase, TextAlignmentOptions.Center);
        }
    }

    private static void RadarRing(RectTransform parent, string name, float centerX, float centerY, float diameter, Color color)
    {
        var ring = Panel(parent, name, centerX - diameter / 2f, centerY - diameter / 2f, diameter, diameter, WithAlpha(color, 0.06f), true, color);
        ring.GetComponent<Image>().type = Image.Type.Sliced;
    }

    private static void Button(RectTransform parent, string name, string label, float x, float y, float width, float height,
        Color fill, Color labelColor, float fontSize, Color? outline = null)
    {
        var rect = Panel(parent, name, x, y, width, height, fill, true, outline ?? Border);
        var image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.interactable = true;
        var colors = button.colors;
        colors.normalColor = fill;
        colors.highlightedColor = Color.Lerp(fill, labelColor, 0.12f);
        colors.pressedColor = Color.Lerp(fill, Navy, 0.25f);
        colors.selectedColor = fill;
        colors.disabledColor = WithAlpha(fill, 0.48f);
        button.colors = colors;
        if (!string.IsNullOrEmpty(label))
            Text(rect, name + "Label", label, 5, (height - Mathf.Min(height, 25)) / 2f, width - 10, Mathf.Min(height, 25), fontSize,
                labelColor, true, TextAlignmentOptions.Center);
    }

    private static void Pill(RectTransform parent, string name, string label, float x, float y, float width, float height, Color fill, Color textColor)
    {
        Panel(parent, name, x, y, width, height, fill, true);
        Text(parent, name + "Text", label, x + 4, y + 2, width - 8, height - 4, 8, textColor, true, TextAlignmentOptions.Center);
    }

    private static RectTransform Panel(Transform parent, string name, float x, float y, float width, float height, Color color,
        bool rounded, Color? outline = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        var image = go.GetComponent<Image>();
        image.sprite = uiSprite;
        image.type = rounded ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        if (outline.HasValue)
        {
            var stroke = go.AddComponent<Outline>();
            stroke.effectColor = outline.Value;
            stroke.effectDistance = new Vector2(1f, -1f);
            stroke.useGraphicAlpha = true;
        }
        return rect;
    }

    private static TextMeshProUGUI Text(Transform parent, string name, string value, float x, float y, float width, float height,
        float size, Color color, bool bold, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        var label = go.GetComponent<TextMeshProUGUI>();
        label.text = value;
        label.font = font;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        return label;
    }

    private static void InputField(RectTransform parent, string name, string placeholder, float x, float y, float width, float height)
    {
        var fieldRect = Panel(parent, name, x, y, width, height, Hex("101C2B"), true, Border);
        var image = fieldRect.GetComponent<Image>();
        image.raycastTarget = true;

        var viewportObject = new GameObject(name + "Viewport", typeof(RectTransform), typeof(RectMask2D));
        var viewport = viewportObject.GetComponent<RectTransform>();
        viewport.SetParent(fieldRect, false);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(10, 5);
        viewport.offsetMax = new Vector2(-10, -5);

        var valueText = Text(viewport, name + "Text", "", 2, 2, width - 28, height - 10, 10, White, false, TextAlignmentOptions.Left);
        var placeholderText = Text(viewport, name + "PlaceholderText", placeholder, 2, 2, width - 28, height - 10, 10, Muted, false, TextAlignmentOptions.Left);
        var input = fieldRect.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = viewport;
        input.textComponent = valueText;
        input.placeholder = placeholderText;
        input.targetGraphic = image;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = TMP_InputField.ContentType.Standard;
        input.characterLimit = name == "MatchCodeInput" ? 11 : 128;
        input.customCaretColor = true;
        input.caretColor = Cyan;
        input.selectionColor = WithAlpha(Cyan, 0.35f);
    }

    private static void Dot(Transform parent, string name, float x, float y, float diameter, Color color)
    {
        var rect = Panel(parent, name, x, y, diameter, diameter, color, true);
        var outline = rect.GetComponent<Outline>();
        if (outline != null) UnityEngine.Object.DestroyImmediate(outline);
        var image = rect.GetComponent<Image>();
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
    }

    private static void Save(string fileName, GameObject root)
    {
        var path = OutputFolder + "/" + fileName + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (string.IsNullOrEmpty(parent)) return;
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString("#" + value.TrimStart('#'), out var color);
        return color;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
