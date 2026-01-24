# ArcadeRoom Chatbot

A minimalist Nakama chat bot that connects to the "test-room" and logs messages. Designed to be run with `npx` or as a backend service.

## Usage

1. Install dependencies:

    npm install

2. Run the bot:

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
