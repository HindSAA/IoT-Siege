using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class NetworkClient : MonoBehaviour
{
    public static NetworkClient Instance { get; private set; }

    [SerializeField] private string serverUrl = "ws://192.168.1.10:18080/ws";
    [SerializeField] private string token = "";
    [SerializeField] private bool connectOnStart = false;

    private const int MaxMessageBytes = 1024 * 1024;

    public event Action<string> Connected;
    public event Action<JObject> StateReceived;
    public event Action<JObject> EffectReceived;
    public event Action<string, JObject> AckReceived;
    public event Action<string, string, string> ErrorReceived;
    public event Action<int> Disconnected;

    public string Role { get; private set; }
    public JObject State { get; private set; }
    public bool IsConnected => socket != null && socket.State == WebSocketState.Open;

    private ClientWebSocket socket;
    private CancellationTokenSource cancel;
    private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
    private long lastSeq;
    private long serverOffsetMs;
    private int requestCounter;
    private string sessionTag;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private async void Start()
    {
        if (connectOnStart)
        {
            await Connect(serverUrl, token);
        }
    }

    public async Task Connect(string url, string playerToken)
    {
        Disconnect();
        socket = new ClientWebSocket();
        cancel = new CancellationTokenSource();
        Role = null;
        State = null;
        lastSeq = 0;
        requestCounter = 0;
        sessionTag = Guid.NewGuid().ToString("N").Substring(0, 8);
        int closeCode = 0;
        try
        {
            await socket.ConnectAsync(new Uri(url), cancel.Token);
            Debug.Log("[Net] Connected to " + url);
            await SendText(JsonConvert.SerializeObject(new { type = "hello", token = playerToken }));
            closeCode = await ReceiveLoop();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception error)
        {
            Debug.LogWarning("[Net] Connection problem: " + error.Message);
        }
        Role = null;
        Disconnected?.Invoke(closeCode);
    }

    public void Disconnect()
    {
        if (cancel != null)
        {
            cancel.Cancel();
            cancel.Dispose();
            cancel = null;
        }
        if (socket != null)
        {
            socket.Dispose();
            socket = null;
        }
    }

    public string Send(string action, object data)
    {
        if (!IsConnected || Role == null)
        {
            Debug.LogWarning("[Net] Not connected, cannot send " + action);
            return null;
        }
        requestCounter++;
        string requestId = sessionTag + "-" + requestCounter;
        string json = JsonConvert.SerializeObject(new { type = "action", request_id = requestId, action = action, data = data ?? new { } });
        _ = SendSafely(json);
        return requestId;
    }

    public long ServerNowMs()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + serverOffsetMs;
    }

    private async Task SendSafely(string text)
    {
        try
        {
            await SendText(text);
        }
        catch (Exception error)
        {
            Debug.LogWarning("[Net] Send failed: " + error.Message);
        }
    }

    private async Task SendText(string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        await sendLock.WaitAsync();
        try
        {
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancel.Token);
        }
        finally
        {
            sendLock.Release();
        }
    }

    private async Task<int> ReceiveLoop()
    {
        byte[] buffer = new byte[8192];
        while (socket.State == WebSocketState.Open)
        {
            using (MemoryStream message = new MemoryStream())
            {
                WebSocketReceiveResult result;
                do
                {
                    result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancel.Token);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        Debug.Log("[Net] Server closed the connection: " + result.CloseStatus + " " + result.CloseStatusDescription);
                        return (int)(result.CloseStatus ?? 0);
                    }
                    message.Write(buffer, 0, result.Count);
                    if (message.Length > MaxMessageBytes)
                    {
                        Debug.LogWarning("[Net] Message too big, disconnecting");
                        return 1009;
                    }
                }
                while (!result.EndOfMessage);
                HandleMessage(Encoding.UTF8.GetString(message.ToArray()));
            }
        }
        return 0;
    }

    private void HandleMessage(string text)
    {
        JObject message;
        try
        {
            message = JObject.Parse(text);
        }
        catch (JsonReaderException)
        {
            Debug.LogWarning("[Net] Ignored a message that is not a JSON object");
            return;
        }
        string type = (string)message["type"];
        long seq = message.Value<long?>("seq") ?? 0;
        long serverTime = message.Value<long?>("server_time") ?? 0;
        JObject data = message["data"] as JObject ?? new JObject();
        if (serverTime > 0)
        {
            serverOffsetMs = serverTime - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }
        bool gap = lastSeq > 0 && seq != lastSeq + 1;
        lastSeq = seq;
        switch (type)
        {
            case "ack":
                if (Role == null && data["role"] != null)
                {
                    Role = (string)data["role"];
                    Debug.Log("[Net] Logged in as " + Role);
                    Connected?.Invoke(Role);
                }
                else
                {
                    AckReceived?.Invoke((string)data["request_id"], data);
                }
                break;
            case "error":
                Debug.LogWarning("[Net] Error " + (string)data["code"] + ": " + (string)data["message"]);
                ErrorReceived?.Invoke((string)data["request_id"], (string)data["code"], (string)data["message"]);
                break;
            case "state":
                State = data;
                StateReceived?.Invoke(data);
                break;
            case "effect":
                EffectReceived?.Invoke(data);
                break;
            default:
                Debug.LogWarning("[Net] Unknown message type: " + type);
                break;
        }
        if (gap && type != "state")
        {
            Debug.LogWarning("[Net] Missed a message, asking for the full state");
            Send("request_state", null);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        Disconnect();
    }
}