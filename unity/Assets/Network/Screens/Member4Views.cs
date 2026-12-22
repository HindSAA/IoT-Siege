using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

public class BuildView : ScreenView
{
    private static readonly Dictionary<string, string> Cards = new Dictionary<string, string>
    {
        { "RouterCardButton", "router" },
        { "IPCameraCardButton", "camera" },
        { "SmartPlugCardButton", "plug" },
        { "SmartSpeakerCardButton", "speaker" },
    };

    private static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
    {
        { "router", "ROUTER" },
        { "camera", "IP CAMERA" },
        { "plug", "SMART PLUG" },
        { "speaker", "SMART SPEAKER" },
    };

    private static readonly Dictionary<string, string> Protections = new Dictionary<string, string>
    {
        { "PasswordButton", "password_changed" },
        { "TelnetOffButton", "telnet_off" },
        { "FirmwareButton", "firmware_updated" },
        { "StreamPasswordButton", "stream_auth" },
    };

    private static readonly Dictionary<string, string> ProtectionTitles = new Dictionary<string, string>
    {
        { "password_changed", "CHANGE PASSWORD" },
        { "telnet_off", "TURN OFF TELNET" },
        { "firmware_updated", "UPDATE FIRMWARE" },
        { "stream_auth", "STREAM PASSWORD" },
    };

    protected override string[] ExpectedNames => new[] { "RouterCardButton", "IPCameraCardButton", "SmartPlugCardButton", "SmartSpeakerCardButton", "PlacedDeviceCountText", "PlaceDeviceButton", "PlaceDeviceButtonLabel", "BuildHintText", "PasswordButton", "TelnetOffButton", "FirmwareButton", "StreamPasswordButton", "EndBuildButton", "EndBuildButtonLabel" };

    protected override void OnAttach()
    {
        foreach (KeyValuePair<string, string> card in Cards)
        {
            string id = card.Value;
            OnClick(card.Key, () => Flow.TapDeviceCard(id));
        }
        foreach (KeyValuePair<string, string> button in Protections)
        {
            string protection = button.Value;
            OnClick(button.Key, () =>
            {
                JObject dev = GameActions.FindDevice(Flow.SelectedDeviceId);
                if (dev != null && GameActions.CanBuy(dev, protection))
                {
                    GameActions.Buy(Flow.SelectedDeviceId, protection);
                }
            });
        }
        OnClick("PlaceDeviceButton", () =>
        {
            JObject dev = GameActions.FindDevice(Flow.SelectedDeviceId);
            if (dev != null && !GameActions.IsPlaced(dev))
            {
                Flow.RequestPlace(Flow.SelectedDeviceId);
            }
        });
        OnClick("EndBuildButton", () =>
        {
            if (AllPlaced())
            {
                GameActions.EndPhase();
            }
        });
    }

    private static bool AllPlaced()
    {
        return GameActions.Devices.Any() && GameActions.Devices.All(GameActions.IsPlaced);
    }

    protected override void OnRefresh()
    {
        int placed = GameActions.Devices.Count(GameActions.IsPlaced);
        foreach (KeyValuePair<string, string> card in Cards)
        {
            JObject dev = GameActions.FindDevice(card.Value);
            bool isPlaced = dev != null && GameActions.IsPlaced(dev);
            bool selected = Flow.SelectedDeviceId == card.Value;
            SetText(card.Key + "TitleText", (selected ? "> " : "") + Titles[card.Value]);
            SetText(card.Key + "SubtitleText", NameOf(card.Value));
            SetText(card.Key + "CostText", isPlaced ? "PLACED" : "NOT PLACED");
            SetActive(card.Key + "SelectedBadge", selected);
            SetActive(card.Key + "SelectedBadgeText", selected);
        }
        JObject chosen = GameActions.FindDevice(Flow.SelectedDeviceId);
        bool chosenPlaced = chosen != null && GameActions.IsPlaced(chosen);
        SetText("PlacedDeviceCountText", "DEVICES PLACED   " + placed + " / " + GameActions.DeviceIds.Length);
        SetText("BuildPromptText", AllPlaced() ? "ALL DEVICES PLACED" : "DEPLOY YOUR DEFENSE");
        SetText("BuildHintText", AllPlaced()
            ? "Pick a device and protect it, then end the build. Tap a device twice to inspect it."
            : "Selected: " + NameOf(Flow.SelectedDeviceId) + ". Tap the floor in AR or press Place. Tap a device twice to inspect it.");
        SetText("PlaceDeviceButtonLabel", chosenPlaced ? Titles[Flow.SelectedDeviceId] + " PLACED" : "PLACE " + Titles[Flow.SelectedDeviceId]);
        SetInteractable("PlaceDeviceButton", chosen != null && !chosenPlaced);
        int left = GameActions.DeviceIds.Length - placed;
        SetText("EndBuildButtonLabel", left == 0 ? "END BUILD" : "END BUILD  /  " + left + " TO PLACE");
        SetInteractable("EndBuildButton", AllPlaced());
        SetText("ProtectionOptionsTitleText", "PROTECT " + NameOf(Flow.SelectedDeviceId) + "  /  CREDITS " + GameActions.MyResource);
        foreach (KeyValuePair<string, string> button in Protections)
        {
            string protection = button.Value;
            bool done = chosen?["protections"]?.Value<bool?>(protection) == true;
            bool possible = chosen != null && GameActions.CanBuy(chosen, protection);
            int cost = GameActions.ProtectionCost(protection);
            SetActive(button.Key, done || possible);
            SetActive(button.Key + "Label", done || possible);
            SetActive(button.Key + "CostText", done || possible);
            SetText(button.Key + "Label", ProtectionTitles[protection]);
            SetText(button.Key + "CostText", done ? "DONE" : cost + " CR");
            SetInteractable(button.Key, possible && GameActions.CanAfford(cost));
        }
    }
}

