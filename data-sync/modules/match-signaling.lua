local nk = require("nakama")
local model = require("model-signaling")
local module_signaling = require("module-signaling")

-- @module andy-http
-- Module handling nakama realtime multiplayer match api functions as described in nakama documentation https://heroiclabs.com/docs/gameplay-multiplayer-server-multiplayer/.

local M = {}

--- Called by Nakama on match creation
-- @param context Context object represents information about the match and server for information purposes.
-- @param setupstate Optional arbitrary second argument passed to match_create(), or nil if none was used. This can be matched users or any other data you'd like to pass into this function.
-- @return You must return three values:
-- (table) - The initial in-memory state of the match. May be any non-nil Lua term, or nil to end the match.
-- (number) - Tick rate representing the desired number of match_loop() calls per second. Must be between 1 and 30, inclusive.
-- (string) - A string label that can be used to filter matches in listing operations. Must be between 0 and 2048 bytes long. This is used in match listing to filter matches.
function M.match_init(context, setupstate)
  local json = nk.json_decode(setupstate.initialstate)
  local gamestate = {
    presences = {},
    tickrate = 1, -- per sec
    playerCount = 0
  }
  
  local label = json.MatchName
  return gamestate, gamestate.tickrate, label
end

--- Executed when a user attempts to join the match using the client's match join operation. Match join attempt can be used to prevent more players from joining after a match has started or disallow the user for any other game specific reason.
-- @param context context object represents information about the match and server for information purposes.
-- @param dispatcher dispatcher exposes useful functions to the match.
-- @param tick  Tick is the current match tick number, starts at 0 and increments after every match_loop call. Does not increment with calls to match_join_attempt, match_join, or match_leave.
-- @param state The current in-memory match state, may be any Lua term except nil.
-- @param presence Presence is the user attempting to join the match.
-- @param metadata Optional metadata arbitrary string key-value pairs received from the client as part of the join request.
-- @return You must return two values, with an optional third:
--  - An (optionally) updated state. May be any non-nil Lua term, or nil to end the match.
--  - True if the join attempt should be allowed, false otherwise.
--  - If the join attempt should be rejected, an optional string rejection reason can be returned to the client.
function M.match_join_attempt(context, dispatcher, tick, state, presence, metadata)
  local acceptuser = true
  return state, acceptuser
end

--- Executed when one or more users have successfully completed the match join process after their match_join_attempt() returns true. When their presences are sent to this function the users are ready to receive match data messages and can be targets for the dispatcher's broadcast_message() function.
-- @param context context object represents information about the match and server for information purposes.
-- @param dispatcher dispatcher exposes useful functions to the match.
-- @param tick  Tick is the current match tick number, starts at 0 and increments after every match_loop call. Does not increment with calls to match_join_attempt, match_join, or match_leave.
-- @param state The current in-memory match state, may be any Lua term except nil.
-- @param presences presences is a list of users that have just joined the match.
-- @Returns You must return:
--  - An (optionally) updated state. May be any non-nil Lua term, or nil to end the match.
function M.match_join(context, dispatcher, tick, state, presences)

  for _, presence in ipairs(presences) do
    state.presences[presence.session_id] = presence
    M.update_player_count(state)
    module_signaling.on_new_user(presence, state.playerCount)
  end

  nk.logger_info(string.format("match_join player numbers %i", state.playerCount))

  return state
end

