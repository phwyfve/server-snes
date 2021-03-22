using Nakama;
using Nakama.TinyJson;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Emu;
using Zenject;


public class NetworkDataContainer
{
    public long opCode;
    public string data;
}

public class EmuMatch
{
    public IMatch Match;
    public MatchDescription Description;
    public int PlayerNumber;
    public int PlayerOneInputState;
    public int PlayerTwoInputState;
    public int NbPlayers;
    public List<IUserPresence> ConnectedOpponents = new List<IUserPresence>();
    public bool ServerJoinedMatch;
    public int ConnectedHumanPlayers {
        get 
        {
            return (ServerJoinedMatch ? ConnectedOpponents.Count - 1 : ConnectedOpponents.Count);
        }
    }
}

[Serializable]
public class PlayerNuberMessage
{
    public int playerNumber;
}

[Serializable]
public class MatchDescriptionList
{
    public List<MatchDescription> matchList;
}

[Serializable]
public class MatchDescription
{
    public bool authoritative;
    public string label;
    public string match_id;
    public int size;
}

public class JsonHelper
{
    public static T[] FromJson<T>(string json)
    {
        Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(json);
        return wrapper.Items;
    }

    public static string ToJson<T>(T[] array)
    {
        Wrapper<T> wrapper = new Wrapper<T>();
        wrapper.Items = array;
        return JsonUtility.ToJson(wrapper);
    }

    public static string ToJson<T>(T[] array, bool prettyPrint)
    {
        Wrapper<T> wrapper = new Wrapper<T>();
        wrapper.Items = array;
        return JsonUtility.ToJson(wrapper, prettyPrint);
    }

    [Serializable]
    private class Wrapper<T>
    {
        public T[] Items;
    }
}

public class DataMessageEvent : UnityEvent<long,string> { }

public class NetworkDataManager : MonoBehaviour
{
    ConnectionState connectionState = ConnectionState.NEW;

    public ConnectionState ConnectionState { get { return connectionState; } }

    const string scheme = "http";
    const string serverKey = "1a19f450-41ca-41b0-8049-9763be59e54b";

    List<IUserPresence> _roomUsers = new List<IUserPresence>(10);

    [Inject]
    EmuConfig emuConfig;

    public DataMessageEvent DataMessageEvent { get;} = new DataMessageEvent();

    protected const string PrefKeyName = "nakama.session";
    string _username = "";
    ISession _session;
    IClient _client;
    ISocket _socket = null;
    IMatch _currentMatch;

    EmuMatch _emuMatch;
    bool _autoJoinMatch = false;

    public EmuMatch CurrentMatch { get { return _emuMatch; } }

    public ISession CurrentSession { get { return _session; } }

    Queue<IEnumerator> receiveDataQueue = new Queue<IEnumerator>();



    public async void Start()
    {
        connectionState = ConnectionState.CHECKING;
#if UNITY_EDITOR
        Debug.Log($"Create Client {emuConfig.serverHost}:{emuConfig.serverPort} ");
#endif
        _client = new Client(scheme, emuConfig.serverHost, emuConfig.serverPort, serverKey, UnityWebRequestAdapter.Instance);
        _client.Timeout = 3600;
        RestoreSession();
    }

    protected virtual void RestoreSession()
    {
#if !UNITY_EDITOR && UNITY_ANDROID
        var authtoken = PlayerPrefs.GetString(PrefKeyName);
        if (!string.IsNullOrEmpty(authtoken))
        {
            Debug.LogError("Session restore");
            var session = Session.Restore(authtoken);
            if (!session.IsExpired)
            {
                _session = session;
                Debug.Log(_session);
                OnStartClient();
                return;
            }
        }
#endif
        AuthenticateAsync();
    }

    private void Update()
    {
        if (receiveDataQueue.Count > 0)
        {
            StartCoroutine(receiveDataQueue.Dequeue());
        }
    }

    private void OnDestroy()
    {
        if (_socket != null && _socket.IsConnected)
        {
            _socket.CloseAsync();
        }
    }