public class HideView : ScreenView
{
    private static readonly Dictionary<string, string> Spots = new Dictionary<string, string>
    {
        { "ClockSpotButton", "clock" },
        { "PlantSpotButton", "potted plant" },
        { "BookSpotButton", "book" },
    };

    private string selectedSpot;

    protected override string[] ExpectedNames => new[] { "ClockSpotButton", "PlantSpotButton", "BookSpotButton", "SelectedSpotPanel", "SelectedSpotText", "ConfirmHidingSpotButton", "ConfirmHidingSpotButtonLabel" };

    protected override void OnAttach()
    {
        foreach (KeyValuePair<string, string> spot in Spots)
        {
            string name = spot.Value;
            OnClick(spot.Key, () => selectedSpot = selectedSpot == name ? null : name);
        }
        OnClick("SelectedSpotPanel", () => Flow.NextHideDevice());
        OnClick("ConfirmHidingSpotButton", () =>
        {
            if (selectedSpot == null)
            {
                GameActions.EndPhase();
                return;
            }
            GameActions.Hide(Flow.HideDeviceId, selectedSpot);
            selectedSpot = null;
        });
    }

    protected override void OnRefresh()
    {
        SetActive("ClockRecognitionConfidenceText", false);
        SetActive("PlantRecognitionConfidenceText", false);
        SetActive("BookRecognitionConfidenceText", false);
        SetText("HideInstructionText", "Pick a device (tap the box below), pick an object, confirm. HQ always stays visible.");
        foreach (KeyValuePair<string, string> spot in Spots)
        {
            JObject holder = GameActions.Devices.FirstOrDefault(dev => GameActions.HiddenIn(dev) == spot.Value);
            string status = holder == null ? "EMPTY" : "HOLDS " + NameOf((string)holder["id"]);
            SetText(spot.Key + "DescriptionText", (selectedSpot == spot.Value ? "SELECTED  /  " : "") + status);
        }
        string device = NameOf(Flow.HideDeviceId);
        SetText("SelectedSpotText", selectedSpot == null
            ? "DEVICE: " + device + "  (TAP TO CHANGE)"
            : "HIDE " + device + " IN THE " + Upper(selectedSpot));
        SetText("ConfirmHidingSpotButtonLabel", selectedSpot == null ? "START THE MATCH" : "CONFIRM HIDING SPOT");
    }
}

public class ReconView : ScreenView
{
    protected override string[] ExpectedNames => new[] { "RequestReconButton", "RequestReconButtonLabel", "ScanStateText", "RevealedTargetsText", "ReconTargetRow", "RevealedTargetNameText", "RevealedTargetRiskText" };

    protected override void OnAttach()
    {
        OnClick("RequestReconButton", () => GameActions.Scout());
        OnClick("ReconTargetRow", () =>
        {
            JObject ghost = GameActions.Ghosts.FirstOrDefault();
            if (ghost != null)
            {
                GameActions.TapReveal((string)ghost["ghost_id"]);
                return;
            }
            JObject target = RiskiestDevice();
            if (target != null)
            {
                Flow.OpenInspector((string)target["id"]);
            }
        });
    }

    private static JObject RiskiestDevice()
    {
        return GameActions.Devices
            .OrderByDescending(dev => GameActions.OpenPorts(dev).Count(port => (string)port["risk"] == "red"))
            .ThenByDescending(dev => GameActions.OpenPorts(dev).Count())
            .FirstOrDefault();
    }

