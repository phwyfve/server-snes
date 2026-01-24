import { NakamaSocketFactory } from './services/connection/ConnectionServiceNakama';
import { ConnectionRoomSingleton, RoomEvents } from './services/connection-room/ConnectionRoom';
import { Flow, Memory, Node } from 'caskada'
import { callLLM } from './utils/callLLM'

// Define interfaces for Memory stores (optional but good practice)
interface QAGlobalStore {
  question?: string
  answer?: string
}
class GetQuestionNode extends Node<QAGlobalStore> {
  async prep(memory: Memory<QAGlobalStore>): Promise<string | undefined> {
    return memory.question
  }

  async exec(question: string | undefined): Promise<string> {
    const prompt = `Answer the following question: ${question}`
    return await callLLM(prompt)
  }

  async post(memory: Memory<QAGlobalStore>, prepRes: string | undefined, execRes: string): Promise<void> {
    memory.answer = execRes
    console.log(`AnswerNode: Stored answer '${execRes}'`)
  }
}

class AnswerNode extends Node<QAGlobalStore> {
  async prep(memory: Memory<QAGlobalStore>): Promise<string | undefined> {
    return memory.question
  }

  async exec(question: string | undefined): Promise<string> {
    const prompt = `Answer the following question: ${question}`
    return await callLLM(prompt)
  }

  async post(memory: Memory<QAGlobalStore>, prepRes: string | undefined, execRes: string): Promise<void> {
    memory.answer = execRes
    console.log(`AnswerNode: Stored answer '${execRes}'`)
  }
}

async function startArcadeRoomBot() {
	console.log('[ArcadeBot] Starting bot...');
	const nakamaService = NakamaSocketFactory.getInstance();
	await nakamaService.GetValidSessionAndSocket();

	if (!nakamaService.Socket) {
		console.error('[ArcadeBot] No valid Nakama socket');
		return;
	}
	console.log('[ArcadeBot] Nakama socket connected');

	const room = ConnectionRoomSingleton.getInstance();
	const connected = await room.ConnectToRoom('test-room');
	if (!connected) {
		console.error('[ArcadeBot] Failed to connect to test-room');
		return;
	}
	console.log('[ArcadeBot] Connected to test-room');

	if (room.RoomEvent) {
		room.RoomEvent.removeAllListeners(RoomEvents.messageReceivedEvent);
		room.RoomEvent.on(RoomEvents.messageReceivedEvent, (msg) => {
			console.log('[ArcadeBot] Message received:', msg);
		});

		// Listen for presence updates (joins/leaves)
		room.RoomEvent.removeAllListeners(RoomEvents.roomPresenceEvent);
		room.RoomEvent.on(RoomEvents.roomPresenceEvent, async ({ onlineUsers, room: joinedRoom, joiners = [], leavers = [] }) => {
			const nakamaService = NakamaSocketFactory.getInstance();
			// Preprocess all user ids to fetch display names
			function getUserId(u) {
				return (u && (u.user_id || u.id)) || '';
			}
			const allUserIds = [
				...(onlineUsers || []).map(getUserId).filter(Boolean),
				...(joiners || []).map(getUserId).filter(Boolean),
				...(leavers || []).map(getUserId).filter(Boolean)
			];
			// Remove duplicates
			const uniqueUserIds = Array.from(new Set(allUserIds));
			const userMap = await nakamaService.fetchUserAccounts(uniqueUserIds);

			// Log display names for online users
			if (onlineUsers && onlineUsers.length > 0) {
				const onlineNames = onlineUsers.map(u => userMap[getUserId(u)]?.display_name || '[unknown]').join(', ');
				console.log('//tmp online display_names:', onlineNames);
			}
			// Log display names for joiners
			if (joiners && joiners.length > 0) {
				const joinNames = joiners.map(u => userMap[getUserId(u)]?.display_name || '[unknown]').join(', ');
				console.log('//tmp joiners display_names:', joinNames);
			}
			// Log display names for leavers
			if (leavers && leavers.length > 0) {
				const leaveNames = leavers.map(u => userMap[getUserId(u)]?.display_name || '[unknown]').join(', ');
				console.log('//tmp leavers display_names:', leaveNames);
			}

			if ((!joiners || joiners.length === 0) && (!leavers || leavers.length === 0)) return;

			// Prepare joiners message
			if (joiners && joiners.length > 0) {
				const joinNames = joiners.map(u => userMap[getUserId(u)]?.display_name || '[unknown]').join(', ');
				let msg;
				if ((onlineUsers || []).length > 3) {
					msg = `👋 Welcome ${joinNames}! There are now ${(onlineUsers || []).length} users in the room.`;
				} else {
					const userList = (onlineUsers || []).map(u => userMap[getUserId(u)]?.display_name || '[unknown]').join(', ');
					msg = `👋 Welcome ${joinNames}! Users currently in the room: ${userList}`;
				}
				console.log(`[ArcadeBot] Sending join message: ${msg}`);
				await room.SendChatMessage(msg);

				// Send room presentation message to each joiner
				for (const joiner of joiners) {
					const displayName = userMap[getUserId(joiner)]?.display_name || '[unknown]';
					const presentation = `${displayName}, this is the lobby of the emulator room. You can play Super Nintendo games!\nTo launch a game, click on the image logo and it will start the game.\nIf a game is already started, you will join as second player, or as a spectator if 2 players are already playing.\nHave fun!`;
					await room.SendChatMessage(presentation);
					// Add message with available games
					const availableGames = [
						{ key: 'earthworm jim' },
						{ key: 'super street fighter II'},
						{ key: 'earthbound'  },
						{ key: 'tetris attack' }
					];
					const gamesListMessage =
						'Available games:\n' +
						availableGames.map(g => `${g.key}`).join('\n');
					await room.SendChatMessage(gamesListMessage);
				}
			}

			// Prepare leavers message
			if (leavers && leavers.length > 0) {
				const leaveNames = leavers.map(u => userMap[getUserId(u)]?.display_name || '[unknown]').join(', ');
				let msg;
				if ((onlineUsers || []).length > 3) {
					msg = `👋 ${leaveNames} left the room. ${onlineUsers.length} users remain.`;
				} else {
					const userList = (onlineUsers || []).map(u => userMap[getUserId(u)]?.display_name || '[unknown]').join(', ');
					msg = `👋 ${leaveNames} left the room. Users still here: ${userList}`;
				}
				console.log(`[ArcadeBot] Sending leave message: ${msg}`);
				await room.SendChatMessage(msg);
			}
		});
	}

	// Example: send a message after connecting
	console.log('[ArcadeBot] Sending hello message...');
	await room.SendChatMessage('Hello from ArcadeBot!');
}

startArcadeRoomBot();
