using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;
using Zenject;
using UnityWebrtc.Marshalling;

namespace Emu
{

    public interface IEmuAudioSource
    {
        IntPtr NativeArray { get; }
        int SamplingFreqHz { get; }
        int NbChannels { get; }
    }

    public class EmuAudioStreamingWorkflow : IEmuAudioSource, IWorkflow
    {
        #region Properties

        [Inject]
        PeerConnectionManager peerConnectionManager;

        [Inject]
        EmuConfig emuConfig;

        public IntPtr NativeArray { get; private set; } = IntPtr.Zero;
        public int SamplingFreqHz { get; private set; } = 32000;
        // public int SamplingFreqHz { get; private set; } = 22050;
        public int NbChannels { get; private set; } = 2;

        private int numberFramesFor10ms;
        private GCHandle nativeFrameBufferHandle;
        short[] frameBuffer;

        // The worker that will publish the audio frames. Cannot be done from the maint thread, because
        // audio frames need to be pushed at 100 fps rate, but the unity app is blocked at 30 fps for performance reason.
        Thread thread = null;

        #endregion

        public EmuAudioStreamingWorkflow()
        {
        }

        // Destructor
        ~EmuAudioStreamingWorkflow()
        {
            if (nativeFrameBufferHandle != null && nativeFrameBufferHandle.IsAllocated)
            {
                nativeFrameBufferHandle.Free();
            }
        }

        public void WorkflowEnable()
        {
            EmuLibretroWrapper.Wrapper.AudioRtcBatch.Clear();
            SamplingFreqHz = emuConfig.fuckAudio;
            numberFramesFor10ms = SamplingFreqHz / 100;
            frameBuffer = new short[numberFramesFor10ms * NbChannels];
            nativeFrameBufferHandle = GCHandle.Alloc(frameBuffer, GCHandleType.Pinned);
            if (nativeFrameBufferHandle.IsAllocated && nativeFrameBufferHandle.AddrOfPinnedObject() != IntPtr.Zero)
            {
                NativeArray = nativeFrameBufferHandle.AddrOfPinnedObject();
            }
            else
            {
                Debug.LogError("InitializeNativeBuffer : Memory Pin/Allocation failed");
            }
            thread = null;
        }

        public void WorkflowDisable()
        {
            thread.Abort();
        }

        public IWorkflow WorkflowUpdate()
        {
            if(thread == null) {
                EmuLibretroWrapper.Wrapper.AudioRtcBatch.Clear();
                AudioThreadWorker worker = new AudioThreadWorker(
                    NativeArray,
                    frameBuffer,
                    SamplingFreqHz,
                    NbChannels,
                    numberFramesFor10ms,
                    peerConnectionManager);
                thread = new Thread(worker.work);
                thread.Start();
            }
            return null;
        }

#region InnerClasses
        [System.Serializable]
        public class AudioThreadWorker
        {
            private IntPtr NativeArray { get; set; }
            short[] FrameBuffer  { get; set; }
            private int SamplingFreqHz { get; set; }
            private int NbChannels { get; set; }
            private int NumberFramesFor10ms { get; set; }
            private PeerConnectionManager PeerConnectionManager { get; set; }

            public AudioThreadWorker(
                IntPtr nativeArray,
                short[] frameBuffer,
                int samplingFreqHz,
                int nbChannels,
                int numberFramesFor10ms,
                PeerConnectionManager peerConnectionManager) {
                    NativeArray = nativeArray;
                    FrameBuffer = frameBuffer;
                    SamplingFreqHz = samplingFreqHz;
                    NbChannels = nbChannels;
                    NumberFramesFor10ms = numberFramesFor10ms;
                    PeerConnectionManager = peerConnectionManager;
            }

            public void work()
            {
                while(true) 
                {
                    // wait until enough data is available
                    if (EmuLibretroWrapper.Wrapper.AudioRtcBatch.Count < (NumberFramesFor10ms * NbChannels)) {
                        Thread.Sleep(5);
                        continue;
                    }

                    // Update native array
                    for (int i=0; i<NumberFramesFor10ms * NbChannels; i++)
                    {
                        FrameBuffer[i] = EmuLibretroWrapper.Wrapper.AudioRtcBatch[i];
                    }

                    // Broadcast the frame to connected clients
                    foreach (NativePeer peer in PeerConnectionManager.PeerConnection)
                    {
                        if (peer.IceConnectionState == ConnectionState.CONNECTED)
                        {
                            //NativePeer.NativeMethods.PushAudioSample(peer.PeerId,
                            //    NativeArray, NumberFramesFor10ms, SamplingFreqHz, NbChannels);
                        }
                    }

                    // remove data from the beginning
                    EmuLibretroWrapper.Wrapper.AudioRtcBatch.RemoveRange(0, NumberFramesFor10ms * NbChannels); 
                }
            }

        }
#endregion

    }

}
