using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;
using Microsoft.MixedReality.WebRTC.Unity;

public class GameWorkflow : MonoBehaviour, IWorkflow
{
    [Inject]
    MenuWorkflow menuWorkflow;

    [Inject]
    PeerConnection peerConnection;

    [Inject]
    NetworkDataManager clientManager;

    [SerializeField]
    string sceneToLoad = "GameScene";

    IWorkflow nextWorkflow = null;

    GameObject RemoteVideoPlayer = null;
    GameObject LocalVideoPlayer = null;

    public void WorkflowEnable() {
        nextWorkflow = null;

        if (RemoteVideoPlayer == null)
        {
            RemoteVideoPlayer = GameObject.Find("RemoteMedia");
        }
        RemoteVideoPlayer.SetActive(false);
        if (LocalVideoPlayer == null)
        {
            LocalVideoPlayer = GameObject.Find("LocalVideoPlayer");
        }
        LocalVideoPlayer.SetActive(false);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneToLoad, LoadSceneMode.Additive);

        op.completed += (AsyncOperation o) =>
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneToLoad));
        };
    }

    public void WorkflowDisable() {
        clientManager.LeaveMatch();
        peerConnection.enabled = false;
        RemoteVideoPlayer.SetActive(true);
        LocalVideoPlayer.SetActive(true);
        AsyncOperation op = SceneManager.UnloadSceneAsync(sceneToLoad);
    }

    public IWorkflow WorkflowUpdate() {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            nextWorkflow = menuWorkflow;
        }
        return nextWorkflow;
    }
}
