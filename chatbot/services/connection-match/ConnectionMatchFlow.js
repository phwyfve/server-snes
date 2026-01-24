import { ConnectionState, ConnectionEvents } from '../connection/ConnectionService.js';
import { NakamaSocketFactory } from '../connection/ConnectionServiceNakama.js';
import { EventEmitter } from 'eventemitter3';

export const EMatchCommandType = {
    PlayerCommand_FlowState: 1,
    PlayerShellCommand_PlayerPerception: 501,
    PlayerShellCommand_JoinChatRoom: 502,
    PlayerShellCommand_FlowStateUpdate: 503,
    ServerCommand_FlowChatbotState: 1000,
    ServerCommand_FlowAssessmentResultState: 1001,
};

export const MatchEvents = {
    connectionFailedEvent: 'match-connection-failed',
    connectionSuccessEvent: 'match-connection-success',
    matchPresenceEvent: 'match-presence',
    flowStateUpdateEvent: 'flow-state-update',
    assessmentResultsEvent: 'assessment-results',
};

export class ConnectionMatchFlow {
        
    #currentMatchId = '';
    #nakamaSocket;
    #defaultMatchName = "test-room";
    #eventEmitter;
    #matchPresences = [];
    #currentMatch;

    constructor(matchName = "test-room") {
        this.#nakamaSocket = NakamaSocketFactory.getInstance();
        this.#eventEmitter = new EventEmitter();
        this.#currentMatchId = '';
        this.#defaultMatchName = matchName;
        this.#matchPresences = [];
        
    }

    get MatchEvent() {
        return this.#eventEmitter;
    }

    get CurrentMatchId() {
        return this.#currentMatchId;
    }

    IsConnectedToMatch() {
        return this.#currentMatchId !== '';
    }

    // Getter public pour accéder au nombre de presences
    get MatchPresences() {
        return this.#matchPresences;
    }

    // Méthode utilitaire pour savoir si le chatbot est prêt
    isChatbotReady(currentMessage) {
        return (currentMessage && currentMessage.trim().length > 0 && this.#matchPresences.length > 2);
    }
    
    async JoinMatch(matchId) {
        try {
            if (this.IsConnectedToMatch()) {
                console.error('Already connected to a match:', this.#currentMatchId);
                this.#eventEmitter.emit(MatchEvents.connectionFailedEvent, 'Already connected to match');
                return false;
            }

            if (!this.#nakamaSocket.Client) {
                console.error('Client not connected.');
                this.#eventEmitter.emit(MatchEvents.connectionFailedEvent, 'Client not connected');
                return false;
            }

            if (!this.#nakamaSocket.Socket) {
                console.error('Socket not connected.');
                this.#eventEmitter.emit(MatchEvents.connectionFailedEvent, 'Socket not connected');
                return false;
            }

            this.addEventListeners();
            
            console.info(`Starting direct match join with ID: ${matchId}`);
            
            this.#matchPresences = [];

            this.#currentMatch = await this.#nakamaSocket.Socket.joinMatch(matchId);
            this.#currentMatchId = matchId;

            console.info(`Successfully joined match directly: ${this.#currentMatchId}`);
            
            if (this.#currentMatch.presences) {
                this.#matchPresences = [...this.#currentMatch.presences];
            }

            this.#eventEmitter.emit(MatchEvents.matchPresenceEvent, {
                'match': this.#currentMatch,
                'presences': this.#matchPresences
            });
            this.#eventEmitter.emit(MatchEvents.connectionSuccessEvent, this.#currentMatchId);
            
            return true;
        } catch (error) {
            console.error(`Failed to join match directly ${matchId}:`, error);
            this.#eventEmitter.emit(MatchEvents.connectionFailedEvent, error);
            return false;
        }
    }