--- update the player count of the match (lua does not have a array.length so you have to count yourself
-- @param state the current state of the match
function M.update_player_count(state)
  local playerCount = 0
  for i, presence in pairs(state.presences) do
    if state.presences[i] ~= nil then
      playerCount = playerCount + 1
    end
  end
  state.playerCount = playerCount
  return state
end

--- Executed when one or more users have left the match for any reason including connection loss.
-- @param context context object represents information about the match and server for information purposes.
-- @param dispatcher dispatcher exposes useful functions to the match.
-- @param tick  Tick is the current match tick number, starts at 0 and increments after every match_loop call. Does not increment with calls to match_join_attempt, match_join, or match_leave.
-- @param state The current in-memory match state, may be any Lua term except nil.
-- @param presences presences is a list of users that have just joined the match.
-- @Returns You must return:
--  - An (optionally) updated state. May be any non-nil Lua term, or nil to end the match.
function M.match_leave(context, dispatcher, tick, state, presences)
  
  for _, presence in ipairs(presences) do
    state.presences[presence.session_id] = nil
    M.update_player_count(state)
    local result = module_signaling.cleanup_match_leave(presence, state.playerCount)
    if(result ~= nil) then
      local peers = {}
      for _, presence in pairs(state.presences) do
        table.insert(peers, presence)
      end
      dispatcher.broadcast_message(result.op_code, nk.json_encode(result.message), peers)
    end
  end
  
  nk.logger_info(string.format("match_leave playerCount: %i", state.playerCount))

  if state.playerCount == 0 then
    -- end game
    return nil
  end

  return state
end

function M.process_result(dispatcher, result, all_peers, all_peers_but_sender, sender)
  local receivers = all_peers
  if result.to == model.MessageBroadcastTo.AllButSender then
    receivers = all_peers_but_sender
  elseif result.to == model.MessageBroadcastTo.SenderOnly then
    receivers = { sender }
  end

  dispatcher.broadcast_message(result.op_code, nk.json_encode(result.message), receivers, sender)
end

--- Executed on an interval based on the tick rate returned by match_init. Each tick the match loop is run which can process messages received from clients and apply changes to the match state before the next tick. It can also dispatch messages to one or more connected opponents.
--- To send messages back to the opponents in the match you can keep track of them in the game state and use the dispatcher object to send messages to subsets of the users or all of them.
-- @param context context object represents information about the match and server for information purposes.
-- @param dispatcher dispatcher exposes useful functions to the match.
-- @param tick  Tick is the current match tick number, starts at 0 and increments after every match_loop call. Does not increment with calls to match_join_attempt, match_join, or match_leave.
-- @param state The current in-memory match state, may be any Lua term except nil.
-- @param messages Messages is a list of data messages received from users between the previous and current tick.
-- @Return  You must return:
--   - An (optionally) updated state. May be any non-nil Lua term, or nil to end the match.
function M.match_loop(context, dispatcher, tick, state, messages)
  local start_time_ms = nk.time()
  local nb_seconds = tick/state.tickrate
  local all_peers = {}
  local all_peers_but_sender = {}
  
  for _, presence in pairs(state.presences) do
    table.insert(all_peers, presence)
  end

  -- Process input messages
  for _, message in ipairs(messages) do
    all_peers_but_sender = {}

    -- by default, send messages to all except sender.
    -- exception for the following commands, the sender will receive them after server processing
    for _, presence in pairs(state.presences) do
      if presence.username ~= message.sender.username then
        table.insert(all_peers_but_sender, presence)
      end
    end

    -- json to data
    local commandParameters = nk.json_decode(message.data)

    -- Process messages
    if (message.op_code == model.NetworkDataType.COMMAND_SIGNALING) then
      local result = module_signaling.process_command(commandParameters)
      if result ~= nil then
        M.process_result(dispatcher, result, all_peers, all_peers_but_sender, message.sender)
      end
    end
  end

  if nb_seconds < 30 then
    -- timeout check on server side
    local result = module_signaling.update(tick, state.tickrate, state.playerCount)
    if result ~= nil then
      M.process_result(dispatcher, result, all_peers, all_peers, nil)
    end
  end

  return state
end

--- Called when the server begins a graceful shutdown process. Will not be called if graceful shutdown is disabled.
--- The match should attempt to complete any processing before the given number of seconds elapses, and optionally send a message to clients to inform them the server is shutting down.
--- When the grace period expires the match will be forcefully closed if it is still running, clients will be disconnected, and the server will shut down.
-- @param context context object represents information about the match and server for information purposes.
-- @param dispatcher dispatcher exposes useful functions to the match.
-- @param tick  Tick is the current match tick number, starts at 0 and increments after every match_loop call. Does not increment with calls to match_join_attempt, match_join, or match_leave.
-- @param state The current in-memory match state, may be any Lua term except nil.
-- @param grace_seconds The number of seconds before the server will shut down. All match handler work must be completed before that time elapses, and the match will end regardless.
-- @eturn You must return:
--  - An (optionally) updated state. May be any non-nil Lua term, or nil to end the match.
function M.match_terminate(context, dispatcher, tick, state, grace_seconds)
  local message = "Server shutting down in " .. grace_seconds .. " seconds"
  return nil
end

return M
