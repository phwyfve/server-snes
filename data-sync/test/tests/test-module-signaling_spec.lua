describe("test module signaling", function()

	local model = require("model-signaling")
	local nk = require("nakama")

	local caller_presence = {
		["username"] = "expert.caller",
	}

	local callee_presence = {
		["username"] = "expert.callee",
	}

	-- Signaling commands sent when a user has a modification of his connection state
	local caller_connected_command = {
		["action"] = model.SignalingAction.ConnectionInfo,
		["net_id"] = "expert.caller",
		["json_data"] = 
		{
			["connection_state"] = model.UserConnectionState.Connected
		}
	}

	local callee_connected_command = {
		["action"] = model.SignalingAction.ConnectionInfo,
		["net_id"] = "expert.callee",
		["json_data"] = 
		{
			["connection_state"] = model.UserConnectionState.Connected
		}
	}

	local caller_closed_call_command = {
		["action"] = model.SignalingAction.ConnectionInfo,
		["net_id"] = "expert.caller",
		["json_data"] = 
		{
			["connection_state"] = model.UserConnectionState.Closed
		}
	}

	local module_signaling

	-- setup function is called once before running all tests below 
	setup(function()
		-- Get the required classes for these tests
		module_signaling = require("module-signaling")
		assert.are_not.same(module_signaling, nil)
	end)

	-- teardown function is called once after running all tests below 
	teardown(function()
		module_signaling = nil
	end)

	-- Test call establish successfuly
	it("test call establish successfuly", function()
		-- Spy on the functions required for this test
		spy.on(module_signaling, "on_new_user")
		spy.on(module_signaling, "process_command")

		-- Check if the module is correctly initialized
		assert.are.same(module_signaling.call_state, model.CallState.Initializing)

		-- caller and calle connection to server
		local on_new_user_result1 = module_signaling.on_new_user(caller_presence, 1)
		local on_new_user_result2 = module_signaling.on_new_user(callee_presence, 2)

		assert.spy(module_signaling.on_new_user).was.called()

		-- Check if the module switch to ringing call state
		assert.are.same(on_new_user_result1, nil)
		assert.are.same(on_new_user_result2.to,  model.MessageBroadcastTo.All)
		assert.are.same(on_new_user_result2.op_code, model.NetworkDataType.COMMAND_SIGNALING)
		assert.are.same(on_new_user_result2.message.json_data.call_state, model.CallState.Ringing)
		assert.are.same(module_signaling.call_state, model.CallState.Ringing)

		-- caller and calle connection state goes from Checking to Connected
		local process_command_result1 = module_signaling.process_command(caller_connected_command)
		local process_command_result2 = module_signaling.process_command(callee_connected_command)

		assert.spy(module_signaling.process_command).was.called()

		-- Check if the module switch from ringing to established
		assert.are.same(process_command_result1, nil)
		assert.are.same(process_command_result2.to,  model.MessageBroadcastTo.All)
		assert.are.same(process_command_result2.op_code, model.NetworkDataType.COMMAND_SIGNALING)
		assert.are.same(process_command_result2.message.json_data.call_state, model.CallState.Established)
		assert.are.same(module_signaling.call_state, model.CallState.Established)
	end)

	-- Test close call 
	it("test close call", function()
		-- Spy on the functions required for this test
		spy.on(module_signaling, "cleanup_match_leave")

		-- Check if the module is in state established
		assert.are.same(module_signaling.call_state, model.CallState.Established)

		-- caller leaves call
		local process_command_result = module_signaling.cleanup_match_leave(caller_presence, 1)

		assert.spy(module_signaling.cleanup_match_leave).was.called()

		-- Check if the module switch from established to closed
		assert.are.same(process_command_result.to,  model.MessageBroadcastTo.All)
		assert.are.same(process_command_result.op_code, model.NetworkDataType.COMMAND_SIGNALING)
		assert.are.same(process_command_result.message.json_data.call_state, model.CallState.Closed)
		assert.are.same(module_signaling.call_state, model.CallState.Closed)
	end)


end)