    protected override void OnRefresh()
    {
        int found = GameActions.Devices.Count();
        int hidden = GameActions.Ghosts.Count();
        int cost = GameActions.CardCost("scout_drone");
        bool afford = GameActions.CanAfford(cost);
        SetText("RequestReconButtonLabel", "SCOUT DRONE  /  " + cost + " ENERGY");
        SetInteractable("RequestReconButton", afford);
        SetText("ScanStateText", found == 0 ? "NO SCAN YET  /  SEND THE SCOUT DRONE" : "SCAN DONE  /  " + found + " DEVICES FOUND");
        SetText("DroneStateText", afford ? "SCOUT DRONE  /  READY" : "SCOUT DRONE  /  NEED " + cost + " ENERGY");
        SetText("RadarTargetLabel", hidden > 0 ? hidden + " HIDDEN" : found > 0 ? found + " FOUND" : "NO SIGNAL");
        SetText("RevealedTargetsText", "HIDDEN DEVICES   " + hidden);
        if (hidden > 0)
        {
            SetText("RevealedTargetNameText", "UNKNOWN DEVICE  /  HIDDEN IN AN OBJECT");
            SetText("RevealedTargetRiskText", "TAP REVEAL  /  " + GameActions.TapRevealCost);
        }
        else
        {
            JObject target = RiskiestDevice();
            SetText("RevealedTargetNameText", target == null ? "NO TARGET YET" : NameOf((string)target["id"]) + "  /  TAP TO INSPECT");
            SetText("RevealedTargetRiskText", target == null ? "" : Risk(target));
        }
        long? left = GameActions.PhaseSecondsLeft;
        SetText("ResultTimeRemainingText", left == null ? "ATTACKS UNLOCK IN BATTLE" : "RECON ENDS  " + Clock(left.Value));
    }

    private static string Risk(JObject dev)
    {
        IEnumerable<JObject> open = GameActions.OpenPorts(dev).ToList();
        if (open.Any(port => (string)port["risk"] == "red"))
        {
            return "EXPOSED";
        }
        return open.Any(port => (string)port["risk"] == "amber") ? "REVIEW" : "SAFE";
    }
}

public class AttackView : ScreenView
{
    private static readonly Dictionary<string, string> Cards = new Dictionary<string, string>
    {
        { "SpyCardButton", "spy" },
        { "ArtilleryCardButton", "artillery" },
        { "DroneSwarmCardButton", "drone_swarm" },
        { "SapperBotCardButton", "sapper" },
    };

    private static readonly Dictionary<string, string> Needs = new Dictionary<string, string>
    {
        { "spy", "plain_http" },
        { "drone_swarm", "factory_login" },
        { "sapper", "old_version" },
    };

    private string selectedCard;

    protected override string[] ExpectedNames => new[] { "SpyCardButton", "ArtilleryCardButton", "DroneSwarmCardButton", "SapperBotCardButton", "SelectedTargetPanel", "SelectedTargetText", "ConfirmAttackButton", "ConfirmAttackButtonLabel", "AttackCreditSummaryText" };

    protected override void OnAttach()
    {
        foreach (KeyValuePair<string, string> card in Cards)
        {
            string name = card.Value;
            OnClick(card.Key, () => selectedCard = selectedCard == name ? null : name);
        }
        OnClick("SelectedTargetPanel", () => Flow.NextTarget());
        OnClick("ConfirmAttackButton", () =>
        {
            if (selectedCard != null && Flow.TargetDeviceId != null)
            {
                GameActions.Attack(selectedCard, Flow.TargetDeviceId, Flow.TargetPort);
                selectedCard = null;
            }
        });
    }

    protected override void OnRefresh()
    {
        Flow.EnsureTarget();
        JObject port = Flow.TargetPortObject();
        List<string> usable = port == null ? new List<string>() : GameActions.UsableCards(port).ToList();
        SetText("SelectedTargetLabel", "TARGET  /  TAP TO CHANGE");
        SetText("SelectedTargetText", port == null
            ? "NO TARGET  /  SCOUT FIRST"
            : NameOf(Flow.TargetDeviceId) + "  /  PORT " + Flow.TargetPort + " " + Upper((string)port["service"]));
        foreach (KeyValuePair<string, string> card in Cards)
        {
            string name = card.Value;
            int cost = GameActions.CardCost(name);
            bool fits = usable.Contains(name);
            bool afford = GameActions.CanAfford(cost);
            string state = selectedCard == name ? "SELECTED" : !fits ? "NOT ON THIS TARGET" : !afford ? "NEED ENERGY" : "AVAILABLE";
            SetText(card.Key + "TitleText", CardName(name));
            if (Needs.TryGetValue(name, out string need))
            {
                SetText(card.Key + "TypeText", "NEEDS " + WeaknessName(need));
                SetText(card.Key + "RequirementText", fits ? "The target has this weakness" : "The target does not have " + WeaknessName(need).ToLowerInvariant());
            }
            else
            {
                SetText(card.Key + "TypeText", "DAMAGES HEALTH");
                SetText(card.Key + "RequirementText", fits ? "Hits any open port, no weakness needed" : "Needs an open port on the target");
            }
            SetText(card.Key + "CostText", cost + " ENERGY");
            SetText(card.Key + "AvailabilityBadgeText", state);
        }
        bool sapperFits = usable.Contains("sapper");
        SetText("SapperLockBadgeText", selectedCard == "sapper" ? "SELECTED" : sapperFits ? "AVAILABLE" : "LOCKED");
        SetText("SapperUnlockRequirementText", sapperFits ? "" : "Needs an old version on the target");
        SetText("AttackCreditSummaryText", "ENERGY   " + GameActions.MyResource + " / " + GameActions.MyResourceMax);
        bool ready = selectedCard != null && usable.Contains(selectedCard) && GameActions.CanAfford(GameActions.CardCost(selectedCard));
        SetText("ConfirmAttackButtonLabel", selectedCard == null ? "SELECT A CARD" : "LAUNCH " + CardName(selectedCard) + "  /  " + GameActions.CardCost(selectedCard));
        SetInteractable("ConfirmAttackButton", ready);
    }
}

