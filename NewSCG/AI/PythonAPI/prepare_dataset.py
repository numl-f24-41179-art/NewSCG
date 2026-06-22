# ═══════════════════════════════════════════════════════════════
# NewSCG — Dataset Preparation Script (Fixed)
# Handles BOTH original PlantVillage folder names AND
# already-cleaned folder names automatically.
# ═══════════════════════════════════════════════════════════════

import os
import json
import random
import numpy as np
from PIL import Image
from tqdm import tqdm

from config import (
    RAW_DATASET_PATH,
    PROCESSED_DATASET,
    LABELS_JSON_PATH,
    IMAGE_SIZE,
    verify_paths
)

TRAIN_RATIO = 0.80
VAL_RATIO   = 0.10
TEST_RATIO  = 0.10
SEED        = 42

random.seed(SEED)
np.random.seed(SEED)

# ════════════════════════════════════════════════════════════════
# COMPLETE LABEL MAP
# Covers BOTH naming conventions:
#   1. Original PlantVillage  → Tomato___Early_blight
#   2. Already cleaned names  → tomato_early_blight
#   3. Partial variations     → potato___late_blight
# ════════════════════════════════════════════════════════════════
LABEL_MAP = {

    # ── Original PlantVillage names ──────────────────────────────
    "Apple___Apple_scab":                            "apple_scab",
    "Apple___Black_rot":                             "apple_black_rot",
    "Apple___Cedar_apple_rust":                      "apple_cedar_rust",
    "Apple___healthy":                               "apple_healthy",

    "Corn_(maize)___Cercospora_leaf_spot Gray_leaf_spot":
                                                     "corn_cercospora_leaf_spot",
    "Corn_(maize)___Cercospora_leaf_spot":           "corn_cercospora_leaf_spot",
    "Corn_(maize)___Common_rust_":                   "corn_common_rust",
    "Corn_(maize)___Common_rust":                    "corn_common_rust",
    "Corn_(maize)___Northern_Leaf_Blight":           "corn_northern_blight",
    "Corn_(maize)___healthy":                        "corn_healthy",

    "Grape___Black_rot":                             "grape_black_rot",
    "Grape___Esca_(Black_Measles)":                  "grape_black_measles",
    "Grape___Leaf_blight_(Isariopsis_Leaf_Spot)":    "grape_leaf_blight",
    "Grape___healthy":                               "grape_healthy",

    "Potato___Early_blight":                         "potato_early_blight",
    "Potato___Late_blight":                          "potato_late_blight",
    "Potato___healthy":                              "potato_healthy",

    "Rice___Brown_Spot":                             "rice_brown_spot",
    "Rice___Hispa":                                  "rice_hispa",
    "Rice___Leaf_Blast":                             "rice_leaf_blast",
    "Rice___healthy":                                "rice_healthy",

    "Tomato___Bacterial_spot":                       "tomato_bacterial_spot",
    "Tomato___Early_blight":                         "tomato_early_blight",
    "Tomato___Late_blight":                          "tomato_late_blight",
    "Tomato___Leaf_Mold":                            "tomato_leaf_mold",
    "Tomato___Septoria_leaf_spot":                   "tomato_septoria_spot",
    "Tomato___Spider_mites Two-spotted_spider_mite": "tomato_spider_mites",
    "Tomato___Spider_mites":                         "tomato_spider_mites",
    "Tomato___Target_Spot":                          "tomato_target_spot",
    "Tomato___Tomato_Yellow_Leaf_Curl_Virus":        "tomato_yellow_curl",
    "Tomato___Tomato_mosaic_virus":                  "tomato_mosaic_virus",
    "Tomato___healthy":                              "tomato_healthy",

    "Wheat___Leaf_rust":                             "wheat_leaf_rust",
    "Wheat___Loose_Smut":                            "wheat_loose_smut",
    "Wheat___healthy":                               "wheat_healthy",

    # ── Already-cleaned names (your dataset variation) ───────────
    "apple_scab":                    "apple_scab",
    "apple_black_rot":               "apple_black_rot",
    "apple_cedar_rust":              "apple_cedar_rust",
    "apple_healthy":                 "apple_healthy",

    "corn_cercospora_leaf_spot":     "corn_cercospora_leaf_spot",
    "corn_common_rust":              "corn_common_rust",
    "corn_northern_blight":          "corn_northern_blight",
    "corn_healthy":                  "corn_healthy",

    "grape_black_rot":               "grape_black_rot",
    "grape_black_measles":           "grape_black_measles",
    "grape_leaf_blight":             "grape_leaf_blight",
    "grape_healthy":                 "grape_healthy",

    "potato_early_blight":           "potato_early_blight",
    "potato_late_blight":            "potato_late_blight",
    "potato___late_blight":          "potato_late_blight",
    "potato_healthy":                "potato_healthy",

    "rice_brown_spot":               "rice_brown_spot",
    "rice_hispa":                    "rice_hispa",
    "rice_leaf_blast":               "rice_leaf_blast",
    "rice_leaf_diseases":            "rice_leaf_blast",
    "rice_healthy":                  "rice_healthy",

    "tomato_bacterial_spot":         "tomato_bacterial_spot",
    "tomato_early_blight":           "tomato_early_blight",
    "tomato_late_blight":            "tomato_late_blight",
    "tomato_leaf_mold":              "tomato_leaf_mold",
    "tomato_septoria_spot":          "tomato_septoria_spot",
    "tomato_septoria_spot_leaf":     "tomato_septoria_spot",
    "tomato_spider_mites":           "tomato_spider_mites",
    "tomato_target_spot":            "tomato_target_spot",
    "tomato_yellow_curl":            "tomato_yellow_curl",
    "tomato_mosaic_virus":           "tomato_mosaic_virus",
    "tomato_healthy":                "tomato_healthy",

    "wheat_leaf_rust":               "wheat_leaf_rust",
    "wheat_loose_smut":              "wheat_loose_smut",
    "wheat_healthy":                 "wheat_healthy",

    # ── Pepper (bonus classes) ───────────────────────────────────
    "Pepper,_bell___Bacterial_spot": "pepper_bacterial_spot",
    "Pepper,_bell___healthy":        "pepper_healthy",
    "pepper_bacterial_spot":         "pepper_bacterial_spot",
    "pepper_healthy":                "pepper_healthy",

    # ── Extra variations found in some PlantVillage versions ─────
    "YellowRust":                    "wheat_yellow_rust",
    "Yellowrust":                    "wheat_yellow_rust",
    "yellow_rust":                   "wheat_yellow_rust",
    "Wheat___Yellow_Rust":           "wheat_yellow_rust",
}

