local nk = require("nakama")

--- return the match id associated to the match label given in payload
--- if the match does not exist, it will create one.
-- @param context the context
-- @param payload the caller data, containing the rom we want to play to
local function match_get(context, payload)
  local json = nk.json_decode(payload)
  local limit = 1
  local isauthoritative = true
  local label = json.rom_name
  -- search the only match having the same conference ID as json.MatchName
  local matches = nk.match_list(limit, isauthoritative, label)
  if (#matches > 0) then
    -- return the match ID corresponding
    return nk.json_encode({["match_id"] = matches[1].match_id })
  else
    -- match not found, create it 
	print('entering match_get <0')
    local modulename = "emu-match"
    local setupstate = { initialstate = payload }
    local matchId = nk.match_create(modulename, setupstate)
    return nk.json_encode({["match_id"] = matchId })
  end
end

nk.register_rpc(match_get, "match_get")