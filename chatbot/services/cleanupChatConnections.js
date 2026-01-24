import { ConnectionRoomSingleton, RoomEvents } from '../services/connection-room/ConnectionRoom';
import { ConnectionMatchFlowSingleton, MatchEvents } from '../services/connection-match/ConnectionMatchFlow';

export async function cleanupChatConnections() {
  const room = ConnectionRoomSingleton.getInstance();
  if (room && room.RoomEvent) {
    room.RoomEvent.removeAllListeners(RoomEvents.messageReceivedEvent);
  }
  if (room && typeof room.LeaveRoom === 'function') {
    room.LeaveRoom();
  }

  const matchFlow = ConnectionMatchFlowSingleton.getInstance();
  if (matchFlow && matchFlow.MatchEvent) {
    matchFlow.MatchEvent.removeAllListeners(MatchEvents.flowStateUpdateEvent);
    matchFlow.MatchEvent.removeAllListeners(MatchEvents.assessmentResultsEvent);
  }
  if (matchFlow && typeof matchFlow.LeaveMatch === 'function') {
    matchFlow.LeaveMatch();
  }
}