# ════════════════════════════════════════════════════════════════
# SMART FOLDER RESOLVER
# If exact match fails, try fuzzy matching as last resort
# ════════════════════════════════════════════════════════════════

def resolve_label(folder_name: str) -> str | None:
    """
    Resolve a folder name to a clean label using multiple strategies:
    1. Exact match in LABEL_MAP
    2. Case-insensitive match
    3. Strip and lowercase match
    4. Partial keyword matching as last resort
    """

    # Strategy 1: Exact match
    if folder_name in LABEL_MAP:
        return LABEL_MAP[folder_name]

    # Strategy 2: Case-insensitive match
    lower = folder_name.lower()
    for key, val in LABEL_MAP.items():
        if key.lower() == lower:
            return val

    # Strategy 3: Normalize underscores / spaces / dashes
    normalized = (folder_name
                  .lower()
                  .replace(' ', '_')
                  .replace('-', '_')
                  .replace('___', '_'))
    for key, val in LABEL_MAP.items():
        key_norm = (key.lower()
                    .replace(' ', '_')
                    .replace('-', '_')
                    .replace('___', '_'))
        if key_norm == normalized:
            return val

    # Strategy 4: Keyword-based fuzzy match
    return fuzzy_match(folder_name.lower())


def fuzzy_match(name: str) -> str | None:
    """
    Match a folder name to a label using crop and disease keywords.
    Only used as a last resort when exact/normalized matching fails.
    """
    name = name.lower()

    # ── Crop detection ───────────────────────────────────────────
    if 'apple' in name:
        if 'scab' in name:           return 'apple_scab'
        if 'black' in name:          return 'apple_black_rot'
        if 'cedar' in name or \
           'rust' in name:           return 'apple_cedar_rust'
        if 'healthy' in name:        return 'apple_healthy'

    if 'corn' in name or 'maize' in name:
        if 'cercospora' in name or \
           'gray' in name:           return 'corn_cercospora_leaf_spot'
        if 'rust' in name:           return 'corn_common_rust'
        if 'blight' in name:         return 'corn_northern_blight'
        if 'healthy' in name:        return 'corn_healthy'

    if 'grape' in name:
        if 'black_rot' in name or \
           'black rot' in name:      return 'grape_black_rot'
        if 'measles' in name or \
           'esca' in name:           return 'grape_black_measles'
        if 'blight' in name or \
           'isariopsis' in name:     return 'grape_leaf_blight'
        if 'healthy' in name:        return 'grape_healthy'

    if 'potato' in name:
        if 'early' in name:          return 'potato_early_blight'
        if 'late' in name:           return 'potato_late_blight'
        if 'healthy' in name:        return 'potato_healthy'

    if 'rice' in name:
        if 'brown' in name:          return 'rice_brown_spot'
        if 'hispa' in name:          return 'rice_hispa'
        if 'blast' in name or \
           'leaf_disease' in name:   return 'rice_leaf_blast'
        if 'healthy' in name:        return 'rice_healthy'

    if 'tomato' in name:
        if 'bacterial' in name:      return 'tomato_bacterial_spot'
        if 'early' in name:          return 'tomato_early_blight'
        if 'late' in name:           return 'tomato_late_blight'
        if 'mold' in name:           return 'tomato_leaf_mold'
        if 'septoria' in name:       return 'tomato_septoria_spot'
        if 'spider' in name or \
           'mite' in name:           return 'tomato_spider_mites'
        if 'target' in name:         return 'tomato_target_spot'
        if 'yellow' in name or \
           'curl' in name:           return 'tomato_yellow_curl'
        if 'mosaic' in name:         return 'tomato_mosaic_virus'
        if 'healthy' in name:        return 'tomato_healthy'

    if 'wheat' in name:
        if 'yellow' in name:         return 'wheat_yellow_rust'
        if 'loose' in name or \
           'smut' in name:           return 'wheat_loose_smut'
        if 'rust' in name:           return 'wheat_leaf_rust'
        if 'healthy' in name:        return 'wheat_healthy'

    if 'pepper' in name:
        if 'bacterial' in name or \
           'spot' in name:           return 'pepper_bacterial_spot'
        if 'healthy' in name:        return 'pepper_healthy'

    return None  # Could not resolve