    async LeaveMatch() {
        try {
            if (this.#currentMatchId && this.#nakamaSocket && this.#nakamaSocket.Socket) {
                console.info(`Leaving match: ${this.#currentMatchId}`);
                await this.#nakamaSocket.Socket.leaveMatch(this.#currentMatchId);
                console.info(`Successfully left match: ${this.#currentMatchId}`);
                
                this.#currentMatchId = '';
                this.#currentMatch = null;
                this.#matchPresences = [];
                
                return true;
            } else {
                console.info('Not connected to any match');
                this.#currentMatchId = '';
                this.#currentMatch = null;
                this.#matchPresences = [];
                return true;
            }
        } catch (error) {
            console.error('Failed to leave match:', error);
            return false;
        }
    }

    addEventListeners() {
        if (!this.#nakamaSocket || !this.#nakamaSocket.Socket) {
            console.warn("Cannot add event listeners - no socket available");
            return;
        }

        this.#nakamaSocket.Socket.onmatchpresence = (presences) => {
            console.info("Match presence update:", presences);
            
            if (presences.leaves && presences.leaves.length > 0) {
                this.#matchPresences = this.#matchPresences.filter((presence) => {
                    return !presences.leaves.some(left => left.session_id === presence.session_id);
                });
                console.info(`${presences.leaves.length} users left the match`);
            }
        
            if (presences.joins && presences.joins.length > 0) {
                this.#matchPresences = this.#matchPresences.concat(presences.joins);
                console.info(`${presences.joins.length} users joined the match`);
            }
            
            this.#eventEmitter.emit(MatchEvents.matchPresenceEvent, {
                'match': this.#currentMatch,
                'presences': this.#matchPresences,
                'changes': presences
            });
        };

        this.#nakamaSocket.Socket.onmatchdata = (result) => {
            console.info("Received match data:", result.op_code, result.data);
            
            try {
                let payload = result.data;
                if (payload instanceof Uint8Array) {
                    const textDecoder = new TextDecoder('utf-8');
                    payload = textDecoder.decode(payload);
                    payload = JSON.parse(payload);
                } else {
                    console.error("Payload is not a byte array:", payload);
                }

                switch (result.op_code) {
                    case EMatchCommandType.ServerCommand_FlowChatbotState:
                        console.info("Received flow state update:", payload);
                        this.#eventEmitter.emit(MatchEvents.flowStateUpdateEvent, payload);
                        break;
                    
                    case EMatchCommandType.ServerCommand_FlowAssessmentResultState:
                        console.info("Received assessment results:", payload);
                        this.#eventEmitter.emit(MatchEvents.assessmentResultsEvent, payload);
                        break;
                    
                    case EMatchCommandType.PlayerShellCommand_JoinChatRoom:
                        console.info("Received join chat room command:", payload);
                        break;
                        
                    case EMatchCommandType.PlayerShellCommand_PlayerPerception:
                        console.info("Received player perception data:", payload);
                        break;
                    
                    default:
                        console.info(`Unhandled match message - op_code: ${result.op_code}, data:`, result.data);
                }
            } catch (error) {
                console.error("Error processing match data:", error);
            }
        };

        this.#nakamaSocket.ConnectionStateChangeEvent.on(ConnectionEvents.connectionStateChangedEvent, (connectionState) => {
            if (this.#nakamaSocket.ConnectionState === ConnectionState.Failed) {
                this.#eventEmitter.emit(MatchEvents.connectionFailedEvent, 'Connection state failed');
            }
        });
    }

    async SendMatchData(opCode, data) {
        try {
            if (!this.IsConnectedToMatch()) {
                console.error("Not connected to a match. Cannot send data.");
                return false;
            }

            console.info(`Sending match data with op_code ${opCode}`);
            
            const dataString = typeof data === 'string' ? data : JSON.stringify(data);
            await this.#nakamaSocket.Socket.sendMatchState(this.#currentMatchId, opCode, dataString);
            
            console.info("Successfully sent match data");
            return true;
        } catch (error) {
            console.error("Failed to send match data:", error);
            return false;
        }
    }

    getMatchState() {
        return {
            matchId: this.#currentMatchId,
            match: this.#currentMatch,
            presences: this.#matchPresences,
            isConnected: this.IsConnectedToMatch()
        };
    }
}

export const ConnectionMatchFlowSingleton = (() => {
    let instance;

    const createInstance = () => {
        return new ConnectionMatchFlow();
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
