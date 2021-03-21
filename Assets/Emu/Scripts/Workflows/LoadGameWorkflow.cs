using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using TMPro;
using Microsoft.MixedReality.WebRTC.Unity;

public class LoadGameWorkflow : MonoBehaviour, IWorkflow
{
    [SerializeField]
    GameObject MainView;

    [SerializeField]
    TextMeshProUGUI LoadingText;

    [SerializeField]
    Slider LoadingSlider;

    [Inject]
    RemoteGameWorkflow remoteGameWorkflow;

    [Inject]
    MenuWorkflow menuWorkflow;

    [Inject]
    NetworkDataManager clientManager;

    [Inject]
    PeerConnection peerConnection;

    IWorkflow nextWorkflow = null;

    LoadGameState state = LoadGameState.Init;

    private void Reset(bool active)
    {
        MainView.SetActive(active);
        state = LoadGameState.Init;
        nextWorkflow = null;
        LoadingSlider.value = active ? 0.0f : 1.0f;
        GetComponent<Image>().enabled = active;
        if(active)
        {
            peerConnection.enabled = true;
        }
    }

    public void WorkflowEnable() { Reset(true);  }
    public void WorkflowDisable() { Reset(false); }
    public IWorkflow WorkflowUpdate() {

        if(state == LoadGameState.Init)
        {
            clientManager.JoinMatch();
            state = LoadGameState.JoinMatch;
        }
        else if (state == LoadGameState.JoinMatch)
        {
            LoadingText.text = "Joining Game";
            LoadingSlider.value = 0.3f;
            if (clientManager.CurrentMatch != null && clientManager.CurrentMatch.Match != null)
            {
                state = LoadGameState.VideoStreamingConnectionStep1;
            }
        }
        else if (state == LoadGameState.VideoStreamingConnectionStep1)
        {
            LoadingSlider.value = 0.5f;
            LoadingText.text = "Establish Streaming Connection (step 1) ...";

            if (clientManager.CurrentMatch != null && clientManager.CurrentMatch.Match != null)
            {
                state = clientManager.CurrentMatch.ServerJoinedMatch ? LoadGameState.VideoStreamingConnectionStep2 : LoadGameState.VideoStreamingConnectionStep1;
                if(state == LoadGameState.VideoStreamingConnectionStep2)
                {
                    peerConnection.StartConnection();
                }
            }
        }
        else if (state == LoadGameState.VideoStreamingConnectionStep2)
        {
            LoadingSlider.value = 0.6f;
            LoadingText.text = "Establish Streaming Connection (step 2) ...";

            // Verify all necessary conditions in order to enter a game
            if (peerConnection.Peer != null && peerConnection.Peer.IsConnected 
                && clientManager.CurrentMatch != null 
                && clientManager.CurrentMatch.Match != null 
                && clientManager.CurrentMatch.ServerJoinedMatch)
            {
                state = LoadGameState.StartRemoteGame;
            }
        }
        else if (state == LoadGameState.StartRemoteGame)
        {
            LoadingSlider.value = 1.0f;
            nextWorkflow = remoteGameWorkflow;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            clientManager.LeaveMatch();
            peerConnection.enabled = false;
            nextWorkflow = menuWorkflow;
        }

        return nextWorkflow;
    }

    public void OnClickCancel()
    {
        nextWorkflow = menuWorkflow;
    }

    private enum LoadGameState
    {
        Init,
        JoinMatch,
        VideoStreamingConnectionStep1,
        VideoStreamingConnectionStep2,
        StartRemoteGame
    }

}