# ════════════════════════════════════════════════════════════════
# SCAN AND SHOW ALL FOLDERS
# Run this first to see exactly what folders exist
# ════════════════════════════════════════════════════════════════

def scan_dataset():
    """
    Scan the raw dataset and show what folders exist
    and how they will be mapped. Run this before processing.
    """
    print("\n📂 Scanning dataset folders...")
    print("─" * 65)

    folders = sorted([
        f for f in os.listdir(RAW_DATASET_PATH)
        if os.path.isdir(
            os.path.join(RAW_DATASET_PATH, f))
    ])

    resolved   = []
    unresolved = []

    for folder in folders:
        label = resolve_label(folder)
        img_count = len([
            f for f in os.listdir(
                os.path.join(RAW_DATASET_PATH, folder))
            if f.lower().endswith(
                ('.jpg', '.jpeg', '.png'))
        ])

        if label:
            resolved.append((folder, label, img_count))
            print(f"  ✅ {folder}")
            print(f"     → {label} "
                  f"({img_count:,} images)")
        else:
            unresolved.append((folder, img_count))
            print(f"  ❌ {folder} "
                  f"({img_count:,} images) "
                  f"— NO MAPPING")

    print("─" * 65)
    print(f"\n  ✅ Resolved   : {len(resolved)} folders")
    print(f"  ❌ Unresolved : {len(unresolved)} folders")

    if unresolved:
        print("\n⚠️  Unresolved folders "
              "(add to LABEL_MAP manually):")
        for folder, count in unresolved:
            print(f"   '{folder}': 'your_label_here',  "
                  f"# {count} images")

    return resolved, unresolved