public class DefenceView : ScreenView
{
    protected override string[] ExpectedNames => new[] { "DeviceHealthText", "IncomingAttackText", "IncomingAttackTimerText", "LockGateButton", "LockGateButtonLabel", "LockGateButtonCostText", "RepairFirewallButton", "RepairRouterButton", "RepairCameraButton", "TurnTimeRemainingText" };

    private JObject Urgent()
    {
        return GameActions.PendingAttacks.OrderBy(attack => (long)attack["lands_at"]).FirstOrDefault();
    }

    private static bool Battle => GameActions.Phase == "battle";

    private static string Counter(string card, string deviceId)
    {
        if (card == "drone_swarm")
        {
            return "change_guards";
        }
        if (card == "sapper")
        {
            return "rebuild_walls";
        }
        return null;
    }

    private static JObject Captured()
    {
        return GameActions.Devices.FirstOrDefault(GameActions.IsCaptured);
    }

    protected override void OnAttach()
    {
        OnClick("DeviceHealthPanel", () => Flow.OpenInspector("router"));
        OnClick("LockGateButton", () =>
        {
            JObject attack = Urgent();
            if (attack != null)
            {
                GameActions.Defend("lock_gate", (string)attack["device_id"], (int)attack["port"]);
            }
        });
        OnClick("RepairFirewallButton", () =>
        {
            JObject attack = Urgent();
            string counter = attack == null ? null : Counter((string)attack["card"], (string)attack["device_id"]);
            if (counter != null)
            {
                GameActions.Defend(counter, (string)attack["device_id"]);
            }
        });
        OnClick("RepairRouterButton", () =>
        {
            JObject attack = Urgent();
            if (attack != null)
            {
                GameActions.Defend("quarantine", (string)attack["device_id"]);
            }
        });
        OnClick("RepairCameraButton", () =>
        {
            JObject captured = Captured();
            if (captured != null)
            {
                GameActions.Defend("rebuild", (string)captured["id"]);
            }
        });
    }

    protected override void OnRefresh()
    {
        JObject hq = GameActions.FindDevice("router");
        int captured = GameActions.Devices.Count(GameActions.IsCaptured);
        int hidden = GameActions.Devices.Count(dev => GameActions.HiddenIn(dev) != null);
        int online = GameActions.Devices.Count(GameActions.IsOnline);
        SetText("DeviceHealthTitleText", "HQ  /  DEVICE HEALTH");
        SetText("DeviceHealthText", "HQ INTEGRITY   " + (hq == null ? 0 : (int)hq["health"]) + "%" + (captured > 0 ? "  /  " + captured + " CAPTURED" : ""));
        SetText("FirewallTitleText", "NETWORK STATUS");
        SetText("FirewallStateText", online + " ONLINE  /  " + captured + " CAPTURED  /  " + hidden + " HIDDEN");
        SetText("FirewallRepairCostText", "");
        JObject attack = Urgent();
        string target = attack == null ? null : NameOf((string)attack["device_id"]);
        long landsIn = attack == null ? 0 : GameActions.AttackSecondsLeft(attack);
        SetText("IncomingAttackText", attack == null
            ? (Battle ? "NO INCOMING ATTACK" : "RED IS SCOUTING")
            : "INCOMING  /  " + CardName((string)attack["card"]) + "  ->  " + target + "  PORT " + attack["port"]);
        SetText("IncomingAttackTimerText", attack != null ? "IMPACT IN  " + Clock(landsIn) : "STAY READY");
        int lockCost = GameActions.DefenceCost("lock_gate");
        bool canLock = Battle && attack != null && GameActions.CanAfford(lockCost);
        SetText("LockGateButtonLabel", attack == null ? "LOCK GATE  /  NO ATTACK"
            : !Battle ? "LOCK GATE  /  IN BATTLE"
            : !GameActions.CanAfford(lockCost) ? "LOCK GATE " + attack["port"] + "  /  NEED " + lockCost + " CR"
            : "LOCK GATE " + attack["port"] + "  /  " + target);
        SetText("LockGateButtonCostText", lockCost + " CR");
        SetInteractable("LockGateButton", canLock);
        SetText("DefenseOptionsTitleText", "MORE DEFENCES");
        string counter = attack == null ? null : Counter((string)attack["card"], (string)attack["device_id"]);
        string counterTitle = counter == "change_guards" ? "CHANGE GUARDS" : counter == "rebuild_walls" ? "REBUILD WALLS" : "NO QUICK FIX";
        string counterDetail = attack == null ? "Fixes the weakness the attack uses"
            : counter == "change_guards" ? "New password on " + target + ", stops the next drone swarms"
            : counter == "rebuild_walls" ? "Update " + target + "'s firmware, stops the next sappers"
            : "Only Lock gate stops this one";
        Option("RepairFirewallButton", counterTitle, counterDetail, counter == null ? 0 : GameActions.DefenceCost(counter), counter != null, attack == null ? "NO ATTACK" : "USE LOCK GATE");
        Option("RepairRouterButton", "QUARANTINE", attack == null ? "Cut a device off the network for a while" : "Cut " + target + " off for a while, no new attacks on it", GameActions.DefenceCost("quarantine"), attack != null);
        JObject lost = Captured();
        Option("RepairCameraButton", lost == null ? "REBUILD" : "REBUILD " + NameOf((string)lost["id"]),
            lost == null ? "Takes back a captured device" : "Take " + NameOf((string)lost["id"]) + " back from Red", GameActions.DefenceCost("rebuild"), lost != null, "NOTHING CAPTURED");
        SetText("TurnTimeRemainingText", !Battle
            ? "BATTLE STARTS IN  " + Clock(GameActions.PhaseSecondsLeft ?? 0)
            : "BATTLE ENDS IN  " + Clock(GameActions.PhaseSecondsLeft ?? 0));
    }