    public async void OnStartClient()
    {
        var account = await _client.GetAccountAsync(_session);
        Debug.LogFormat("User id: '{0}'", account.User.Id);
        Debug.LogFormat("User username: '{0}'", account.User.Username);
        Debug.LogFormat("Account virtual wallet: '{0}'", account.Wallet);
        _username = account.User.Username;
        if (_socket == null)
        {
            _socket = _client.NewSocket();
            _socket.Connected += OnClientConnected;
            _socket.Closed += OnClientDisconnected;
        }
        _socket.ReceivedMatchState += OnReceivedData;
        _socket.ReceivedMatchPresence += presenceEvent =>
        {
            foreach (var presence in presenceEvent.Leaves)
            {
                _emuMatch.ConnectedOpponents.Remove(presence);
                if(presence.Username.Contains("4server4"))
                {
                    _emuMatch.ServerJoinedMatch = false;
                }
            }
            UpdatePresences(presenceEvent.Joins);
        };
        _socket.ReceivedChannelMessage += message =>
        {
            Debug.LogFormat("Received: {0}", message);
            Debug.LogFormat("Message has channel id: {0}", message.ChannelId);
            Debug.LogFormat("Message content: {0}", message.Content);
        };
        _socket.ReceivedChannelPresence += presenceEvent =>
        {
            foreach (var presence in presenceEvent.Leaves)
            {
                _roomUsers.Remove(presence);
            }

            _roomUsers.AddRange(presenceEvent.Joins);
            Debug.LogFormat("Room users: [{0}]", string.Join(",\n  ", _roomUsers));
        };
        await _socket.ConnectAsync(_session);
    }

    public void OnClientDisconnected()
    {
        connectionState = ConnectionState.CLOSED;
        Debug.Log("Disconnected from Server ");
        _socket.ReceivedMatchState -= OnReceivedData;
    }
    public async void OnClientConnected()
    {
        connectionState = ConnectionState.CONNECTED;
        Debug.Log("Successfully Connected to Server ");
        if (_autoJoinMatch)
        {
            JoinMatch();
        }
    }

    public async void JoinRoom(string roomName = "arcade-room")
    {
        var persistence = false;
        var hidden = false;
        var channel = await _socket.JoinChatAsync(roomName, ChannelType.Room, persistence, hidden);
        Debug.LogFormat("Now connected to channel id: '{0}'", channel.Id);
    }

    public async void LeaveRoom(string roomName = "arcade-room")
    {

    }

    public async void JoinMatch(EmuMatch match = null) {
        // 1) find a match if necessary
        if (match == null)
        {
            _emuMatch = new EmuMatch();
            var rpcGetListMatchId = "getListMatchRpc";
            var rpcListMatchInfo = await _socket.RpcAsync(rpcGetListMatchId);
            Debug.LogFormat("Match List info: {0}", "{\"Items\":" + rpcListMatchInfo.Payload + "}");
            MatchDescription[] matchDescriptionList = JsonHelper.FromJson<MatchDescription>("{\"Items\":" + rpcListMatchInfo.Payload + "}");
            Debug.Log("list match descrption " + JsonUtility.ToJson(matchDescriptionList));
            Debug.LogFormat("Match List info: {0}", "{\"Items\":" + rpcListMatchInfo.Payload + "}");
            if (matchDescriptionList == null || matchDescriptionList.Length == 0)
            {
                Debug.Log("No match available");
                Debug.Log("Creating Emu match");
                var payload = "{\"MathchName\": \"" + _username + "\"}";
                var rpcCreateMatchId = "create_match_rpc";
                var rpcMatchInfo = await _socket.RpcAsync(rpcCreateMatchId, payload);
                rpcListMatchInfo = await _socket.RpcAsync(rpcGetListMatchId);
                Debug.LogFormat("Match List info: {0}", rpcListMatchInfo.Payload);
                matchDescriptionList = JsonHelper.FromJson<MatchDescription>("{\"Items\":" + rpcListMatchInfo.Payload + "}");
                Debug.Log("list match descrption " + JsonUtility.ToJson(matchDescriptionList));
            }
            _emuMatch.Description = matchDescriptionList[0];
            match = _emuMatch;
        }
        
        // 2) Join match
        Debug.Log("joining match : " + match.Description.label);
        _currentMatch = await _socket.JoinMatchAsync(match.Description.match_id);
        UpdatePresences(_currentMatch.Presences);

        _emuMatch.Match = _currentMatch;
    }

