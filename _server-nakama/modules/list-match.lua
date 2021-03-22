local nk = require("nakama")

local function get_list_match()
	local limit = 10
	local isAuthoritative = true
	local label = nil
	local min_size = 0
	local max_size = 20
	local matches = nk.match_list(limit, isAuthoritative, label, min_size, max_size)
	return nk.json_encode(matches)
end
nk.register_rpc(get_list_match, "getListMatchRpc")