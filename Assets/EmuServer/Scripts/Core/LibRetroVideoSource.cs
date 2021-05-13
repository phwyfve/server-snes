using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace Emu
{
    public class LibRetroVideoSource : MonoBehaviour, IEmuVideoSource
    {

        #region PROPERTIES_AND_FIELDS
        
        Argb32VideoFrame _videoFrame;
        private Texture2D streamingTexture;
        private GCHandle streamingTextureHandle;

        private IEnumerator _videoSourceCoroutine = null;

        public Argb32VideoFrame Frame
        {
            get
            {
                return _videoFrame;
            }
        }
        #endregion

        #region MonoBehaviours

        void OnDestroy()
        {
            if (streamingTextureHandle != null && streamingTextureHandle.IsAllocated)
            {
                streamingTextureHandle.Free();
            }
        }

        
        #endregion

        #region PUBLIC_METHODS

        public void StartVideoSource()
        {
            if (_videoSourceCoroutine != null)
            {
                StopCoroutine(_videoSourceCoroutine);
                _videoSourceCoroutine = null;
            }
            _videoSourceCoroutine = VideoSourceCoroutine(30);
            StartCoroutine(_videoSourceCoroutine);
        }

        public void StopVideoSource()
        {
            if (_videoSourceCoroutine != null)
            {
                StopCoroutine(_videoSourceCoroutine);
                _videoSourceCoroutine = null;
            }
        }

        void CaptureFrame()
        {
            if (EmuLibretroWrapper.tex == null)
            {
                return;
            }

            if (streamingTexture == null)
            {
                streamingTexture = new Texture2D(EmuLibretroWrapper.tex.width, EmuLibretroWrapper.tex.height, TextureFormat.ARGB32, false);
                _videoFrame = new Argb32VideoFrame();
                _videoFrame.FrameId = 0;
                _videoFrame.Width = streamingTexture.width;
                _videoFrame.Height = streamingTexture.height;
                //Memory alloc and pin of texture2D array
                byte[] imageBuffer = streamingTexture.GetRawTextureData();
                streamingTextureHandle = GCHandle.Alloc(imageBuffer, GCHandleType.Pinned);
                if (streamingTextureHandle.IsAllocated && streamingTextureHandle.AddrOfPinnedObject() != IntPtr.Zero)
                {
                    _videoFrame.Ptr = streamingTextureHandle.AddrOfPinnedObject();
                }
                else
                {
                    Debug.LogError("InitializeStreamingBuffer : Memory Pin/Allocation failed");
                }

            }

            // Update Streaming buffer
            Color[] colors565 = EmuLibretroWrapper.tex.GetPixels();
            streamingTexture.SetPixels(colors565);
            
            streamingTexture.Apply();            
            colors565 = null;
            
            byte[] textureData = streamingTexture.GetRawTextureData();
            if (_videoFrame.Ptr != IntPtr.Zero)
            {
                Marshal.Copy(textureData, 0, _videoFrame.Ptr, textureData.Length);
                _videoFrame.FrameId = _videoFrame.FrameId + 1;

            }
            textureData = null;

        }
        
        #endregion

        #region Private Methods

        private IEnumerator VideoSourceCoroutine(uint framerate)
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(1f / framerate);
                CaptureFrame();
            }
        }

        #endregion
    }


}
