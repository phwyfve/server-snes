using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;
using System.Runtime.InteropServices;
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
        }

        public void WorkflowDisable()
        {
            
        }

        public IWorkflow WorkflowUpdate()
        {
            // wait until enough data is available
            if (EmuLibretroWrapper.Wrapper.AudioRtcBatch.Count < (numberFramesFor10ms * NbChannels))
                return null;

            // Update native array
            for (int i=0; i<numberFramesFor10ms * NbChannels; i++)
            {
                frameBuffer[i] = EmuLibretroWrapper.Wrapper.AudioRtcBatch[i];
            }

            // Broadcast the frame to connected clients
            foreach (NativePeer peer in peerConnectionManager.PeerConnection)
            {
                if (peer.IceConnectionState == ConnectionState.CONNECTED)
                {

                    //NativePeer.NativeMethods.PushAudioSample(peer.PeerId,
                    //    NativeArray, numberFramesFor10ms, SamplingFreqHz, NbChannels);
                }
            }

            // remove data from the beginning
            EmuLibretroWrapper.Wrapper.AudioRtcBatch.RemoveRange(0, numberFramesFor10ms * NbChannels);

            return null;
        }

    }

}
