local nk = require("nakama")
local model = require("model-signaling")


-- @module module_signaling
-- keep the conection status of all users connected to the call.
-- call steps:
-- 1) caller initialize the call
--   1-1) caller will create a match using a nakama http route.
--   1-2) nakama send a 'call' notification with the matchId and conferenceId to the callee.
--   1-3) caller connect to the match having this matchId.
--   1-4) the call state is Initializing
-- 2) callee phone is Establishing
--   2-1) callee connect to the match receied in the notification.
--   2-2) if callee joined match in less that 5 seconds, call state is Establishing
--        if callee did not join match in less that 5 seconds, call state is Closed (error 408 'user could not be reached'), and the match is over.
-- 3-a) callee accepts or decline the call. if call is declined, the call will stop here.
-- 3-b) caller creates a peer connection and send the sdp offer to callee.
-- 4) callee receives the sdp offer, and generates an answer.
-- 5) call establish or fail
--   5-1) caller and callee send the peer connection state to the match
--   5-2) if both state are 'connected' in less than 20 seconds, call state is Established
--        if caller or callee cancel the call, call state is Closed (487 'Request Terminated')
--        if both state are not 'connected' in less than 20 seconds, call state is Closed (error 480 'user temporarily unavailable'), and the match is over.
local module_signaling = {
    call_state = model.CallState.Initializing,
    call_users_number = 0,
    call_accepted = false,
    sdp_offer = nil,
    user_state = {}
}

-- on_new_user function called on modules when new presence(s) enter the match
function module_signaling.on_new_user(presence, total_users)
    local result = nil

    module_signaling.call_users_number = total_users
    
    if module_signaling.user_state[presence.username] == nil then
        module_signaling.user_state[presence.username] = { ["connection_state"] = model.UserConnectionState.Checking }
    end

    if module_signaling.call_users_number > 1 and module_signaling.call_state == model.CallState.Initializing then
        module_signaling.call_state = model.CallState.Establishing
        local data = {
            ["call_state"] = model.CallState.Establishing
        }
        local message = {
            ["action"] = model.SignalingAction.CallStateInfo,
            ["json_data"] = nk.json_encode(data)
        }

        result = {
            ["to"] = model.MessageBroadcastToAll,
            ["op_code"] = model.NetworkDataType.COMMAND_SIGNALING,
            ["message"] = message
        }
    end

    return result
end

function module_signaling.cleanup_match_leave(presence, total_users)

    local result = nil
    module_signaling.call_users_number = total_users

    if module_signaling.user_state[presence.username] ~= nil then
        module_signaling.user_state[presence.username] = nil
    end

    if module_signaling.call_users_number == 1 and 
      (module_signaling.call_state == model.CallState.Establishing or module_signaling.call_state == model.CallState.Established) then
            -- call canceled, match will be cleanup and killed
        module_signaling.call_state = model.CallState.Closed

        local data = {
            ["call_state"] = model.CallState.Closed, 
            ["error_code"] = "487", 
            ["error_message"] = "request terminated",
        }
        local message = {
            ["action"] = model.SignalingAction.CallStateInfo,
            ["json_data"] = nk.json_encode(data)
        }
        result = {
            ["to"] = model.MessageBroadcastTo.All,
            ["op_code"] = model.NetworkDataType.COMMAND_SIGNALING,
            ["message"] = message
        }
        
    end

	return result
end

function module_signaling.update_match_state()
    local message = nil
    local nb_users = module_signaling.call_users_number
    local nb_checking = 0
    local nb_connected = 0
    local nb_failed = 0
    local nb_closed = 0

    for _, user in pairs(module_signaling.user_state) do
        local user_connection_state = tonumber(user.connection_state)
        if user_connection_state == model.UserConnectionState.Checking then
            nb_checking = nb_checking + 1
        elseif user_connection_state == model.UserConnectionState.Connected then
            nb_connected = nb_connected + 1
        elseif user_connection_state == model.UserConnectionState.Complete then
            nb_connected = nb_connected + 1
        elseif user_connection_state == model.UserConnectionState.Failed then
            nb_failed = nb_failed + 1
        elseif user_connection_state == model.UserConnectionState.Closed then
            nb_closed = nb_closed + 1
        end
    end

    -- Establishing state (caller and callee Establishing, waiting for the call to be established)
    if module_signaling.call_state == model.CallState.Establishing then
        
        if nb_users == 2 then
            if nb_connected == nb_users then
                module_signaling.call_state = model.CallState.Established

                local data = {
                    ["call_state"] = model.CallState.Established
                }
                message = {
                    ["action"] = model.SignalingAction.CallStateInfo,
                    ["json_data"] = nk.json_encode(data)
                }
            end
        end

    end

    return message

