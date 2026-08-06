# AI Voice/Text Communication Game (Unity)

A Unity game project featuring integrated AI capabilities for voice and text communication between the player and in-game entities.

## What is used in it and for what
- **Unity Engine & C#:** Used to build the 3D game environment, player controllers, and UI (`/Assets`, `/ProjectSettings`).
- **Python / Node.js (AI_Server):** A backend server used to process natural language (voice/text) using AI models (like OpenAI or local LLMs) and return responses to the game.

## Architecture
- `/Assets`: Contains all the Unity game assets, C# scripts, scenes, and prefabs.
- `/AI_Server`: The external backend server that handles heavy AI processing to keep the game client lightweight.
- `/Packages` & `/ProjectSettings`: Unity configuration files and dependency management.

## How to run it
1. **Start the AI Server:**
   Navigate to the `/AI_Server` directory, install its dependencies, and start the server (e.g., `python server.py` or `npm start`).
2. **Launch the Game:**
   Open the root directory of this repository in the **Unity Hub**.
3. Load the main scene from the `/Assets/Scenes` folder.
4. Press the **Play** button in the Unity Editor to start the game and test the AI communication.
