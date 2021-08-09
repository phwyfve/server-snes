local nk = require("nakama")
local emu_worker = require("emu-worker")
local service_rom = require("service-rom")

local M = {}

local EmuMessageDataType = {
	PlayerNumber = 0,
	PlayerOneInput = 1,
	PlayerTwoInput = 2,
	IceMessage = 3,
	SdpMessage = 4,
}

function M.match_init(context, setupstate)
  local json = nk.json_decode(setupstate.initialstate)
  local gamestate = {
    presences = {},
	  playerNumber = {},
	  tickrate = 30, -- per sec
	  playerCount = 0,
	  serverJoined = 0,
	  serverLeft = 0
  }
  
  local label = json.rom_name
  
  -- Create game worker
  local romFileName = service_rom.rom_file_name(label)
  print("match label " .. label)
  print("rom File Name " .. romFileName)
  emu_worker.run_worker(romFileName, label)
  
  return gamestate, gamestate.tickrate, label
end

function M.match_join_attempt(context, dispatcher, tick, state, presence, metadata)
  local acceptuser = true
  return state, acceptuser
end

function M.match_join(context, dispatcher, tick, state, presences)

  for _, presence in ipairs(presences) do
    state.presences[presence.session_id] = presence
	if (string.find(presence.username, "4server4")) then
	  print("server joined")
      state.serverJoined = 1
	end
  end
  M.update_player_count(state, dispatcher)
  print("match_join playerCount= " .. state.playerCount)
  
  -- send the player number to all presences (except for server)
  for _, presence in ipairs(presences) do
    if ( not string.find(presence.username, "4server4")) then
      print("send player nb to " .. presence.username .. " " ..  state.playerNumber[presence.session_id])
      dispatcher.broadcast_message(EmuMessageDataType.PlayerNumber, nk.json_encode({["playerNumber"] = state.playerNumber[presence.session_id]}), {presence})
	end
  end
  
  
  return state
end

function M.update_player_count(state)
  local playerCount = 0
  for i, presence in pairs(state.presences) do
    if (state.presences[i] ~= nil and not string.find(state.presences[i].username, "4server4")) then
		playerCount = playerCount + 1
		state.playerNumber[state.presences[i].session_id] = playerCount
	end
  end
  state.playerCount = playerCount
  return state
end

function M.match_leave(context, dispatcher, tick, state, presences)

  for _, presence in ipairs(presences) do
    state.presences[presence.session_id] = nil
	if (string.find(presence.username, "4server4")) then
	  print("server left")
	  -- does nothing dispatcher.match_kick(state.presences)
          state.serverLeft = 1
	end
  end
  M.update_player_count(state)
  print("match_leave playerCount= " .. state.playerCount .. ", server joined " .. state.serverJoined .. ", serverLeft " .. state.serverLeft)
  if (state.playerCount == 0) then
    print("End Game")
	return nil
  end
  return state
  
end

function M.match_loop(context, dispatcher, tick, state, messages)


  for _, message in ipairs(messages) do

    -- send messages to all 
    local peers = {}
    for _, presence in pairs(state.presences) do
		if ( message.op_code == EmuMessageDataType.PlayerOneInput or message.op_code == EmuMessageDataType.PlayerTwoInput) then
			-- only send keyboard inputs to server
			if(string.find(presence.username, "4server4")) then
				table.insert(peers, presence)
			end
		else 
			if presence.user_id ~= message.sender.user_id then
				print("Sending ice/sdp message to " .. presence.username)
				table.insert(peers, presence)
			end
		end
    end
    dispatcher.broadcast_message(message.op_code, message.data, peers)
  end
  
  if(state.server_left == 1) then
    dispatcher.broadcast_message(99, nk.json_encode({['game'] = 'over'}))
    return nil
  end

  return state
end

function M.match_terminate(context, dispatcher, tick, state, grace_seconds)
  local message = "Server shutting down in " .. grace_seconds .. " seconds"
  dispatcher.broadcast_message(99, message)
  print(message)
  return nil
end

return M
