using System;

/// <summary>
/// Enumeration describing the Connection state.
/// </summary>
public enum ConnectionState
{
    //! Created, not started connecting/checking yet.
    NEW = 0,
    //! Trying to connect to a server. or trying to reconnect to a server after a connection has been lost.
    CHECKING = 1,
    //! Connected to server.
    CONNECTED = 2,
    //! Failed after multiple CHECKING.
    FAILED = 4,
    //! Discconnected from server, usually a temporary state between two connected states.
    DISCONNECTED = 5,
    //! Closed, end of use of this connection.
    CLOSED = 6
}