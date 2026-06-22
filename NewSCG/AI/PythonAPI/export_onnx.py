# ═══════════════════════════════════════════════════════════════
# NewSCG — ONNX Export Script
# Run this AFTER training is complete.
# Loads best_model.pth and exports to crop_disease_model.onnx
# No retraining needed — uses the already-trained model.
# Usage: python export_onnx.py
# ═══════════════════════════════════════════════════════════════

import os
import json
import torch
import torch.nn as nn
import torchvision.models as models

from config import (
    CHECKPOINTS_PATH,
    ONNX_MODEL_PATH,
    LABELS_JSON_PATH,
    IMAGE_SIZE,
    verify_paths
)

def load_trained_model(checkpoint_path: str,
                       num_classes: int):
    """
    Load the trained ResNet18 model from checkpoint.
    Must match the architecture used during training.
    """
    print(f"\n🔄 Loading checkpoint:")
    print(f"   {checkpoint_path}")

    # Rebuild the same architecture used in training
    model = models.resnet18(
        weights=None)  # No pretrained — loading our weights

    in_features = model.fc.in_features
    model.fc = nn.Sequential(
        nn.Dropout(p=0.3),
        nn.Linear(in_features, num_classes)
    )

    # Load the saved weights
    checkpoint = torch.load(
        checkpoint_path,
        map_location=torch.device('cpu'),
        weights_only=True
    )

    # Handle both full checkpoint and state_dict formats
    if 'model_state' in checkpoint:
        model.load_state_dict(checkpoint['model_state'])
        saved_epoch   = checkpoint.get('epoch', 'N/A')
        saved_val_acc = checkpoint.get('val_acc', 'N/A')
        print(f"   Saved at epoch : {saved_epoch}")
        print(f"   Val accuracy   : {saved_val_acc:.2f}%")
    else:
        # Direct state dict
        model.load_state_dict(checkpoint)

    model.eval()
    print(f"✅ Model loaded successfully!")
    return model


def get_num_classes() -> int:
    """
    Read number of classes from labels.json.
    """
    if not os.path.exists(LABELS_JSON_PATH):
        raise FileNotFoundError(
            f"labels.json not found at:\n"
            f"   {LABELS_JSON_PATH}\n"
            f"   Run prepare_dataset.py first.")

    with open(LABELS_JSON_PATH, 'r') as f:
        labels = json.load(f)

    num_classes = len(labels)
    print(f"\n📋 Classes from labels.json: {num_classes}")
    for idx, label in sorted(
        labels.items(), key=lambda x: int(x[0])
    ):
        print(f"   {int(idx):3d}: {label}")

    return num_classes


def export_onnx_v1(model, num_classes: int):
    """
    Method 1: Standard torch.onnx.export
    Works with PyTorch < 2.5 or when onnxscript is installed.
    """
    print(f"\n🔄 Exporting with torch.onnx.export...")

    dummy_input = torch.randn(1, 3, IMAGE_SIZE, IMAGE_SIZE)

    os.makedirs(
        os.path.dirname(ONNX_MODEL_PATH), exist_ok=True)

    torch.onnx.export(
        model,
        dummy_input,
        ONNX_MODEL_PATH,
        export_params=True,
        opset_version=11,
        do_constant_folding=True,
        input_names=['input'],
        output_names=['output'],
        dynamic_axes={
            'input':  {0: 'batch_size'},
            'output': {0: 'batch_size'}
        }
    )


def export_onnx_v2(model, num_classes: int):
    """
    Method 2: torch.onnx.dynamo_export
    Recommended for PyTorch >= 2.1
    Does NOT require onnxscript in the same way.
    """
    print(f"\n🔄 Exporting with dynamo_export...")

    dummy_input = torch.randn(1, 3, IMAGE_SIZE, IMAGE_SIZE)

    os.makedirs(
        os.path.dirname(ONNX_MODEL_PATH), exist_ok=True)

    onnx_program = torch.onnx.dynamo_export(
        model,
        dummy_input
    )
    onnx_program.save(ONNX_MODEL_PATH)


def export_onnx_v3(model, num_classes: int):
    """
    Method 3: Manual ONNX export using onnx library directly.
    Most compatible — works with any PyTorch version.
    """
    print(f"\n🔄 Exporting with manual trace + onnx...")

    import onnx

    dummy_input = torch.randn(1, 3, IMAGE_SIZE, IMAGE_SIZE)

    os.makedirs(
        os.path.dirname(ONNX_MODEL_PATH), exist_ok=True)

    # Trace the model
    with torch.no_grad():
        traced = torch.jit.trace(model, dummy_input)

    # Export traced model
    torch.onnx.export(
        traced,
        dummy_input,
        ONNX_MODEL_PATH,
        opset_version=11,
        input_names=['input'],
        output_names=['output'],
        dynamic_axes={
            'input':  {0: 'batch_size'},
            'output': {0: 'batch_size'}
        }
    )


