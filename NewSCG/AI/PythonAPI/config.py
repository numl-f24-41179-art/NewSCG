# ═══════════════════════════════════════════════════════════════
# NewSCG — Central Path Configuration
# ALL Python scripts import from here.
# Change paths here once — affects all scripts automatically.
# ═══════════════════════════════════════════════════════════════

import os

# ── External Dataset Root ─────────────────────────────────────────
# This is where your dataset lives OUTSIDE the project
EXTERNAL_ROOT = r"C:\NewSCG_AI"

# ── Dataset Paths ─────────────────────────────────────────────────
RAW_DATASET_PATH  = os.path.join(EXTERNAL_ROOT, "PlantVillage")
PROCESSED_DATASET = os.path.join(EXTERNAL_ROOT, "dataset")
TRAIN_PATH        = os.path.join(PROCESSED_DATASET, "train")
VAL_PATH          = os.path.join(PROCESSED_DATASET, "val")
TEST_PATH         = os.path.join(PROCESSED_DATASET, "test")

# ── Checkpoints & Outputs ─────────────────────────────────────────
CHECKPOINTS_PATH  = os.path.join(EXTERNAL_ROOT, "checkpoints")
OUTPUTS_PATH      = os.path.join(EXTERNAL_ROOT, "outputs")

# ── Project Paths (where model outputs go INTO the project) ───────
# Update this to match your actual Visual Studio project location
PROJECT_ROOT = r"C:\Advanced Programming Labs\NewSCG\NewSCG"

AI_MODELS_PATH = os.path.join(PROJECT_ROOT, "AI", "Models")
ONNX_MODEL_PATH = os.path.join(AI_MODELS_PATH, "crop_disease_model.onnx")
LABELS_JSON_PATH = os.path.join(AI_MODELS_PATH, "labels.json")

# ── Model Settings ────────────────────────────────────────────────
IMAGE_SIZE         = 224
BATCH_SIZE         = 32
NUM_EPOCHS         = 15
LEARNING_RATE      = 0.001
NUM_WORKERS        = 4
CONFIDENCE_THRESHOLD = 0.70

# ImageNet normalization (must match training in C# preprocessing)
IMAGENET_MEAN = [0.485, 0.456, 0.406]
IMAGENET_STD  = [0.229, 0.224, 0.225]

# ── Verify paths exist on import ──────────────────────────────────
def verify_paths():
    """
    Call this at the start of any script to confirm
    all required paths exist before running.
    """
    print("\n📂 Path Verification:")
    print("─" * 55)

    paths = {
        "External Root"    : EXTERNAL_ROOT,
        "Raw Dataset"      : RAW_DATASET_PATH,
        "Processed Dataset": PROCESSED_DATASET,
        "Checkpoints"      : CHECKPOINTS_PATH,
        "Project Root"     : PROJECT_ROOT,
        "AI Models Folder" : AI_MODELS_PATH,
    }

    all_ok = True
    for name, path in paths.items():
        exists = os.path.exists(path)
        status = "✅" if exists else "❌ NOT FOUND"
        print(f"  {name:20s}: {status}")
        print(f"  {'':20s}  {path}")
        if not exists:
            all_ok = False

    print("─" * 55)

    if all_ok:
        print("  ✅ All paths verified successfully!\n")
    else:
        print("  ❌ Some paths are missing!")
        print("  Please create missing folders or")
        print("  update paths in config.py\n")

    return all_ok


if __name__ == "__main__":
    verify_paths()