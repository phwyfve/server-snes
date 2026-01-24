package main

import (
	"context"
	"database/sql"
	"github.com/heroiclabs/nakama-common/runtime"
)

func InitModule(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule, initializer runtime.Initializer) error {
	// Register the match handler for emulation matches
	if err := initializer.RegisterMatch("match-emulation", func(ctx context.Context, logger runtime.Logger, db *sql.DB, nk runtime.NakamaModule) (runtime.Match, error) {
		return &EmulationMatch{}, nil
	}); err != nil {
		logger.Error("Error registering match handler: %v", err)
		return err
	}

	// Emulation room (per rom)
	if err := initializer.RegisterRpc("match_get", MatchEmulationGet); err != nil {
		logger.Error("Error registering RPC: %v", err)
		return err
	}

	// Generic storage RPCs (Collection/Key Value Store)
	if err := initializer.RegisterRpc("public_data_get", PublicDataGet); err != nil {
		logger.Error("Error registering public_data_get RPC: %v", err)
		return err
	}
	if err := initializer.RegisterRpc("public_data_set", PublicDataSet); err != nil {
		logger.Error("Error registering public_data_set RPC: %v", err)
		return err
	}

	logger.Info("Emulation runtime module initialized successfully")
	return nil
}
