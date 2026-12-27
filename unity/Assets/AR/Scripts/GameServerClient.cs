using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>Small Unity WebSocket client for the IoT Siege game-server protocol.</summary>
public sealed class GameServerClient : MonoBehaviour
{
    public static GameServerClient Instance { get; private set; }
    public static event Action<GameServerClient> InstanceChanged;

    [SerializeField, Min(1024)] private int maxMessageBytes = 262144;

    private readonly ConcurrentQueue<Action> mainThreadCallbacks = new ConcurrentQueue<Action>();
    private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
    private ClientWebSocket socket;
    private CancellationTokenSource connectionCancellation;
    private Task receiveLoop;

    public string Role { get; private set; }
    public bool IsConnected => socket != null && socket.State == WebSocketState.Open;

    public event Action<string> Connected;
    public event Action Disconnected;
    public event Action<JObject> StateReceived;
    public event Action<JObject> EffectReceived;
    public event Action<JObject> ErrorReceived;

    public static GameServerClient GetOrCreate()
    {
        if (Instance != null) return Instance;
        var host = new GameObject("IoT Siege Game Server");
        return host.AddComponent<GameServerClient>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InstanceChanged?.Invoke(this);
    }

    public async Task<bool> ConnectAsync(string serverAddress, string matchCode)
    {
        Disconnect();
        if (string.IsNullOrWhiteSpace(serverAddress)) throw new ArgumentException("Enter the game-server WebSocket address.", nameof(serverAddress));
        if (string.IsNullOrWhiteSpace(matchCode)) throw new ArgumentException("Enter the match code.", nameof(matchCode));

        var cancellation = new CancellationTokenSource();
        var client = new ClientWebSocket();
        connectionCancellation = cancellation;
        socket = client;
        try
        {
            await client.ConnectAsync(BuildWebSocketUri(serverAddress), cancellation.Token);
            await SendJsonAsync(client, new JObject
            {
                ["type"] = "hello",
                ["token"] = matchCode.Trim()
            }, cancellation.Token);

            var helloReply = await ReceiveJsonAsync(client, cancellation.Token);
            var replyType = (string)helloReply["type"];
            var replyData = helloReply["data"] as JObject;
            if (replyType == "error")
                throw new InvalidOperationException((string)replyData?["message"] ?? "The game server rejected the match code.");

            Role = (string)replyData?["role"];
            if (replyType != "ack" || string.IsNullOrEmpty(Role))
                throw new InvalidOperationException("The server did not confirm a Blue or Red role.");

            Dispatch(() => Connected?.Invoke(Role));
            receiveLoop = ReceiveLoopAsync(client, cancellation.Token);
            return true;
        }
        catch
        {
            if (ReferenceEquals(socket, client))
            {
                socket = null;
                Role = null;
            }
            cancellation.Cancel();
            client.Abort();
            client.Dispose();
            cancellation.Dispose();
            throw;
        }
    }

    public async Task<bool> SendPlacementAsync(string deviceId, Vector3 sharedPosition, float localRotationY)
    {
        if (Role != "blue") return false;

        var data = new JObject
        {
            ["device_id"] = deviceId,
            ["position"] = new JObject
            {
                ["x"] = RoundCoordinate(sharedPosition.x),
                ["y"] = RoundCoordinate(sharedPosition.y),
                ["z"] = RoundCoordinate(sharedPosition.z),
                ["rot_y"] = Mathf.Round(Mathf.Repeat(localRotationY, 360f)) % 360f
            }
        };
        await SendActionAsync("place_device", data);
        return true;
    }

    public async Task<string> SendActionAsync(string action, JObject data)
    {
        if (!IsConnected) throw new InvalidOperationException("Connect to the game server before sending an action.");
        var requestId = Guid.NewGuid().ToString("N");
        var message = new JObject
        {
            ["type"] = "action",
            ["request_id"] = requestId,
            ["action"] = action,
            ["data"] = data ?? new JObject()
        };
        await SendJsonAsync(socket, message, connectionCancellation.Token);
        return requestId;
    }

