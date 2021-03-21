using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IUser {

    string DeviceId { get; set; }

}

public class UserServer : IUser
{
    private string deviceId = "SERVER16-c5b6-4344-accd-df3e54e968a9";

    public string DeviceId { get; set; }

}
