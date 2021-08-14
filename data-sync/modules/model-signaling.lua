local model = {
	
    NetworkDataType = 
    {
        COMMAND_SIGNALING = 85
    },

    MessageBroadcastTo =
    {
        All,
        AllButSender
    },

    -- user connection state as defined by webrtc
    UserConnectionState = {
        New = 0,
        Checking = 1,
        Connected = 2,
        Failed = 3,
        Closed = 4
    },

    -- call state 
    CallState = {
        Initializing = 0,
        Ringing = 1,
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
    },

    -- copy of the SignalingMetadataKeys enum as defined on C# project
    SignalingMetadataKeys = {
        Action = "action",
        NetId = "net_id",
        JsonData = "json_data"
    }

}


return model
