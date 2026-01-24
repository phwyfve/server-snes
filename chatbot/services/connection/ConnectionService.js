import { EventEmitter } from 'eventemitter3';

export const ConnectionState = {
    New: 0,
    Checking: 1,
    Connected: 2,
    Failed: 4,
    Disconnected: 5,
    Closed: 6
};

export const ConnectionEvents = {
    connectionStateChangedEvent: "connection-state-changed",
};

export class ConnectionService {
    #connectionState;
    #connectionStateEventEmitter;
    
    constructor() {
        this.#connectionState = ConnectionState.New;
        this.#connectionStateEventEmitter = new EventEmitter();
    }

    get ConnectionState() {
        return this.#connectionState;
    }
    
    get ConnectionStateChangeEvent() {
        return this.#connectionStateEventEmitter;
    }

    set ConnectionState(connectionState) {
        const oldState = this.#connectionState;
        this.#connectionState = connectionState;
        
        if (oldState !== connectionState) {
            console.log(`Connection state changed from ${oldState} to ${connectionState}`);
            this.#connectionStateEventEmitter.emit(ConnectionEvents.connectionStateChangedEvent, connectionState);
        }
    }

    IsClosedState() {
        return this.#connectionState === ConnectionState.New || this.#connectionState === ConnectionState.Closed;
    }
}
