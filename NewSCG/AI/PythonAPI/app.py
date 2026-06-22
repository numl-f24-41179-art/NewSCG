# ═══════════════════════════════════════════════════════════════
# NewSCG — FastAPI Inference Server (Optional)
# Use this if you want Python to handle inference
# instead of ONNX Runtime directly in C#.
# Requirements: pip install fastapi uvicorn onnxruntime pillow
# Run: uvicorn app:app --host 0.0.0.0 --port 5001
# ═══════════════════════════════════════════════════════════════

import io
import json
import time
import numpy as np
from PIL import Image
from fastapi import FastAPI, File, UploadFile, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel
from typing import List, Dict
import onnxruntime as ort

app = FastAPI(
    title="NewSCG AI Inference API",
    description="Crop disease detection using PlantVillage model",
    version="1.0.0"
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
)

# ── Config ───────────────────────────────────────────────────────
MODEL_PATH  = "../AI/Models/crop_disease_model.onnx"
LABELS_PATH = "../AI/Models/labels.json"
IMAGE_SIZE  = 224
MEAN        = np.array([0.485, 0.456, 0.406], dtype=np.float32)
STD         = np.array([0.229, 0.224, 0.225], dtype=np.float32)
CONF_THRESHOLD = 0.70

# ── Load Model Once at Startup ───────────────────────────────────
session     = None
label_map   = {}
input_name  = ""
output_name = ""

@app.on_event("startup")
async def load_model():
    global session, label_map, input_name, output_name

    print("🔄 Loading ONNX model...")
    session = ort.InferenceSession(
        MODEL_PATH,
        providers=['CPUExecutionProvider']
    )
    input_name  = session.get_inputs()[0].name
    output_name = session.get_outputs()[0].name

    with open(LABELS_PATH) as f:
        label_map = json.load(f)

    print(f"✅ Model loaded: {len(label_map)} classes")

# ── Response Models ──────────────────────────────────────────────
class PredictionItem(BaseModel):
    label: str
    confidence: float
    confidence_percent: str

class PredictionResponse(BaseModel):
    success:     bool
    label:       str
    confidence:  float
    confidence_percent: str
    is_healthy:  bool
    meets_threshold: bool
    top_predictions: List[PredictionItem]
    inference_ms: float
    error:        str = ""

# ── Preprocessing ────────────────────────────────────────────────
def preprocess_image(image_bytes: bytes) -> np.ndarray:
    """Convert image bytes to normalized NCHW float32 tensor."""
    img = Image.open(io.BytesIO(image_bytes)).convert('RGB')
    img = img.resize((IMAGE_SIZE, IMAGE_SIZE), Image.LANCZOS)

    arr = np.array(img, dtype=np.float32) / 255.0

    # Normalize: (pixel - mean) / std
    arr = (arr - MEAN) / STD

    # HWC → CHW → NCHW
    arr = arr.transpose(2, 0, 1)
    arr = np.expand_dims(arr, axis=0)

    return arr.astype(np.float32)

def softmax(logits: np.ndarray) -> np.ndarray:
    """Numerically stable softmax."""
    e = np.exp(logits - logits.max())
    return e / e.sum()

# ── Endpoints ────────────────────────────────────────────────────
@app.get("/health")
async def health():
    return {
        "status":      "healthy",
        "model_loaded": session is not None,
        "num_classes":  len(label_map)
    }

@app.post("/predict", response_model=PredictionResponse)
async def predict(file: UploadFile = File(...)):
    """
    Accepts an uploaded crop image and returns a disease prediction.
    Called by NewSCG C# AIModelService when PythonApiUrl is configured.
    """
    if session is None:
        raise HTTPException(
            status_code=503,
            detail="Model not loaded"
        )

    # Validate file type
    allowed = {'image/jpeg', 'image/png', 'image/webp'}
    if file.content_type not in allowed:
        raise HTTPException(
            status_code=400,
            detail=f"Unsupported file type: {file.content_type}"
        )

    try:
        image_bytes = await file.read()
        tensor      = preprocess_image(image_bytes)

        # Run inference
        t0 = time.perf_counter()
        outputs = session.run(
            [output_name], {input_name: tensor})[0]
        inference_ms = (time.perf_counter() - t0) * 1000

        probabilities = softmax(outputs[0])

        # Top-5 predictions
        top_indices = np.argsort(probabilities)[::-1][:5]
        top_preds   = [
            PredictionItem(
                label=label_map.get(str(i), f"class_{i}"),
                confidence=float(probabilities[i]),
                confidence_percent=f"{probabilities[i]*100:.1f}%"
            )
            for i in top_indices
        ]

        top_label = top_preds[0].label
        top_conf  = top_preds[0].confidence

        return PredictionResponse(
            success=True,
            label=top_label,
            confidence=top_conf,
            confidence_percent=f"{top_conf*100:.1f}%",
            is_healthy='healthy' in top_label.lower(),
            meets_threshold=top_conf >= CONF_THRESHOLD,
            top_predictions=top_preds,
            inference_ms=round(inference_ms, 2)
        )

    except Exception as e:
        return PredictionResponse(
            success=False,
            label="",
            confidence=0.0,
            confidence_percent="0%",
            is_healthy=False,
            meets_threshold=False,
            top_predictions=[],
            inference_ms=0.0,
            error=str(e)
        )

@app.get("/labels")
async def get_labels():
    return {"labels": label_map, "count": len(label_map)}