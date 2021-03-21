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
        AuthenticateAsync("4server4-5d61-48f6-836f-0390d7f42cfc");
    }
    
}
