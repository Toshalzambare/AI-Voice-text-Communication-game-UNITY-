from flask import Flask, request, send_file, jsonify, after_this_request
from vosk import Model, KaldiRecognizer
import pyttsx3
import json
import os
import tempfile
import multiprocessing

# --- INITIALIZATION ---
app = Flask(__name__)

# Load Vosk Model
model_path = "vosk-model-small-en-us-0.15"
if not os.path.exists(model_path):
    print(f"Vosk model not found at path: {model_path}")
    exit(1)
model = Model(model_path)

# This function runs the TTS in a separate, clean process
# This function runs the TTS in a separate, clean process
def generate_speech_file(text, filename):
    try:
        engine = pyttsx3.init()

        # --- ADD THIS LINE TO CHANGE THE SPEED ---
        engine.setProperty('rate', 150) # You can experiment with this value. 150-170 is a good range.

        engine.save_to_file(text, filename)
        engine.runAndWait()
    except Exception as e:
        print(f"Error in TTS process: {e}")

# --- API ENDPOINTS ---

@app.route('/stt', methods=['POST'])
def speech_to_text():
    """Converts speech audio (WAV) to text."""
    audio_data = request.data
    rec = KaldiRecognizer(model, 16000)
    if rec.AcceptWaveform(audio_data):
        result = json.loads(rec.Result())
        print(f"Recognized text: {result['text']}")
        return jsonify({"text": result['text']})
    else:
        partial_result = json.loads(rec.PartialResult())
        if partial_result.get("partial"):
            print(f"Recognized partial text: {partial_result['partial']}")
            return jsonify({"text": partial_result['partial']})
    return jsonify({"text": ""})

@app.route('/tts', methods=['POST'])
def text_to_speech():
    """Converts text to speech in an isolated process."""
    data = request.get_json()
    if not data or 'text' not in data:
        return "Invalid request: missing text", 400
    
    text_to_speak = data['text']
    print(f"Received text for TTS: {text_to_speak}")

    with tempfile.NamedTemporaryFile(suffix='.wav', delete=False) as tmpfile:
        temp_filename = tmpfile.name
    
    # Run the TTS generation in a separate process
    p = multiprocessing.Process(target=generate_speech_file, args=(text_to_speak, temp_filename))
    p.start()
    p.join() # Wait for the process to complete

    if os.path.exists(temp_filename) and os.path.getsize(temp_filename) > 44:
        print("TTS file created successfully.")
    else:
        print("Error: TTS process created a silent or invalid file.")
        if os.path.exists(temp_filename):
            os.remove(temp_filename)
        return "TTS failed to generate valid audio", 500

    @after_this_request
    def cleanup(response):
        try:
            if os.path.exists(temp_filename):
                os.remove(temp_filename)
        except Exception as e:
            # Just print a quiet note instead of a big red error
            print(f"Note: Couldn't clean up temp file. Windows will handle it.") # <-- CHANGED LINE
        return response
    
    print("Sending TTS audio file to Unity...")
    return send_file(temp_filename, mimetype='audio/wav')

# --- RUN THE SERVER ---
if __name__ == '__main__':
    multiprocessing.freeze_support() # Recommended for Windows
    app.run(host='0.0.0.0', port=5000)