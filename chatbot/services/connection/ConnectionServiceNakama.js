import { Client, Session } from "@heroiclabs/nakama-js";
import { ConnectionState, ConnectionService, ConnectionEvents } from "./ConnectionService.js";
import { EventEmitter } from 'eventemitter3';

class ConnectionServiceNakama extends ConnectionService {
    #serverkey = null;
    #host = "localhost";
    #port = 8360;
    #useSSL = false;
    #timeout = 20000;
    #client = null;
    #session = null;
    #account = null;
    #socket = null;
    #connectionStateEventEmitter = null;

    constructor() {
        const isDev = false; //import.meta.env.DEV;

        super();
        this.#serverkey = process.env.NAKAMA_SERVER_KEY;
        if (!this.#serverkey) {
            throw new Error('NAKAMA_SERVER_KEY must be set for the chatbot');
        }
        this.#host = (isDev ? "localhost" : "neutralstate.net");
        this.#port = (isDev ? 8350 : 7350);
        this.#useSSL = (isDev ? false : true);
        this.#timeout = 20000;
        this.#client = null;
        this.#session = null;
        this.#socket = null;
        this.#account = null;
        this.#connectionStateEventEmitter = new EventEmitter();
    }

    get Client() {
        return this.#client;
    }

    get Session() {
        return this.#session;
    }

    get Socket() {
        return this.#socket;
    }

    get SessionUniqueId() {
        if (!this.#session) {
            console.log("no session, cannot get SessionUniqueId");
            return 0;
        }

        let hash = 0, i, chr;
        if (this.#session.user_id.length === 0) return hash;
        for (i = 0; i < this.#session.user_id.length; i++) {
            chr = this.#session.user_id.charCodeAt(i);
            hash = ((hash << 5) - hash) + chr;
            hash |= 0;
        }
        return hash;
    }
    
    get ConnectionStateChangeEvent() {
        return this.#connectionStateEventEmitter;
    }

    async GetValidSessionAndSocket() {
        try {
            if (this.Socket && this.ConnectionState === ConnectionState.Connected) {
                return;
            }

            const user = { username: 'arcaderoom-chatbot' };

            const account = await this.loginWithDevice(user.username);

            if (!account || !this.Socket) {
                console.error('[Nakama] Could not restore session or connect socket');
            } else {
                console.log('[Nakama] Session and socket ready');
            }
        } catch (err) {
            console.error('[Nakama] Error in GetValidSessionAndSocket:', err);
        }
    }

    async loginWithDevice(username) {
        this.ConnectionState = ConnectionState.Checking;
        this.#client = new Client(this.#serverkey, this.#host, this.#port, this.#useSSL, this.#timeout);

        const hasValidSession = await this.refreshSession(username);
        
        if (hasValidSession && this.#session && !this.#session.isexpired()) {
            console.log("Using validated restored session");
            this.onValidSession();
            await this._waitForConnectionState();
            console.log("Session restore succeeded!");
            this.#account = await this.#client.getAccount(this.#session);
            return this.#account;
        } else {
            console.log("Session expired or invalid, authenticating with email...");

            try {
                var email = `${username}@arcaderoom.ai`;
                const password = process.env.NAKAMA_BOT_PASSWORD;
                if (!password) {
                    throw new Error('NAKAMA_BOT_PASSWORD must be set for the chatbot');
                }
                const session = await this.#client.authenticateEmail(email, password, true, username);
                console.log("authenticate succeeded!");
                
                this.#session = session;
                
                let account = await this.#client.getAccount(session);
                const user = account.user;
                const dbUsername = user.displayName;
                if (username !== dbUsername) {
                    const displayName = username;
                    const request = {
                        display_name: displayName
                    };
                    await this.#client.updateAccount(session, request);
                    console.log("try to update display name succeeded!");
                    account = await this.#client.getAccount(session);
                    console.log("Updated display name: " + account.user.display_name);
                }
                
                this.#account = account;
                this.onValidSession();
                await this._waitForConnectionState();
                return this.#account;
            } catch (error) {
                console.log("authenticate failed: " + JSON.stringify(error));
                this.ConnectionState = ConnectionState.Failed;
                throw error;
            }
        }
    }

    async refreshSession(username) {
        return false;
    }

    uuidv4() {
        return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function(c) {
            const r = Math.random() * 16 | 0, v = c === 'x' ? r : (r & 0x3 | 0x8);
            return v.toString(16);
        });
    }