    public async void LeaveMatch()
    {
        await _socket.LeaveMatchAsync(_currentMatch.Id);
    }

    private void UpdatePresences(IEnumerable<IUserPresence> newPresences)
    {
        foreach (var presence in newPresences)
        {
            IUserPresence pres = _emuMatch.ConnectedOpponents.FirstOrDefault(p => p.UserId == presence.UserId);
            if(pres == null)
            {
                _emuMatch.ConnectedOpponents.Add(presence);
                if (presence.Username.Contains("4server4"))
                {
                    Debug.Log("Server joined match");
                    _emuMatch.ServerJoinedMatch = true;
                }
            }
        }
        Debug.LogFormat("Connected opponents: [{0}]", string.Join(",\n  ", _emuMatch.ConnectedOpponents));
        // Update player count
        _emuMatch.NbPlayers = _emuMatch.ConnectedOpponents.Count;
    }

    void OnReceivedData(IMatchState newState)
    {
        receiveDataQueue.Enqueue(ReceiveDataCoroutine(newState));
    }

    IEnumerator ReceiveDataCoroutine(IMatchState newState)
    {
        var enc = System.Text.Encoding.UTF8;
        var content = enc.GetString(newState.State);
        switch (newState.OpCode)
        {
            case 0:
                PlayerNuberMessage playerNumberMessage = JsonUtility.FromJson<PlayerNuberMessage>(content);
                _emuMatch.PlayerNumber = playerNumberMessage.playerNumber;
                // Security in order to not allow more than 2 players
                if (_emuMatch.PlayerNumber > 2) _emuMatch.PlayerNumber = 2;
                break;
            case 1:
                int.TryParse(content, out _emuMatch.PlayerOneInputState);
                break;
            case 2:
                int.TryParse(content, out _emuMatch.PlayerTwoInputState);
                break;
            default:
                DataMessageEvent.Invoke(newState.OpCode, content);
                break;
        }
        yield return null;
    }

    public async void SendData(NetworkDataContainer container)
    {
        // 1) Reconnect if necessary
        if (!_socket.IsConnected)
        {
            var authtoken = PlayerPrefs.GetString(PrefKeyName);
            if (!string.IsNullOrEmpty(authtoken))
            {
                var session = Session.Restore(authtoken);
                if (!session.IsExpired)
                {
                    _session = session;
                    Debug.Log(_session);
                    OnStartClient();
                    return;
                }
            }

            AuthenticateAsync();
            // Reconnect to the match
            JoinMatch(CurrentMatch);
        }
        // 2) Send data
        _socket.SendMatchStateAsync(_currentMatch.Id, container.opCode, container.data);
        
    }

    protected async void AuthenticateAsync(string id = null)
    {
        string deviceId = id == null ? Guid.NewGuid().ToString() : id;
        _session = await _client.AuthenticateDeviceAsync(deviceId, deviceId, true);
#if !UNITY_EDITOR && UNITY_ANDROID
        PlayerPrefs.SetString(PrefKeyName, _session.AuthToken);
#endif

        Debug.Log(_session);
        Debug.Log(_session.AuthToken); // raw JWT token
        Debug.LogFormat("Session user id: '{0}'", _session.UserId);
        Debug.LogFormat("Session user username: '{0}'", _session.Username);
        Debug.LogFormat("Session has expired: {0}", _session.IsExpired);
        Debug.LogFormat("Session expires at: {0}", _session.ExpireTime); // in seconds.

        OnStartClient();
    }


    
}
