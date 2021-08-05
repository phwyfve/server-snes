local nk = require("nakama")

-- copy of the NotificationType enum as defined on C# sdk project
local NotificationType =
{
	Call = 0
}

--- Create a match and return the match id. server to server function only.
-- @param context the context
-- @param payload the post data sent by the caller
local function match_create_signaling(context, payload)

  local modulename = "andy-match"
  local caller_data = nk.json_decode(payload)
  
  -- generate a unique id for the call
  local conferenceId = nk.uuid_v4()
  local json_initial_state = nk.json_encode({["MatchName"] = conferenceId})
  local setupstate = { initialstate = payload }
  nk.logger_info("id created for the call " .. call_id)

  -- create a match having json.MatchName containing the conference ID
  local match_id = nk.match_create(modulename, setupstate)

  -- send a notification to the callee(s) (if any)
  if caller_data.callees ~= nil then
    for _, user in caller_data.callees do
      local user_id = user.user_id
      local sender_id = caller_data.caller.user_id
      local content = {
        matchId = match_id
      }
      local subject = "Call"
      local code = NotificationType.Call
      local persistent = true
      nk.notification_send(user_id, subject, content, code, sender_id, persistent)
    end
  end

  -- return the matchId and conferenceId
  return nk.json_encode({
    ["matchId"] = match_id,
    ["conferenceId"] = conferenceId,
  })
end

nk.register_rpc(match_create_signaling, "match_create_signaling")