    private void Option(string button, string title, string detail, int cost, bool possible, string impossible = "NO ATTACK")
    {
        bool afford = GameActions.CanAfford(cost);
        SetText(button + "TitleText", title);
        SetText(button + "DetailText", detail);
        SetText(button + "CostChipText", cost > 0 ? cost + " CR" : "");
        SetText(button + "StatusText", !Battle ? "UNLOCKS IN BATTLE" : !possible ? impossible : !afford ? "NOT ENOUGH CREDITS" : "READY");
        SetInteractable(button, Battle && possible && afford);
    }
}

public class InspectorView : ScreenView
{
    protected override string[] ExpectedNames => new[] { "DeviceNameText", "CloseInspectorButton", "RiskStateText", "PortsListText", "ServicesListText", "VersionsListText", "CVEListText", "RequestRepairButton", "RequestRepairButtonLabel" };

    private struct Repair
    {
        public string Label;
        public int Cost;
        public bool Done;
        public System.Action Run;
    }

    private static readonly string[] ProtectionOrder = { "password_changed", "telnet_off", "firmware_updated", "stream_auth" };
    private static readonly string[] ProtectionLabels = { "PASSWORD", "TELNET OFF", "FIRMWARE", "STREAM PASS" };

    private readonly List<GameObject> buttons = new List<GameObject>();
    private readonly List<Repair> shown = new List<Repair>();
    private Vector2 singlePosition;
    private Vector2 singleSize;
    private Vector2 labelPosition;
    private Vector2 labelSize;
    private bool gridLayout;