# ════════════════════════════════════════════════════════════════
# DIRECTORY CREATION
# ════════════════════════════════════════════════════════════════

def create_output_dirs(all_labels: set):
    """Create output directories for all resolved labels."""
    for split in ['train', 'val', 'test']:
        for label in all_labels:
            path = os.path.join(
                PROCESSED_DATASET, split, label)
            os.makedirs(path, exist_ok=True)
    print(f"\n✅ Output directories created at:"
          f"\n   {PROCESSED_DATASET}")


# ════════════════════════════════════════════════════════════════
# IMAGE VALIDATION & PREPROCESSING
# ════════════════════════════════════════════════════════════════

def validate_image(path: str) -> bool:
    try:
        with Image.open(path) as img:
            img.verify()
        return True
    except Exception:
        return False


def preprocess_and_save(src: str, dst: str):
    with Image.open(src) as img:
        img = img.convert('RGB')
        img = img.resize(
            (IMAGE_SIZE, IMAGE_SIZE),
            Image.LANCZOS)
        img.save(dst, 'JPEG', quality=95)


# ════════════════════════════════════════════════════════════════
# MAIN PROCESSING
# ════════════════════════════════════════════════════════════════

def split_and_process(resolved_folders: list):
    """
    Process all resolved folders.
    Merges images from multiple source folders
    into the same destination label folder.
    (e.g. tomato_early_blight from multiple sources
     all go to the same output folder)
    """
    print(f"\n🔄 Processing {len(resolved_folders)} "
          f"folders...\n")

    total_processed = 0
    total_skipped   = 0

    # Group by destination label
    # (multiple source folders can map to same label)
    label_sources: dict[str, list] = {}

    for folder_name, clean_label, _ in resolved_folders:
        if clean_label not in label_sources:
            label_sources[clean_label] = []
        label_sources[clean_label].append(folder_name)

    for clean_label, source_folders in \
            label_sources.items():

        # Collect all images from all source folders
        all_images = []
        for folder_name in source_folders:
            src_folder = os.path.join(
                RAW_DATASET_PATH, folder_name)
            images = [
                (folder_name, f)
                for f in os.listdir(src_folder)
                if f.lower().endswith(
                    ('.jpg', '.jpeg', '.png'))
                and validate_image(
                    os.path.join(src_folder, f))
            ]
            all_images.extend(images)

        if not all_images:
            continue

        random.shuffle(all_images)
        n       = len(all_images)
        n_train = int(n * TRAIN_RATIO)
        n_val   = int(n * VAL_RATIO)

        splits = {
            'train': all_images[:n_train],
            'val':   all_images[n_train:
                                n_train + n_val],
            'test':  all_images[n_train + n_val:]
        }

        src_display = ', '.join(source_folders) \
            if len(source_folders) > 1 \
            else source_folders[0]

        print(f"  📁 {clean_label}")
        if len(source_folders) > 1:
            print(f"     Sources: {src_display}")
        print(f"     Total: {n:,} | "
              f"Train: {len(splits['train']):,} | "
              f"Val: {len(splits['val']):,} | "
              f"Test: {len(splits['test']):,}")

        for split_name, split_images in splits.items():
            dst_folder = os.path.join(
                PROCESSED_DATASET,
                split_name,
                clean_label)

            for idx, (src_folder_name, img_name) \
                    in enumerate(tqdm(
                split_images,
                desc=f"     {split_name:5s}",
                leave=False
            )):
                src = os.path.join(
                    RAW_DATASET_PATH,
                    src_folder_name,
                    img_name)

                # Use unique name to avoid collisions
                # when merging multiple source folders
                unique_name = f"{src_folder_name}"\
                              f"_{img_name}"
                dst = os.path.join(
                    dst_folder, unique_name)

                try:
                    preprocess_and_save(src, dst)
                    total_processed += 1
                except Exception as e:
                    total_skipped += 1
                    print(f"\n  ❌ {img_name}: {e}")

    print(f"\n✅ Processing complete!")
    print(f"   Processed : {total_processed:,} images")
    print(f"   Skipped   : {total_skipped:,} images")


