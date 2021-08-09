local nk = require("nakama")

local andy_worker = {
	
}

function andy_worker.run_worker(game, matchId)
	local url = "http://3.127.228.233:5000/game"
	local method = "POST"
	local headers = {
	  ["Content-Type"] = "application/json"
	}
	local req_body = {["game"] = game, ["match"] = matchId}
	print("body " .. nk.json_encode(req_body))
	local content = nk.json_encode(req_body) -- encode table as JSON string
	local timeout = 5000 -- 5 seconds timeout
	local success, code, headers, body = pcall(nk.http_request, url, method, headers, content, timeout)
	if (not success) then
	  nk.logger_error(string.format("Failed %q", code))
	elseif (code >= 400) then
	  nk.logger_error(string.format("Failed %q %q", code, body))
	else
	  nk.logger_info(string.format("Success %q %q", code, body))
	end
	
end

return andy_worker
