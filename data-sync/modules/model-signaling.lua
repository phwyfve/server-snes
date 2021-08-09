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
        ConnectionInfo = 0,
        CallStateInfo = 1,
        Sdp = 2,
        IceCandidate = 3,
    },

    -- copy of the SignalingMetadataKeys enum as defined on C# project
    SignalingMetadataKeys = {
        Action = "action",
        NetId = "net_id",
        JsonData = "json_data"
    }

}


return model
