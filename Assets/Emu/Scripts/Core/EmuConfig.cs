using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.XR;
using Zenject;

namespace Emu
{

    class EmuConfigFactory : IFactory<EmuConfig>
    {

        private static string configFileName = "emuConfig.json";
        private static string configFilePath = Application.streamingAssetsPath + Path.DirectorySeparatorChar + configFileName;

        public EmuConfig Create()
        {

            string json = null;
            EmuConfig emuConfig = null;

#if !UNITY_EDITOR && UNITY_ANDROID
            WWW reader = new WWW(configFilePath);
            while (!reader.isDone) { }
            json = reader.text;
#else
            if (File.Exists(configFilePath))
            {
                json = File.ReadAllText(configFilePath);
            }
            else
            {
                Debug.LogError("Config file not found at " + Path.GetFullPath(configFilePath));
            }
#endif

            try
            {
                emuConfig = JsonUtility.FromJson<EmuConfig>(json);
                //init = true;                
            }
            catch (Exception exc)
            {
                Debug.LogError("emuConfig.getemuConfigInstance : Config file conversion error : " + exc.Message);
            }

            return emuConfig;
        }

    }
}


[Serializable]
public class EmuConfig
{

#region MEMBERS 

    [SerializeField]
    public string serverHost;
    [SerializeField]
    public string scheme;
    [SerializeField]
    public int serverPort;
    [SerializeField]
    public string serverKey;
    [SerializeField]
    public string serverDeviceId;
    [SerializeField]
    public string stunServer;
    [SerializeField]
    public string envGameFileName;
    [SerializeField]
    public string envMatch;
    [SerializeField]
    public int nativeLogLevel = 2;

#endregion

}
