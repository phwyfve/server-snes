using System;
using UnityEngine;
using UnityWebrtc.Marshalling;

namespace Emu
{

    public interface IEmuAudioSource
    {
        int SamplingFreqHz { get; }
        int NbChannels { get; }
    }

    /// <summary>
    /// Forwards the audio of the emulator to the WebRTC plugin.
    /// The core produces one batch of samples per emulated video frame. The batch is handed over
    /// as is: the plugin buffers it, resamples it to 48 kHz and cuts it into the 10 ms frames
    /// WebRTC needs. The audio device is shared by all the peer connections, so the audio is
    /// pushed once, whatever the number of players.
    /// </summary>
    public class EmuAudioStreamingWorkflow : IEmuAudioSource, IWorkflow
    {
        public int SamplingFreqHz { get { return EmuLibretroWrapper.Wrapper.AudioSampleRate; } }
        public int NbChannels { get; private set; } = 2;

        private bool pluginHasAudio = true;

        public void WorkflowEnable()
        {
            EmuLibretroWrapper.Wrapper.AudioSampleBatchReady = OnAudioSampleBatch;
        }

        public void WorkflowDisable()
        {
            EmuLibretroWrapper.Wrapper.AudioSampleBatchReady = null;
        }

        public IWorkflow WorkflowUpdate()
        {
            return null;
        }

        private void OnAudioSampleBatch(IntPtr samples, int nbFrames, int samplingFreqHz)
        {
            if (!pluginHasAudio)
            {
                return;
            }
            try
            {
                NativePeer.NativeMethods.PushAudioSample(0, samples, nbFrames, samplingFreqHz, NbChannels);
            }
            catch (Exception exc)
            {
                // Plugin built without the audio entry point (old binary).
                pluginHasAudio = false;
                Debug.LogError("Audio streaming disabled: " + exc.Message);
            }
        }
    }

}
