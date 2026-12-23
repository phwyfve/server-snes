package main

import (
	"context"
	"database/sql"
	"encoding/json"
	"bytes"
	"fmt"
	"net/http"
	"os"
	"strings"

	"github.com/heroiclabs/nakama-common/runtime"
)

// --- EmuMessageDataType (from emu-match.lua) ---
const (
	EmuMessagePlayerNumber   = 0
	EmuMessagePlayerOneInput = 1
	EmuMessagePlayerTwoInput = 2
	EmuMessageIceMessage     = 3
	EmuMessageSdpMessage     = 4
)

// romFileName returns the ROM file name for a given match label.
// The keys must be lower case: the label is lowered before the lookup.
func romFileName(matchId string) string {
	roms := map[string]string{
		"earthworm jim":           "Earthworm Jim (USA).sfc",
		"super street fighter ii": "Super Street Fighter II (Europe).sfc",
		"earthbound":              "Earthbound (U) [f1].smc",
		"tetris attack":           "Tetris Attack (USA) (En,Ja).sfc",
	}
	return roms[strings.ToLower(matchId)]
}

// runEmulationGameServer posts the emulation game server request to the external endpoint.
func runEmulationGameServer(logger runtime.Logger, game, matchId string) {
	// The launcher runs on the host, next to the Unity game server build.
	url := os.Getenv("EMU_LAUNCHER_URL")
	if url == "" {
		url = "http://host.docker.internal:5000/game"
	}
	body := map[string]string{"game": game, "match": matchId}
	content, err := json.Marshal(body)
	if err != nil {
		logger.Error("Failed to marshal request body: %v", err)
		return
	}
	req, err := http.NewRequest(http.MethodPost, url, bytes.NewBuffer(content))
	if err != nil {
		logger.Error("Failed to create launcher request: %v", err)
		return
	}
	req.Header.Set("Content-Type", "application/json")
	req.Header.Set("X-Launcher-Token", os.Getenv("EMU_LAUNCHER_TOKEN"))
	resp, err := http.DefaultClient.Do(req)
	if err != nil {
		logger.Error("HTTP POST failed: %v", err)
		return
	}
	defer resp.Body.Close()
	logger.Info("POST %s status: %d", url, resp.StatusCode)
}

// --- Match state ---
type EmulationMatchState struct {
	Presences     map[string]runtime.Presence
	PlayerNumber  map[string]int
	Tickrate      int
	PlayerCount   int
	ServerJoined  int
	ServerLeft    int
}

type EmulationMatch struct{}


func (m *EmulationMatch) MatchInit(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, params map[string]interface{}) (interface{}, int, string) {
	state := &EmulationMatchState{
		Presences:    make(map[string]runtime.Presence),
		PlayerNumber: make(map[string]int),
		Tickrate:     30,
		PlayerCount:  0,
		ServerJoined: 0,
		ServerLeft:   0,
	}
	label := ""
	if params != nil {
		if initial, ok := params["initialstate"].(string); ok {
			var initialState map[string]interface{}
			_ = json.Unmarshal([]byte(initial), &initialState)
			if romName, ok := initialState["rom_name"].(string); ok {
				label = romName
			}
		}
	}
	romFile := romFileName(label)
	logger.Info("match label %s", label)
	logger.Info("rom File Name %s", romFile)
	runEmulationGameServer(logger, romFile, label)
	return state, state.Tickrate, label
}

func (m *EmulationMatch) MatchJoinAttempt(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, presence runtime.Presence, metadata map[string]string) (interface{}, bool, string) {
	return state, true, ""
}

func (m *EmulationMatch) MatchJoin(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, presences []runtime.Presence) interface{} {
	matchState, ok := state.(*EmulationMatchState)
	if !ok {
		logger.Error("state not a valid EmulationMatchState object")
		return nil
	}
	for _, presence := range presences {
		matchState.Presences[presence.GetSessionId()] = presence
		if strings.Contains(presence.GetUsername(), "4server4") {
			logger.Info("server joined")
			matchState.ServerJoined = 1
		}
	}
	updatePlayerCount(matchState)
	logger.Info("match_join playerCount= %d", matchState.PlayerCount)
	// send the player number to all presences (except for server)
	for _, presence := range presences {
		if !strings.Contains(presence.GetUsername(), "4server4") {
			logger.Info("send player nb to %s %d", presence.GetUsername(), matchState.PlayerNumber[presence.GetSessionId()])
			msg := map[string]int{"playerNumber": matchState.PlayerNumber[presence.GetSessionId()]}
			data, _ := json.Marshal(msg)
			dispatcher.BroadcastMessage(EmuMessagePlayerNumber, data, []runtime.Presence{presence}, nil, true)
		}
	}
	return matchState
}

// count players and assign a valid playerId to each presence
func updatePlayerCount(state *EmulationMatchState) {
	playerCount := 0
	for _, presence := range state.Presences {
		if presence != nil && !strings.Contains(presence.GetUsername(), "4server4") {
			playerCount++
			state.PlayerNumber[presence.GetSessionId()] = playerCount
		}
	}
	state.PlayerCount = playerCount
}

func (m *EmulationMatch) MatchLeave(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, presences []runtime.Presence) interface{} {
	matchState, ok := state.(*EmulationMatchState)
	if !ok {
		logger.Error("state not a valid EmulationMatchState object")
		return nil
	}
	for _, presence := range presences {
		delete(matchState.Presences, presence.GetSessionId())
		if strings.Contains(presence.GetUsername(), "4server4") {
			logger.Info("server left")
			matchState.ServerLeft = 1
		}
	}
	updatePlayerCount(matchState)
	logger.Info("match_leave playerCount= %d, server joined %d, serverLeft %d", matchState.PlayerCount, matchState.ServerJoined, matchState.ServerLeft)
	if matchState.PlayerCount == 0 {
		logger.Info("End Game")
		return nil
	}
	return matchState
}

func (m *EmulationMatch) MatchLoop(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, messages []runtime.MatchData) interface{} {
	matchState, ok := state.(*EmulationMatchState)
	if !ok {
		logger.Error("state not a valid EmulationMatchState object")
		return nil
	}
	for _, message := range messages {
		peers := make([]runtime.Presence, 0)
		for _, presence := range matchState.Presences {
			if message.GetOpCode() == EmuMessagePlayerOneInput || message.GetOpCode() == EmuMessagePlayerTwoInput {
				if strings.Contains(presence.GetUsername(), "4server4") {
					peers = append(peers, presence)
				}
			} else {
				if presence.GetUserId() != message.GetUserId() {
					logger.Info("Sending ice/sdp message to %s", presence.GetUsername())
					peers = append(peers, presence)
				}
			}
		}
		dispatcher.BroadcastMessage(message.GetOpCode(), message.GetData(), peers, nil, true)
	}
	if matchState.ServerLeft == 1 {
		msg := map[string]string{"game": "over"}
		data, _ := json.Marshal(msg)
		dispatcher.BroadcastMessage(99, data, nil, nil, true)
		return nil
	}
	return matchState
}

func (m *EmulationMatch) MatchTerminate(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, graceSeconds int) interface{} {
	message := fmt.Sprintf("Server shutting down in %d seconds", graceSeconds)
	dispatcher.BroadcastMessage(99, []byte(message), nil, nil, true)
	logger.Info(message)
	return nil
}

func (m *EmulationMatch) MatchSignal(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, dispatcher runtime.MatchDispatcher, tick int64, state interface{}, data string) (interface{}, string) {
	return state, "signal received: " + data
}
