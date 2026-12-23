module nakama-vc-module

go 1.25

// Must be the exact versions the Nakama release of the Dockerfile was built
// with (go version -m /nakama/nakama), or Nakama refuses to load the plugin.
require (
	github.com/heroiclabs/nakama-common v1.44.1
	google.golang.org/protobuf v1.36.11
)
