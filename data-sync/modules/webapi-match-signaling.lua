local nk = require("nakama")
local model = require("model-signaling")

-- copy of the NotificationType enum as defined on C# sdk project
local NotificationType =
{
	Call = 1
}

--- Create a match and return the match id. server to server function only.
-- @param context the context
-- @param payload the post data sent by the caller
local function match_create_signaling(context, payload)

  local modulename = "match-signaling"
  local caller_data = nk.json_decode(payload)
  
  -- generate a unique id for the call
  local conferenceId = nk.uuid_v4()
  local json_initial_state = nk.json_encode({["MatchName"] = conferenceId})
  local setupstate = { initialstate = json_initial_state }
  nk.logger_info("id created for the call " .. conferenceId)

  -- create a match having json.MatchName containing the conference ID
  local match_id = nk.match_create(modulename, setupstate)

  local data = {
    ["match_id"] = match_id,
    ["conference_id"] = conference_id,
  }
  local json_data = nk.json_encode(data)
  local command = {
    ["action"] = model.SignalingAction.NewCall,
    ["json_data"] = json_data,
    ["net_id"] = caller_data.user_id_caller
  }
  -- send a notification to the callee
  local user_id = caller_data.user_id_callee
  local sender_id = caller_data.user_id_caller
  local subject = "Call"
  local code = NotificationType.Call
  local persistent = true
  nk.notification_send(user_id, subject, command, code, sender_id, persistent)

  -- return the matchId and conferenceId
  return nk.json_encode(command)
end

nk.register_rpc(match_create_signaling, "match_create_signaling")
