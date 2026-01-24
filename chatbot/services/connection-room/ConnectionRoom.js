import { ConnectionState, ConnectionEvents } from '../connection/ConnectionService.js';
import { NakamaSocketFactory } from '../connection/ConnectionServiceNakama.js';
import { EventEmitter } from 'eventemitter3';

export const RoomEvents = {
    connectionFailedEvent: 'connection-failed',
    connectionSuccessEvent: 'connection-success',
    roomPresenceEvent: 'room-presence',
    messageReceivedEvent: 'message-received',
};

export class ConnectionRoom {
    #nakamaSocket;
    #defaultRoomName = "test-room";
    #currentRoom;
    #eventEmitter;
    #onlineUsers;

    constructor(roomName = "test-room") {
        this.#nakamaSocket = NakamaSocketFactory.getInstance();
        this.#eventEmitter = new EventEmitter();
        this.#onlineUsers = [];
        this.#defaultRoomName = roomName;
        
        this.addEventListeners();
    }

    get Session() {
        return this.#nakamaSocket.Session;
    }

    get RoomEvent() {
        return this.#eventEmitter;
    }

    async Login(login) {
        try {
            const account = await this.#nakamaSocket.loginWithDevice(login);
            return { state: this.#nakamaSocket.ConnectionState, account: account };
        } catch (error) {
            return { state: this.#nakamaSocket.ConnectionState, error };
        }
    }

    async ConnectToRoom(roomName = null) {
        try {
            const targetRoom = roomName || this.#defaultRoomName;
            const persistence = true;
            const hidden = false;
            
            this.#onlineUsers = [];
            
            if (!this.#nakamaSocket || !this.#nakamaSocket.Socket) {
                console.error("No valid socket connection available");
                this.#eventEmitter.emit(RoomEvents.connectionFailedEvent, "No valid socket connection");
                return false;
            }

            this.addEventListeners();
            
            console.info(`Joining room: ${targetRoom}`);
            
            this.#currentRoom = await this.#nakamaSocket.Socket.joinChat(targetRoom, 1, persistence, hidden);
            console.info("Successfully joined channel:", this.#currentRoom);
            
            if (this.#currentRoom.presences) {
                this.#onlineUsers = this.#onlineUsers.concat(this.#currentRoom.presences);
                
                this.#onlineUsers = this.#onlineUsers.filter((user) => {
                    return user != this.#currentRoom.self;
                });
            }
            
            this.#eventEmitter.emit(RoomEvents.roomPresenceEvent, {
                'room': this.#currentRoom, 
                'onlineUsers': this.#onlineUsers, 
                'joiners': [],
                'leavers': []
            });
            this.#eventEmitter.emit(RoomEvents.connectionSuccessEvent, this.Session);
            
            return true;
        } catch (error) {
            console.error(`Failed to join room ${roomName}:`, error);
            this.#eventEmitter.emit(RoomEvents.connectionFailedEvent, error);
            return false;
        }
    }

    async connectToMedicalQuizRoom(exoId) {
        try {
            console.info(`Starting medical quiz with assessment ID: ${exoId}`);
            
            if (!this.#nakamaSocket || !this.#nakamaSocket.Socket) {
                console.error("No valid socket connection available");
                this.#eventEmitter.emit(RoomEvents.connectionFailedEvent, "No valid socket connection");
                return false;
            }

            const quizResponse = await this.#nakamaSocket.Socket.rpc('start_medical_quiz', JSON.stringify({
                assessment_id: exoId
            }));
            
            const quizResult = JSON.parse(quizResponse.payload);
            console.info('Medical quiz start result:', quizResult);
            
            if (!quizResult.success) {
                throw new Error('Failed to start medical quiz: ' + (quizResult.message || 'Unknown error'));
            }

            const roomName = quizResult.room_name;
            console.info(`Medical quiz assigned room: ${roomName}`);
            
            const connected = await this.ConnectToRoom(roomName);
            
            if (connected) {
                console.info(`Successfully connected to medical quiz room: ${roomName}`);
                return { success: true, roomName, quizData: quizResult };
            } else {
                throw new Error('Failed to connect to medical quiz room');
            }
            
        } catch (error) {
            console.error(`Failed to connect to medical quiz room:`, error);
            this.#eventEmitter.emit(RoomEvents.connectionFailedEvent, error);
            return { success: false, error: error.message };
        }
    }

    async SendChatMessage(message) {
        if (!this.#currentRoom || !this.#currentRoom.id) {
            console.error("Not connected to a room. Cannot send message.");
            return false;
        }
        
        try {
            console.info(`Sending chat message "${message}" to channel ${this.#currentRoom.id}`);
            
            const messageContent = {
                "Message": message,
                "Sender": this.#nakamaSocket.Session.username
            };
            
            const messageAck = await this.#nakamaSocket.Socket.writeChatMessage(
                this.#currentRoom.id,
                messageContent
            );
            
            console.info("Successfully sent chat message:", messageAck);
            return true;
        } catch (error) {
            console.error(`Failed to send message to room:`, error);
            return false;
        }
    }

    addEventListeners() {
        if (!this.#nakamaSocket || !this.#nakamaSocket.Socket) {
            console.warn("Cannot add event listeners - no socket available");
            return;
        }
        
        this.#nakamaSocket.Socket.onchannelmessage = (message) => {
            console.info("Received new chat message:", message);
            if (message.sender_id === this.#nakamaSocket.Session.user_id) {
                console.info("Ignoring own message");
                return;
            }
            this.#eventEmitter.emit(RoomEvents.messageReceivedEvent, message);
        };
        
        this.#nakamaSocket.Socket.onchannelpresence = (presences) => {
            this.updateUserPresences(presences);
            this.#eventEmitter.emit(RoomEvents.roomPresenceEvent, {
                'room': this.#currentRoom,
                'onlineUsers': this.#onlineUsers,
                'joiners': presences.joins,
                'leavers': presences.leaves
            });
        };
        
        this.#nakamaSocket.Socket.onstatuspresence = (statusPresence) => {
            console.info("Received status presence update:", statusPresence);
        };
        
        this.#nakamaSocket.ConnectionStateChangeEvent.on(ConnectionEvents.connectionStateChangedEvent, (connectionState) => {
            if (this.#nakamaSocket.ConnectionState === ConnectionState.Failed) {
                this.#eventEmitter.emit(RoomEvents.connectionFailedEvent, '');
            }
        });
    }

    updateUserPresences(presences) {
        if (presences.leaves) {
            this.#onlineUsers = this.#onlineUsers.filter((user) => {
                // Only keep users whose user_id is not in any of the leaves' user_id
                return !presences.leaves.some(leave => leave.user_id === user.user_id);
            });
        }
        
        if (presences.joins) {
            for (const joiner of presences.joins) {
                if (!this.#onlineUsers.some(user => user.user_id === joiner.user_id)) {
                    this.#onlineUsers.push(joiner);
                }
            }
        }
        // remove null entries
        this.#onlineUsers = this.#onlineUsers.filter(user => user != null);
        //remove duplicates
        this.#onlineUsers = Array.from(new Set(this.#onlineUsers));
    }

    async LeaveRoom() {
        if (this.#currentRoom && this.#currentRoom.id && this.#nakamaSocket && this.#nakamaSocket.Socket) {
            try {
                console.info(`Leaving room: ${this.#currentRoom.id}`);
                await this.#nakamaSocket.Socket.leaveChat(this.#currentRoom.id);
                
                this.#currentRoom = null;
                this.#onlineUsers = [];
                
                return true;
            } catch (error) {
                console.error('Failed to leave room:', error);
                return false;
            }
        } else {
            console.info('Not connected to any room');
            this.#currentRoom = null;
            this.#onlineUsers = [];
            return true;
        }
    }
}

export const ConnectionRoomSingleton = (() => {
    let instance;

    const createInstance = () => {
        return new ConnectionRoom();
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
