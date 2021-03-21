using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using Microsoft.MixedReality.WebRTC;

[Serializable]
public class IceCandidateDTO
{
    [SerializeField]
    public int PeerConnectionId;
    [SerializeField]
    public string Sdp;
    [SerializeField]
    public int SdpMlineIndex;
    [SerializeField]
    public string SdpMid;

    public IceCandidateDTO(int peerConnectionId, string sdp, int sdpMlineIndex, string sdpMid)
    {
        PeerConnectionId = peerConnectionId;
        Sdp = sdp;
        SdpMlineIndex = sdpMlineIndex;
        SdpMid = sdpMid;
    }
}

[Serializable]
public class SdpDTO
{
    [SerializeField]
    public int PeerConnectionId;
    [SerializeField]
    public string Type;
    [SerializeField]
    public string Sdp;

    public SdpDTO(int peerConnectionId, string type, string sdp)
    {
        PeerConnectionId = peerConnectionId;
        Type = type;
        Sdp = sdp;
    }
}

public class EmuDTOUtils 
{
    /// <summary>
    /// Convert from Webrtc Mixed Reality to Emu SdpDTO
    /// </summary>
    /// <param name="message"></param>
    /// <param name="peerConnectionId"></param>
    /// <returns></returns>
    public static SdpDTO ToSdpDTO(SdpMessage message, int peerConnectionId)
    {
        var sdpDto = new SdpDTO(peerConnectionId,
            SdpMessageTypeToString(message.Type),
            message.Content);
        return sdpDto;
    }

    /// <summary>
    /// Convert from Webrtc Mixed Reality to Emu SdpDTO
    /// </summary>
    /// <param name="candidate"></param>
    /// <param name="peerConnectionId"></param>
    /// <returns></returns>
    public static IceCandidateDTO ToIceCandidateDTO(IceCandidate candidate, int peerConnectionId)
    {
        var candidateDto = new IceCandidateDTO(peerConnectionId,
            candidate.Content,
            candidate.SdpMlineIndex,
            candidate.SdpMid);
        return candidateDto;
    }

    /// <summary>
    /// Convert from Emu DTO to Webrtc Mixed Reality
    /// </summary>
    /// <param name="candidate"></param>
    /// <param name="peerConnectionId"></param>
    /// <returns></returns>
    public static IceCandidate ToIceCandidate(IceCandidateDTO candidateDto)
    {
        var candidate = new IceCandidate();
        candidate.Content = candidateDto.Sdp;
        candidate.SdpMlineIndex = candidateDto.SdpMlineIndex;
        candidate.SdpMid = candidateDto.SdpMid;
        return candidate;
    }

    /// <summary>
    /// Convert from Emu DTO to Webrtc Mixed Reality
    /// </summary>
    /// <param name="candidate"></param>
    /// <param name="peerConnectionId"></param>
    /// <returns></returns>
    public static SdpMessage ToSdpMessage(SdpDTO messageDto)
    {
        var sdp = new SdpMessage();
        sdp.Type = StringToSdpMessageType(messageDto.Type);
        sdp.Content = messageDto.Sdp;
        return sdp;
    }

    public static SdpMessageType StringToSdpMessageType(string type)
    {
        if (string.Equals(type, "offer", StringComparison.OrdinalIgnoreCase))
        {
            return SdpMessageType.Offer;
        }
        else if (string.Equals(type, "answer", StringComparison.OrdinalIgnoreCase))
        {
            return SdpMessageType.Answer;
        }
        throw new ArgumentException($"Cannot convert invalid SdpMessageType string '{type}'.");
    }

    public static string SdpMessageTypeToString(SdpMessageType type)
    {
        if (type == SdpMessageType.Offer)
        {
            return "offer";
        }
        else if (type == SdpMessageType.Answer)
        {
            return "answer";
        }
        throw new ArgumentException($"Cannot convert invalid SdpMessageType '{type}'.");
    }

}
