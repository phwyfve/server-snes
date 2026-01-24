package main

import (
	"context"
	"database/sql"
	"encoding/json"

	"github.com/heroiclabs/nakama-common/runtime"
)

type MatchEmulationPayload struct {
	Label string `json:"label"`
}

type MatchEmulationGetResponse struct {
	MatchID string `json:"match_id"`
}

// MatchEmulationGet returns the match ID associated to the match label given in payload.
// If the match does not exist, it will create one.
func MatchEmulationGet(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, payload string) (string, error) {
	
	// Parse payload if provided
	label := ""
	if payload != "" {
		var request MatchEmulationPayload
		if err := json.Unmarshal([]byte(payload), &request); err != nil {
			logger.Error("Error unmarshaling payload: %v", err)
			return "", err
		} else {
			label = request.Label
		}
	}

	// Search for existing matches
	limit := 1
	isAuthoritative := true
	var minSize *int = nil
	var maxSize *int = nil
	query := ""
	
	matches, err := nk.MatchList(ctx, limit, isAuthoritative, label, minSize, maxSize, query)
	if err != nil {
		logger.Error("Error listing matches: %v", err)
		return "", err
	}

	var matchID string

	if len(matches) > 0 {
		// Return the existing match ID
		matchID = matches[0].MatchId
		logger.Info("Found existing match: %s with label: %s", matchID, label)
	} else {
		// Match not found, create it
		moduleName := "match-emulation"
		
		// Prepare setup state with initial payload
		setupState := map[string]interface{}{
			"initialstate": payload,
		}
		
		matchID, err = nk.MatchCreate(ctx, moduleName, setupState)
		if err != nil {
			logger.Error("Error creating match: %v", err)
			return "", err
		}
		logger.Info("Created new match: %s with label: %s", matchID, label)
	}

	// Prepare response
	response := MatchEmulationGetResponse{
		MatchID: matchID,
	}

	responseBytes, err := json.Marshal(response)
	if err != nil {
		logger.Error("Error marshaling response: %v", err)
		return "", err
	}

	return string(responseBytes), nil
}
