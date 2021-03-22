local nk = require("nakama")
local function create_match(context, payload)
  local modulename = "emu-match"
  local setupstate = { initialstate = payload }
  local matchid = nk.match_create(modulename, setupstate)

  -- Send notification of some kind
  return matchid
end
nk.register_rpc(create_match, "create_match_rpc")