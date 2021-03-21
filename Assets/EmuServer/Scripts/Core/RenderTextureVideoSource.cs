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
    public class RenderTextureVideoSource : MonoBehaviour, IEmuVideoSource
    {

        #region PROPERTIES_AND_FIELDS

        private RenderTexture renderTexture;
        private Texture2D streamingTexture;

        private GCHandle streamingTextureHandle;
        int _width = 640; int _height = 480;
        Argb32VideoFrame _videoFrame;

        private Camera SourceCamera;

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

        void Start()
        {

            if (SourceCamera == null)
            {
                var mainCameraGameObject = GameObject.FindGameObjectWithTag("MainCamera");
                if (mainCameraGameObject != null)
                {
                    SourceCamera = mainCameraGameObject.GetComponent<Camera>();
                }
            }
            renderTexture = new RenderTexture(_width, _height, 24);
            streamingTexture = new Texture2D(_width, _height, TextureFormat.ARGB32, false);
            _videoFrame = new Argb32VideoFrame();
            _videoFrame.Width = _width;
            _videoFrame.Height = _height;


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
        #endregion

        #region PUBLIC_METHODS

        public void StartVideoSource()
        {
            _videoFrame.FrameId = 0;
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

        public virtual Argb32VideoFrame CaptureFrame()
        {
            // Render Texture
            SourceCamera.targetTexture = renderTexture;
            SourceCamera.Render();
            RenderTexture.active = renderTexture;
            streamingTexture.ReadPixels(new Rect(0, 0, 640, 480), 0, 0);

            streamingTexture.Apply();
            SourceCamera.targetTexture = null;
            RenderTexture.active = null;

            // Update Streaming buffer
            byte[] textureData = streamingTexture.GetRawTextureData();
            if (_videoFrame.Ptr != IntPtr.Zero)
            {
                Marshal.Copy(textureData, 0, _videoFrame.Ptr, textureData.Length);
                _videoFrame.FrameId = _videoFrame.FrameId + 1;
            }

            return _videoFrame;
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
