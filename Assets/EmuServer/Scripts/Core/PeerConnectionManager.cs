using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityWebrtc.Marshalling;
using Zenject;

public class PeerConnectionManager : MonoBehaviour, IWorkflow
{
    /// <summary>
    /// List of peer connections
    /// </summary>
    List<NativePeer> _peerConnection = new List<NativePeer>();

    public List<NativePeer> PeerConnection { get { return _peerConnection; } }

    /// <summary>
    /// Action queue to make the callbacks execution thread safe.
    /// </summary>
    private Queue<Action> _executionQueue = new Queue<Action>();

    /// <summary>
    /// Lock of the queue.
    /// </summary>
    private object _queueLock = new object();

    List<string> _stuns = new List<string>();

    public bool HasActiveConnection
    {
        get
        {
            foreach (NativePeer peer in PeerConnection)
            {
                if (peer.IceConnectionState == ConnectionState.CONNECTED)
                {
                    return true;
                }
            }
            return false;
        }
    }

    [Inject]
    EmuConfig emuConfig;

    [Inject]
    NetworkDataManager networkDataManager;


    public void Start()
    {
        _stuns.Add(emuConfig.stunServer);
        networkDataManager.DataMessageEvent.AddListener(OnDataMessage);
    }

    public void OnDestroy()
    {
        Reset();
    }

    public void WorkflowEnable()
    {
        Reset();
    }

    public void WorkflowDisable()
    {
        Reset();
    }

    public IWorkflow WorkflowUpdate()
    {
        // Execute queued actions
        lock (_queueLock)
        {
            while (_executionQueue.Count > 0)
            {
                Action qa = _executionQueue.Dequeue();

                if (qa != null)
                    qa.Invoke();

            }
        }

        return null;
    }

    public void Reset()
    {
        _executionQueue.Clear();
        // Close peer connections
        foreach (NativePeer nativePeer in _peerConnection)
        {
            if (!NativePeer.IsClosedState(nativePeer))
            {
                nativePeer.ClosePeerConnection();
            }
        }
        _peerConnection.Clear();
    }

    private void OnDataMessage(long opCode, string data)
    {
        switch (opCode)
        {
            case 3:
                var iceMsg = JsonUtility.FromJson<IceCandidateDTO>(data);
                NativePeer nativePeer = _peerConnection.FirstOrDefault(d => d.RemotePeerId == iceMsg.PeerConnectionId);
                if (nativePeer != null)
                {
                    nativePeer.AddIceCandidate(
                    iceMsg.Sdp,
                    iceMsg.SdpMlineIndex,
                    iceMsg.SdpMid);
                }
                
                break;
            case 4:
                var sdp = JsonUtility.FromJson<SdpDTO>(data);

                if (sdp.Type == "offer") 
                {
                    Debug.Log("Create new peer connection for remote peer id " + sdp.PeerConnectionId);
                    NativePeer newNativePeer = new NativePeer(emuConfig.nativeLogLevel, _stuns, "", "", sdp.PeerConnectionId);
                    _peerConnection.Add(newNativePeer);
                    newNativePeer.LocalSdpReadytoSend += NPLocalSdpReadytoSend;
                    newNativePeer.IceConnectionStateChanged += NPIceConnectionStateChanged;
                    newNativePeer.AddStream(false);
                    newNativePeer.SetRemoteDescription(sdp.Type, sdp.Sdp);
                    newNativePeer.CreateAnswer();
                }
                else if ( sdp.Type == "answer")
                {
                    // answers are not part of the workflow
                    Debug.LogError("Broadcaster should not receive an answer");
                }
                break;
            default:
                break;
        }
    }

    private void NPLocalSdpReadytoSend(int peerConnectionId,
    string type,
    string sdp)
    {

        EnqueueAction(() => LocalSdpReadytoSend(new SdpDTO(peerConnectionId,
            type,
            sdp)));
    }

    private void NPIceConnectionStateChanged(int peerConnectionId, int status)
    {
        EnqueueAction(() => IceConnectionStateChanged(peerConnectionId, status));
    }

    private void IceConnectionStateChanged(int peerConnectionId, int status)
    {
        NativePeer nativePeer = _peerConnection.SingleOrDefault( pc => pc.PeerId == peerConnectionId );
        if(nativePeer != null && NativePeer.IsClosedState(nativePeer) ) 
        {
            _peerConnection.Remove( nativePeer );
            Debug.Log($"removed peer connection {peerConnectionId}, remaining peer connections: {_peerConnection.Count} ");
        }
    }

    private void LocalSdpReadytoSend(SdpDTO sdp)
    {
        string jsonMessage = JsonUtility.ToJson(sdp);
        Debug.Log($"Send SdpMessage {jsonMessage}");
        networkDataManager.SendData(new NetworkDataContainer
        {
            opCode = 4,
            data = jsonMessage
        });
    }

    /// <summary>
    /// Enqueue action in the Update execution queue.
    /// </summary>
    /// <param name="action">Action to enqueue.</param>
    private void EnqueueAction(Action action)
    {
        lock (_executionQueue)
        {
            _executionQueue.Enqueue(action);
        }
    }

}