    public void Disconnect()
    {
        var oldSocket = socket;
        var oldCancellation = connectionCancellation;
        socket = null;
        connectionCancellation = null;
        Role = null;
        receiveLoop = null;

        if (oldCancellation != null)
        {
            oldCancellation.Cancel();
            oldCancellation.Dispose();
        }
        if (oldSocket != null)
        {
            oldSocket.Abort();
            oldSocket.Dispose();
        }
        Dispatch(() => Disconnected?.Invoke());
    }

    private void Update()
    {
        while (mainThreadCallbacks.TryDequeue(out var callback)) callback();
    }

    private void OnDestroy()
    {
        Disconnect();
        if (Instance == this)
        {
            Instance = null;
            InstanceChanged?.Invoke(null);
        }
    }

    private async Task ReceiveLoopAsync(ClientWebSocket client, CancellationToken cancellationToken)
    {
        try
        {
            while (client.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var message = await ReceiveJsonAsync(client, cancellationToken);
                var messageType = (string)message["type"];
                var data = message["data"] as JObject ?? new JObject();
                if (messageType == "state") Dispatch(() => StateReceived?.Invoke(data));
                else if (messageType == "effect") Dispatch(() => EffectReceived?.Invoke(data));
                else if (messageType == "error") Dispatch(() => ErrorReceived?.Invoke(data));
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException error)
        {
            Dispatch(() => ErrorReceived?.Invoke(new JObject { ["message"] = error.Message }));
        }
        catch (Exception error)
        {
            Dispatch(() => ErrorReceived?.Invoke(new JObject { ["message"] = error.Message }));
        }
        finally
        {
            if (ReferenceEquals(socket, client))
            {
                socket = null;
                Role = null;
                Dispatch(() => Disconnected?.Invoke());
            }
        }
    }

    private async Task SendJsonAsync(ClientWebSocket client, JObject message, CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(message.ToString(Newtonsoft.Json.Formatting.None));
        await sendLock.WaitAsync(cancellationToken);
        try
        {
            if (client.State != WebSocketState.Open) throw new InvalidOperationException("The game-server connection is not open.");
            await client.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
        }
        finally
        {
            sendLock.Release();
        }
    }

    private async Task<JObject> ReceiveJsonAsync(ClientWebSocket client, CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        using (var message = new MemoryStream())
        {
            WebSocketReceiveResult result;
            do
            {
                result = await client.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                    throw new WebSocketException("The game server closed the connection.");
                message.Write(buffer, 0, result.Count);
                if (message.Length > maxMessageBytes)
                    throw new WebSocketException("The game-server message exceeded the configured size limit.");
            }
            while (!result.EndOfMessage);

            if (result.MessageType != WebSocketMessageType.Text)
                throw new WebSocketException("The game server sent a non-text message.");
            return JObject.Parse(Encoding.UTF8.GetString(message.ToArray()));
        }
    }

    private static Uri BuildWebSocketUri(string address)
    {
        var value = address.Trim();
        if (!value.Contains("://")) value = "ws://" + value;
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) value = "ws://" + value.Substring(7);
        else if (value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) value = "wss://" + value.Substring(8);

        var uri = new Uri(value, UriKind.Absolute);
        if (uri.Scheme != "ws" && uri.Scheme != "wss")
            throw new ArgumentException("Use a ws:// or wss:// game-server address.", nameof(address));
        if (string.IsNullOrEmpty(uri.AbsolutePath) || uri.AbsolutePath == "/")
            uri = new Uri(uri, "/ws");
        return uri;
    }

    private void Dispatch(Action callback) => mainThreadCallbacks.Enqueue(callback);
    private static float RoundCoordinate(float value) => Mathf.Round(value * 100f) / 100f;
}
