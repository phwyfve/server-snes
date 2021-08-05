describe("test module signaling", function()

	local model = require("model-signaling")
	local nk = require("nakama")

	local caller_presence = {
		["username"] = "expert.caller",
	}

	local callee_presence = {
		["username"] = "expert.callee",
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

	-- Test call timeout user could not be reached
	it("test call timeout user could not be reached", function()
		-- Spy on the functions required for this test
		spy.on(module_signaling, "on_new_user")
		spy.on(module_signaling, "update")

		-- Check if the module is correctly initialized
		assert.are.same(module_signaling.call_state, model.CallState.Initializing)

		-- caller connection to server
		local on_new_user_result1 = module_signaling.on_new_user(caller_presence, 1)
		local on_new_user_result2 = module_signaling.on_new_user(callee_presence, 2)

		assert.spy(module_signaling.on_new_user).was.called()

		-- Check if the module still in Initializing state
		assert.are.same(on_new_user_result1, nil)
		assert.are.same(on_new_user_result2.to,  model.MessageBroadcastTo.All)
		assert.are.same(on_new_user_result2.op_code, model.NetworkDataType.COMMAND_SIGNALING)
		assert.are.same(on_new_user_result2.message.json_data.call_state, model.CallState.Ringing)
		assert.are.same(module_signaling.call_state, model.CallState.Ringing)

		-- callee not connected after 5 seconds
		local update_result1 = module_signaling.update(20,1,2)
		local update_result2 = module_signaling.update(21,1,2)

		assert.spy(module_signaling.update).was.called()

		-- Check if the module switch to closed and sent correct error code
		assert.are.same(update_result1, nil)
		assert.are.same(update_result2.to,  model.MessageBroadcastTo.All)
		assert.are.same(update_result2.op_code, model.NetworkDataType.COMMAND_SIGNALING)
		assert.are.same(update_result2.message.json_data.call_state, model.CallState.Closed)
		assert.are.same(update_result2.message.json_data.error_code, '480')
		assert.are.same(module_signaling.call_state, model.CallState.Closed)
	end)

end)
