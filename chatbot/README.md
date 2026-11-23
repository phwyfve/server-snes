# ArcadeRoom Chatbot

A minimalist Nakama chat bot that connects to the "test-room" and logs messages. Designed to be run with `npx` or as a backend service.

## Usage

1. Install dependencies:

    npm install

2. Run the bot:

    Set `NAKAMA_SERVER_KEY` to the key configured on the server and
    `NAKAMA_BOT_PASSWORD` to a new password for the bot account. Never commit
    these credentials (a local `.env` is ignored, but load it into the
    environment before running the bot).

    npx tsx arcaderoom-chatbot.ts

Or add to your launcher:

    npx tsx arcaderoom-chatbot.ts

## Project Structure
- arcaderoom-chatbot.ts — Main bot script
- services/ — Connection and Nakama helpers

## Requirements
- Node.js 18+
- Nakama server running and accessible

## License
MIT