    protected override void OnAttach()
    {
        OnClick("CloseInspectorButton", () => Flow.CloseInspector());
        GameObject original = Find("RequestRepairButton");
        if (original == null)
        {
            return;
        }
        RectTransform rect = original.GetComponent<RectTransform>();
        RectTransform label = LabelOf(original)?.GetComponent<RectTransform>();
        if (rect != null)
        {
            singlePosition = rect.anchoredPosition;
            singleSize = rect.sizeDelta;
        }
        if (label != null)
        {
            labelPosition = label.anchoredPosition;
            labelSize = label.sizeDelta;
        }
        buttons.Add(original);
        for (int i = 1; i < ProtectionOrder.Length; i++)
        {
            GameObject copy = Object.Instantiate(original, original.transform.parent);
            copy.name = "RequestRepairButton_" + i;
            buttons.Add(copy);
        }
        for (int i = 0; i < buttons.Count; i++)
        {
            int index = i;
            Button button = buttons[i].GetComponent<Button>();
            if (button == null)
            {
                button = buttons[i].AddComponent<Button>();
            }
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => Press(index));
        }
    }

    private static TMP_Text LabelOf(GameObject button)
    {
        TMP_Text[] texts = button.GetComponentsInChildren<TMP_Text>(true);
        return texts.Length > 0 ? texts[0] : null;
    }

    private void Press(int index)
    {
        if (index < shown.Count && !shown[index].Done)
        {
            shown[index].Run?.Invoke();
        }
    }

    private List<Repair> FindRepairs()
    {
        List<Repair> repairs = new List<Repair>();
        JObject dev = GameActions.FindDevice(Flow.InspectedDeviceId);
        if (dev == null || !GameActions.IsBlue)
        {
            return repairs;
        }
        string id = (string)dev["id"];
        List<JObject> open = GameActions.OpenPorts(dev).ToList();
        if (GameActions.Phase == "build")
        {
            for (int i = 0; i < ProtectionOrder.Length; i++)
            {
                string protection = ProtectionOrder[i];
                bool done = dev["protections"]?.Value<bool?>(protection) == true;
                if (done || GameActions.CanBuy(dev, protection))
                {
                    repairs.Add(new Repair { Label = ProtectionLabels[i], Cost = GameActions.ProtectionCost(protection), Done = done, Run = () => GameActions.Buy(id, protection) });
                }
            }
            return repairs;
        }
        if (GameActions.Phase == "battle")
        {
            if (GameActions.IsCaptured(dev))
            {
                repairs.Add(new Repair { Label = "REBUILD", Cost = GameActions.DefenceCost("rebuild"), Run = () => GameActions.Defend("rebuild", id) });
                return repairs;
            }
            JObject worst = open.OrderByDescending(port => (string)port["risk"] == "red" ? 2 : (string)port["risk"] == "amber" ? 1 : 0).FirstOrDefault();
            if (worst != null)
            {
                int number = (int)worst["port"];
                repairs.Add(new Repair { Label = "LOCK GATE " + number, Cost = GameActions.DefenceCost("lock_gate"), Run = () => GameActions.Defend("lock_gate", id, number) });
            }
        }
        return repairs;
    }

    private void Layout(bool grid)
    {
        if (gridLayout == grid && buttons.Count > 0)
        {
            return;
        }
        gridLayout = grid;
        float width = (singleSize.x - 10f) / 2f;
        float height = 30f;
        for (int i = 0; i < buttons.Count; i++)
        {
            RectTransform rect = buttons[i].GetComponent<RectTransform>();
            RectTransform label = LabelOf(buttons[i])?.GetComponent<RectTransform>();
            if (rect == null)
            {
                continue;
            }
            if (grid)
            {
                rect.anchoredPosition = new Vector2(singlePosition.x + (i % 2) * (width + 10f), singlePosition.y + 29f - (i / 2) * (height + 4f));
                rect.sizeDelta = new Vector2(width, height);
                if (label != null)
                {
                    label.anchoredPosition = new Vector2(5f, -(height - labelSize.y) / 2f);
                    label.sizeDelta = new Vector2(width - 10f, labelSize.y);
                }
            }
            else
            {
                rect.anchoredPosition = singlePosition;
                rect.sizeDelta = singleSize;
                if (label != null)
                {
                    label.anchoredPosition = labelPosition;
                    label.sizeDelta = labelSize;
                }
            }
        }
    }

    protected override void OnRefresh()
    {
        JObject dev = GameActions.FindDevice(Flow.InspectedDeviceId);
        if (dev == null)
        {
            return;
        }
        List<JObject> ports = GameActions.Ports(dev).ToList();
        List<JObject> open = ports.Where(GameActions.IsOpen).ToList();
        SetText("InspectorSectionLabel", "DEVICE INSPECTOR  /  " + Upper((string)dev["id"]));
        SetText("DeviceNameText", Upper((string)dev["name"]));
        string status = GameActions.IsCaptured(dev) ? "CAPTURED BY RED" : GameActions.IsOnline(dev) ? "ONLINE" : Upper((string)dev["status"]);
        SetText("DeviceAddressText", dev["ip"] + "  /  " + status);
        string risk = GameActions.IsCaptured(dev) ? "CAPTURED  /  REBUILD IT"
            : open.Any(port => (string)port["risk"] == "red") ? "EXPOSED  /  FIX NOW"
            : open.Any(port => (string)port["risk"] == "amber") ? "REVIEW  /  WEAK SPOT"
            : "SAFE  /  NO OPEN WEAKNESS";
        SetText("RiskStateText", risk);
        SetText("PortsListText", string.Join("  /  ", ports.Select(port => port["port"] + (GameActions.IsOpen(port) ? "" : " CLOSED"))));
        SetText("ServicesListText", string.Join("  /  ", ports.Select(port => Upper((string)port["service"]))));
        List<string> versions = ports.Where(port => !GameActions.IsNull(port["version"])).Select(port => (string)port["version"]).ToList();
        SetText("VersionsListText", versions.Count == 0 ? "UNKNOWN" : string.Join("  /  ", versions));
        List<string> cves = ports.SelectMany(port => (port["cves"] as JArray ?? new JArray()).Select(cve => (string)cve["id"])).ToList();
        SetText("CVEListText", cves.Count == 0 ? "NONE FOUND" : string.Join("  /  ", cves));
        SetText("InspectorResultNoteText", GameActions.IsBlue ? "Live data from the game server." : "What your scan revealed.");
        shown.Clear();
        shown.AddRange(FindRepairs());
        bool build = GameActions.Phase == "build";
        SetActive("RepairOptionsPanel", shown.Count > 0);
        SetActive("RepairOptionsTitleText", shown.Count > 0);
        SetActive("RepairOptionsText", shown.Count > 0 && !build);
        Layout(build);
        if (shown.Count > 0)
        {
            SetText("RepairOptionsTitleText", build ? "PROTECTIONS  /  TAP TO BUY" : "AVAILABLE ACTION");
            if (!build)
            {
                SetText("RepairOptionsText", shown[0].Label + "  /  COST " + shown[0].Cost + " CREDITS");
            }
        }
        for (int i = 0; i < buttons.Count; i++)
        {
            bool visible = i < shown.Count;
            if (buttons[i].activeSelf != visible)
            {
                buttons[i].SetActive(visible);
            }
            if (!visible)
            {
                continue;
            }
            Repair repair = shown[i];
            TMP_Text label = LabelOf(buttons[i]);
            string text = repair.Done ? repair.Label + "  /  DONE" : repair.Label + "  /  " + repair.Cost + " CR";
            if (label != null && label.text != text)
            {
                label.text = text;
            }
            Button button = buttons[i].GetComponent<Button>();
            bool usable = !repair.Done && GameActions.CanAfford(repair.Cost);
            if (button != null && button.interactable != usable)
            {
                button.interactable = usable;
            }
        }
    }
}

