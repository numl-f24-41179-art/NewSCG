# ═══════════════════════════════════════════════════════════════
# NewSCG — Model Training Script
# Reads dataset from : C:\NewSCG_AI\dataset\
# Saves checkpoints  : C:\NewSCG_AI\checkpoints\
# Saves ONNX model   : C:\Advanced Programming Labs\NewSCG\
#                      NewSCG\AI\Models\crop_disease_model.onnx
# ═══════════════════════════════════════════════════════════════

import os
import json
import time
import copy
import torch
import torch.nn as nn
import torch.optim as optim
import torchvision.transforms as transforms
import torchvision.datasets as datasets
import torchvision.models as models
from torch.utils.data import DataLoader
from tqdm import tqdm
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt

# ── Import all paths from central config ─────────────────────────
from config import (
    PROCESSED_DATASET,
    CHECKPOINTS_PATH,
    OUTPUTS_PATH,
    ONNX_MODEL_PATH,
    LABELS_JSON_PATH,
    IMAGE_SIZE,
    BATCH_SIZE,
    NUM_EPOCHS,
    LEARNING_RATE,
    NUM_WORKERS,
    IMAGENET_MEAN,
    IMAGENET_STD,
    verify_paths
)

# ── Device ────────────────────────────────────────────────────────
device = torch.device(
    'cuda' if torch.cuda.is_available() else
    'mps'  if torch.backends.mps.is_available() else
    'cpu'
)
print(f"🖥️  Using device: {device}")

# ── Transforms ───────────────────────────────────────────────────
train_transforms = transforms.Compose([
    transforms.RandomResizedCrop(IMAGE_SIZE, scale=(0.7, 1.0)),
    transforms.RandomHorizontalFlip(p=0.5),
    transforms.RandomVerticalFlip(p=0.1),
    transforms.RandomRotation(degrees=15),
    transforms.ColorJitter(
        brightness=0.3, contrast=0.3,
        saturation=0.3, hue=0.05),
    transforms.ToTensor(),
    transforms.Normalize(
        mean=IMAGENET_MEAN, std=IMAGENET_STD),
])

val_transforms = transforms.Compose([
    transforms.Resize(256),
    transforms.CenterCrop(IMAGE_SIZE),
    transforms.ToTensor(),
    transforms.Normalize(
        mean=IMAGENET_MEAN, std=IMAGENET_STD),
])

def load_datasets():
    train_ds = datasets.ImageFolder(
        root=os.path.join(PROCESSED_DATASET, 'train'),
        transform=train_transforms)
    val_ds = datasets.ImageFolder(
        root=os.path.join(PROCESSED_DATASET, 'val'),
        transform=val_transforms)
    test_ds = datasets.ImageFolder(
        root=os.path.join(PROCESSED_DATASET, 'test'),
        transform=val_transforms)

    train_loader = DataLoader(
        train_ds, batch_size=BATCH_SIZE,
        shuffle=True, num_workers=NUM_WORKERS,
        pin_memory=True)
    val_loader = DataLoader(
        val_ds, batch_size=BATCH_SIZE,
        shuffle=False, num_workers=NUM_WORKERS,
        pin_memory=True)
    test_loader = DataLoader(
        test_ds, batch_size=BATCH_SIZE,
        shuffle=False, num_workers=NUM_WORKERS,
        pin_memory=True)

    print(f"\n📊 Dataset loaded from: {PROCESSED_DATASET}")
    print(f"   Train : {len(train_ds):,} images")
    print(f"   Val   : {len(val_ds):,} images")
    print(f"   Test  : {len(test_ds):,} images")
    print(f"   Classes: {len(train_ds.classes)}")

    return (train_loader, val_loader, test_loader,
            train_ds.classes, len(train_ds.classes))

def build_model(num_classes):
    model = models.resnet18(
        weights=models.ResNet18_Weights.IMAGENET1K_V1)

    for name, param in model.named_parameters():
        if 'layer4' not in name and 'fc' not in name:
            param.requires_grad = False

    in_features = model.fc.in_features
    model.fc = nn.Sequential(
        nn.Dropout(p=0.3),
        nn.Linear(in_features, num_classes))

    return model.to(device)

def train_one_epoch(model, loader, criterion, optimizer):
    model.train()
    running_loss, running_correct, total = 0.0, 0, 0

    for images, labels in tqdm(
        loader, desc='  Training', leave=False
    ):
        images = images.to(device, non_blocking=True)
        labels = labels.to(device, non_blocking=True)

        optimizer.zero_grad()
        outputs = model(images)
        loss    = criterion(outputs, labels)
        loss.backward()
        torch.nn.utils.clip_grad_norm_(
            model.parameters(), max_norm=1.0)
        optimizer.step()

        _, predicted = outputs.max(1)
        running_correct += predicted.eq(labels).sum().item()
        running_loss    += loss.item() * images.size(0)
        total           += images.size(0)

    return running_loss / total, 100. * running_correct / total

@torch.no_grad()
def evaluate(model, loader, criterion, name='Val'):
    model.eval()
    running_loss, running_correct, total = 0.0, 0, 0

    for images, labels in tqdm(
        loader, desc=f'  {name}', leave=False
    ):
        images = images.to(device, non_blocking=True)
        labels = labels.to(device, non_blocking=True)
        outputs = model(images)
        loss    = criterion(outputs, labels)
        _, predicted = outputs.max(1)
        running_correct += predicted.eq(labels).sum().item()
        running_loss    += loss.item() * images.size(0)
        total           += images.size(0)

    return running_loss / total, 100. * running_correct / total

