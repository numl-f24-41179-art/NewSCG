/* ═══════════════════════════════════════════════════════════
   NewSCG — Upload Page JavaScript
   Handles image preview, drag-drop, and validation.
   ═══════════════════════════════════════════════════════════ */

document.addEventListener('DOMContentLoaded', function () {

    const fileInput = document.getElementById('fileInput');
    const dropZone = document.getElementById('dropZone');
    const preview = document.getElementById('imagePreview');
    const previewCont = document.getElementById('previewContainer');
    const placeholder = document.getElementById('uploadPlaceholder');
    const analyzeBtn = document.getElementById('analyzeBtn');
    const loadingState = document.getElementById('loadingState');
    const uploadForm = document.getElementById('uploadForm');

    if (!fileInput) return; // Not on upload page

    // ── File selected via input ──────────────────────────────
    fileInput.addEventListener('change', function () {
        handleFile(this.files[0]);
    });

    // ── Drag over ────────────────────────────────────────────
    dropZone.addEventListener('dragover', function (e) {
        e.preventDefault();
        e.stopPropagation();
        dropZone.classList.add('drag-over');
    });

    // ── Drag leave ───────────────────────────────────────────
    dropZone.addEventListener('dragleave', function (e) {
        e.preventDefault();
        dropZone.classList.remove('drag-over');
    });

    // ── Drop ─────────────────────────────────────────────────
    dropZone.addEventListener('drop', function (e) {
        e.preventDefault();
        e.stopPropagation();
        dropZone.classList.remove('drag-over');

        const files = e.dataTransfer.files;
        if (files.length > 0) {
            // Transfer dropped file to the actual file input
            const dataTransfer = new DataTransfer();
            dataTransfer.items.add(files[0]);
            fileInput.files = dataTransfer.files;
            handleFile(files[0]);
        }
    });

    // ── Handle selected file ─────────────────────────────────
    function handleFile(file) {
        if (!file) return;

        // Client-side validation before server
        const allowedTypes = ['image/jpeg', 'image/png', 'image/webp'];
        const maxSizeMB = 10;

        if (!allowedTypes.includes(file.type)) {
            showUploadError(
                'Please upload a JPG, PNG, or WEBP image.');
            resetPreview();
            return;
        }

        if (file.size > maxSizeMB * 1024 * 1024) {
            showUploadError(
                `File too large. Max size is ${maxSizeMB} MB.`);
            resetPreview();
            return;
        }

        // Show image preview
        const reader = new FileReader();
        reader.onload = function (e) {
            preview.src = e.target.result;
            previewCont.classList.remove('d-none');
            placeholder.classList.add('d-none');
        };
        reader.readAsDataURL(file);

        clearUploadError();
    }

    // ── Form submit — show loading state ─────────────────────
    if (uploadForm) {
        uploadForm.addEventListener('submit', function () {
            if (fileInput.files.length === 0) return;

            if (analyzeBtn) {
                analyzeBtn.disabled = true;
                analyzeBtn.dataset.noLoading = 'true';
            }

            if (loadingState) {
                loadingState.classList.remove('d-none');
            }
        });
    }

    // ── Reset preview to placeholder ─────────────────────────
    function resetPreview() {
        if (previewCont) previewCont.classList.add('d-none');
        if (placeholder) placeholder.classList.remove('d-none');
        if (preview) preview.src = '#';
        fileInput.value = '';
    }

    // ── Show/clear upload error ──────────────────────────────
    function showUploadError(message) {
        let errEl = document.getElementById('uploadError');

        if (!errEl) {
            errEl = document.createElement('div');
            errEl.id = 'uploadError';
            errEl.className = 'alert alert-danger small ' +
                'mt-2 mb-0 rounded-3 border-0';
            dropZone.parentNode.insertBefore(
                errEl, dropZone.nextSibling);
        }

        errEl.textContent = message;
        errEl.style.display = 'block';
    }

    function clearUploadError() {
        const errEl = document.getElementById('uploadError');
        if (errEl) errEl.style.display = 'none';
    }

});