local model = {
	
    NetworkDataType = 
    {
        COMMAND_SIGNALING = 85
    },

    MessageBroadcastTo =
    {
        All = 0,
        AllButSender = 1,
        SenderOnly = 2,
    },

    -- user connection state as defined by webrtc
    UserConnectionState = {
        New = 0,
        Checking = 1,
        Connected = 2,
        Complete = 3,
        Failed = 4,
        Closed = 5,
    },

    -- call state 
    CallState = {
        Initializing = 0,
        Establishing = 1,
        Established = 2,
        Closed = 3
    },

    -- copy of the SignalingAction enum as defined on C# project
    SignalingAction = {
        NewCall = 0,
        ConnectionInfo = 1,
        CallStateInfo = 2,
        Sdp = 3,
        IceCandidate = 4,
        CallAccepted = 5,
    },

    -- copy of the SignalingMetadataKeys enum as defined on C# project
    SignalingMetadataKeys = {
        Action = "action",
        NetId = "net_id",
        JsonData = "json_data",
    }

}


return model
