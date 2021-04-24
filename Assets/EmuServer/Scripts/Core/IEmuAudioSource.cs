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

        public IntPtr NativeArray { get; private set; } = IntPtr.Zero;
        public int SamplingFreqHz { get; private set; } = 32040;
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
            numberFramesFor10ms = SamplingFreqHz / 100; // eg.  80 for 8KHz and 160 for 16kHz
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
            thread = null;
        }

        public void WorkflowDisable()
        {
            thread.Abort();
        }

        public IWorkflow WorkflowUpdate()
        {
            if(thread == null) {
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
                            NativePeer.NativeMethods.PushAudioSample(peer.PeerId,
                                NativeArray, NumberFramesFor10ms, SamplingFreqHz, NbChannels);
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