public class ResultView : ScreenView
{
    private readonly string prefix;

    public ResultView(string prefix)
    {
        this.prefix = prefix;
    }

    protected override string[] ExpectedNames => new[] { prefix + "TitleText", prefix + "ReasonText", "OpenMatchReportButton", "ReturnToRoomButton", "ReturnToRoomButtonLabel" };

    protected override void OnAttach()
    {
        OnClick("OpenMatchReportButton", () => Flow.OpenReport());
        OnClick("ReturnToRoomButton", () => GameActions.NewMatch());
    }

    protected override void OnRefresh()
    {
        string winner = GameActions.Winner;
        bool blueWon = winner == "blue";
        JObject hq = GameActions.FindDevice("router");
        int captured = GameActions.Devices.Count(GameActions.IsCaptured);
        int total = GameActions.DeviceIds.Length;
        SetText(prefix + "TitleText", prefix == "Victory" ? Upper(winner) + " WINS" : (blueWon ? "BLUE HELD HQ" : "RED CAPTURED HQ"));
        SetText(prefix + "ReasonText", blueWon ? "HQ held until the timer ended" : "HQ captured before the timer ended");
        SetText(prefix + "SummaryText", Flow.Blocked + " attack(s) blocked, " + Flow.Landed + " landed, " + Flow.Revealed + " hidden device(s) found.");
        SetText(prefix + "HqHealthValue", (hq == null ? 0 : (int)hq["health"]) + "%");
        bool red = !GameActions.IsBlue;
        SetText(prefix + "DevicesLabel", red ? "DEVICES CAPTURED" : prefix == "Victory" ? "DEVICES SAFE" : "DEVICES LOST");
        SetText(prefix + "DevicesValue", (red || prefix != "Victory" ? captured : total - captured) + " / " + total);
        SetText(prefix + "CreditsLabel", GameActions.IsBlue ? "CREDITS" : "ENERGY");
        SetText(prefix + "CreditsValue", GameActions.MyResource.ToString());
        SetText(prefix + "ReportStatusText", "MATCH REPORT  /  AVAILABLE");
        SetText("ReturnToRoomButtonLabel", "PLAY AGAIN");
    }
}

public class ReportView : ScreenView
{
    private static readonly string[] Slots = { "BuildEvent", "ReconEvent", "FirewallEvent", "RescanEvent" };
    private static readonly string[] DetailButtons = { "OpenBuildEventButton", "OpenReconEventButton", "OpenDefenseEventButton", "OpenRescanEventButton" };

    protected override string[] ExpectedNames => new[] { "WinnerText", "ScoreText", "DeviceCountText", "BuildEventTitleText", "ReturnToResultsButton" };

    protected override void OnAttach()
    {
        OnClick("ReturnToResultsButton", () => Flow.CloseReport());
        foreach (string button in DetailButtons)
        {
            SetActive(button, false);
        }
    }

    protected override void OnRefresh()
    {
        bool blueWon = GameActions.Winner == "blue";
        int captured = GameActions.Devices.Count(GameActions.IsCaptured);
        int total = GameActions.DeviceIds.Length;
        SetText("ActiveTeamText", "MATCH REPORT");
        SetText("WinnerText", "MATCH REPORT  /  " + (blueWon ? "BLUE HELD HQ" : "RED CAPTURED HQ"));
        SetText("ScoreText", "BLOCKED " + Flow.Blocked + " : " + Flow.Landed + " LANDED");
        SetText("DeviceCountText", "DEVICES SAFE  " + (total - captured) + " / " + total);
        SetText("TimelineTitleText", "EVENT TIMELINE");
        IReadOnlyList<ScreenFlow.TimelineEntry> timeline = Flow.Timeline;
        int start = System.Math.Max(0, timeline.Count - Slots.Length);
        for (int i = 0; i < Slots.Length; i++)
        {
            int index = start + i;
            bool has = index < timeline.Count;
            SetActive(Slots[i] + "TimelineCard", has);
            if (has)
            {
                SetText(Slots[i] + "TimeText", Clock(timeline[index].Seconds));
                SetText(Slots[i] + "TitleText", timeline[index].Title);
                SetText(Slots[i] + "StatusText", timeline[index].Status);
            }
        }
        SetText("ScanAndRescanResultsText", "DEFENCES " + Flow.Defences + "  /  REAL SCAN VERIFIED " + Flow.Verified + (Flow.NotVerified > 0 ? ", NOT " + Flow.NotVerified : "") + "  /  HIDDEN FOUND " + Flow.Revealed);
        SetText("ReportDataDisclaimerText", "Recorded on this phone from the server's live events.");
    }
}