# ════════════════════════════════════════════════════════════════
# SAVE LABELS
# ════════════════════════════════════════════════════════════════

def save_labels():
    """
    Save labels.json (index → label) and
    class_to_idx.json (label → index) to VS project.
    """
    train_path = os.path.join(PROCESSED_DATASET, 'train')

    if not os.path.exists(train_path):
        print("❌ Train path not found.")
        return []

    labels = sorted([
        d for d in os.listdir(train_path)
        if os.path.isdir(
            os.path.join(train_path, d))
    ])

    # Index → label  (used by InferenceService.cs)
    label_dict = {
        str(i): label
        for i, label in enumerate(labels)
    }

    # Label → index  (used by train_model.py)
    class_to_idx = {
        label: i
        for i, label in enumerate(labels)
    }

    os.makedirs(
        os.path.dirname(LABELS_JSON_PATH),
        exist_ok=True)

    with open(LABELS_JSON_PATH, 'w') as f:
        json.dump(label_dict, f, indent=2)

    idx_path = os.path.join(
        os.path.dirname(LABELS_JSON_PATH),
        "class_to_idx.json")

    with open(idx_path, 'w') as f:
        json.dump(class_to_idx, f, indent=2)

    print(f"\n✅ labels.json saved:")
    print(f"   {LABELS_JSON_PATH}")
    print(f"\n✅ class_to_idx.json saved:")
    print(f"   {idx_path}")
    print(f"\n📋 Final classes ({len(labels)} total):")
    for i, label in enumerate(labels):
        print(f"   {i:3d}: {label}")

    return labels


# ════════════════════════════════════════════════════════════════
# FINAL STATISTICS
# ════════════════════════════════════════════════════════════════

def print_stats():
    print("\n📊 Final Dataset Statistics:")
    print("─" * 50)
    grand_total = 0
    for split in ['train', 'val', 'test']:
        split_path = os.path.join(
            PROCESSED_DATASET, split)
        if not os.path.exists(split_path):
            continue
        total   = 0
        classes = [
            d for d in os.listdir(split_path)
            if os.path.isdir(
                os.path.join(split_path, d))
        ]
        for cls in classes:
            total += len(os.listdir(
                os.path.join(split_path, cls)))
        grand_total += total
        print(f"  {split:8s}: "
              f"{total:6,d} images | "
              f"{len(classes):2d} classes")
    print("─" * 50)
    print(f"  {'TOTAL':8s}: {grand_total:6,d} images")
    print("─" * 50)


# ════════════════════════════════════════════════════════════════
# MAIN
# ════════════════════════════════════════════════════════════════

if __name__ == "__main__":
    print("═" * 65)
    print("  NewSCG — Dataset Preparation (Smart Mapper)")
    print("═" * 65)

    # Step 1: Verify paths
    if not verify_paths():
        print("\n❌ Fix paths in config.py first.")
        exit(1)

    print(f"\n📂 Source : {RAW_DATASET_PATH}")
    print(f"📂 Output : {PROCESSED_DATASET}")

    # Step 2: Scan and resolve all folders
    resolved, unresolved = scan_dataset()

    if not resolved:
        print("\n❌ No folders could be resolved.")
        print("   Check your dataset path.")
        exit(1)

    # Step 3: Create output directories
    all_labels = set(label for _, label, _ in resolved)
    create_output_dirs(all_labels)

    # Step 4: Process and split images
    split_and_process(resolved)

    # Step 5: Save label files to VS project
    save_labels()

    # Step 6: Print statistics
    print_stats()

    if unresolved:
        print(f"\n⚠️  {len(unresolved)} folders "
              f"were not mapped:")
        for folder, count in unresolved:
            print(f"   • {folder} "
                  f"({count:,} images)")
        print("\n   To include them, add entries to "
              "LABEL_MAP in prepare_dataset.py")

    print("\n" + "═" * 65)
    print("  ✅ Dataset preparation complete!")
    print(f"  📁 Dataset  → {PROCESSED_DATASET}")
    print(f"  📋 Labels   → {LABELS_JSON_PATH}")
    print("  ▶  Next step: python train_model.py")
    print("═" * 65)