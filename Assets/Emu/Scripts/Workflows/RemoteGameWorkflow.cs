using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;
using Microsoft.MixedReality.WebRTC.Unity;

public class RemoteGameWorkflow : MonoBehaviour, IWorkflow
{
    // TODO, this would be better to use a variable from Native Peer Connection, but it does not seem to be reachable.
    public static int GameID = 0;

    [Inject]
    MenuWorkflow menuWorkflow;

    [Inject]
    NetworkDataManager clientManager;

    [Inject]
    PeerConnection peerConnection;

    GameObject LocalVideoPlayer = null;

    IWorkflow nextWorkflow = null;

    public void WorkflowEnable()
    {
        RemoteGameWorkflow.GameID++;
        nextWorkflow = null;
        if (LocalVideoPlayer == null)
        {
            LocalVideoPlayer = GameObject.Find("LocalMedia");
        }
        LocalVideoPlayer.SetActive(false);

    }

    public void WorkflowDisable()
    {
        nextWorkflow = null;
        clientManager.LeaveMatch();
        peerConnection.enabled = false;
        LocalVideoPlayer.SetActive(true);
    }

    public IWorkflow WorkflowUpdate()
    {
        if(clientManager.CurrentMatch.NbPlayers < 2 || !peerConnection.Peer.IsConnected)
        {
            // solo in the game, or disconnected, we can leave the game
            // TODO try to implement reconnection
            nextWorkflow = menuWorkflow;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            nextWorkflow = menuWorkflow;
        }
        return nextWorkflow;
    }
}