def train(model, train_loader, val_loader, num_classes):
    criterion = nn.CrossEntropyLoss(label_smoothing=0.1)
    optimizer = torch.optim.AdamW(
        filter(lambda p: p.requires_grad, model.parameters()),
        lr=LEARNING_RATE, weight_decay=1e-4)
    scheduler = torch.optim.lr_scheduler.CosineAnnealingLR(
        optimizer, T_max=NUM_EPOCHS, eta_min=1e-6)

    os.makedirs(CHECKPOINTS_PATH, exist_ok=True)
    os.makedirs(OUTPUTS_PATH, exist_ok=True)

    best_val_acc     = 0.0
    best_model_wts   = copy.deepcopy(model.state_dict())
    patience_counter = 0
    patience         = 5
    history = {
        'train_loss':[], 'train_acc':[],
        'val_loss':[], 'val_acc':[]
    }

    print(f"\n🚀 Training for {NUM_EPOCHS} epochs...\n")
    print("─" * 65)

    for epoch in range(1, NUM_EPOCHS + 1):
        start = time.time()

        train_loss, train_acc = train_one_epoch(
            model, train_loader, criterion, optimizer)
        val_loss, val_acc = evaluate(
            model, val_loader, criterion, 'Val')

        scheduler.step()
        elapsed = time.time() - start
        lr = optimizer.param_groups[0]['lr']

        history['train_loss'].append(train_loss)
        history['train_acc'].append(train_acc)
        history['val_loss'].append(val_loss)
        history['val_acc'].append(val_acc)

        print(f"Epoch [{epoch:3d}/{NUM_EPOCHS}] "
              f"Train: {train_acc:.2f}% "
              f"Val: {val_acc:.2f}% "
              f"LR: {lr:.2e} "
              f"Time: {elapsed:.1f}s")

        if val_acc > best_val_acc:
            best_val_acc   = val_acc
            best_model_wts = copy.deepcopy(model.state_dict())
            patience_counter = 0

            # Save checkpoint to EXTERNAL folder
            ckpt = os.path.join(
                CHECKPOINTS_PATH, 'best_model.pth')
            torch.save({
                'epoch': epoch,
                'model_state': model.state_dict(),
                'val_acc': val_acc,
                'num_classes': num_classes
            }, ckpt)
            print(f"  ✅ Best model saved → {ckpt}")
        else:
            patience_counter += 1
            if patience_counter >= patience:
                print(f"\n⏹️  Early stopping.")
                break

    print("─" * 65)
    print(f"\n🏆 Best Val Accuracy: {best_val_acc:.2f}%")

    model.load_state_dict(best_model_wts)

    # Save training plot to EXTERNAL outputs folder
    plot_path = os.path.join(
        OUTPUTS_PATH, 'training_history.png')
    fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(12, 4))
    ax1.plot(history['train_loss'], label='Train',
             color='#2d8a4e')
    ax1.plot(history['val_loss'], label='Val',
             color='#e53935')
    ax1.set_title('Loss'); ax1.legend()
    ax2.plot(history['train_acc'], label='Train',
             color='#2d8a4e')
    ax2.plot(history['val_acc'], label='Val',
             color='#e53935')
    ax2.set_title('Accuracy (%)'); ax2.legend()
    plt.suptitle('NewSCG Training History')
    plt.tight_layout()
    plt.savefig(plot_path, dpi=150)
    print(f"📈 Training plot → {plot_path}")

    return model

def export_to_onnx(model, num_classes):
    """
    Export model to ONNX and save directly
    into the Visual Studio project AI/Models folder.
    """
    model.eval()
    dummy = torch.randn(
        1, 3, IMAGE_SIZE, IMAGE_SIZE).to(device)

    # ── ONNX goes directly INTO the VS project ────────────────
    os.makedirs(os.path.dirname(ONNX_MODEL_PATH), exist_ok=True)

    torch.onnx.export(
        model, dummy, ONNX_MODEL_PATH,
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

    size_mb = os.path.getsize(ONNX_MODEL_PATH) / (1024*1024)
    print(f"\n✅ ONNX model saved to VS project:")
    print(f"   {ONNX_MODEL_PATH}")
    print(f"   Size: {size_mb:.1f} MB")

def save_final_labels(classes):
    """
    Save final labels.json directly into the VS project.
    """
    label_dict = {
        str(i): cls for i, cls in enumerate(classes)}

    os.makedirs(
        os.path.dirname(LABELS_JSON_PATH), exist_ok=True)

    with open(LABELS_JSON_PATH, 'w') as f:
        json.dump(label_dict, f, indent=2)

    print(f"\n✅ labels.json saved to VS project:")
    print(f"   {LABELS_JSON_PATH}")
    print(f"   {len(label_dict)} classes")

# ── MAIN ─────────────────────────────────────────────────────────
if __name__ == "__main__":
    print("═" * 60)
    print("  NewSCG — Model Training")
    print("═" * 60)

    if not verify_paths():
        print("❌ Fix paths in config.py first.")
        exit(1)

    (train_loader, val_loader, test_loader,
     classes, num_classes) = load_datasets()

    model = build_model(num_classes)
    model = train(model, train_loader, val_loader, num_classes)

    criterion = nn.CrossEntropyLoss()
    test_loss, test_acc = evaluate(
        model, test_loader, criterion, 'Test')
    print(f"\n🧪 Test Accuracy: {test_acc:.2f}%")

    export_to_onnx(model, num_classes)
    save_final_labels(classes)

    print("\n" + "═" * 60)
    print("  ✅ Training Complete!")
    print(f"  📁 Model  → {ONNX_MODEL_PATH}")
    print(f"  📋 Labels → {LABELS_JSON_PATH}")
    print("═" * 60)