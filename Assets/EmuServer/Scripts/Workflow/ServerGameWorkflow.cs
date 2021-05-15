using System;
using System.Linq;
using UnityEngine;
using Zenject;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using UnityWebrtc.Marshalling;
using System.Diagnostics;

namespace Emu {
    
public class ServerGameWorkflow : WorkflowManager, IWorkflow
{

    float timeAlone = 0f;

    int lastPushFrameId = 0;

    ServerGameState state = ServerGameState.New;

    [Inject]
    NetworkDataManager networkDataManager;

    [Inject]
    IEmuVideoSource videoSource;

    [Inject]
    PeerConnectionManager peerConnectionManager;

    [Inject]
    private EmuAudioStreamingWorkflow audioStreaming;

    [Inject]
    private CommandLineArguments commandLine;

    public void Awake()
    {
        Application.targetFrameRate = 60;
    }

    public void Start()
    {
        StartWorkflow(this);
    }

    public void WorkflowEnable()
    {
        lastPushFrameId = 0;
        timeAlone = 0f;
        if (videoSource.Frame != null)
        {
            videoSource.Frame.FrameId = 0;
        }
        peerConnectionManager.WorkflowEnable();
        audioStreaming.WorkflowEnable();
        state = ServerGameState.New;
    }

    public void WorkflowDisable()
    {
        lastPushFrameId = 0;
        timeAlone = 0f;
        if (videoSource.Frame != null)
        {
            videoSource.Frame.FrameId = 0;
        }
        peerConnectionManager.WorkflowDisable();
        audioStreaming.WorkflowDisable();
        videoSource.StopVideoSource();
        state = ServerGameState.Closed;
    }

    public IWorkflow WorkflowUpdate()
    {
        // UpdateSubworkflow
        peerConnectionManager.WorkflowUpdate();

        if (state == ServerGameState.New)
        {
            if(networkDataManager.ConnectionState == ConnectionState.CONNECTED)
            {
                UnityEngine.Debug.Log("Switch ServerGameState from New to JoinMatch");
                networkDataManager.JoinMatch();
                state = ServerGameState.JoinMatch;
            }
        }
        else if (state == ServerGameState.JoinMatch)
        {
            if (networkDataManager.CurrentMatch != null && networkDataManager.CurrentMatch.Match != null)
            {
                UnityEngine.Debug.Log("Switch ServerGameState from JoinMatch to WaitForClient");
                state = ServerGameState.WaitForClient;
            }
        }
        else if (state == ServerGameState.WaitForClient)
        {
            // Wait for at least one client connected
            foreach (NativePeer peer in peerConnectionManager.PeerConnection)
            {
                if (peer.IceConnectionState == ConnectionState.CONNECTED)
                {
                    UnityEngine.Debug.LogWarning("Switch ServerGameState from WaitForClient to GameInProgress");
                    videoSource.StartVideoSource();
                    state = ServerGameState.GameInProgress;
                }
            }
        }
        else if (state == ServerGameState.GameInProgress)
        {
            // Video Streaming
            if (videoSource.Frame != null && videoSource.Frame.FrameId > lastPushFrameId)
            {
                // Update the I420 Frame
                lastPushFrameId = videoSource.Frame.FrameId;
                UpdateI420Frame(videoSource.Frame);
                // Broadcast the frame to connected clients
                foreach (NativePeer peer in peerConnectionManager.PeerConnection)
                {
                    if (peer.IceConnectionState == ConnectionState.CONNECTED)
                    {
                        NativePeer.NativeMethods.PushFrame(peer.PeerId);
                    }
                }
            }

            // Audio Streaming workflow
            audioStreaming.WorkflowUpdate();

        }
        
        if(IdleTimeout()) {
            WorkflowDisable();
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                // TODO fix dll and all thread cleanup, and call Application.Quit() instead.
                Process.GetCurrentProcess().Kill();
            #endif
        }

        return null;
    }


        [Inject]
        EmuConfig emuConfig;

    #region Private Functions
    private void UpdateI420Frame(NativeVideoFrame frame)
    {

        IntPtr mdY = NativePeer.NativeMethods.MutableDataY();
        if (mdY == IntPtr.Zero)
        {
            UnityEngine.Debug.LogWarning($"initialize frame {frame.Width} {frame.Height}");
            NativePeer.NativeMethods.InitializeVideoStreamingService(frame.Width, frame.Height);
            mdY = NativePeer.NativeMethods.MutableDataY();
        }

        IntPtr mdU = NativePeer.NativeMethods.MutableDataU();
        IntPtr mdV = NativePeer.NativeMethods.MutableDataV();

        TextureConversion.NP_RGB565ToI420(frame.Ptr,
                                                (uint)frame.Width, (uint)frame.Height,
                                                mdY, NativePeer.NativeMethods.StrideY(),
                                                mdU, NativePeer.NativeMethods.StrideU(),
                                                mdV, NativePeer.NativeMethods.StrideV());
    }

    private bool IdleTimeout()
    {
        if(networkDataManager.CurrentMatch?.ConnectedHumanPlayers < 1)
        {
            timeAlone = timeAlone + Time.deltaTime;
            // Check if we have reached beyond idle seconds.
            if (timeAlone > 20.0f)
            {
                UnityEngine.Debug.Log(" Quit application ");
                return true;
            }
        }
        else
        {
            timeAlone = 0f;
            return false;
        }

        return false;
    }

    private enum ServerGameState
    {
        New,
        JoinMatch,
        WaitForClient,
        GameInProgress,
        Closed
    }
    #endregion
}

}