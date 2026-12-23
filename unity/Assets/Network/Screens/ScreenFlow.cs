using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public class ScreenFlow : MonoBehaviour
{
    public struct TimelineEntry
    {
        public long Seconds;
        public string Title;
        public string Status;
    }

    private static readonly Dictionary<string, float[]> StandInSpots = new Dictionary<string, float[]>
    {
        { "router", new[] { 0f, 0f, -1f } },
        { "camera", new[] { 0.6f, 0f, -1.2f } },
        { "plug", new[] { -0.6f, 0f, -1.2f } },
        { "speaker", new[] { 0f, 0f, -1.8f } },
    };

    public static ScreenFlow Instance { get; private set; }

    public static event Action<string> PlaceRequested;

    [SerializeField] private GameObject buildScreen;
    [SerializeField] private GameObject hideScreen;
    [SerializeField] private GameObject inspectorScreen;
    [SerializeField] private GameObject reconScreen;
    [SerializeField] private GameObject attackScreen;
    [SerializeField] private GameObject defenceScreen;
    [SerializeField] private GameObject reportScreen;
    [SerializeField] private GameObject victoryScreen;
    [SerializeField] private GameObject defeatScreen;
    [SerializeField] private GameObject lobbyScreen;
    [SerializeField] private bool arMode = true;

    private readonly Dictionary<string, ScreenView> views = new Dictionary<string, ScreenView>();
    private readonly List<TimelineEntry> timeline = new List<TimelineEntry>();
    private float matchStartedAt;
    private ScreenView shown;
    private bool reportOpen;

    public string SelectedDeviceId { get; set; } = "router";
    public string HideDeviceId { get; private set; } = "camera";
    public string InspectedDeviceId { get; private set; }
    public string TargetDeviceId { get; private set; }
    public int TargetPort { get; private set; }
    public IReadOnlyList<TimelineEntry> Timeline => timeline;
    public int Blocked { get; private set; }
    public int Landed { get; private set; }
    public int Defences { get; private set; }
    public int Revealed { get; private set; }
    public int Verified { get; private set; }
    public int NotVerified { get; private set; }
    public string ShownScreen => shown == null ? null : shown.Root.name;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        Add("build", buildScreen, new BuildView());
        Add("hide", hideScreen, new HideView());
        Add("inspector", inspectorScreen, new InspectorView());
        Add("recon", reconScreen, new ReconView());
        Add("attack", attackScreen, new AttackView());
        Add("defence", defenceScreen, new DefenceView());
        Add("report", reportScreen, new ReportView());
        Add("victory", victoryScreen, new ResultView("Victory"));
        Add("defeat", defeatScreen, new ResultView("Defeat"));
        Add("lobby", lobbyScreen, new LobbyView());
        if (views.Count > 0 && FindFirstObjectByType<EventSystem>() == null)
        {
#if ENABLE_INPUT_SYSTEM
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
#else
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
        }
    }

    private void Add(string key, GameObject prefab, ScreenView view)
    {
        if (prefab == null)
        {
            return;
        }
        GameObject instance = Instantiate(prefab, transform);
        instance.name = prefab.name;
        instance.SetActive(false);
        view.Attach(instance, this, arMode);
        views[key] = view;
    }

    private void OnEnable()
    {
        GameEvents.MatchStarted += OnMatchStarted;
        GameEvents.PhaseChanged += OnPhaseChanged;
        GameEvents.AttackLaunched += OnAttackLaunched;
        GameEvents.AttackLanded += OnAttackLanded;
        GameEvents.AttackBlocked += OnAttackBlocked;
        GameEvents.DefenceApplied += OnDefenceApplied;
        GameEvents.DeviceRevealed += OnDeviceRevealed;
        GameEvents.MatchOver += OnMatchOver;
        GameEvents.NewMatch += OnNewMatch;
        GameEvents.FixVerified += OnFixVerified;
    }

    private void OnDisable()
    {
        GameEvents.MatchStarted -= OnMatchStarted;
        GameEvents.PhaseChanged -= OnPhaseChanged;
        GameEvents.AttackLaunched -= OnAttackLaunched;
        GameEvents.AttackLanded -= OnAttackLanded;
        GameEvents.AttackBlocked -= OnAttackBlocked;
        GameEvents.DefenceApplied -= OnDefenceApplied;
        GameEvents.DeviceRevealed -= OnDeviceRevealed;
        GameEvents.MatchOver -= OnMatchOver;
        GameEvents.NewMatch -= OnNewMatch;
        GameEvents.FixVerified -= OnFixVerified;
        GamePanel.Compact = false;
    }

    private void Update()
    {
        ScreenView next = PickScreen();
        GamePanel.Compact = next != null;
        if (GamePanel.DrawerOpen)
        {
            next = null;
        }
        if (next != shown)
        {
            if (shown != null)
            {
                shown.Root.SetActive(false);
            }
            shown = next;
            if (shown != null)
            {
                shown.Root.SetActive(true);
            }
        }
        shown?.Refresh();
    }

    private ScreenView PickScreen()
    {
        if (!GameActions.InGame)
        {
            InspectedDeviceId = null;
            return View("lobby");
        }
        string phase = GameActions.Phase;
        bool blue = GameActions.IsBlue;
        if (phase == "report")
        {
            InspectedDeviceId = null;
            if (reportOpen)
            {
                return View("report");
            }
            return View(GameActions.Winner == GameActions.Role ? "victory" : "defeat");
        }
        reportOpen = false;
        if (InspectedDeviceId != null && phase != "lobby" && GameActions.FindDevice(InspectedDeviceId) != null)
        {
            return View("inspector");
        }
        InspectedDeviceId = null;
        switch (phase)
        {
            case "build": return blue ? View("build") : null;
            case "hide": return blue ? View("hide") : null;
            case "recon": return blue ? View("defence") : View("recon");
            case "battle": return blue ? View("defence") : View("attack");
            case "lobby": return View("lobby");
            default: return null;
        }
    }

    private ScreenView View(string key)
    {
        return views.TryGetValue(key, out ScreenView view) ? view : null;
    }

    public void TapDeviceCard(string deviceId)
    {
        JObject dev = GameActions.FindDevice(deviceId);
        if (SelectedDeviceId == deviceId && dev != null && GameActions.IsPlaced(dev))
        {
            OpenInspector(deviceId);
            return;
        }
        SelectedDeviceId = deviceId;
    }

    public void RequestPlace(string deviceId)
    {
        if (PlaceRequested != null)
        {
            PlaceRequested(deviceId);
            return;
        }
        float[] spot = StandInSpots[deviceId];
        GameActions.Place(deviceId, spot[0], spot[1], spot[2], 0f);
    }

    public void NextHideDevice()
    {
        List<string> choices = GameActions.DeviceIds.Where(id => id != "router").ToList();
        int index = choices.IndexOf(HideDeviceId);
        HideDeviceId = choices[(index + 1) % choices.Count];
    }

    public void OpenInspector(string deviceId)
    {
        InspectedDeviceId = deviceId;
    }

    public void CloseInspector()
    {
        InspectedDeviceId = null;
    }

    public void OpenReport()
    {
        reportOpen = true;
    }

    public void CloseReport()
    {
        reportOpen = false;
    }

    public void SelectTarget(string deviceId, int port)
    {
        TargetDeviceId = deviceId;
        TargetPort = port;
    }

    private List<(string device, int port)> Targets()
    {
        List<(string, int)> targets = new List<(string, int)>();
        foreach (JObject dev in GameActions.Devices)
        {
            if (GameActions.IsCaptured(dev) || !GameActions.IsOnline(dev))
            {
                continue;
            }
            foreach (JObject port in GameActions.OpenPorts(dev))
            {
                targets.Add(((string)dev["id"], (int)port["port"]));
            }
        }
        return targets;
    }

    public JObject TargetPortObject()
    {
        JObject dev = GameActions.FindDevice(TargetDeviceId);
        return dev == null ? null : GameActions.OpenPorts(dev).FirstOrDefault(port => (int)port["port"] == TargetPort);
    }

    public void EnsureTarget()
    {
        List<(string device, int port)> targets = Targets();
        if (targets.Any(target => target.device == TargetDeviceId && target.port == TargetPort))
        {
            return;
        }
        (string device, int port) best = targets.FirstOrDefault(target =>
        {
            JObject dev = GameActions.FindDevice(target.device);
            JObject port = GameActions.OpenPorts(dev).First(p => (int)p["port"] == target.port);
            return GameActions.UsableCards(port).Any(card => card != "artillery");
        });
        if (best.device == null && targets.Count > 0)
        {
            best = targets[0];
        }
        TargetDeviceId = best.device;
        TargetPort = best.port;
    }

    public void NextTarget()
    {
        List<(string device, int port)> targets = Targets();
        if (targets.Count == 0)
        {
            return;
        }
        int index = targets.FindIndex(target => target.device == TargetDeviceId && target.port == TargetPort);
        (string device, int port) next = targets[(index + 1) % targets.Count];
        TargetDeviceId = next.device;
        TargetPort = next.port;
    }

    private void Record(string title, string status)
    {
        timeline.Add(new TimelineEntry { Seconds = (long)(Time.realtimeSinceStartup - matchStartedAt), Title = title, Status = status });
    }

    private static string Name(string deviceId)
    {
        return GameActions.DeviceName(deviceId);
    }

    private void OnMatchStarted()
    {
        timeline.Clear();
        Blocked = Landed = Defences = Revealed = Verified = NotVerified = 0;
        matchStartedAt = Time.realtimeSinceStartup;
        SelectedDeviceId = "router";
        Record("Match started", "LOBBY  /  BUILD");
    }

    private void OnNewMatch()
    {
        reportOpen = false;
        InspectedDeviceId = null;
    }

    private void OnPhaseChanged(string phase)
    {
        if (phase == "recon")
        {
            Record("Blue network ready", "BUILD  /  RECON");
        }
        else if (phase == "battle")
        {
            Record("Battle started", "RECON  /  BATTLE");
        }
    }

    private void OnAttackLaunched(string attackId, string card, string deviceId, int port)
    {
        Record(card.Replace("_", " ") + " launched at " + Name(deviceId) + " port " + port, "ATTACK  /  LAUNCHED");
    }

    private void OnAttackLanded(string deviceId, bool captured)
    {
        Landed++;
        Record(Name(deviceId) + (captured ? " captured" : " damaged"), "ATTACK  /  LANDED");
    }

    private void OnAttackBlocked(string deviceId, int? port)
    {
        Blocked++;
        Record("Attack blocked on " + Name(deviceId) + (port == null ? "" : " port " + port), "DEFENCE  /  BLOCKED");
    }

    private void OnDefenceApplied(string deviceId, int? port)
    {
        Defences++;
        Record("Defence applied on " + Name(deviceId), "DEFENCE  /  APPLIED");
    }

    private void OnFixVerified(string deviceId, int? port, string check, bool verified)
    {
        string what = check == "lock_gate" ? "port " + port + " closed" : "factory password gone";
        if (verified)
        {
            Verified++;
            Record(Name(deviceId) + ": " + what + ", confirmed by a real scan", "SCAN  /  VERIFIED");
        }
        else
        {
            NotVerified++;
            Record(Name(deviceId) + ": " + what + ", not confirmed by the real scan", "SCAN  /  NOT VERIFIED");
        }
    }

    private void OnDeviceRevealed(string deviceId)
    {
        Revealed++;
        Record(Name(deviceId) + " revealed", "RECON  /  REVEALED");
    }

    private void OnMatchOver(string winner)
    {
        Record((winner == "blue" ? "Blue" : "Red") + " wins", "MATCH  /  OVER");
    }
}