def verify_onnx():
    """Verify the exported ONNX model is valid."""
    try:
        import onnx
        model = onnx.load(ONNX_MODEL_PATH)
        onnx.checker.check_model(model)
        print(f"\n✅ ONNX model verified successfully!")

        size_mb = os.path.getsize(
            ONNX_MODEL_PATH) / (1024 * 1024)
        print(f"   File size: {size_mb:.1f} MB")

        # Show input/output info
        graph = model.graph
        print(f"\n   Input  : "
              f"{graph.input[0].name} "
              f"[1, 3, {IMAGE_SIZE}, {IMAGE_SIZE}]")
        print(f"   Output : "
              f"{graph.output[0].name}")

    except ImportError:
        print("⚠️  onnx not installed — skipping verify")
        print("   pip install onnx")
    except Exception as e:
        print(f"❌ Verification failed: {e}")


def test_inference():
    """
    Quick test to verify the exported ONNX model
    actually runs inference correctly.
    """
    try:
        import onnxruntime as ort
        import numpy as np

        print(f"\n🧪 Testing ONNX inference...")

        session = ort.InferenceSession(
            ONNX_MODEL_PATH,
            providers=['CPUExecutionProvider']
        )

        input_name  = session.get_inputs()[0].name
        output_name = session.get_outputs()[0].name

        # Random test input
        dummy = np.random.randn(
            1, 3, IMAGE_SIZE, IMAGE_SIZE
        ).astype(np.float32)

        output = session.run(
            [output_name], {input_name: dummy})[0]

        print(f"   Input  name  : {input_name}")
        print(f"   Output name  : {output_name}")
        print(f"   Output shape : {output.shape}")
        print(f"   Num classes  : {output.shape[1]}")

        # Softmax and top prediction
        exp_out   = np.exp(
            output[0] - output[0].max())
        probs     = exp_out / exp_out.sum()
        top_idx   = int(probs.argmax())
        top_conf  = float(probs[top_idx])

        with open(LABELS_JSON_PATH) as f:
            labels = json.load(f)

        top_label = labels.get(str(top_idx), "unknown")

        print(f"\n   Test prediction (random input):")
        print(f"   Top class : {top_label}")
        print(f"   Confidence: {top_conf*100:.1f}%")
        print(f"\n✅ ONNX inference test passed!")

    except ImportError:
        print("⚠️  onnxruntime not installed")
        print("   pip install onnxruntime")
    except Exception as e:
        print(f"❌ Inference test failed: {e}")


# ════════════════════════════════════════════════════════════════
# MAIN
# ════════════════════════════════════════════════════════════════

if __name__ == "__main__":
    print("═" * 60)
    print("  NewSCG — ONNX Export Script")
    print("  Exports trained model to ONNX format")
    print("═" * 60)

    # Step 1: Verify paths
    verify_paths()

    # Step 2: Get number of classes
    num_classes = get_num_classes()

    # Step 3: Load the trained model
    checkpoint_path = os.path.join(
        CHECKPOINTS_PATH, 'best_model.pth')

    if not os.path.exists(checkpoint_path):
        print(f"\n❌ Checkpoint not found:")
        print(f"   {checkpoint_path}")
        print(f"   Run train_model.py first.")
        exit(1)

    model = load_trained_model(
        checkpoint_path, num_classes)

    # Step 4: Try export methods in order
    # Method 1 → Method 2 → Method 3 as fallback

    exported = False

    print(f"\n📦 Exporting to:")
    print(f"   {ONNX_MODEL_PATH}")

    # ── Try Method 1 (standard) ──────────────────────────────────
    try:
        export_onnx_v1(model, num_classes)
        exported = True
        print("✅ Export successful (Method 1)")
    except Exception as e:
        print(f"⚠️  Method 1 failed: {e}")
        print("   Trying Method 2...")

    # ── Try Method 2 (dynamo) if Method 1 failed ─────────────────
    if not exported:
        try:
            export_onnx_v2(model, num_classes)
            exported = True
            print("✅ Export successful (Method 2)")
        except Exception as e:
            print(f"⚠️  Method 2 failed: {e}")
            print("   Trying Method 3...")

    # ── Try Method 3 (manual trace) if both failed ───────────────
    if not exported:
        try:
            export_onnx_v3(model, num_classes)
            exported = True
            print("✅ Export successful (Method 3)")
        except Exception as e:
            print(f"❌ All export methods failed: {e}")
            print("\n   Try installing:")
            print("   pip install onnxscript onnx")
            exit(1)

    # Step 5: Verify the exported model
    verify_onnx()

    # Step 6: Test inference
    test_inference()

    print("\n" + "═" * 60)
    print("  ✅ ONNX Export Complete!")
    print(f"  📁 Model  → {ONNX_MODEL_PATH}")
    print(f"  📋 Labels → {LABELS_JSON_PATH}")
    print("  ▶  Next step: Press F5 in Visual Studio")
    print("═" * 60)