    onValidSession() {
        const expiresat = this.#session.expires_at;
        console.log("Session will expire at", new Date(expiresat * 1000).toISOString());

        if (this.#socket) {
            console.log("connected");
            this.onSocketConnected();
        } else {
            this.connect();
        }
    }

    /**
     * Fetch a Nakama user account by user id and return the user object (with display_name)
     * @param {string} userId - Nakama user id
     * @returns {Promise<object|null>} - User object with display_name or null if not found
     */
    async fetchUserAccount(userId) {
        if (!this.#client ) {
            console.error('[Nakama] fetchUserAccount: No client available');
            return null;
        }
        try {
            const users = await this.#client.getUsers(this.#session, [userId]);
            if (users && users.users && users.users.length > 0) {
                const userObj = users.users[0];
                return userObj; 
            } else {
                console.log('//tmp fetchUserAccount: no users found in response');
            }
            return null;
        } catch (err) {
            console.error('[Nakama] fetchUserAccount error:', err);
            return null;
        }
    }

    /**
     * Fetch multiple Nakama user accounts by user ids and return a map of user_id -> user object
     * @param {string[]} userIds - Array of Nakama user ids
     * @returns {Promise<Object>} - Map of user_id to user object (with display_name)
     */
    async fetchUserAccounts(userIds) {
        if (!this.#client) {
            console.error('[Nakama] fetchUserAccounts: No client available');
            return {};
        }
        if (!userIds || userIds.length === 0) return {};
        try {
            const users = await this.#client.getUsers(this.#session, userIds);
            // temp log
            console.log('//tmp fetchUserAccounts response:', JSON.stringify(users, null, 2));
            const map = {};
            if (users && users.users && users.users.length > 0) {
                for (const userObj of users.users) {
                    map[userObj.id] = userObj;
                }
            }
            return map;
        } catch (err) {
            console.error('[Nakama] fetchUserAccounts error:', err);
            return {};
        }
    }

    connect() {
        if (!this.#session) {
            console.log("no session");
            return;
        }

        if (this.#socket) {
            console.log("already connected");
            return;
        }

        const _this = this;
        const verboseLogging = false;
        const createStatus = false;

        this.#socket = this.#client.createSocket(this.#useSSL, verboseLogging);
        this.#socket.connect(this.#session, createStatus)
            .then(
                function() {
                    console.log("connected");
                    _this.onSocketConnected();
                },
                function(error) {
                    console.log("connect failed:", JSON.stringify(error));
                    _this.ConnectionState = ConnectionState.Failed;
                    _this.#socket = null;
                }
            );
    }

    disconnect(emitEvent = true) {
        this.clearSession();
        this.#client = null;

        if (this.#socket) {
            this.#socket.disconnect(emitEvent);
            this.#socket = null;
        }
        this.ConnectionState = ConnectionState.Closed;
    }

    clearSession() {
        this.#session = null;
        localStorage.removeItem("nakamaToken");
    }

    async callRpc(rpcId, payload = {}) {
        if (!this.#client || !this.#session) {
            throw new Error('No client or session available for RPC call');
        }
        
        try {
            const result = await this.#client.rpc(this.#session, rpcId, payload);
            return result;
        } catch (error) {
            console.error(`RPC call failed for ${rpcId}:`, error);
            throw error;
        }
    }

    onSocketConnected() {
        const _this = this;
        this.ConnectionState = ConnectionState.Connected;
        console.log("Connected to the server");

        this.#socket.ondisconnect = (event) => {
            console.log("Disconnected from the server. event: " + JSON.stringify(event));
            _this.ConnectionState = ConnectionState.Disconnected;
            _this.#socket = null;
        };

    }

    async _waitForConnectionState(timeoutMs = 3000, intervalMs = 50) {
        const sleep = (ms) => new Promise(resolve => setTimeout(resolve, ms));
        const start = Date.now();

        while (this.ConnectionState !== ConnectionState.Connected) {
            if (Date.now() - start >= timeoutMs) {
                console.warn("Timeout waiting for socket to connect");
                return false;
            }
            await sleep(intervalMs);
        }

        return true;
    }
}

export const NakamaSocketFactory = (() => {
    let instance;

    const createInstance = () => {
        return new ConnectionServiceNakama();
    };

    return {
        getInstance: () => {
            if (!instance) {
                instance = createInstance();
            }
            return instance;
        }
    };
})();