public class LobbyView : ScreenView
{
    private const string UrlKey = "iot_siege_server_url";

    private string status = "NOT CONNECTED";
    private bool connecting;

    protected override string[] ExpectedNames => new[] { "ServerAddressInput", "MatchCodeInput", "ConnectButton", "ConnectButtonLabel", "ConnectStatusText", "LobbyStatusText", "OpponentStatusText", "ReadyButton", "ReadyButtonLabel" };

    private static NetworkClient Client => NetworkClient.Instance;

    private TMP_InputField Input(string name)
    {
        return Find(name)?.GetComponent<TMP_InputField>();
    }

    protected override void OnAttach()
    {
        TMP_InputField address = Input("ServerAddressInput");
        if (address != null)
        {
            address.text = PlayerPrefs.GetString(UrlKey, "");
        }
        TMP_InputField secret = Input("MatchCodeInput");
        if (secret != null)
        {
            secret.contentType = TMP_InputField.ContentType.Password;
            secret.asteriskChar = '*';
            secret.ForceLabelUpdate();
        }
        OnClick("ConnectButton", () =>
        {
            if (GameActions.InGame)
            {
                Client?.Disconnect();
                status = "LEFT THE MATCH";
                return;
            }
            Connect();
        });
        OnClick("ReadyButton", () =>
        {
            if (GameActions.InGame && GameActions.Phase == "lobby" && !GameActions.IsReady(GameActions.Role))
            {
                GameActions.Ready();
            }
        });
        if (Client != null)
        {
            Client.Connected += role =>
            {
                connecting = false;
                status = "CONNECTED AS " + Upper(role);
            };
            Client.Disconnected += code =>
            {
                connecting = false;
                if (code == 1008)
                {
                    status = "REFUSED  /  WRONG CODE OR TEAM ALREADY IN";
                }
                else if (!status.StartsWith("REFUSED") && status != "LEFT THE MATCH")
                {
                    status = "CONNECTION LOST OR SERVER UNREACHABLE";
                }
            };
            Client.ErrorReceived += (requestId, code, message) =>
            {
                if (requestId == null && !GameActions.InGame)
                {
                    connecting = false;
                    status = "REFUSED  /  " + Upper(message ?? code);
                }
            };
        }
    }

    private void Connect()
    {
        string url = (Input("ServerAddressInput")?.text ?? "").Trim();
        string code = (Input("MatchCodeInput")?.text ?? "").Trim();
        if (Client == null)
        {
            status = "NO NETWORK CLIENT IN THE SCENE";
            return;
        }
        if (!url.StartsWith("ws://") && !url.StartsWith("wss://"))
        {
            status = "ADDRESS MUST START WITH ws:// OR wss://";
            return;
        }
        if (code.Length == 0)
        {
            status = "ENTER YOUR TEAM CODE";
            return;
        }
        PlayerPrefs.SetString(UrlKey, url);
        PlayerPrefs.Save();
        connecting = true;
        status = "CONNECTING...";
        _ = Client.Connect(url, code);
    }

    protected override void OnRefresh()
    {
        bool inGame = GameActions.InGame;
        SetText("ScreenTitleText", "LOBBY");
        SetText("LobbyConnectionTitleText", inGame ? "CONNECTED" : "CONNECT TO MATCH");
        SetText("ConnectStatusText", status);
        SetText("ConnectButtonLabel", inGame ? "LEAVE" : connecting ? "CONNECTING..." : "CONNECT");
        SetInteractable("ConnectButton", inGame || !connecting);
        TMP_InputField address = Input("ServerAddressInput");
        TMP_InputField code = Input("MatchCodeInput");
        if (address != null)
        {
            address.interactable = !inGame && !connecting;
        }
        if (code != null)
        {
            code.interactable = !inGame && !connecting;
        }
        SetText("LobbyHelpText", "Each team has its own code. Ask the game host for yours.");
        if (!inGame)
        {
            SetText("LobbyStatusText", "NOT CONNECTED");
            SetText("OpponentStatusText", "ENTER THE ADDRESS AND YOUR CODE");
            SetText("ReadyButtonLabel", "READY");
            SetInteractable("ReadyButton", false);
            return;
        }
        string other = GameActions.OtherRole;
        bool meReady = GameActions.IsReady(GameActions.Role);
        string otherState = !GameActions.IsConnected(other) ? "NOT CONNECTED" : GameActions.IsReady(other) ? "READY" : "CONNECTED, NOT READY";
        SetText("LobbyStatusText", meReady ? "YOU ARE READY  /  WAITING FOR " + Upper(other) : "PRESS READY WHEN YOU ARE SET");
        SetText("OpponentStatusText", Upper(other) + " TEAM  /  " + otherState);
        SetText("ReadyButtonLabel", meReady ? "WAITING FOR " + Upper(other) : "READY");
        SetInteractable("ReadyButton", GameActions.Phase == "lobby" && !meReady);
    }
}