end

--- process_command using data dictionnary[CommandKeys, CommandValues]
-- @param commandParameters the command parameters as sent by the user
-- @return commandParameters the command parameters as modified by the server, to be sent to the users
function module_signaling.process_command(commandParameters)

    local result = nil

    local action = tonumber(commandParameters[model.SignalingMetadataKeys.Action])

    -- ConnectionInfo sent when the user connection evolves
    if action == model.SignalingAction.ConnectionInfo then
		local netId = commandParameters[model.SignalingMetadataKeys.NetId]
		local data = nk.json_decode(commandParameters[model.SignalingMetadataKeys.JsonData])
        if module_signaling.user_state[netId] ~= nil then
            module_signaling.user_state[netId] = data
            local message = module_signaling.update_match_state()
            if message ~= nil then
                result = {
                    ["to"] = model.MessageBroadcastTo.All,
                    ["op_code"] = model.NetworkDataType.COMMAND_SIGNALING,
                    ["message"] = message
                }
            end
        end
    end

    -- Sdp
    if action == model.SignalingAction.Sdp then
        -- forward the sdp or backup it until the callee accepts the call
        if module_signaling.call_accepted then
            result = {
                ["to"] = model.MessageBroadcastTo.AllButSender,
                ["op_code"] = model.NetworkDataType.COMMAND_SIGNALING,
                ["message"] = commandParameters
            }
        else
            print('backup sdp')
            module_signaling.sdp_offer = {
                ["to"] = model.MessageBroadcastTo.SenderOnly,
                ["op_code"] = model.NetworkDataType.COMMAND_SIGNALING,
                ["message"] = commandParameters
            }
        end
    end

    -- Call Accepted by callee, eventually send sdp offer if the caller already sent it to server 
    if action == model.SignalingAction.CallAccepted then
        print('call accepted')
        module_signaling.call_accepted = true
        if module_signaling.sdp_offer ~= nil then
            print('send backuped sdp')
            result = module_signaling.sdp_offer
        end
    end

    return result

end

--- called every tick, for very fast operations only
-- @parameter tick number of ticks since the match startup
-- @parameter tickrate tickrate of the match
-- @parameter player_count number of users connected to the match
function module_signaling.update(tick, tickrate, player_count)
    local result = nil
    local nb_seconds = tick/tickrate
    
    -- Initializing state (callee not yet Establishing)
    if ( module_signaling.call_state == model.CallState.Initializing ) then

        if nb_seconds > 5 and player_count < 2 then
            -- call timeout, match will be cleanup and killed
            nk.logger_info("solo call timeout")
            module_signaling.call_state = model.CallState.Closed
            local data = {
                ["call_state"] = model.CallState.Closed, 
                ["error_code"] = "408", 
                ["error_message"] = "user could not be reached",
            }
            local message = {
                ["action"] = model.SignalingAction.CallStateInfo,
                ["json_data"] = nk.json_encode(data)
            }

            result = {
                ["to"] = model.MessageBroadcastTo.All,
                ["op_code"] = model.NetworkDataType.COMMAND_SIGNALING,
                ["message"] = message
            }
        end
    end

    -- Establishing state (caller and callee Establishing, waiting for the call to be established)
    if ( module_signaling.call_state == model.CallState.Establishing ) then
        if ( nb_seconds > 20 ) then
            nk.logger_info("duo call timeout")
            -- call timeout, match will be cleanup and killed
            module_signaling.call_state = model.CallState.Closed
            local data = {
                ["call_state"] = model.CallState.Closed, 
                ["error_code"] = "480", 
                ["error_message"] = "user temporarily unavailable",
            }
            local message = {
                ["action"] = model.SignalingAction.CallStateInfo,
                ["json_data"] = nk.json_encode(data)
            }

            result = {
                ["to"] = model.MessageBroadcastTo.All,
                ["op_code"] = model.NetworkDataType.COMMAND_SIGNALING,
                ["message"] = message
            }
        end
    end

    return result
end

return module_signaling
