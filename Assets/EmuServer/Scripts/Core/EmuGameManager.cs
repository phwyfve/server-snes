using System.IO;
using RetroUnity.Utility;
using UnityEngine;
using Zenject;

namespace Emu {
    public class EmuGameManager : MonoBehaviour {

        [SerializeField] private string CoreName = "snes9x_libretro";

        [Inject]
        EmuConfig emuConfig;

        [Inject]
        private CommandLineArguments commandLine;

        private EmuLibretroWrapper.Wrapper wrapper;

        private float _frameTimer;

        public Renderer Display;

        private void Awake() {
            string romName = commandLine.GetEnv("game");
            if(romName == null) {
                romName = emuConfig.envGameFileName;
            } 
            LoadRom(Application.streamingAssetsPath + "/" + romName);
        }

        private void Update() {
            if (wrapper != null) {
                _frameTimer += Time.deltaTime;
                float timePerFrame = 1f / (float)wrapper.GetAVInfo().timing.fps;

                while (_frameTimer >= timePerFrame)
                {
                    wrapper.Update();
                    _frameTimer -= timePerFrame;
                }
            }
            if (EmuLibretroWrapper.tex != null) {
                Display.material.mainTexture = EmuLibretroWrapper.tex;
            }
        }

        public void LoadRom(string path) {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX
            // If the file doesn't exist the application gets stuck in a loop.
            if (!File.Exists(path))
            {
                Debug.LogError(path + " not found.");
                return;
            } 
            else 
            {
                Debug.Log("Loading game " + path);
            }
#endif
            Display.material.color = Color.white;

            wrapper = new EmuLibretroWrapper.Wrapper(CoreName);

            wrapper.Init();
            wrapper.LoadGame(path);
        }

        private void OnDestroy() {
            wrapper.DLLHandler.UnloadCore();
        }
    }
}
