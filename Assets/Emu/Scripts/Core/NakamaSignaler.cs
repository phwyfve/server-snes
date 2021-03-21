using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Microsoft.MixedReality.WebRTC.Unity;
using Microsoft.MixedReality.WebRTC;
using System.Threading.Tasks;
using Zenject;

public class NakamaSignaler : Signaler
{

    [Inject]
    NetworkDataManager networkDataManager;

    public void Start()
    {
        networkDataManager.DataMessageEvent.AddListener(OnDataMessage);
    }

    /// <inheritdoc/>
    public override Task SendMessageAsync(SdpMessage message)
    {
        int uniquePeerConnectionID = RemoteGameWorkflow.GameID + networkDataManager.CurrentSession.UserId.GetHashCode();
        var sdpDto = EmuDTOUtils.ToSdpDTO(message, uniquePeerConnectionID);
        string jsonMessage = JsonUtility.ToJson(sdpDto);
        Debug.Log($"Send SdpMessage {jsonMessage}");
        var tcs = new TaskCompletionSource<bool>();
        _mainThreadWorkQueue.Enqueue(() =>
        networkDataManager.SendData(new NetworkDataContainer
        {
            opCode = 4,
            data = jsonMessage
        }));
        return tcs.Task;
    }

    /// <inheritdoc/>
    public override Task SendMessageAsync(IceCandidate candidate)
    {
        int uniquePeerConnectionID = RemoteGameWorkflow.GameID + networkDataManager.CurrentSession.UserId.GetHashCode();
        var candidateDto = EmuDTOUtils.ToIceCandidateDTO(candidate, uniquePeerConnectionID);
        string jsonMessage = JsonUtility.ToJson(candidateDto);
        Debug.Log($"Send IceCandidate {jsonMessage}");
        var tcs = new TaskCompletionSource<bool>();
        _mainThreadWorkQueue.Enqueue(() =>
        networkDataManager.SendData(new NetworkDataContainer
        {
            opCode = 3,
            data = jsonMessage
        }));
        return tcs.Task;
    }

    public void OnDataMessage(long opCode, string data)
    {
        switch (opCode)
        {
            case 3:
                // Do not process ice candidate on client, sdp arrive with ice Candidates
                //var iceDTO = JsonUtility.FromJson<IceCandidateDTO>(data);
                //var iceMsg = EmuDTOUtils.ToIceCandidate(iceDTO);
                //_nativePeer.AddIceCandidate(iceMsg);
                break;
            case 4:
                var sdpDTO = JsonUtility.FromJson<SdpDTO>(data);
                var sdp = EmuDTOUtils.ToSdpMessage(sdpDTO);
                int uniquePeerConnectionID = RemoteGameWorkflow.GameID + networkDataManager.CurrentSession.UserId.GetHashCode();
                if (sdp.Type == SdpMessageType.Offer)
                {
                    // client send offer and receive answers
                    //PeerConnection.HandleConnectionMessageAsync(sdp).ContinueWith(_ =>
                    //{
                    //    // If the remote description was successfully applied then immediately send
                    //    // back an answer to the remote peer to acccept the offer.
                    //    _nativePeer.CreateAnswer();
                    //}, TaskContinuationOptions.OnlyOnRanToCompletion | TaskContinuationOptions.RunContinuationsAsynchronously);
                }
                else if (sdp.Type == SdpMessageType.Answer && sdpDTO.PeerConnectionId == uniquePeerConnectionID)
                {
                    _ = PeerConnection.HandleConnectionMessageAsync(sdp);
                }
                break;
            default:
                break;
        }
    }

}
