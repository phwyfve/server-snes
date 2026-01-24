# Multi-stage build for Nakama Go plugin
# Stage 1: Build the Go plugin with the EXACT Go version Nakama uses
# CRITICAL: Must match Nakama's Go version exactly (go1.25.5) to avoid plugin.Open errors
FROM golang:1.25.5 AS builder

WORKDIR /backend

# Copy Go module files and source code
COPY modules/go.mod ./
COPY modules/*.go ./

# Install Nakama runtime package explicitly
RUN go get github.com/heroiclabs/nakama-common/runtime

# Download dependencies, tidy, and vendor them
# go mod vendor creates a vendor/ directory with exact dependency copies
# This ensures reproducible builds and matches Nakama's recommended workflow
RUN go mod download && go mod tidy && go mod vendor

# Build the plugin using vendored dependencies
# Must match Nakama's build environment exactly:
# - CGO_ENABLED=1 for plugin support
# - GOOS=linux for container environment
# - -trimpath for reproducible builds
# - -mod=vendor to use vendored dependencies
RUN CGO_ENABLED=1 GOOS=linux GOARCH=amd64 \
    go build --buildmode=plugin --trimpath --mod=vendor -o modules.so .

# Stage 2: Create final Nakama image with the compiled plugin
FROM heroiclabs/nakama:3.36.0

# Copy the compiled plugin from builder stage
COPY --from=builder /backend/modules.so /nakama/data/modules/

# Nakama will load the plugin on startup via docker-compose command
