package main

import (
	"context"
	"database/sql"
	"encoding/json"

	"github.com/heroiclabs/nakama-common/runtime"
)

// PublicDataGetRequest represents the request for reading public storage
type PublicDataGetRequest struct {
	Collection string `json:"collection"`
	Key        string `json:"key"`
}

// PublicDataSetRequest represents the request for writing public storage
type PublicDataSetRequest struct {
	Collection string                 `json:"collection"`
	Key        string                 `json:"key"`
	Data       map[string]interface{} `json:"data"`
}

// PublicDataGet reads data from storage with system user.
// Reads from public storage (no user_id) and returns the value.
func PublicDataGet(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, payload string) (string, error) {
	// Parse request
	var request PublicDataGetRequest
	if err := json.Unmarshal([]byte(payload), &request); err != nil {
		logger.Error("Error unmarshaling payload: %v", err)
		return "", err
	}

	// Read from storage (system user - no user_id)
	objectIDs := []*runtime.StorageRead{
		{
			Collection: request.Collection,
			Key:        request.Key,
			UserID:     "", // System storage (no user)
		},
	}

	objects, err := nk.StorageRead(ctx, objectIDs)
	if err != nil {
		logger.Error("Error reading storage: %v", err)
		return "", err
	}

	// Return first object's value
	if len(objects) > 0 {
		return objects[0].Value, nil
	}

	// Return empty JSON if not found
	return "{}", nil
}

// PublicDataSet inserts data in storage with system user.
// Writes to public storage with read permission = 2 (public read), write = 1 (owner only).
func PublicDataSet(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, payload string) (string, error) {
	// Parse request
	var request PublicDataSetRequest
	if err := json.Unmarshal([]byte(payload), &request); err != nil {
		logger.Error("Error unmarshaling payload: %v", err)
		return "", err
	}

	// Marshal the data to JSON string
	dataJSON, err := json.Marshal(request.Data)
	if err != nil {
		logger.Error("Error marshaling data: %v", err)
		return "", err
	}

	// Write to storage (system user - no user_id)
	writes := []*runtime.StorageWrite{
		{
			Collection:      request.Collection,
			Key:             request.Key,
			UserID:          "", // System storage (no user)
			Value:           string(dataJSON),
			PermissionRead:  2, // Public read
			PermissionWrite: 1, // Owner write only
		},
	}

	_, err = nk.StorageWrite(ctx, writes)
	if err != nil {
		logger.Error("Error writing storage: %v", err)
		return "", err
	}

	return "{}", nil
}
