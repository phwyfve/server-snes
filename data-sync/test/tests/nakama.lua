-- @module : nakama
-- stub module for nakama runtime functions
local nakama = {}

--- json_encode stub for nakama function json_encode
-- @param json the json data
-- @return same data as input param
function nakama.json_encode(json)
	return json
end

--- json_decode stub for nakama function json_decode
-- @param json the json data
-- @return same data as input param
function nakama.json_decode(json)
	return json
end

--- json_decode stub for nakama function json_decode
-- @param json the json data
-- @return same data as input param
function nakama.http_request(url, method, headers, content, timeout)
	return 1, 200, "stub", "stub"
end

--- logger_error stub for nakama function logger_error
-- @param error_message the error message
function nakama.logger_error(error_message)
	print(error_message)
end
	
--- logger_debug stub for nakama function logger_debug
-- @param debug_message the debug message
function nakama.logger_debug(debug_message)
	print(debug_message)
end

--- logger_info stub for nakama function logger_info
-- @param debug_message the debug message
function nakama.logger_info(debug_message)
	print(debug_message)
end

return nakama
