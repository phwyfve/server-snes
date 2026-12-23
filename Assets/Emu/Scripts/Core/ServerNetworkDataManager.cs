using Nakama;
using Nakama.TinyJson;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Emu;
using Zenject;


public class ServerNetworkDataManager : NetworkDataManager
{
    
    protected override void RestoreSession()
    {
        // The device id is the Nakama login of the game server: keep it out of the sources.
        // The match handler recognises the game server by the "4server4" prefix of its username.
        string deviceId = emuConfig.serverDeviceId;
        if (string.IsNullOrEmpty(deviceId) || !deviceId.StartsWith("4server4"))
        {
            Debug.LogError("serverDeviceId must be set in emuConfig.json and start with 4server4");
            connectionState = ConnectionState.CLOSED;
            return;
        }
        AuthenticateAsync(deviceId);
    }
    
}
