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

    public interface IEmuVideoSource
    {
        NativeVideoFrame Frame { get; }

        void StartVideoSource();

        void StopVideoSource();

    }

    public class NativeVideoFrame
    {
        public int FrameId { get; set; } = 0;
        public int Width { get; set; }
        public int Height { get; set; }
        public IntPtr Ptr { get; set; }
    }

    public class HeadlessVideoSource : MonoBehaviour, IEmuVideoSource
    {
        #region PROPERTIES_AND_FIELDS
        
        NativeVideoFrame _videoFrame;
        private GCHandle _imageBufferHandle;

        private IEnumerator _videoSourceCoroutine = null;

        public NativeVideoFrame Frame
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
            if (_imageBufferHandle != null && _imageBufferHandle.IsAllocated)
            {
                _imageBufferHandle.Free();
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
            if (EmuLibretroWrapper.Dst == null)
            {
                return;
            }

            if (_videoFrame == null)
            {
                _videoFrame = new NativeVideoFrame();
                _videoFrame.FrameId = 0;
                _videoFrame.Width = EmuLibretroWrapper.w;
                _videoFrame.Height = EmuLibretroWrapper.h;

                _imageBufferHandle = GCHandle.Alloc(EmuLibretroWrapper.Dst, GCHandleType.Pinned);
                if (_imageBufferHandle.IsAllocated && _imageBufferHandle.AddrOfPinnedObject() != IntPtr.Zero)
                {
                    _videoFrame.Ptr = _imageBufferHandle.AddrOfPinnedObject();
                }
                else
                {
                    Debug.LogError("InitializeStreamingBuffer : Memory Pin/Allocation failed");
                }

            }

            _videoFrame.FrameId = _videoFrame.FrameId + 1;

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

    public class UnityTextureVideoSource : MonoBehaviour, IEmuVideoSource
    {

        #region PROPERTIES_AND_FIELDS
        
        NativeVideoFrame _videoFrame;
        private Texture2D streamingTexture;
        private GCHandle streamingTextureHandle;

        private IEnumerator _videoSourceCoroutine = null;

        public NativeVideoFrame Frame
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
                streamingTexture = new Texture2D(EmuLibretroWrapper.tex.width, EmuLibretroWrapper.tex.height, TextureFormat.RGB565, false);
                _videoFrame = new NativeVideoFrame();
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

            byte[] textureData = EmuLibretroWrapper.tex.GetRawTextureData();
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
